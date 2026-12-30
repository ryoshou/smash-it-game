using System.Collections;
using Game.Meta;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>Android's Back against the real Game scene: every screen steps back, none is skipped or left stuck.</summary>
    public sealed class BackButtonPlayTests
    {
        [SetUp]
        public void SetUp() => AppTestKit.ClearSave();

        [TearDown]
        public void TearDown() => AppTestKit.ClearSave();

        private static BackAction Back() => AppTestKit.App.GoBack();

        private static void Tap<T>(string button) where T : Component => AppTestKit.ButtonNamed<T>(button).onClick.Invoke();

        [UnityTest]
        public IEnumerator Back_InARound_PausesThenResumes()
        {
            yield return AppTestKit.LaunchAndPlay();

            Back();
            Assert.AreEqual(AppScreen.Paused, AppTestKit.App.Screen);
            Assert.IsTrue(AppTestKit.IsShown<PausePanel>());

            Back();
            Assert.AreEqual(AppScreen.Playing, AppTestKit.App.Screen);
            Assert.IsFalse(AppTestKit.IsShown<PausePanel>());
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Back_FromALevelPicker_GoesToTheMapThenHomeThenLeaves()
        {
            yield return AppTestKit.Launch();
            Tap<HomeScreen>("Rooms");
            Tap<RoomMapPanel>("Room 1");
            Assert.IsTrue(AppTestKit.IsShown<LevelPickerPanel>());

            Back();
            Assert.IsFalse(AppTestKit.IsShown<LevelPickerPanel>());
            Assert.IsTrue(AppTestKit.IsShown<RoomMapPanel>());

            Back();
            Assert.IsFalse(AppTestKit.IsShown<RoomMapPanel>());
            Assert.IsTrue(AppTestKit.IsShown<HomeScreen>());

            Assert.AreEqual(BackAction.LeaveApp, Back());
        }

        [UnityTest]
        public IEnumerator Back_FromSettings_ClosesThem()
        {
            yield return AppTestKit.Launch();
            Tap<HomeScreen>("Settings");
            Assert.IsTrue(AppTestKit.IsShown<PausePanel>());

            Back();

            Assert.IsFalse(AppTestKit.IsShown<PausePanel>());
            Assert.AreEqual(AppScreen.Home, AppTestKit.App.Screen);
        }

        [UnityTest]
        public IEnumerator Back_OnTheBuyQuestion_CancelsItThenClosesTheCloset()
        {
            yield return AppTestKit.Launch();
            AppTestKit.App.DebugAddStars();
            Tap<HomeScreen>("Closet");
            Tap<ClosetPanel>("Item 2 Action");
            Assert.IsTrue(AppTestKit.ShowsText<ClosetPanel>("Cancel"), "the buy question is up");
            int stars = AppTestKit.Saved.stars;

            Back();
            Assert.IsFalse(AppTestKit.ShowsText<ClosetPanel>("Cancel"));
            Assert.IsTrue(AppTestKit.IsShown<ClosetPanel>());
            Assert.AreEqual(stars, AppTestKit.Saved.stars, "nothing was bought");

            Back();
            Assert.IsFalse(AppTestKit.IsShown<ClosetPanel>());
            Assert.IsTrue(AppTestKit.IsShown<HomeScreen>());
        }

        [UnityTest]
        public IEnumerator Back_OnAResult_GoesHome()
        {
            yield return AppTestKit.LaunchAndPlay();
            yield return AppTestKit.Lose();
            Assert.IsTrue(AppTestKit.IsShown<ResultPanel>());

            Back();

            Assert.AreEqual(AppScreen.Home, AppTestKit.App.Screen);
            Assert.IsFalse(AppTestKit.IsShown<ResultPanel>());
        }

        [UnityTest]
        public IEnumerator Back_WhileAnAdShows_DoesNothing()
        {
            yield return AppTestKit.LaunchAndPlay();
            AppTestKit.Ads.ShowInterstitial(() => { });
            Assume.That(AppTestKit.Ads.IsShowing);

            Assert.AreEqual(BackAction.None, Back());
            Assert.AreEqual(AppScreen.Playing, AppTestKit.App.Screen);
        }

        /// <summary>Android adds its key device with the first Back, whose press and release arrive in one frame.</summary>
        [UnityTest]
        public IEnumerator FirstBackPress_OnADeviceJustAdded_IsNotLost()
        {
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editorInput = settings.editorInputBehaviorInPlayMode;
            // The headless editor has no focused game view, and keyboards are ignored without one.
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Keyboard keys = null;
            try
            {
                yield return AppTestKit.Launch();
                Tap<HomeScreen>("Rooms");
                Assert.IsTrue(AppTestKit.IsShown<RoomMapPanel>());

                keys = InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Escape));
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                yield return null;
                yield return null;

                Assert.IsFalse(AppTestKit.IsShown<RoomMapPanel>(), "Back should have closed the map");
                Assert.AreEqual(AppScreen.Home, AppTestKit.App.Screen);
            }
            finally
            {
                if (keys != null) InputSystem.RemoveDevice(keys);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editorInput;
            }
        }
    }
}
