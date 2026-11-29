namespace Lipad.Models.Realtime;

public class AmbientTrackModel
{
    public string TrackId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string AudioPath { get; set; } = string.Empty;
    public bool IsPlaying { get; set; }
    public double Volume { get; set; } = 0.5;
}