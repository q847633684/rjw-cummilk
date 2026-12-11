using ACI.Core.Constants;

namespace ACI.Core.Strings;

public static class LoreThemeManager
{
	public static void ApplyCurrentTheme()
	{
		StringRepository.RefreshAllDefsWithCurrentTheme();
	}

	public static string? GetThemedNotificationTitle(NotificationType type)
	{
		NotificationStringKey? notificationStringKey = type switch
		{
			NotificationType.StrongBlood => NotificationStringKey.StrongBloodNotificationTitle, 
			NotificationType.Inbred => NotificationStringKey.InbredNotificationTitle, 
			NotificationType.Legacy => NotificationStringKey.LegacyNotificationTitle, 
			_ => null, 
		};
		if (!notificationStringKey.HasValue)
		{
			return "Unknown";
		}
		return StringRepository.GetString(notificationStringKey.Value);
	}

	public static string? GetThemedNotificationText(NotificationType type)
	{
		NotificationStringKey? notificationStringKey = type switch
		{
			NotificationType.StrongBlood => NotificationStringKey.StrongBloodNotificationText, 
			NotificationType.Inbred => NotificationStringKey.InbredNotificationText, 
			NotificationType.Legacy => NotificationStringKey.LegacyNotificationText, 
			_ => null, 
		};
		if (!notificationStringKey.HasValue)
		{
			return "Unknown notification for {0}";
		}
		return StringRepository.GetString(notificationStringKey.Value);
	}
}
