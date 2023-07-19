using System.ComponentModel.DataAnnotations;

namespace issuetracker.Dtos;

public class EditNameDto
{
	[Required]
	public string FirstName { get; set; }

	[Required]
	public string LastName { get; set; }
}