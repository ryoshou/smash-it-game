using System;
using Game.Meta;
using Game.Notifications;

namespace Game
{
    /// <summary>
    /// When to plan, drop and ask for reminders. The app leaving plans them (ReminderPlan), coming back drops them, the
    /// first win asks permission once. A full-screen ad pauses the app too; that pause belongs to the ad, so it neither
    /// plans nor drops anything. Plain C#, owned by AppController.
    /// </summary>
    public sealed class ReminderScheduler
    {
        private readonly INotificationService service;
        private readonly Profile profile;
        private readonly CosmeticCatalog catalog;
        private readonly AppConfig config;
        private readonly UiStrings strings;
        private readonly Func<DateTime> now;

        public ReminderScheduler(INotificationService service, Profile profile, CosmeticCatalog catalog, AppConfig config,
            UiStrings strings, Func<DateTime> now)
        {
            this.service = service;
            this.profile = profile;
            this.catalog = catalog;
            this.config = config;
            this.strings = strings;
            this.now = now;
        }

        /// <summary>The OS allows notifications now (the Pause switch explains when it doesn't).</summary>
        public bool IsAllowed => service.IsAllowed;

        /// <summary>The player was asked and the OS still blocks notifications: the switch can't be turned on from here.</summary>
        public bool IsBlocked => profile.Data.reminderAsked && !service.IsAllowed;

        /// <summary>What the Pause switch shows: off once the player declined or revoked, so it never promises what won't happen.</summary>
        public bool SwitchShowsOn => profile.Data.reminders && !IsBlocked;

        /// <summary>How long the app waits for the permission dialog's answer before it stops treating pauses as the dialog's.</summary>
        public const double PermissionWaitSeconds = 60;

        /// <summary>The system permission dialog is up; its pause and resume are not the player leaving or returning.</summary>
        public bool IsPermissionPending { get; private set; }

        /// <summary>True once per reminder the player tapped to open (or bring back) the app; false after it was reported.</summary>
        public bool ConsumeLaunchedFromReminder() => service.ConsumeLaunchedFromReminder();

        private DateTime permissionAskedAt;

        private Reminder? testReminder;

        /// <summary>Debug panel: one reminder this many seconds from now, kept through the next leave so it fires with the app away.</summary>
        public void ScheduleTest(int seconds)
        {
            testReminder = new Reminder(now().AddSeconds(seconds), strings.reminderTitle);
            service.Schedule(testReminder.Value);
        }

        public void OnLeave(bool isAdShowing)
        {
            if (isAdShowing || IsPermissionPending) return;
            service.CancelAll();
            if (testReminder.HasValue && testReminder.Value.FireAt > now()) service.Schedule(testReminder.Value);
            var context = new ReminderContext { IsOn = profile.Data.reminders, IsAllowed = service.IsAllowed };
            FillNearItem(ref context);
            foreach (var reminder in ReminderPlan.Build(now(), context, config, strings)) service.Schedule(reminder);
        }

        public void OnReturn(bool isAdShowing)
        {
            if (isAdShowing || IsPermissionPending) return;
            testReminder = null;
            service.CancelAll();
        }

        /// <summary>After the first win, once: asks the OS (not when it already allows, as before Android 13).</summary>
        public void OnWin()
        {
            if (profile.Data.reminderAsked || service.IsAllowed) return;
            profile.MarkReminderAsked();
            IsPermissionPending = true;
            permissionAskedAt = now();
            service.RequestPermission(_ => IsPermissionPending = false);
        }

        /// <summary>
        /// The dialog is gone: the app came back to the front (backing out of it reports no answer) or it took too long.
        /// An answer that still arrives later is harmless.
        /// </summary>
        public void EndPermissionWait()
        {
            if (!IsPermissionPending) return;
            IsPermissionPending = false;
            service.StopWaitingForPermission();
        }

        /// <summary>Every frame: ends a wait the OS never answered.</summary>
        public void Tick()
        {
            if (IsPermissionPending && (now() - permissionAskedAt).TotalSeconds >= PermissionWaitSeconds) EndPermissionWait();
        }

        /// <summary>The Pause switch. Turning on never prompts; AppController says how to allow it when IsAllowed is false.</summary>
        public void SetOn(bool on)
        {
            profile.SetReminders(on);
            if (!on) service.CancelAll();
        }

        private void FillNearItem(ref ReminderContext context)
        {
            var item = catalog == null ? null : Closet.NearestUnowned(profile.Data, catalog);
            if (item == null) return;
            context.NearItemName = strings.CosmeticName(item.id);
            context.StarsShort = item.price - profile.Data.stars;
        }
    }
}
