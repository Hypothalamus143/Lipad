namespace Lipad.Models.Realtime;

public class FlightTimerState
{
    public TimeSpan TimeRemaining { get; set; }
    public TimeSpan TimeElapsed { get; set; }
    public double ProgressPercent { get; set; } // 0.0 to 100.0 (uses Planned + Group Delay)
    public int TotalGroupDelaySeconds { get; set; }
    public string CurrentPhase { get; set; } = "Boarding"; // Boarding, Takeoff, Cruising, Approach, Landed
    public bool IsDelayed => TotalGroupDelaySeconds > 0;
}