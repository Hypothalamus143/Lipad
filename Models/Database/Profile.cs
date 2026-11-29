using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Lipad.Models.Database;

[Table("profiles")]
public class Profile : BaseModel
{
    [PrimaryKey("id", true)] // Matches auth.users.id
    public Guid Id { get; set; } // uuid (PK, FK -> auth.users.id)

    [Column("username")]
    public string Username { get; set; } = string.Empty; // text (UNIQUE, NOT NULL)

    [Column("display_name")]
    public string DisplayName { get; set; } = string.Empty; // text

    [Column("avatar_key")]
    public string AvatarKey { get; set; } = "pilot_01"; // text

    [Column("total_flight_minutes")]
    public int TotalFlightMinutes { get; set; } // int4 (default 0)

    [Column("completed_flights_count")]
    public int CompletedFlightsCount { get; set; } // int4 (default 0)

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } // timestamptz
}