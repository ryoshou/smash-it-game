using System.Collections;
using Game.Core;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Game.Tests.AppTestKit;

namespace Game.Tests
{
    /// <summary>Spec §8 against the real scene: save on win, paced interstitials on Next, the optional +3 shots.</summary>
    public sealed class ResultFlowPlayTests
    {
        private const int Level6 = 5;
        private float clock;

        [SetUp]
        public void SetUp() => ClearSave();

        [TearDown]
        public void TearDown() => ClearSave();

        private IEnumerator PlayLevel6At(float seconds, bool removeAds = false)
        {
            yield return LaunchAndPlay(Level6, removeAds);
            clock = 0f;
            App.SetClockForTest(() => clock);
            clock = seconds;
        }

        private static void Tap(string button) => ButtonNamed<ResultPanel>(button).onClick.Invoke();

        /// <summary>The stars are saved the moment the round is won, before the win panel's delay is up.</summary>
        [UnityTest]
        public IEnumerator Win_SavesStarsBeforePanel()
        {
            yield return LaunchAndPlay();
            foreach (var prop in Object.FindAnyObjectByType<Game.World.LevelSpawner>().Spawned)
            {
                prop.Body.isKinematic = true;
                prop.Body.position = new Vector3(prop.Body.position.x, -1f, prop.Body.position.z);
            }

            yield return WaitFor(() => Bootstrap.State == RoundState.Won);

            Assert.IsFalse(IsShown<ResultPanel>(), "the panel should still be waiting");
            Assert.GreaterOrEqual(Saved.stars, 1);
        }

        /// <summary>Home from the win panel starts nothing: the next level_start is the Play tap's, once.</summary>
        [UnityTest]
        public IEnumerator WinThenHomeThenPlay_ReportsOneLevelStart()
        {
            int starts = 0;
            void Count(string message, string stack, LogType type)
            {
                if (message.StartsWith("[Analytics] level_start")) starts++;
            }
            PlayerPrefs.SetInt("smash.dev.firebase", 1); // the editor is a dev build: collection needs the dev switch
            Application.logMessageReceived += Count;
            try
            {
                yield return LaunchAndPlay();
                yield return Win();
                yield return WaitFor(IsShown<ResultPanel>);
                starts = 0;

                Tap("Home");
                yield return null;
                ButtonNamed<HomeScreen>("Play").onClick.Invoke();
                yield return null;

                Assert.AreEqual(1, starts);
            }
            finally
            {
                Application.logMessageReceived -= Count;
                PlayerPrefs.DeleteKey("smash.dev.firebase");
            }
        }

        [UnityTest]
        public IEnumerator Win_SavesProgressBeforeNext()
        {
            yield return LaunchAndPlay();

            yield return Win();

            Assert.IsTrue(IsShown<ResultPanel>());
            Assert.AreEqual(1, Saved.levelIndex);
        }

        [UnityTest]
        public IEnumerator Win_PanelWaitsForTheCelebration_ProgressSavedAtOnce()
        {
            yield return LaunchAndPlay();
            foreach (var prop in Object.FindAnyObjectByType<Game.World.LevelSpawner>().Spawned)
            {
                prop.Body.isKinematic = true;
                prop.Body.position = new Vector3(prop.Body.position.x, -1f, prop.Body.position.z);
            }

            yield return WaitFor(() => Bootstrap.State == RoundState.Won);
            yield return null;

            Assert.IsFalse(IsShown<ResultPanel>(), "the confetti plays first");
            Assert.AreEqual(1, Saved.levelIndex);
            yield return WaitFor(IsShown<ResultPanel>);
        }

        [UnityTest]
        public IEnumerator Next_OnLevel6After90s_ShowsInterstitialThenLoadsNext()
        {
            yield return PlayLevel6At(100f);
            yield return Win();

            Tap("Primary");

            Assert.IsTrue(Ads.IsShowing);
            Assert.AreEqual(Level6, Bootstrap.LevelIndex);
            yield return new WaitForSecondsRealtime(Ads.AdSeconds + 0.2f);
            Ads.Close();
            Assert.AreEqual(Level6 + 1, Bootstrap.LevelIndex);
            Assert.IsFalse(IsShown<ResultPanel>());
        }

        [UnityTest]
        public IEnumerator Next_WithInterstitialNotReady_LoadsNextLevelImmediately()
        {
            yield return PlayLevel6At(100f);
            Ads.Offline = true;
            yield return Win();

            Tap("Primary");

            Assert.IsFalse(Ads.IsShowing);
            Assert.AreEqual(Level6 + 1, Bootstrap.LevelIndex);
        }

        [UnityTest]
        public IEnumerator Next_WithRemoveAds_NeverShowsInterstitial()
        {
            yield return PlayLevel6At(100f, removeAds: true);
            yield return Win();

            Tap("Primary");

            Assert.IsFalse(Ads.IsShowing);
            Assert.AreEqual(Level6 + 1, Bootstrap.LevelIndex);
        }

        [UnityTest]
        public IEnumerator Lose_Offline_HidesContinue()
        {
            yield return LaunchAndPlay();
            Ads.Offline = true;

            yield return Lose();

            Assert.IsFalse(ButtonNamed<ResultPanel>("Primary").gameObject.activeSelf);
            Assert.IsTrue(ButtonNamed<ResultPanel>("Secondary").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Lose_RewardedClosedEarly_StaysLost()
        {
            yield return LaunchAndPlay();
            yield return Lose();

            Tap("Primary");
            Assert.IsTrue(Ads.IsShowing);
            Ads.Close();

            Assert.AreEqual(RoundState.Lost, Bootstrap.State);
            Assert.AreEqual(0, Bootstrap.Budget.Remaining);
            Assert.IsTrue(IsShown<ResultPanel>());
        }

        /// <summary>Review: the ad went away between the lose panel opening and the tap; the panel must not freeze.</summary>
        [UnityTest]
        public IEnumerator Lose_AdGoneBeforeContinueTap_ReShowsLoseWithRetry()
        {
            yield return LaunchAndPlay();
            yield return Lose();
            Assert.IsTrue(ButtonNamed<ResultPanel>("Primary").gameObject.activeSelf);

            Ads.Offline = true;
            Tap("Primary");

            Assert.IsTrue(IsShown<ResultPanel>());
            Assert.IsFalse(ButtonNamed<ResultPanel>("Primary").gameObject.activeSelf, "+3 shots should hide once no ad is ready");
            Tap("Secondary");
            Assert.AreEqual(RoundState.Playing, Bootstrap.State, "Retry must still work");
        }

        [UnityTest]
        public IEnumerator Lose_RewardedWatched_AddsThreeShots()
        {
            yield return LaunchAndPlay();
            yield return Lose();

            Tap("Primary");
            yield return new WaitForSecondsRealtime(Ads.AdSeconds + 0.2f);
            Ads.Close();

            Assert.AreEqual(RoundState.Playing, Bootstrap.State);
            Assert.AreEqual(3, Bootstrap.Budget.Remaining);
            Assert.IsFalse(IsShown<ResultPanel>());
        }

        [UnityTest]
        public IEnumerator ResultPanel_SecondTap_IsIgnored()
        {
            yield return LaunchAndPlay();
            yield return Win();

            Tap("Primary");
            Tap("Primary");

            Assert.AreEqual(1, Bootstrap.LevelIndex);
        }

        [UnityTest]
        public IEnumerator Retry_NeverShowsInterstitial()
        {
            yield return PlayLevel6At(100f);
            yield return Lose();

            Tap("Secondary");

            Assert.IsFalse(Ads.IsShowing);
            Assert.AreEqual(Level6, Bootstrap.LevelIndex);
            Assert.AreEqual(RoundState.Playing, Bootstrap.State);
        }

        /// <summary>Room identity: a room's last level is a room-cleared moment that names the next room.</summary>
        /// <summary>"Watch for +3 shots" plays an ad, so its button carries the pack's bolt (a flagged stand-in); Next shows the pack's
        /// arrow, which points up in the pack and is turned to point right — the bolt is never turned.</summary>
        [UnityTest]
        public IEnumerator Lose_ContinueShowsTheAdIcon_WinShowsTheArrow()
        {
            yield return LaunchAndPlay();
            yield return Lose();
            var icon = ButtonNamed<ResultPanel>("Primary").transform.Find("Face/Icon").GetComponent<UnityEngine.UI.Image>();

            Assert.IsTrue(icon.gameObject.activeInHierarchy, "+3 shots shows an icon");
            Assert.AreEqual("energy_icon_256px", icon.sprite.name);
            Assert.AreEqual(0f, icon.rectTransform.localEulerAngles.z, 0.1f, "the bolt stands upright");

            Tap("Secondary"); // Retry
            yield return null;
            yield return Win();

            Assert.IsTrue(icon.gameObject.activeInHierarchy);
            Assert.AreEqual("arrow_white", icon.sprite.name);
            Assert.AreEqual(270f, icon.rectTransform.localEulerAngles.z, 0.1f, "the arrow points right");
        }

        /// <summary>Step B: yellow rays turn behind the win card; they are drawn first, so the card sits on them.</summary>
        [UnityTest]
        public IEnumerator Win_ShowsTheSunburst_Turning()
        {
            yield return LaunchAndPlay();
            yield return Win();

            var rays = Object.FindAnyObjectByType<ResultPanel>().transform.Find("Sunburst");
            Assert.IsTrue(rays.gameObject.activeInHierarchy);
            Assert.IsNotNull(rays.GetComponent<Spin>());
            Assert.Less(rays.GetSiblingIndex(), rays.parent.Find("Card").GetSiblingIndex(), "behind the card");
        }

        /// <summary>Owner feedback (2026-12-10): the main button (Next) sits mid-screen, in easy thumb reach; the rays stay
        /// centred on the card, and Home/Replay stay on screen.</summary>
        [UnityTest]
        public IEnumerator Win_NextIsCentredOnTheScreen()
        {
            yield return LaunchAndPlay();
            yield return Win();
            yield return new WaitForSecondsRealtime(1f);  // the card's pop-in has settled

            var panel = Object.FindAnyObjectByType<ResultPanel>().transform;
            var primary = (RectTransform)ButtonNamed<ResultPanel>("Primary").transform;
            Assert.AreEqual(Screen.height / 2f, Centre(primary).y, 0.04f * Screen.height, "Next mid-screen");
            var card = (RectTransform)panel.Find("Card");
            Assert.AreEqual(Centre(card).y, Centre((RectTransform)panel.Find("Sunburst")).y, 1f, "rays centred on the card");
            var corners = new Vector3[4];
            ((RectTransform)ButtonNamed<ResultPanel>("Home").transform).GetWorldCorners(corners);
            Assert.Greater(corners[0].y, 0f, "Home on screen");
        }

        private static Vector3 Centre(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return (corners[0] + corners[2]) / 2f;
        }

        /// <summary>A loss after a win never keeps the win's rays.</summary>
        [UnityTest]
        public IEnumerator Lose_HidesTheSunburst()
        {
            yield return LaunchAndPlay();
            Ads.Offline = true;
            yield return Win();
            Tap("Primary"); // Next
            yield return null;

            yield return Lose();

            Assert.IsFalse(Object.FindAnyObjectByType<ResultPanel>().transform.Find("Sunburst").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Win_OnARoomsLastLevel_SaysClearedAndEnterTheNext()
        {
            yield return LaunchAndPlay(24);
            yield return Win();

            Assert.IsTrue(ShowsText<ResultPanel>("Home Office cleared!"));
            Assert.IsTrue(ShowsText<ResultPanel>("Enter the Kitchen"));
        }

        [UnityTest]
        public IEnumerator Win_MidRoom_SaysDeskCleared()
        {
            yield return LaunchAndPlay(10);
            yield return Win();

            Assert.IsTrue(ShowsText<ResultPanel>("Desk cleared!"));
            Assert.IsTrue(ShowsText<ResultPanel>("Next"));
        }

        /// <summary>Review focus 2: after the last room there is no next room; Next wraps to level 1 as before.</summary>
        [UnityTest]
        public IEnumerator Win_OnTheLastLevel_SaysClearedAndPlainNext()
        {
            yield return LaunchAndPlay(299); // level 300, the Farmers' Market's last (rooms 9–12 spec)
            yield return Win();

            Assert.IsTrue(ShowsText<ResultPanel>("Farmers' Market cleared!"));
            Assert.IsTrue(ShowsText<ResultPanel>("Next"));
            Tap("Primary");
            Assert.AreSame(Bootstrap.Levels.At(0), Bootstrap.Level, "Next after the last level wraps to level 1");
        }

        [UnityTest]
        public IEnumerator Win_Home_GoesHomeAtTheSavedLevel()
        {
            yield return LaunchAndPlay(10);
            yield return Win();

            Tap("Home");
            yield return null;

            Assert.AreEqual(Game.Meta.AppScreen.Home, App.Screen);
            Assert.IsTrue(ShowsText<Game.UI.HomeScreen>("Level 12"));
        }

        [UnityTest]
        public IEnumerator Win_Replay_ReplaysTheLevel()
        {
            yield return LaunchAndPlay(10);
            yield return Win();

            Tap("Replay");

            Assert.AreEqual(10, Bootstrap.LevelIndex);
            Assert.AreEqual(RoundState.Playing, Bootstrap.State);
            Assert.IsFalse(IsShown<ResultPanel>());
        }

        [UnityTest]
        public IEnumerator Lose_Home_GoesHome_ReplayHidden()
        {
            yield return LaunchAndPlay();
            yield return Lose();

            Assert.IsFalse(ButtonNamed<ResultPanel>("Replay").gameObject.activeSelf, "Retry already replays");
            Tap("Home");
            yield return null;

            Assert.AreEqual(Game.Meta.AppScreen.Home, App.Screen);
        }

        /// <summary>Review focus 3: the first tap on any result button locks the others.</summary>
        [UnityTest]
        public IEnumerator ResultButtons_LockAfterTheFirstTap()
        {
            yield return LaunchAndPlay(10);
            yield return Win();

            Tap("Replay");
            Tap("Home");
            yield return null;

            Assert.AreEqual(Game.Meta.AppScreen.Playing, App.Screen);
            Assert.AreEqual(10, Bootstrap.LevelIndex);
        }

        [UnityTest]
        public IEnumerator Win_ShowsRevealOfNextNewThing()
        {
            yield return LaunchAndPlay();
            yield return Win();

            Assert.IsTrue(ShowsText<ResultPanel>("New thing to knock over: Coffee Mug!"));
        }
    }
}
