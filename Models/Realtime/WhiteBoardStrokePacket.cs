namespace Lipad.Models.Realtime;

public class WhiteboardStrokePacket
{
    public Guid SenderUserId { get; set; }
    public string Action { get; set; } = "Draw"; // Draw, Erase, Undo, Clear
    public string ColorHex { get; set; } = "#1E293B";
    public double BrushWidth { get; set; } = 3.0;
    public List<StrokePoint> Points { get; set; } = new();
}