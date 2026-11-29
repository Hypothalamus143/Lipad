using Lipad.Models.Constants;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Lipad.Models.Database;

[Table("boarding_passes")]
public class BoardingPass : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; } // uuid

    [Column("flight_id")]
    public Guid FlightId { get; set; } // uuid (FK -> flights.id)

    [Column("user_id")]
    public Guid UserId { get; set; } // uuid (FK -> profiles.id)

    [Column("pass_number")]
    public string PassNumber { get; set; } = string.Empty; // text (UNIQUE)

    [Column("topic")]
    public string Topic { get; set; } = string.Empty; // text

    [Column("origin_code")]
    public string OriginCode { get; set; } = "MNL"; // text

    [Column("destination_code")]
    public string DestinationCode { get; set; } = string.Empty; // text

    [Column("flight_class")]
    public string FlightClass { get; set; } = FlightClasses.Economy; // text

    [Column("planned_duration_minutes")]
    public int PlannedDurationMinutes { get; set; } // int4

    [Column("group_delay_seconds")]
    public int GroupDelaySeconds { get; set; } // int4 (Total +30s delays the crew survived)

    [Column("landing_grade")]
    public string LandingGrade { get; set; } = LandingGrades.Smooth; // text (Shared by whole crew)

    [Column("issued_at")]
    public DateTime IssuedAt { get; set; } // timestamptz
}