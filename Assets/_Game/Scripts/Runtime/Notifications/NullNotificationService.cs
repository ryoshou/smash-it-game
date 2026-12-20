using System;
using Game.Meta;
using UnityEngine;

namespace Game.Notifications
{
    /// <summary>
    /// For the editor and iOS: schedules nothing and asks for nothing (the editor logs what it would schedule). It reads
    /// as allowed so the Reminders switch has no denial to explain.
    /// </summary>
    public sealed class NullNotificationService : INotificationService
    {
        public bool IsAllowed => true;

        public bool ConsumeLaunchedFromReminder() => false;

        public void StopWaitingForPermission() { }

        public void RequestPermission(Action<bool> done) => done?.Invoke(true);

        public void CancelAll() { }

        public void Schedule(Reminder r)
        {
#if UNITY_EDITOR
            Debug.Log($"[Reminders] would schedule {r.FireAt:yyyy-MM-dd HH:mm}: {r.Text}");
#endif
        }
    }
}
