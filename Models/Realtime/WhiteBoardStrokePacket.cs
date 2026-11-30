namespace Lipad.Models.Realtime;

public class WhiteboardStrokePacket
{
    public Guid SenderUserId { get; set; }
    public Guid? TargetUserId { get; set; } // Used for SyncRequest & SyncResponse
    public string Action { get; set; } = "Draw"; // Draw, Erase, Clear, SyncRequest, SyncResponse, LoadImage
    public string ColorHex { get; set; } = "#1E293B";
    public double BrushWidth { get; set; } = 3.0;
    public List<StrokePoint> Points { get; set; } = new();
    public string? ImageDataUrl { get; set; } // Used for SyncResponse & LoadImage
}