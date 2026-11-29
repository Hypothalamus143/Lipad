namespace Lipad.Models.Realtime;

public class TurbulenceAlertPacket
{
    public Guid TriggeredByUserId { get; set; }
    public string TriggeredByUsername { get; set; } = string.Empty;
    public int SecondsAdded { get; set; } = 30;
    public int NewTotalDelaySeconds { get; set; }
    public DateTime NewExpectedArrivalAtUtc { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}