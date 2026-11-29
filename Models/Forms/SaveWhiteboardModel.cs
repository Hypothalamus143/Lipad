using System.ComponentModel.DataAnnotations;

namespace Lipad.Models.Forms;

public class SaveWhiteboardModel
{
    [Required(ErrorMessage = "Please give this whiteboard a title.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Title must be between 2 and 60 characters.")]
    [RegularExpression(@"^.*\S.*$", ErrorMessage = "Title cannot be blank.")]
    public string Title { get; set; } = string.Empty;
}