using System.ComponentModel.DataAnnotations;

namespace Lipad.Models.Forms;

public class ProfileEditModel
{
    [Required(ErrorMessage = "Display name is required.")]
    [StringLength(30, MinimumLength = 2, ErrorMessage = "Display name must be between 2 and 30 characters.")]
    [RegularExpression(@"^.*\S.*$", ErrorMessage = "Display name cannot be blank.")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please choose an avatar.")]
    public string SelectedAvatarKey { get; set; } = "pilot_01";
}