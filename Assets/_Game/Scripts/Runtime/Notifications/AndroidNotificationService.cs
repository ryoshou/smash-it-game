#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using Game.Meta;
using Unity.Notifications.Android;
using UnityEngine;

namespace Game.Notifications
{
    /// <summary>Unity's Android notifications: one default-importance channel, the white-silhouette small icon.</summary>
    public sealed class AndroidNotificationService : INotificationService
    {
        public const string ChannelId = "reminders";
        /// <summary>Registered with the package's settings by ReleaseSettings.</summary>
        public const string SmallIcon = "icon_reminder";
        private const string ChannelName = "Reminders";
        private const string ChannelDescription = "Gentle reminders to come back and play";

        private readonly string title;

        /// <param name="title">The notification's title (UiStrings.reminderTitle).</param>
        public AndroidNotificationService(string title)
        {
            this.title = title;
            AndroidNotificationCenter.RegisterNotificationChannel(
                new AndroidNotificationChannel(ChannelId, ChannelName, ChannelDescription, Importance.Default));
        }

        public bool IsAllowed => AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.Allowed;

        public bool LaunchedFromReminder => AndroidNotificationCenter.GetLastNotificationIntent() != null;

        public void RequestPermission(Action<bool> done)
        {
            var request = new PermissionRequest();
            if (request.Status != PermissionStatus.RequestPending)
            {
                done?.Invoke(request.Status == PermissionStatus.Allowed);
                return;
            }
            PermissionPoll.Begin(request, done);
        }

        public void CancelAll() => AndroidNotificationCenter.CancelAllScheduledNotifications();

        public void Schedule(Reminder r)
        {
            var notification = new AndroidNotification(title, r.Text, r.FireAt)
            {
                SmallIcon = SmallIcon,
                ShouldAutoCancel = true,
            };
            AndroidNotificationCenter.SendNotification(notification, ChannelId);
        }
    }
}
#endif
