using System;
using System.Collections.Generic;
using Game.Meta;
using Game.Notifications;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>When the app leaves, returns or wins: what the scheduler tells the notification service.</summary>
    public sealed class ReminderSchedulerTests
    {
        private static readonly DateTime Afternoon = new DateTime(2026, 12, 21, 14, 0, 0);

        private sealed class FakeStore : ISaveStore
        {
            public string Json;
            public string Load() => Json;
            public void Save(string json) => Json = json;
        }

        private sealed class FakeService : INotificationService
        {
            public bool IsAllowed { get; set; } = true;
            public bool Launched;
            public int StopWaits;
            public bool ConsumeLaunchedFromReminder() { bool was = Launched; Launched = false; return was; }
            public void StopWaitingForPermission() => StopWaits++;
            public int CancelCount;
            public int PermissionRequests;
            public readonly List<Reminder> Scheduled = new List<Reminder>();

            public Action<bool> PendingDone;
            public void RequestPermission(Action<bool> done) { PermissionRequests++; PendingDone = done; }
            public void CancelAll() { CancelCount++; Scheduled.Clear(); }
            public void Schedule(Reminder r) => Scheduled.Add(r);
        }

        private FakeService service;
        private FakeStore store;
        private Profile profile;
        private AppConfig config;
        private UiStrings strings;
        private CosmeticCatalog catalog;
        private ReminderScheduler scheduler;
        private DateTime clock;

        [SetUp]
        public void SetUp()
        {
            clock = Afternoon;
            service = new FakeService();
            store = new FakeStore();
            profile = new Profile(store);
            config = ScriptableObject.CreateInstance<AppConfig>();
            strings = ScriptableObject.CreateInstance<UiStrings>();
            catalog = ScriptableObject.CreateInstance<CosmeticCatalog>();
            scheduler = new ReminderScheduler(service, profile, catalog, config, strings, () => clock);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(config);
            UnityEngine.Object.DestroyImmediate(strings);
            UnityEngine.Object.DestroyImmediate(catalog);
        }

        [Test]
        public void OnLeave_SchedulesPlan()
        {
            scheduler.OnLeave(isAdShowing: false);

            Assert.AreEqual(3, service.Scheduled.Count);
            Assert.AreEqual(Afternoon.AddDays(1), service.Scheduled[0].FireAt);
            Assert.AreEqual(Afternoon.AddDays(7), service.Scheduled[2].FireAt);
            Assert.AreEqual(1, service.CancelCount, "old reminders go first");
        }

        [Test]
        public void OnLeave_WhileAdShowing_SchedulesNothing()
        {
            scheduler.OnLeave(isAdShowing: true);

            Assert.IsEmpty(service.Scheduled);
            Assert.AreEqual(0, service.CancelCount);
        }

        [Test]
        public void OnLeave_NotAllowed_SchedulesNothing()
        {
            service.IsAllowed = false;

            scheduler.OnLeave(isAdShowing: false);

            Assert.IsEmpty(service.Scheduled);
        }

        [Test]
        public void OnLeave_SwitchedOff_SchedulesNothing()
        {
            profile.SetReminders(false);

            scheduler.OnLeave(isAdShowing: false);

            Assert.IsEmpty(service.Scheduled);
        }

        [Test]
        public void OnReturn_CancelsAll()
        {
            scheduler.OnLeave(isAdShowing: false);

            scheduler.OnReturn(isAdShowing: false);

            Assert.IsEmpty(service.Scheduled);
        }

        [Test]
        public void OnReturn_WhileAdShowing_KeepsPending()
        {
            scheduler.OnLeave(isAdShowing: false);

            scheduler.OnReturn(isAdShowing: true);

            Assert.AreEqual(3, service.Scheduled.Count);
        }

        [Test]
        public void OnWin_FirstTime_AsksOnce()
        {
            service.IsAllowed = false;

            scheduler.OnWin();
            scheduler.OnWin();

            Assert.AreEqual(1, service.PermissionRequests);
            Assert.IsTrue(profile.Data.reminderAsked);
        }

        [Test]
        public void OnWin_AlreadyAsked_DoesNotAsk()
        {
            service.IsAllowed = false;
            profile.MarkReminderAsked();

            scheduler.OnWin();

            Assert.AreEqual(0, service.PermissionRequests);
        }

        [Test]
        public void OnWin_AlreadyAllowed_DoesNotAsk()
        {
            scheduler.OnWin();

            Assert.AreEqual(0, service.PermissionRequests);
        }

        [Test]
        public void SwitchShows_Off_WhenAskedAndNotAllowed()
        {
            service.IsAllowed = false;
            profile.MarkReminderAsked();

            Assert.IsFalse(scheduler.SwitchShowsOn);
            Assert.IsTrue(scheduler.IsBlocked);
        }

        [Test]
        public void SwitchShows_On_BeforeAsked()
        {
            service.IsAllowed = false;

            Assert.IsTrue(scheduler.SwitchShowsOn);
            Assert.IsFalse(scheduler.IsBlocked);
        }

        [Test]
        public void SwitchShows_On_WhenAllowedAndOn()
        {
            profile.MarkReminderAsked();

            Assert.IsTrue(scheduler.SwitchShowsOn);
        }

        [Test]
        public void SwitchShows_Off_WhenPlayerTurnedOff()
        {
            profile.SetReminders(false);

            Assert.IsFalse(scheduler.SwitchShowsOn);
        }

        [Test]
        public void PermissionPending_IgnoresLeaveAndReturn()
        {
            service.IsAllowed = false;
            scheduler.OnWin();
            service.IsAllowed = true;

            scheduler.OnLeave(isAdShowing: false);
            scheduler.OnReturn(isAdShowing: false);

            Assert.IsTrue(scheduler.IsPermissionPending);
            Assert.IsEmpty(service.Scheduled);
            Assert.AreEqual(0, service.CancelCount);
        }

        [Test]
        public void PermissionWait_EndsOnResume()
        {
            service.IsAllowed = false;
            scheduler.OnWin();
            Assert.IsTrue(scheduler.IsPermissionPending, "backing out of the dialog reports no answer");

            scheduler.EndPermissionWait();
            service.IsAllowed = true;
            scheduler.OnLeave(isAdShowing: false);
            scheduler.OnReturn(isAdShowing: false);

            Assert.IsFalse(scheduler.IsPermissionPending);
            Assert.AreEqual(1, service.StopWaits, "the polling stops with the wait");
            Assert.AreEqual(2, service.CancelCount, "leave and return are handled again");
        }

        [Test]
        public void PermissionWait_AnswerAfterItEnded_IsHarmless()
        {
            service.IsAllowed = false;
            scheduler.OnWin();
            scheduler.EndPermissionWait();

            service.PendingDone(true);

            Assert.IsFalse(scheduler.IsPermissionPending);
        }

        [Test]
        public void PermissionWait_EndsAfterTheTimeout()
        {
            service.IsAllowed = false;
            scheduler.OnWin();

            clock = Afternoon.AddSeconds(ReminderScheduler.PermissionWaitSeconds - 1);
            scheduler.Tick();
            Assert.IsTrue(scheduler.IsPermissionPending, "still within the wait");

            clock = Afternoon.AddSeconds(ReminderScheduler.PermissionWaitSeconds);
            scheduler.Tick();

            Assert.IsFalse(scheduler.IsPermissionPending);
            Assert.AreEqual(1, service.StopWaits);
        }

        [Test]
        public void EndPermissionWait_WithNoWait_DoesNothing()
        {
            scheduler.EndPermissionWait();

            Assert.AreEqual(0, service.StopWaits);
        }

        [Test]
        public void ConsumeLaunchedFromReminder_ReportsEachTapOnce()
        {
            service.Launched = true;

            Assert.IsTrue(scheduler.ConsumeLaunchedFromReminder());
            Assert.IsFalse(scheduler.ConsumeLaunchedFromReminder());
        }

        [Test]
        public void PermissionAnswered_ResumesLeaveHandling()
        {
            service.IsAllowed = false;
            scheduler.OnWin();

            service.PendingDone(true);
            service.IsAllowed = true;
            scheduler.OnLeave(isAdShowing: false);

            Assert.IsFalse(scheduler.IsPermissionPending);
            Assert.AreEqual(3, service.Scheduled.Count);
        }

        [Test]
        public void SetOn_False_CancelsAndSaves()
        {
            scheduler.OnLeave(isAdShowing: false);

            scheduler.SetOn(false);

            Assert.IsEmpty(service.Scheduled);
            Assert.IsFalse(profile.Data.reminders);
            Assert.IsFalse(SaveCodec.Read(store.Json).reminders, "written through");
        }

        [Test]
        public void SetOn_True_SavesWithoutAsking()
        {
            service.IsAllowed = false;
            profile.SetReminders(false);

            scheduler.SetOn(true);

            Assert.IsTrue(profile.Data.reminders);
            Assert.AreEqual(0, service.PermissionRequests);
        }

        [Test]
        public void OnLeave_NearItem_NamesIt()
        {
            catalog.items = new[] { new CosmeticItem { id = "ChefHat", kind = CosmeticKind.Hat, price = 20 } };
            profile.AddStars(15);

            scheduler.OnLeave(isAdShowing: false);

            StringAssert.Contains("5", service.Scheduled[0].Text);
            StringAssert.Contains(strings.CosmeticName("ChefHat"), service.Scheduled[0].Text);
        }

        [Test]
        public void TestReminder_SurvivesTheNextLeave()
        {
            scheduler.ScheduleTest(10);

            scheduler.OnLeave(isAdShowing: false);

            Assert.IsTrue(service.Scheduled.Exists(r => r.FireAt == Afternoon.AddSeconds(10)));
        }

        [Test]
        public void TestReminder_AfterReturn_IsGone()
        {
            scheduler.ScheduleTest(10);
            scheduler.OnReturn(isAdShowing: false);

            scheduler.OnLeave(isAdShowing: false);

            Assert.IsFalse(service.Scheduled.Exists(r => r.FireAt == Afternoon.AddSeconds(10)));
        }
    }
}
