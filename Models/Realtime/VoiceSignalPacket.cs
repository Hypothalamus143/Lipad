namespace Lipad.Models.Realtime;

public class VoiceSignalPacket
{
    public Guid SenderUserId { get; set; }
    public Guid? TargetUserId { get; set; }
    public string Type { get; set; } = string.Empty; // join-voice, leave-voice, offer, answer, ice
    public string? Sdp { get; set; }
    public string? CandidateJson { get; set; }
}