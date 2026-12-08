using Game.Meta;

namespace Game.Monetization
{
    /// <summary>Where play events and crash reports go: Firebase on device, the log in the editor.</summary>
    public interface IAnalytics
    {
        /// <summary>Dropped while collection is off.</summary>
        void Log(AnalyticsEvent analyticsEvent);

        /// <summary>Turns play-event collection on or off (AnalyticsGate decides).</summary>
        void SetCollection(bool enabled);

        /// <summary>Development builds only: a test crash that Crashlytics should report.</summary>
        void TestCrash();
    }
}
