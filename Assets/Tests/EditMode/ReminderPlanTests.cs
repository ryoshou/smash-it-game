using System;
using Game.Meta;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class ReminderPlanTests
    {
        private AppConfig config;
        private UiStrings strings;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<AppConfig>();
            strings = ScriptableObject.CreateInstance<UiStrings>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(config);
            UnityEngine.Object.DestroyImmediate(strings);
        }

        private static ReminderContext On(string item = "", int starsShort = 0) =>
            new ReminderContext { IsOn = true, IsAllowed = true, IsAdShowing = false, NearItemName = item, StarsShort = starsShort };

        private static readonly DateTime Afternoon = new DateTime(2026, 12, 21, 14, 0, 0);

        [Test]
        public void Build_Daytime_ThreeAtDelays()
        {
            var list = ReminderPlan.Build(Afternoon, On(), config, strings);

            Assert.AreEqual(3, list.Count);
            Assert.AreEqual(Afternoon.AddDays(1), list[0].FireAt);
            Assert.AreEqual(Afternoon.AddDays(3), list[1].FireAt);
            Assert.AreEqual(Afternoon.AddDays(7), list[2].FireAt);
        }

        [Test]
        public void Build_LandsAt2330_MovesToNext10()
        {
            var now = new DateTime(2026, 12, 21, 23, 30, 0);

            var list = ReminderPlan.Build(now, On(), config, strings);

            Assert.AreEqual(new DateTime(2026, 12, 23, 10, 0, 0), list[0].FireAt);
        }

        [Test]
        public void Build_LandsAt0300_MovesTo10SameDay()
        {
            var now = new DateTime(2026, 12, 21, 3, 0, 0);

            var list = ReminderPlan.Build(now, On(), config, strings);

            Assert.AreEqual(new DateTime(2026, 12, 22, 10, 0, 0), list[0].FireAt);
        }

        [Test]
        public void Build_TwoOnSameDay_KeepsFirst()
        {
            config.reminderDelayHours = new[] { 24, 26 };
            var now = new DateTime(2026, 12, 21, 12, 0, 0);

            var list = ReminderPlan.Build(now, On(), config, strings);

            Assert.AreEqual(1, list.Count);
            Assert.AreEqual(now.AddHours(24), list[0].FireAt);
        }

        [Test]
        public void Build_Off_IsEmpty()
        {
            var ctx = On();
            ctx.IsOn = false;

            Assert.IsEmpty(ReminderPlan.Build(Afternoon, ctx, config, strings));
        }

        [Test]
        public void Build_NotAllowed_IsEmpty()
        {
            var ctx = On();
            ctx.IsAllowed = false;

            Assert.IsEmpty(ReminderPlan.Build(Afternoon, ctx, config, strings));
        }

        [Test]
        public void Build_WhileAdShowing_IsEmpty()
        {
            var ctx = On();
            ctx.IsAdShowing = true;

            Assert.IsEmpty(ReminderPlan.Build(Afternoon, ctx, config, strings));
        }

        [Test]
        public void Text_NearItemWithinReach_UsesFormat()
        {
            var list = ReminderPlan.Build(Afternoon, On("Chef hat", 12), config, strings);

            Assert.AreEqual(string.Format(strings.reminderNearItemFormat, 12, "Chef hat"), list[0].Text);
            StringAssert.Contains("Chef hat", list[0].Text);
        }

        [Test]
        public void Text_NoItemOrTooFar_UsesCatLine()
        {
            var far = ReminderPlan.Build(Afternoon, On("Chef hat", 40), config, strings);
            var none = ReminderPlan.Build(Afternoon, On("", 5), config, strings);

            foreach (var r in far) CollectionAssert.Contains(strings.reminderCatLines, r.Text);
            foreach (var r in none) CollectionAssert.Contains(strings.reminderCatLines, r.Text);
        }

        [Test]
        public void Text_CatLine_PickedByDayOfYear()
        {
            var list = ReminderPlan.Build(Afternoon, On(), config, strings);

            int lines = strings.reminderCatLines.Length;
            Assert.AreEqual(strings.reminderCatLines[list[0].FireAt.DayOfYear % lines], list[0].Text);
        }

        [Test]
        public void Defaults_MatchSpec()
        {
            CollectionAssert.AreEqual(new[] { 24, 72, 168 }, config.reminderDelayHours);
            Assert.AreEqual(22, config.quietStartHour);
            Assert.AreEqual(9, config.quietEndHour);
            Assert.AreEqual(10, config.quietMoveToHour);
            Assert.AreEqual(30, config.reminderReachStars);
            Assert.AreEqual("Kitty Knockout", strings.reminderTitle);
        }
    }
}
