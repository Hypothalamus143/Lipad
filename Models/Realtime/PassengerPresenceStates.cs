namespace Lipad.Models.Realtime;

public class PassengerPresenceState
{
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string SeatNumber { get; set; } = "1A";
    public string LiveStatus { get; set; } = "Ready"; // Ready, Focusing, AwayWarning, Offline
    public bool InVoice { get; set; }
    public bool IsMuted { get; set; } = true;
    public bool RequestReply { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}