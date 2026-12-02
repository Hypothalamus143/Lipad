using Newtonsoft.Json;
using Supabase.Realtime.Models;

namespace Lipad.Models.Realtime;

public class PassengerPresenceState : BasePresence
{
    [JsonProperty("userId")]
    public Guid UserId { get; set; }

    [JsonProperty("username")]
    public string Username { get; set; } = string.Empty;

    [JsonProperty("seatNumber")]
    public string SeatNumber { get; set; } = "1A";

    [JsonProperty("liveStatus")]
    public string LiveStatus { get; set; } = "Ready";

    [JsonProperty("inVoice")]
    public bool InVoice { get; set; }

    [JsonProperty("isMuted")]
    public bool IsMuted { get; set; } = true;

    [JsonProperty("updatedAtUtc")]
    public DateTime UpdatedAtUtc { get; set; }
}