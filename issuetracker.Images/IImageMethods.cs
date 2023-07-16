using Microsoft.AspNetCore.Http;

namespace issuetracker.Images;
public interface IImageMethods
{
	Task<string> UploadImage(IFormFile image, string name);
	Task DeleteImage(string name);
}