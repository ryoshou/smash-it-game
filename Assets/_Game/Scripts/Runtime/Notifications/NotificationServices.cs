using Game.Meta;

namespace Game.Notifications
{
    /// <summary>Picks the notification service for the platform this build runs on.</summary>
    public static class NotificationServices
    {
        public static INotificationService Create(UiStrings strings)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidNotificationService(strings.reminderTitle);
#else
            return new NullNotificationService();
#endif
        }
    }
}
