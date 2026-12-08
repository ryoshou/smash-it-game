namespace Game.Meta
{
    /// <summary>
    /// The play funnel sent to Firebase (Play soft-launch spec §5.4): where players start, win, fail and quit, and which
    /// ads they see. Level numbers are global (1–200); rooms are 1–8.
    /// </summary>
    public static class AnalyticsEvents
    {
        private const string Level = "level";
        private const string Room = "room";
        private const string ShotsUsed = "shots_used";
        private const string ShotsAllowed = "shots_allowed";
        private const string Format = "format";

        public static AnalyticsEvent LevelStart(int levelNumber, int room) =>
            new AnalyticsEvent("level_start", new (string, long)[] { (Level, levelNumber), (Room, room) });

        public static AnalyticsEvent LevelWin(int levelNumber, int room, int shotsUsed, int shotsAllowed) =>
            LevelEnd("level_win", levelNumber, room, shotsUsed, shotsAllowed);

        public static AnalyticsEvent LevelFail(int levelNumber, int room, int shotsUsed, int shotsAllowed) =>
            LevelEnd("level_fail", levelNumber, room, shotsUsed, shotsAllowed);

        public static AnalyticsEvent ContinueUsed(int levelNumber) =>
            new AnalyticsEvent("continue_used", new (string, long)[] { (Level, levelNumber) });

        public static AnalyticsEvent AdShown(AdFormat format, int levelNumber) =>
            new AnalyticsEvent("ad_shown", new (string, long)[] { (Level, levelNumber) },
                new[] { (Format, format == AdFormat.Interstitial ? "interstitial" : "rewarded") });

        public static AnalyticsEvent TutorialComplete() => new AnalyticsEvent("tutorial_complete");

        private static AnalyticsEvent LevelEnd(string name, int levelNumber, int room, int shotsUsed, int shotsAllowed) =>
            new AnalyticsEvent(name, new (string, long)[]
            {
                (Level, levelNumber), (Room, room), (ShotsUsed, shotsUsed), (ShotsAllowed, shotsAllowed),
            });
    }
}
