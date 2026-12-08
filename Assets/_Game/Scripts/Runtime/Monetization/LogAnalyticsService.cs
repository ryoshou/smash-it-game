using Game.Meta;
using UnityEngine;

namespace Game.Monetization
{
    /// <summary>The editor's analytics: logs events while collection is on (Firebase never runs in the editor).</summary>
    public sealed class LogAnalyticsService : MonoBehaviour, IAnalytics
    {
        private bool isCollecting;

        public void Log(AnalyticsEvent analyticsEvent)
        {
            if (isCollecting) Debug.Log($"[Analytics] {analyticsEvent}");
        }

        public void SetCollection(bool enabled) => isCollecting = enabled;

        public void TestCrash() => Debug.LogException(new System.Exception("Kitty Knockout test crash (editor, not sent)"));
    }
}
