using System.Collections;
using Game.Core;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Game.Tests.AppTestKit;

namespace Game.Tests
{
    /// <summary>The first-play guide in the real scene: a new player's level 1 until the first shot, out of the way otherwise.</summary>
    public sealed class CoachPlayTests
    {
        [SetUp]
        public void SetUp() => ClearSave();

        [TearDown]
        public void TearDown() => ClearSave();

        private static CoachOverlay Coach => Object.FindAnyObjectByType<CoachOverlay>(FindObjectsInactive.Include);
        private static Vector2 Pull => SlingshotMath.PullFor(0f, 0.5f, Bootstrap.Tuning);

        [UnityTest]
        public IEnumerator NewPlayer_SeesTheGuideOnLevel1()
        {
            yield return LaunchAndPlay();

            Assert.IsTrue(IsShown<CoachOverlay>());
        }

        [UnityTest]
        public IEnumerator Home_HasNoGuide()
        {
            yield return Launch();

            Assert.IsFalse(IsShown<CoachOverlay>());
        }

        [UnityTest]
        public IEnumerator FirstShot_EndsTheGuideForGood()
        {
            yield return LaunchAndPlay();

            Bootstrap.FireForTest(Pull);
            yield return null;

            Assert.IsFalse(IsShown<CoachOverlay>());
            Assert.IsTrue(Saved.coachDone);
            Bootstrap.Retry();
            yield return null;
            Assert.IsFalse(IsShown<CoachOverlay>(), "a retry doesn't bring it back");
        }

        [UnityTest]
        public IEnumerator HoldingAPull_FadesTheGuide()
        {
            yield return LaunchAndPlay();
            yield return new WaitForSecondsRealtime(0.4f);
            var group = Coach.GetComponent<CanvasGroup>();
            Assert.AreEqual(1f, group.alpha, 0.01f);

            Bootstrap.HoldForTest(Pull);
            yield return new WaitForSecondsRealtime(0.4f);

            Assert.AreEqual(0f, group.alpha, 0.01f);
            Assert.IsTrue(IsShown<CoachOverlay>(), "it only steps aside until a shot is fired");
        }

        [UnityTest]
        public IEnumerator Pause_HidesTheGuide_ResumeBringsItBack()
        {
            yield return LaunchAndPlay();

            ButtonNamed<Hud>("Pause").onClick.Invoke();
            yield return null;
            Assert.IsFalse(IsShown<CoachOverlay>());

            ButtonNamed<PausePanel>("Resume").onClick.Invoke();
            yield return null;
            Assert.IsTrue(IsShown<CoachOverlay>());
        }

        [UnityTest]
        public IEnumerator ReturningPlayer_NeverSeesIt()
        {
            yield return LaunchAndPlay(5);

            Assert.IsFalse(IsShown<CoachOverlay>());
        }

        [UnityTest]
        public IEnumerator Guide_DrawsUnderTheDebugPanel()
        {
            yield return LaunchAndPlay();
            var debug = Object.FindAnyObjectByType<DebugTuningPanel>(FindObjectsInactive.Include).transform;

            Assert.AreEqual(debug.parent, Coach.transform.parent);
            Assert.Less(Coach.transform.GetSiblingIndex(), debug.GetSiblingIndex(), "its dim and card would cover the sliders");
        }

        [UnityTest]
        public IEnumerator Guide_TakesNoTaps()
        {
            yield return LaunchAndPlay();

            Assert.IsFalse(Coach.GetComponent<CanvasGroup>().blocksRaycasts);
            foreach (var graphic in Coach.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                Assert.IsFalse(graphic.raycastTarget, graphic.name);
        }
    }
}
