using issuetracker.Aws;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace issuetracker.Images;

public class ImageMehods : IImageMethods
{
	private readonly IS3Client s3Client;
	private readonly IConfiguration configuration;

	public ImageMehods(IS3Client s3Client, IConfiguration configuration)
	{
		this.s3Client = s3Client;
		this.configuration = configuration;
	}


	public async Task DeleteImage(string name)
	{
		string filename = name.Split(".com/")[1];
		await s3Client.DeleteImage(filename);
	}

	public async Task<string> UploadImage(IFormFile image, string name)
	{
		string imageName = await s3Client.UploadImage(image, name);
		string imageUrl = $"https://{configuration["AWS:BucketName"]}.s3.amazonaws.com/{imageName}";
		return imageUrl;
	}
}