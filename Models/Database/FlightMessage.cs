using Lipad.Models.Constants;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Lipad.Models.Database;

[Table("flight_messages")]
public class FlightMessage : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; } // uuid

    [Column("flight_id")]
    public Guid FlightId { get; set; } // uuid (FK -> flights.id)

    [Column("user_id")]
    public Guid UserId { get; set; } // uuid (FK -> profiles.id)

    [Reference(typeof(Profile), ReferenceAttribute.JoinType.Inner, includeInQuery: true)]
    public Profile? SenderProfile { get; set; }

    [Column("content")]
    public string Content { get; set; } = string.Empty; // text

    [Column("message_type")]
    public string MessageType { get; set; } = MessageTypes.UserChat; // text

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } // timestamptz
}