using Game.Meta;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>When Firebase may collect (Play soft-launch spec §5.4): after consent, never from test builds by default.</summary>
    public sealed class AnalyticsGateTests
    {
        [Test]
        public void Gate_BeforeConsent_DoesNotCollect() =>
            Assert.IsFalse(AnalyticsGate.ShouldCollect(isDevelopmentBuild: false, isDevSwitchOn: false,
                isConsentResolved: false, canRequestAds: false));

        [Test]
        public void Gate_AfterConsent_Collects() =>
            Assert.IsTrue(AnalyticsGate.ShouldCollect(isDevelopmentBuild: false, isDevSwitchOn: false,
                isConsentResolved: true, canRequestAds: true));

        [Test]
        public void Gate_ConsentDenied_DoesNotCollect() =>
            Assert.IsFalse(AnalyticsGate.ShouldCollect(isDevelopmentBuild: false, isDevSwitchOn: false,
                isConsentResolved: true, canRequestAds: false));

        [Test]
        public void Gate_DevBuild_OnlyWithSwitch()
        {
            Assert.IsFalse(AnalyticsGate.ShouldCollect(true, isDevSwitchOn: false, isConsentResolved: true, canRequestAds: true));
            Assert.IsTrue(AnalyticsGate.ShouldCollect(true, isDevSwitchOn: true, isConsentResolved: true, canRequestAds: true));
            Assert.IsFalse(AnalyticsGate.ShouldCollect(true, isDevSwitchOn: true, isConsentResolved: false, canRequestAds: true));
        }

        [Test]
        public void Crashes_ReleaseAlways_DevOnlyWithSwitch()
        {
            Assert.IsTrue(AnalyticsGate.ShouldReportCrashes(isDevelopmentBuild: false, isDevSwitchOn: false));
            Assert.IsFalse(AnalyticsGate.ShouldReportCrashes(isDevelopmentBuild: true, isDevSwitchOn: false));
            Assert.IsTrue(AnalyticsGate.ShouldReportCrashes(isDevelopmentBuild: true, isDevSwitchOn: true));
        }
    }
}
