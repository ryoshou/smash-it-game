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

        private int lastReportedIntentId = int.MinValue;
        private PermissionPoll poll;

        /// <summary>The package keeps the last tapped notification until another is tapped: report each one once.</summary>
        public bool ConsumeLaunchedFromReminder()
        {
            var intent = AndroidNotificationCenter.GetLastNotificationIntent();
            if (intent == null || intent.Id == lastReportedIntentId) return false;
            lastReportedIntentId = intent.Id;
            return true;
        }

        public void RequestPermission(Action<bool> done)
        {
            var request = new PermissionRequest();
            if (request.Status != PermissionStatus.RequestPending)
            {
                done?.Invoke(request.Status == PermissionStatus.Allowed);
                return;
            }
            poll = PermissionPoll.Begin(request, done);
        }

        public void StopWaitingForPermission()
        {
            if (poll != null) poll.Stop();
            poll = null;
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
