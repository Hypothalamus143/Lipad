using System.ComponentModel.DataAnnotations;

namespace Lipad.Models.Forms;

public class JoinFlightModel
{
    [Required(ErrorMessage = "Flight code is required.")]
    [RegularExpression(@"^LP-\d{4}$", ErrorMessage = "Flight code must match LP-1234 (4 digits).")]
    public string FlightCode { get; set; } = string.Empty;
}