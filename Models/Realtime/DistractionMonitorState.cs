namespace Lipad.Models.Realtime;

public class DistractionMonitorState
{
    public bool IsTabActive { get; set; } = true;
    public DateTime? LeftTabAtUtc { get; set; }
    public int GraceSecondsRemaining { get; set; } = 5;
    public bool IsInGracePeriod { get; set; }
    public bool PenaltyAppliedForCurrentAbsence { get; set; } // Prevents infinite +1m AFK loops
}