using System;
using Firebase;
using Firebase.Analytics;
using Firebase.Crashlytics;
using Firebase.Extensions;
using Game.Meta;
using UnityEngine;

namespace Game.Monetization
{
    /// <summary>
    /// Firebase on device (Play soft-launch spec §5.4): Crashlytics crash reports and Analytics play events. Both start off
    /// (FirebaseDefaults.androidlib); crash reports turn on at init for release builds, play events when AppController
    /// passes the consent result through AnalyticsGate. Events before init or while collection is off are dropped.
    /// AppController disables this in the editor.
    /// </summary>
    public sealed class FirebaseAnalyticsService : MonoBehaviour, IAnalytics
    {
        private bool isReady;
        private bool isCollecting;

        public void Log(AnalyticsEvent analyticsEvent)
        {
            if (!isReady || !isCollecting) return;
            var parameters = new Parameter[analyticsEvent.Ints.Count + analyticsEvent.Strings.Count];
            int i = 0;
            foreach (var (key, value) in analyticsEvent.Ints) parameters[i++] = new Parameter(key, value);
            foreach (var (key, value) in analyticsEvent.Strings) parameters[i++] = new Parameter(key, value);
            FirebaseAnalytics.LogEvent(analyticsEvent.Name, parameters);
        }

        public void SetCollection(bool enabled)
        {
            isCollecting = enabled;
            if (isReady) FirebaseAnalytics.SetAnalyticsCollectionEnabled(enabled);
        }

        public void TestCrash()
        {
            if (!isReady) return;
            Crashlytics.LogException(new Exception("Kitty Knockout test crash (tuning panel)"));
            Debug.Log("[Firebase] Test crash reported to Crashlytics.");
        }

        private void Start()
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.Result != DependencyStatus.Available)
                {
                    Debug.LogWarning($"[Firebase] Not available: {(task.IsFaulted ? task.Exception?.Message : task.Result.ToString())}");
                    return;
                }
                isReady = true;
                Crashlytics.IsCrashlyticsCollectionEnabled =
                    AnalyticsGate.ShouldReportCrashes(Debug.isDebugBuild, FirebaseDevSwitch.IsOn);
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(isCollecting);
            });
        }
    }
}
