using issuetracker.Entities;
using issuetracker.Services;

namespace issuetracker.notification;
public class NotificationMethods : INotificationMethods
{
	private readonly INotificationService notificationService;

	public NotificationMethods(INotificationService notificationService)
	{
		this.notificationService = notificationService;
	}


	// method to create notification in db
	public async Task CreateNotification(string text, CreatedInType createdInType, Guid createdInId, AppUser toUser)
	{
		Notification notification = new()
		{
			Text = text,
			CreatedIn = createdInType,
			CreatedInId = createdInId,
			ToUser = toUser
		};

		await notificationService.CreateNotification(notification);
	}
}
