using System.Collections;
using Game.Meta;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Game.Tests.AppTestKit;

namespace Game.Tests
{
    /// <summary>The cream flash-in that softens the cuts: after the splash and whenever a level loads from a screen.</summary>
    public sealed class ScreenFadePlayTests
    {
        private const float Settle = 0.6f; // longer than AppConfig.screenFadeSeconds

        [SetUp]
        public void SetUp() => ClearSave();

        [TearDown]
        public void TearDown() => ClearSave();

        private static ScreenFade Fade => Object.FindAnyObjectByType<ScreenFade>(FindObjectsInactive.Include);

        [UnityTest]
        public IEnumerator Home_AfterTheSplash_FlashesIn()
        {
            yield return Launch();

            Assert.IsTrue(Fade.IsFading);
            Assert.IsFalse(Fade.GetComponent<Image>().raycastTarget, "the flash never swallows taps");
            yield return new WaitForSecondsRealtime(Settle);
            Assert.IsFalse(Fade.IsFading);
        }

        [UnityTest]
        public IEnumerator Next_FlashesInOverTheNewLevel()
        {
            yield return LaunchAndPlay();
            yield return Win();
            yield return new WaitForSecondsRealtime(Settle);
            Assert.IsFalse(Fade.IsFading, "the splash flash is long gone");

            ButtonNamed<ResultPanel>("Primary").onClick.Invoke();

            Assert.IsTrue(Fade.IsFading);
            Assert.AreEqual(1f, Fade.GetComponent<Image>().color.a, 0.001f, "opaque on the frame the level appears");
            Assert.AreEqual(1, Bootstrap.LevelIndex, "the level loads at once; only the cover fades");
            yield return new WaitForSecondsRealtime(Settle);
            Assert.IsFalse(Fade.IsFading);
        }

        /// <summary>Review focus 4: the level loads under the splash; nothing flashes over the splash.</summary>
        [UnityTest]
        public IEnumerator Splash_DoesNotFlash()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;

            Assert.AreEqual(AppScreen.Splash, App.Screen);
            Assert.IsFalse(Fade.IsFading);
        }
    }
}
