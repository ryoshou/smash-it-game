namespace Game.Meta
{
    /// <summary>
    /// When Firebase may collect (Play soft-launch spec §5.4). Play events wait for the consent flow and need the player's
    /// OK to request ads; development builds stay silent unless the tuning panel's "Firebase on" switch is set, so
    /// testing never mixes into soft-launch data. Crash reports carry no ad id: every release build sends them.
    /// </summary>
    public static class AnalyticsGate
    {
        public static bool ShouldCollect(bool isDevelopmentBuild, bool isDevSwitchOn, bool isConsentResolved, bool canRequestAds) =>
            (!isDevelopmentBuild || isDevSwitchOn) && isConsentResolved && canRequestAds;

        public static bool ShouldReportCrashes(bool isDevelopmentBuild, bool isDevSwitchOn) => !isDevelopmentBuild || isDevSwitchOn;
    }
}
