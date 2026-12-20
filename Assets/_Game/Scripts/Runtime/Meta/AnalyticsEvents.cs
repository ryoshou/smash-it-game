using System.Collections.Generic;

namespace Game.Meta
{
    /// <summary>
    /// The play funnel sent to Firebase (Play soft-launch spec §5.4): where players start, win, fail and quit, and which
    /// ads they see. Level numbers are global (1–300) on the main path and 1–10 within a bonus set; rooms are 1–12 (a
    /// set reports the room it follows). `set` is "main" or the bonus set's id.
    /// </summary>
    public static class AnalyticsEvents
    {
        private const string Level = "level";
        private const string Room = "room";
        private const string ShotsUsed = "shots_used";
        private const string ShotsAllowed = "shots_allowed";
        private const string Stars = "stars";
        private const string Format = "format";
        private const string Set = "set";
        private const string Placement = "placement";
        private const string StarsAdded = "stars_added";
        private const string Price = "price";
        private const string BalanceAfter = "balance_after";
        private const string Item = "item";
        public const string Main = "main";

        public static AnalyticsEvent LevelStart(int levelNumber, int room, string set = Main) =>
            new AnalyticsEvent("level_start", new (string, long)[] { (Level, levelNumber), (Room, room) }, SetParam(set));

        public static AnalyticsEvent LevelWin(int levelNumber, int room, int shotsUsed, int shotsAllowed, int stars,
            string set = Main) =>
            LevelEnd("level_win", levelNumber, room, shotsUsed, shotsAllowed, set, (Stars, stars));

        public static AnalyticsEvent LevelFail(int levelNumber, int room, int shotsUsed, int shotsAllowed, string set = Main) =>
            LevelEnd("level_fail", levelNumber, room, shotsUsed, shotsAllowed, set);

        public static AnalyticsEvent SetComplete(string setId) => new AnalyticsEvent("set_complete", null, SetParam(setId));

        public static AnalyticsEvent ContinueUsed(int levelNumber) =>
            new AnalyticsEvent("continue_used", new (string, long)[] { (Level, levelNumber) });

        public static AnalyticsEvent AdShown(AdFormat format, int levelNumber, AdPlacement placement) =>
            new AnalyticsEvent("ad_shown", new (string, long)[] { (Level, levelNumber) },
                new[]
                {
                    (Format, format == AdFormat.Interstitial ? "interstitial" : "rewarded"),
                    (Placement, placement.ToString().ToLowerInvariant()),
                });

        public static AnalyticsEvent DoubleStars(int levelNumber, int starsAdded) =>
            new AnalyticsEvent("double_stars", new (string, long)[] { (Level, levelNumber), (StarsAdded, starsAdded) });

        /// <summary>This run started from a tap on a reminder notification.</summary>
        public static AnalyticsEvent ReminderOpened() => new AnalyticsEvent("reminder_opened");

        public static AnalyticsEvent ClosetBuy(string item, int price, int balanceAfter) =>
            new AnalyticsEvent("closet_buy", new (string, long)[] { (Price, price), (BalanceAfter, balanceAfter) },
                new[] { (Item, item) });

        public static AnalyticsEvent ClosetWear(string item) =>
            new AnalyticsEvent("closet_wear", null, new[] { (Item, item) });

        public static AnalyticsEvent TutorialComplete() => new AnalyticsEvent("tutorial_complete");

        private static AnalyticsEvent LevelEnd(string name, int levelNumber, int room, int shotsUsed, int shotsAllowed,
            string set, params (string, long)[] extra)
        {
            var ints = new List<(string, long)>
            {
                (Level, levelNumber), (Room, room), (ShotsUsed, shotsUsed), (ShotsAllowed, shotsAllowed),
            };
            ints.AddRange(extra);
            return new AnalyticsEvent(name, ints.ToArray(), SetParam(set));
        }

        private static (string, string)[] SetParam(string set) => new[] { (Set, string.IsNullOrEmpty(set) ? Main : set) };
    }
}
