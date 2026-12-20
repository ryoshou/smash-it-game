using System.Linq;
using System.Text.RegularExpressions;
using Game.Meta;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>The play events sent to Firebase (Play soft-launch spec §5.4).</summary>
    public sealed class AnalyticsEventsTests
    {
        private static long Int(AnalyticsEvent e, string key) => e.Ints.Single(p => p.key == key).value;

        [Test]
        public void LevelStart_HasLevelAndRoom()
        {
            var e = AnalyticsEvents.LevelStart(levelNumber: 7, room: 1);

            Assert.AreEqual("level_start", e.Name);
            Assert.AreEqual(7, Int(e, "level"));
            Assert.AreEqual(1, Int(e, "room"));
        }

        [Test]
        public void LevelWin_Level200_ReportsRoom8()
        {
            var e = AnalyticsEvents.LevelWin(levelNumber: 200, room: 8, shotsUsed: 9, shotsAllowed: 12, stars: 1);

            Assert.AreEqual("level_win", e.Name);
            Assert.AreEqual(200, Int(e, "level"));
            Assert.AreEqual(8, Int(e, "room"));
        }

        [Test]
        public void LevelWin_CarriesStars()
        {
            var e = AnalyticsEvents.LevelWin(levelNumber: 5, room: 1, shotsUsed: 4, shotsAllowed: 6, stars: 2);

            Assert.AreEqual(2, Int(e, "stars"));
        }

        [Test]
        public void LevelFail_ReportsShots()
        {
            var e = AnalyticsEvents.LevelFail(levelNumber: 30, room: 2, shotsUsed: 8, shotsAllowed: 8);

            Assert.AreEqual("level_fail", e.Name);
            Assert.AreEqual(8, Int(e, "shots_used"));
            Assert.AreEqual(8, Int(e, "shots_allowed"));
        }

        [Test]
        public void ContinueUsed_HasLevel()
        {
            var e = AnalyticsEvents.ContinueUsed(levelNumber: 12);

            Assert.AreEqual("continue_used", e.Name);
            Assert.AreEqual(12, Int(e, "level"));
        }

        [TestCase(AdFormat.Interstitial, "interstitial")]
        [TestCase(AdFormat.Rewarded, "rewarded")]
        public void AdShown_UsesFormatName(AdFormat format, string name)
        {
            var e = AnalyticsEvents.AdShown(format, levelNumber: 6, AdPlacement.Interstitial);

            Assert.AreEqual("ad_shown", e.Name);
            Assert.AreEqual(name, e.Strings.Single(p => p.key == "format").value);
            Assert.AreEqual(6, Int(e, "level"));
        }

        [TestCase(AdPlacement.Interstitial, "interstitial")]
        [TestCase(AdPlacement.Continue, "continue")]
        [TestCase(AdPlacement.Double, "double")]
        public void AdShown_CarriesPlacement(AdPlacement placement, string name)
        {
            var e = AnalyticsEvents.AdShown(AdFormat.Rewarded, 6, placement);

            Assert.AreEqual(name, e.Strings.Single(p => p.key == "placement").value);
        }

        [Test]
        public void DoubleStars_HasLevelAndStarsAdded()
        {
            var e = AnalyticsEvents.DoubleStars(levelNumber: 9, starsAdded: 3);

            Assert.AreEqual("double_stars", e.Name);
            Assert.AreEqual(9, Int(e, "level"));
            Assert.AreEqual(3, Int(e, "stars_added"));
        }

        [Test]
        public void ReminderOpened_HasNoParameters()
        {
            var e = AnalyticsEvents.ReminderOpened();

            Assert.AreEqual("reminder_opened", e.Name);
            Assert.IsEmpty(e.Ints);
            Assert.IsEmpty(e.Strings);
        }

        [Test]
        public void TutorialComplete_HasNoParameters()
        {
            var e = AnalyticsEvents.TutorialComplete();

            Assert.AreEqual("tutorial_complete", e.Name);
            Assert.IsEmpty(e.Ints);
            Assert.IsEmpty(e.Strings);
        }

        [Test]
        public void EventNames_AreFirebaseSafe()
        {
            var names = new[]
            {
                AnalyticsEvents.LevelStart(1, 1), AnalyticsEvents.LevelWin(1, 1, 1, 1, 1), AnalyticsEvents.LevelFail(1, 1, 1, 1),
                AnalyticsEvents.ContinueUsed(1), AnalyticsEvents.AdShown(AdFormat.Rewarded, 1, AdPlacement.Double), AnalyticsEvents.DoubleStars(1, 2), AnalyticsEvents.TutorialComplete(),
                AnalyticsEvents.SetComplete("birthday"), AnalyticsEvents.ReminderOpened(),
            };
            var safe = new Regex("^[a-z][a-z0-9_]{0,39}$");

            foreach (var e in names)
            {
                StringAssert.IsMatch(safe.ToString(), e.Name);
                foreach (var (key, _) in e.Ints) StringAssert.IsMatch(safe.ToString(), key);
                foreach (var (key, _) in e.Strings) StringAssert.IsMatch(safe.ToString(), key);
            }
        }

        private static string Str(AnalyticsEvent e, string key) => e.Strings.Single(p => p.key == key).value;

        [Test]
        public void LevelWin_InSet_CarriesSetParam()
        {
            var e = AnalyticsEvents.LevelWin(levelNumber: 3, room: 2, shotsUsed: 4, shotsAllowed: 7, stars: 1, set: "birthday");

            Assert.AreEqual("birthday", Str(e, "set"));
            Assert.AreEqual(3, Int(e, "level"));
        }

        [Test]
        public void LevelWin_Main_CarriesMain() =>
            Assert.AreEqual("main", Str(AnalyticsEvents.LevelWin(5, 1, 3, 6, 1), "set"));

        [Test]
        public void LevelStart_Main_CarriesMain() =>
            Assert.AreEqual("main", Str(AnalyticsEvents.LevelStart(5, 1), "set"));

        [Test]
        public void SetComplete_NamesSet()
        {
            var e = AnalyticsEvents.SetComplete("birthday");

            Assert.AreEqual("set_complete", e.Name);
            Assert.AreEqual("birthday", Str(e, "set"));
        }
    }
}
