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
            public bool LaunchedFromReminder => false;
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

        [SetUp]
        public void SetUp()
        {
            service = new FakeService();
            store = new FakeStore();
            profile = new Profile(store);
            config = ScriptableObject.CreateInstance<AppConfig>();
            strings = ScriptableObject.CreateInstance<UiStrings>();
            catalog = ScriptableObject.CreateInstance<CosmeticCatalog>();
            scheduler = new ReminderScheduler(service, profile, catalog, config, strings, () => Afternoon);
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
