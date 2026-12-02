using Lipad.Models.Database;
using Lipad.Models.Realtime;
using Supabase.Realtime;
using Supabase.Realtime.Interfaces;
using Supabase.Realtime.PostgresChanges;
using static Supabase.Realtime.PostgresChanges.PostgresChangesOptions;

namespace Lipad.Services;

public class FlightRealtimeService : IAsyncDisposable
{
    private readonly Supabase.Client _supabase;
    private RealtimeChannel? _channel;
    private RealtimeChannel? _whiteboardChannel;
    private RealtimeChannel? _voiceChannel;
    private RealtimePresence<PassengerPresenceState>? _presence;
    private RealtimeBroadcast<TurbulenceBroadcast>? _turbulenceBroadcast;
    private RealtimeBroadcast<WhiteboardBroadcast>? _whiteboardBroadcast;
    private RealtimeBroadcast<VoiceSignalBroadcast>? _voiceBroadcast;

    public event Action<Flight>? OnFlightUpdated;
    public event Action<FlightPassenger>? OnPassengerChanged;
    public event Action<FlightMessage>? OnMessageInserted;
    public event Action<List<PassengerPresenceState>>? OnPresenceSynced;
    public event Action<TurbulenceAlertPacket>? OnTurbulenceReceived;
    public event Action<WhiteboardStrokePacket>? OnWhiteboardStrokeReceived;
    public event Action<VoiceSignalPacket>? OnVoiceSignalReceived;

    public FlightRealtimeService(Supabase.Client supabase)
    {
        _supabase = supabase;
    }

    public async Task JoinRoomAsync(Guid flightId, PassengerPresenceState myInitialPresence)
    {
        LeaveRoom();

        await _supabase.Realtime.ConnectAsync();

        // --- CHANNEL 1: Flight DB changes, Presence & Turbulence ---
        _channel = _supabase.Realtime.Channel($"flight-{flightId}");

        _channel.OnPostgresChange((_, change) =>
        {
            var updated = change.Model<Flight>();
            if (updated != null && updated.Id == flightId)
                OnFlightUpdated?.Invoke(updated);
        }, ListenType.Updates, new PostgresChangesFilter
        {
            Schema = "public",
            Table = "flights",
            Filter = $"id=eq.{flightId}"
        });

        _channel.OnPostgresChange((_, change) =>
        {
            var passenger = change.Model<FlightPassenger>();
            if (passenger != null && passenger.FlightId == flightId)
                OnPassengerChanged?.Invoke(passenger);
        }, ListenType.All, new PostgresChangesFilter
        {
            Schema = "public",
            Table = "flight_passengers",
            Filter = $"flight_id=eq.{flightId}"
        });

        _channel.OnPostgresChange((_, change) =>
        {
            var message = change.Model<FlightMessage>();
            if (message != null && message.FlightId == flightId)
                OnMessageInserted?.Invoke(message);
        }, ListenType.Inserts, new PostgresChangesFilter
        {
            Schema = "public",
            Table = "flight_messages",
            Filter = $"flight_id=eq.{flightId}"
        });

        _presence = _channel.Register<PassengerPresenceState>(myInitialPresence.UserId.ToString());
        _presence.AddPresenceEventHandler(IRealtimePresence.EventType.Sync, (_, _) =>
        {
            if (_presence == null) return;
            var list = _presence.CurrentState.Values
                .SelectMany(entries => entries)
                .ToList();
            OnPresenceSynced?.Invoke(list);
        });

        _turbulenceBroadcast = _channel.Register<TurbulenceBroadcast>(broadcastSelf: true);
        _turbulenceBroadcast.AddBroadcastEventHandler((_, _) =>
        {
            var packet = _turbulenceBroadcast.Current()?.Payload;
            if (packet != null) OnTurbulenceReceived?.Invoke(packet);
        });

        await _channel.Subscribe();
        await _presence.Track(myInitialPresence);

        // --- CHANNEL 2: Collaborative Whiteboard Broadcast ---
        _whiteboardChannel = _supabase.Realtime.Channel($"whiteboard-{flightId}");

        _whiteboardBroadcast = _whiteboardChannel.Register<WhiteboardBroadcast>(broadcastSelf: false);
        _whiteboardBroadcast.AddBroadcastEventHandler((_, _) =>
        {
            var stroke = _whiteboardBroadcast.Current()?.Payload;
            if (stroke != null) OnWhiteboardStrokeReceived?.Invoke(stroke);
        });

        await _whiteboardChannel.Subscribe();

        // --- CHANNEL 3: WebRTC Audio Signaling Broadcast ---
        _voiceChannel = _supabase.Realtime.Channel($"voice-{flightId}");

        _voiceBroadcast = _voiceChannel.Register<VoiceSignalBroadcast>(broadcastSelf: false);
        _voiceBroadcast.AddBroadcastEventHandler((_, _) =>
        {
            var signal = _voiceBroadcast.Current()?.Payload;
            if (signal != null) OnVoiceSignalReceived?.Invoke(signal);
        });

        await _voiceChannel.Subscribe();
    }

    public async Task EnsureSocketConnectedAsync(PassengerPresenceState currentPresence)
    {
        try
        {
            await _supabase.Realtime.ConnectAsync();
            if (_presence != null)
                await _presence.Track(currentPresence);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Realtime reconnect warning: {ex.Message}");
        }
    }

    public async Task UpdatePresenceAsync(PassengerPresenceState state)
    {
        if (_presence != null)
            await _presence.Track(state);
    }

    public async Task BroadcastTurbulenceAsync(TurbulenceAlertPacket alert)
    {
        if (_turbulenceBroadcast != null)
            await _turbulenceBroadcast.Send("turbulence", new TurbulenceBroadcast { Payload = alert });
    }

    public async Task BroadcastStrokeAsync(WhiteboardStrokePacket stroke)
    {
        if (_whiteboardBroadcast != null)
            await _whiteboardBroadcast.Send("stroke", new WhiteboardBroadcast { Payload = stroke });
    }

    public async Task BroadcastVoiceSignalAsync(VoiceSignalPacket signal)
    {
        if (_voiceBroadcast != null)
            await _voiceBroadcast.Send("voice", new VoiceSignalBroadcast { Payload = signal });
    }

    public void LeaveRoom()
    {
        if (_channel != null)
        {
            _channel.Unsubscribe();
            _channel = null;
            _presence = null;
            _turbulenceBroadcast = null;
        }

        if (_whiteboardChannel != null)
        {
            _whiteboardChannel.Unsubscribe();
            _whiteboardChannel = null;
            _whiteboardBroadcast = null;
        }

        if (_voiceChannel != null)
        {
            _voiceChannel.Unsubscribe();
            _voiceChannel = null;
            _voiceBroadcast = null;
        }
    }

    public ValueTask DisposeAsync()
    {
        LeaveRoom();
        return ValueTask.CompletedTask;
    }
}