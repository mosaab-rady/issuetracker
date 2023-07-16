using issuetracker.Aws;
using Microsoft.AspNetCore.Http;

namespace issuetracker.Images;

public class ImageMehods : IImageMethods
{
	private readonly IS3Client s3Client;

	public ImageMehods(IS3Client s3Client)
	{
		this.s3Client = s3Client;
	}


	public async Task DeleteImage(string name)
	{
		string filename = name.Split(".com/")[1];
		await s3Client.DeleteImage(filename);
	}

	public async Task<string> UploadImage(IFormFile image, string name)
	{
		return await s3Client.UploadImage(image, name);
	}
}