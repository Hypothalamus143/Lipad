using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Lipad.Models.Database;

[Table("whiteboard_snapshots")]
public class WhiteboardSnapshot : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; } // uuid

    [Column("flight_id")]
    public Guid FlightId { get; set; } // uuid (FK -> flights.id)

    [Reference(typeof(Flight), ReferenceAttribute.JoinType.Inner, includeInQuery: true)]
    public Flight? FlightInfo { get; set; }

    [Column("saved_by_user_id")]
    public Guid SavedByUserId { get; set; } // uuid (FK -> profiles.id)

    [Column("title")]
    public string Title { get; set; } = string.Empty; // text

    [Column("image_url")]
    public string ImageUrl { get; set; } = string.Empty; // text

    [Column("canvas_data_json")]
    public string? CanvasDataJson { get; set; } // jsonb / text

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } // timestamptz
}