using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace issuetracker.Dtos;

public class EditImageDto
{
	[Required]
	public IFormFile Image { get; set; }
}