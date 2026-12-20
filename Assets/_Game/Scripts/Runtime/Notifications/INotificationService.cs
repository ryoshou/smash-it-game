using System;
using Game.Meta;

namespace Game.Notifications
{
    /// <summary>
    /// Local notifications behind one door: Android uses Unity's mobile notifications package, the editor and iOS a
    /// service that schedules nothing (iOS gets its own at the iOS release).
    /// </summary>
    public interface INotificationService
    {
        /// <summary>The OS lets this app post notifications now.</summary>
        bool IsAllowed { get; }

        /// <summary>Asks the OS once; done(true) when the player agreed. May call back later, from the OS dialog.</summary>
        void RequestPermission(Action<bool> done);

        void CancelAll();

        void Schedule(Reminder r);

        /// <summary>This run of the app was opened by tapping one of our reminders.</summary>
        bool LaunchedFromReminder { get; }
    }
}
