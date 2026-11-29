using System.ComponentModel.DataAnnotations;

namespace Lipad.Models.Forms;

public class ChatInputModel
{
    [Required(ErrorMessage = "Message cannot be empty.")]
    [StringLength(500, ErrorMessage = "Message cannot exceed 500 characters.")]
    [RegularExpression(@"^.*\S.*$", ErrorMessage = "Message cannot be only whitespace.")]
    public string MessageText { get; set; } = string.Empty;
}