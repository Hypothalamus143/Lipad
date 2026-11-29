using System.ComponentModel.DataAnnotations;

namespace Lipad.Models.Forms;

public class CreateFlightModel
{
    [Required(ErrorMessage = "Please enter a study topic or goal.")]
    [StringLength(80, MinimumLength = 3, ErrorMessage = "Topic must be between 3 and 80 characters.")]
    [RegularExpression(@"^.*\S.*$", ErrorMessage = "Topic cannot be blank spaces.")]
    public string Topic { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select or enter a flight duration.")]
    [Range(15, 240, ErrorMessage = "Flight duration must be between 15 and 240 minutes.")]
    public int DurationMinutes { get; set; } = 30;

    [Required]
    [Range(1, 20, ErrorMessage = "Passenger capacity must be between 1 and 20.")]
    public int MaxPassengers { get; set; } = 8;

    public bool StrictModeEnabled { get; set; } = true;

    public bool TurbulenceShakeEnabled { get; set; } = true;
}