using Lipad.Models.Realtime;
using Microsoft.JSInterop;

namespace Lipad.Services;

public class AmbientAudioService
{
    private readonly IJSRuntime _js;

    public List<AmbientTrackModel> Tracks { get; } = new()
    {
        new() { TrackId = "cabin", Title = "Cabin White Noise", Category = "Cabin", AudioPath = "audio/cabin-hum.mp3", Volume = 0.5 },
        new() { TrackId = "rain",  Title = "Rain on Runway",    Category = "Rain",  AudioPath = "audio/runway-rain.mp3", Volume = 0.5 },
        new() { TrackId = "lofi",  Title = "Midnight Terminal", Category = "LoFi",  AudioPath = "audio/lofi-terminal.mp3", Volume = 0.5 }
    };

    public AmbientAudioService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task ToggleTrackAsync(AmbientTrackModel track)
    {
        track.IsPlaying = !track.IsPlaying;
        if (track.IsPlaying)
            await _js.InvokeVoidAsync("lipadInterop.playAudio", track.TrackId, track.AudioPath, track.Volume);
        else
            await _js.InvokeVoidAsync("lipadInterop.pauseAudio", track.TrackId);
    }

    public async Task SetVolumeAsync(AmbientTrackModel track, double volume)
    {
        track.Volume = Math.Clamp(volume, 0.0, 1.0);
        await _js.InvokeVoidAsync("lipadInterop.setAudioVolume", track.TrackId, track.Volume);
    }

    public async Task StopAllAsync()
    {
        foreach (var t in Tracks)
        {
            t.IsPlaying = false;
            await _js.InvokeVoidAsync("lipadInterop.pauseAudio", t.TrackId);
        }
    }
}