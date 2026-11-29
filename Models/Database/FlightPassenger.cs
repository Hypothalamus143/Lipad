using Lipad.Models.Constants;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Lipad.Models.Database;

[Table("flight_passengers")]
public class FlightPassenger : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; } // uuid

    [Column("flight_id")]
    public Guid FlightId { get; set; } // uuid (FK -> flights.id)

    [Column("user_id")]
    public Guid UserId { get; set; } // uuid (FK -> profiles.id)

    [Reference(typeof(Profile), ReferenceAttribute.JoinType.Inner, includeInQuery: true)]
    public Profile? PassengerProfile { get; set; }

    [Column("seat_number")]
    public string SeatNumber { get; set; } = "1A"; // text

    [Column("status")]
    public string Status { get; set; } = PassengerStatuses.Boarded; // text

    [Column("distraction_count")]
    public int DistractionCount { get; set; } // int4 (Optional cabin log counter)

    [Column("joined_at")]
    public DateTime JoinedAt { get; set; } // timestamptz

    [Column("landed_at")]
    public DateTime? LandedAt { get; set; } // timestamptz
}