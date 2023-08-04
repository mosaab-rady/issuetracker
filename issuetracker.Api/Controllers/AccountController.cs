using AutoMapper;
using issuetracker.Dtos;
using issuetracker.Email;
using issuetracker.Entities;
using issuetracker.Images;
using issuetracker.notification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace issuetracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountController : ControllerBase
{
	private readonly UserManager<AppUser> userManager;
	private readonly RoleManager<IdentityRole> roleManager;
	private readonly SignInManager<AppUser> signInManager;
	private readonly IEmailSender emailSender;
	private readonly IMapper mapper;
	private readonly IConfiguration configuration;
	private readonly IImageMethods imageMethods;

	private readonly INotificationMethods notificationMethods;

	public AccountController(
		UserManager<AppUser> userManager,
		RoleManager<IdentityRole> roleManager,
		SignInManager<AppUser> signInManager,
		IEmailSender emailSender,
		IMapper mapper,
		IConfiguration configuration,
		INotificationMethods notificationMethods,
		IImageMethods imageMethods)
	{
		this.userManager = userManager;
		this.roleManager = roleManager;
		this.signInManager = signInManager;
		this.emailSender = emailSender;
		this.mapper = mapper;
		this.configuration = configuration;
		this.notificationMethods = notificationMethods;
		this.imageMethods = imageMethods;
	}

	[HttpGet("isAuthenticted")]
	public async Task<ActionResult<UserDto>> IsAuthenticated()
	{
		if (User.Identity.IsAuthenticated)
		{
			AppUser user = await userManager.FindByEmailAsync(User.Identity.Name);
			UserDto userDto = mapper.Map<UserDto>(user);
			userDto.Roles = (await userManager.GetRolesAsync(user)).ToList();

			return userDto;
		}
		return Unauthorized();
	}

	[HttpGet("isEmailUsed")]
	public async Task<Boolean> IsEmailUsed(string email)
	{
		var user = await userManager.FindByEmailAsync(email);

		if (user is null)
		{
			return false;
		}
		return true;
	}

	[HttpPost("login")]
	public async Task<ActionResult<UserDto>> LogIn(LoginDto model)
	{
		var user = await userManager.FindByEmailAsync(model.Email);

		if (user is null)
		{
			return Problem(
			detail: "Invalid Email or Password",
			statusCode: StatusCodes.Status400BadRequest);
		}

		// if (user != null && !user.EmailConfirmed && (await userManager.CheckPasswordAsync(user, model.Password)))
		// {
		// 	return Problem(
		// 		detail: "Email not confirmed yet.",
		// 		statusCode: StatusCodes.Status400BadRequest);
		// }

		var result = await signInManager.PasswordSignInAsync(user, model.Password, isPersistent: model.RememberMe, lockoutOnFailure: false);

		if (!result.Succeeded)
		{
			return Problem(
				detail: "Invalid Email or Password",
				statusCode: StatusCodes.Status400BadRequest);
		}

		UserDto userDto = mapper.Map<UserDto>(user);
		userDto.Roles = (await userManager.GetRolesAsync(user)).ToList();

		return userDto;

	}

	[HttpPost("signup")]
	public async Task<IActionResult> Signup([FromForm] RegisterDto model)
	{

		string imageUrl = "";

		if (model.Image != null)
		{
			if (!model.Image.ContentType.StartsWith("image"))
			{
				return Problem(
					detail: "Image field must be an image.",
					statusCode: StatusCodes.Status400BadRequest);
			}
			imageUrl = await imageMethods.UploadImage(model.Image, $"{model.FirstName}--{model.LastName}");


		}

		AppUser user = new()
		{
			FirstName = model.FirstName,
			LastName = model.LastName,
			Email = model.Email,
			UserName = model.Email,
			Image = imageUrl
		};

		var result = await userManager.CreateAsync(user, model.Password);

		if (!result.Succeeded)
		{
			if (model.Image != null)
			{
				await imageMethods.DeleteImage(imageUrl);
			}
			List<string> errors = new List<string>();
			foreach (var err in result.Errors)
			{
				errors.Add(err.Description);
			}
			return BadRequest(error: new { errors = errors });
		}


		try
		{
			await userManager.AddToRoleAsync(user, "member");
		}
		catch (System.InvalidOperationException)
		{
			IdentityRole role = new() { Name = "member" };
			await roleManager.CreateAsync(role);
			await userManager.AddToRoleAsync(user, "member");
		}

		// string token = await userManager.GenerateEmailConfirmationTokenAsync(user);

		// string code = HttpUtility.UrlEncode(token);

		// string url = configuration["UI:Url"];

		// string confiramtionLink = $"{url}/email-confirmed?userId={user.Id}&token={code}";


		// var confiramtionLink = Url.Action("EmailConfirmed", "/Account", new { userId = user.Id, token = token }, Request.Scheme);


		// send Email
		// try
		// {
		// 	await emailSender.SendConfirmationLink(user.Email, confiramtionLink);
		// }
		// catch (System.Exception)
		// {
		// 	await userManager.DeleteAsync(user);
		// 	await s3Client.DeleteImage(user.Image);

		// 	return Problem(
		// 		detail: "we can not send you a verification email please try later!!",
		// 		statusCode: StatusCodes.Status500InternalServerError);
		// }


		// send notification to managers
		var managers = await userManager.GetUsersInRoleAsync("manager");
		foreach (var manager in managers)
		{
			await notificationMethods.CreateNotification(
				$"{user.FirstName} have signed up check him out.",
				CreatedInType.User,
				Guid.Parse(user.Id),
				manager);
		}


		return Ok(new
		{
			statusCode = StatusCodes.Status200OK,
			detail = "thank you for signing up."
		});

	}


	[Authorize]
	[HttpPost("logout")]
	public async Task<IActionResult> Logout()
	{
		await signInManager.SignOutAsync();

		return NoContent();
	}

	// identity redirect url
	[AcceptVerbs("GET", "POST")]
	[Route("notloggedin")]
	public IActionResult NotLoggedIn()
	{
		return Problem(
			detail: "You are not logged in please log in first to get access.",
			statusCode: StatusCodes.Status401Unauthorized);
	}

	[AcceptVerbs("GET", "POST")]
	[Route("AccessDenied")]
	public IActionResult AccessDenied()
	{
		return Problem(
			detail: "You do not have permission to access this resource.",
			statusCode: StatusCodes.Status403Forbidden);
	}


	[HttpGet("EmailConfirmed")]
	public async Task<IActionResult> EmailConfirmed(string userId, string token)
	{
		if (userId == null || token == null)
		{
			return NotFound();
		}

		var user = await userManager.FindByIdAsync(userId);
		if (user is null)
		{
			return NotFound();
		}

		var result = await userManager.ConfirmEmailAsync(user, token);
		if (!result.Succeeded)
		{
			return BadRequest();
		}

		await signInManager.SignInAsync(user, isPersistent: false);

		return Ok(new
		{
			statusCode = StatusCodes.Status200OK,
			detail = "You confirmed your email successfully"
		});
	}



	// edit user image
	[Authorize]
	[HttpPost("editImage")]
	public async Task<ActionResult<UserDto>> EditImage([FromForm] EditImageDto editImageDto)
	{
		// get the signned in user
		var signnedInUser = await userManager.FindByEmailAsync(User.Identity.Name);
		string oldImage = signnedInUser.Image;


		// make sure the field is image
		if (!editImageDto.Image.ContentType.StartsWith("image"))
		{
			return Problem(
				detail: "Image field must be an Image.",
				statusCode: StatusCodes.Status400BadRequest);
		}

		// upload the image 
		string newImageUrl = await imageMethods.UploadImage(editImageDto.Image, $"{signnedInUser.FirstName}--{signnedInUser.LastName}");

		// update user info
		signnedInUser.Image = newImageUrl;

		IdentityResult result = await userManager.UpdateAsync(signnedInUser);

		// if result is not succeeded delete the image and return bad request
		if (!result.Succeeded)
		{
			// delete image
			await imageMethods.DeleteImage(newImageUrl);

			// return bad request with errors
			List<string> errors = new List<string>();
			foreach (var err in result.Errors)
			{
				errors.Add(err.Description);
			}
			return BadRequest(error: new { errors = errors });
		}

		//delete the old image 
		// use try catch because there is an error in aws account
		try
		{
			await imageMethods.DeleteImage(oldImage);
		}
		catch { }


		// return userDto
		UserDto userDto = mapper.Map<UserDto>(signnedInUser);
		userDto.Roles = (await userManager.GetRolesAsync(signnedInUser)).ToList();

		return userDto;

	}



	[Authorize]
	[HttpPost("editName")]
	public async Task<ActionResult<UserDto>> EditName(EditNameDto editNameDto)
	{
		// get user
		AppUser signnedInUser = await userManager.FindByEmailAsync(User.Identity.Name);


		// update user info
		signnedInUser.FirstName = editNameDto.FirstName;
		signnedInUser.LastName = editNameDto.LastName;


		IdentityResult result = await userManager.UpdateAsync(signnedInUser);

		// if failed return err
		if (!result.Succeeded)
		{
			List<string> errors = new List<string>();
			foreach (var err in result.Errors)
			{
				errors.Add(err.Description);
			}
			return BadRequest(error: new { errors = errors });
		}

		// return userDto
		UserDto userDto = mapper.Map<UserDto>(signnedInUser);
		userDto.Roles = (await userManager.GetRolesAsync(signnedInUser)).ToList();

		return userDto;

	}



	// change password
	[Authorize]
	[HttpPost("changePassword")]
	public async Task<ActionResult<UserDto>> ChangePassword(ChangePasswordDto changePasswordDto)
	{
		// get current user
		AppUser signnedInUser = await userManager.FindByEmailAsync(User.Identity.Name);

		// confirm old password and change to new password
		IdentityResult result = await userManager.ChangePasswordAsync(
				signnedInUser,
				changePasswordDto.OldPassword,
				changePasswordDto.NewPassword);

		// check result
		if (!result.Succeeded)
		{
			List<string> errors = new List<string>();
			foreach (var err in result.Errors)
			{
				errors.Add(err.Description);
			}
			return BadRequest(error: new { errors = errors });
		}


		// return userDto
		UserDto userDto = mapper.Map<UserDto>(signnedInUser);
		userDto.Roles = (await userManager.GetRolesAsync(signnedInUser)).ToList();

		return userDto;
	}

}