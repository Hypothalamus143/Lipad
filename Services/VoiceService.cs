using Lipad.Models.Realtime;
using Microsoft.JSInterop;

namespace Lipad.Services;

public class VoiceService : IAsyncDisposable
{
    private readonly IJSRuntime _js;
    private readonly FlightRealtimeService _realtime;
    private readonly DistractionService _distraction;

    private DotNetObjectReference<VoiceService>? _dotNetRef;
    private Guid _myUserId;

    public bool IsInVoice { get; private set; }
    public bool IsMuted { get; private set; } = true;
    public bool IsBusy { get; private set; }
    public string? Error { get; private set; }

    public VoiceService(IJSRuntime js, FlightRealtimeService realtime, DistractionService distraction)
    {
        _js = js;
        _realtime = realtime;
        _distraction = distraction;
    }

    public async Task<bool> JoinVoiceAsync(Guid myUserId)
    {
        if (IsInVoice || IsBusy) return IsInVoice;

        IsBusy = true;
        Error = null;
        _myUserId = myUserId;

        try
        {
            _distraction.SuppressFocusChecks = true;

            _dotNetRef ??= DotNetObjectReference.Create(this);
            var ok = await _js.InvokeAsync<bool>(
                "lipadInterop.joinVoice",
                _dotNetRef,
                myUserId.ToString());

            if (!ok)
            {
                Error = "Microphone permission denied or no microphone found.";
                return false;
            }

            IsInVoice = true;
            IsMuted = true;

            await _realtime.BroadcastVoiceSignalAsync(new VoiceSignalPacket
            {
                SenderUserId = _myUserId,
                Type = "join-voice"
            });

            return true;
        }
        catch (Exception ex)
        {
            Error = $"Could not join voice: {ex.Message}";
            return false;
        }
        finally
        {
            _distraction.SuppressFocusChecks = false;
            IsBusy = false;
        }
    }

    public async Task SetMutedAsync(bool muted)
    {
        if (!IsInVoice) return;
        IsMuted = muted;
        await _js.InvokeVoidAsync("lipadInterop.setVoiceMuted", muted);
    }

    public async Task LeaveVoiceAsync()
    {
        if (!IsInVoice) return;

        IsInVoice = false;
        IsMuted = true;

        try
        {
            await _js.InvokeVoidAsync("lipadInterop.leaveVoice");
            await _realtime.BroadcastVoiceSignalAsync(new VoiceSignalPacket
            {
                SenderUserId = _myUserId,
                Type = "leave-voice"
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Leave voice warning: {ex.Message}");
        }
    }

    public async Task HandleSignalAsync(VoiceSignalPacket packet)
    {
        if (!IsInVoice || packet.SenderUserId == _myUserId) return;
        if (packet.TargetUserId != null && packet.TargetUserId != _myUserId) return;

        await _js.InvokeVoidAsync(
            "lipadInterop.handleVoiceSignal",
            packet.Type,
            packet.SenderUserId.ToString(),
            packet.Sdp,
            packet.CandidateJson);
    }

    [JSInvokable]
    public async Task SendVoiceSignal(string type, string? targetUserId, string? sdp, string? candidateJson)
    {
        Guid? targetGuid = Guid.TryParse(targetUserId, out var parsed) ? parsed : null;

        await _realtime.BroadcastVoiceSignalAsync(new VoiceSignalPacket
        {
            SenderUserId = _myUserId,
            TargetUserId = targetGuid,
            Type = type,
            Sdp = sdp,
            CandidateJson = candidateJson
        });
    }

    public async ValueTask DisposeAsync()
    {
        await LeaveVoiceAsync();
        _dotNetRef?.Dispose();
        _dotNetRef = null;
    }
}