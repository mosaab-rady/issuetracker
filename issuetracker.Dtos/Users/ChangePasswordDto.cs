using System.ComponentModel.DataAnnotations;

namespace issuetracker.Dtos;

public class ChangePasswordDto
{
	[Required]
	public string OldPassword { get; set; }

	[Required]
	public string NewPassword { get; set; }

	[Required]
	[Compare("NewPassword", ErrorMessage = "New Password and Confirm New Password must be the same.")]
	public string ConfirmNewPassword { get; set; }
}