using System.Collections;
using Game.Levels;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>The HUD and home sit inside the device's safe area (clear of the notch, Dynamic Island and home bar).</summary>
    public sealed class UiLayoutPlayTests
    {
        private const SafeArea.SafeAreaMode AllEdges =
            SafeArea.SafeAreaMode.Top | SafeArea.SafeAreaMode.Bottom | SafeArea.SafeAreaMode.Left | SafeArea.SafeAreaMode.Right;

        [TearDown]
        public void TearDown() => AppTestKit.ClearSave();

        [UnityTest]
        public IEnumerator HudAndHome_InsideASafeAreaThatInsetsEveryEdge()
        {
            yield return SceneManager.LoadSceneAsync("Game");

            var hud = Object.FindAnyObjectByType<Hud>(FindObjectsInactive.Include);
            var home = Object.FindAnyObjectByType<HomeScreen>(FindObjectsInactive.Include);
            var hudArea = hud.GetComponentInParent<SafeArea>(true);
            var homeArea = home.GetComponentInParent<SafeArea>(true);

            Assert.IsNotNull(hudArea, "the HUD is inside a SafeArea");
            Assert.AreSame(hudArea, homeArea, "home shares it");
            Assert.AreEqual(AllEdges, hudArea.Edges, "no edges means no inset at all");
        }

        /// <summary>The longest level name ("Level N · Feast!") shrinks to fit its badge instead of being cut.</summary>
        [UnityTest]
        public IEnumerator Hud_LongLevelNameFits()
        {
            yield return AppTestKit.LaunchAndPlay();
            var hud = Object.FindAnyObjectByType<Hud>();
            hud.SetLevel(37, Difficulty.Feast);
            Canvas.ForceUpdateCanvases();

            var label = hud.transform.Find("Level/Face/Label").GetComponent<Text>();
            Assert.AreEqual(label.text.Length, label.cachedTextGenerator.characterCountVisible, label.text);
        }

        /// <summary>One UI look (owner, 2026-12-04): the HUD's level badge keeps the pack's purple in every room.</summary>
        [UnityTest]
        public IEnumerator Hud_LevelBadgeIsUntinted()
        {
            yield return AppTestKit.LaunchAndPlay(30); // Kitchen

            var face = Object.FindAnyObjectByType<Hud>().transform.Find("Level/Face").GetComponent<Image>();
            Assert.AreEqual(Color.white, face.color);
            Assert.AreEqual("button_purple", face.sprite.name);
        }

        /// <summary>The owner (2026-12-04): no pause icon — the in-play button shows the settings gear.</summary>
        [UnityTest]
        public IEnumerator HudPause_ShowsTheGear()
        {
            yield return AppTestKit.LaunchAndPlay(3);

            var icon = AppTestKit.ButtonNamed<Hud>("Pause").transform.Find("Face/Icon").GetComponent<Image>();
            Assert.AreEqual("settings_icon_256px", icon.sprite.name);
        }

        /// <summary>Review focus 5: the pause panel is sized to its content — short as Settings from home, tall in game.</summary>
        [UnityTest]
        public IEnumerator Pause_IsShortAsSettings_TallInGame()
        {
            yield return AppTestKit.Launch(30);
            AppTestKit.ButtonNamed<HomeScreen>("Settings").onClick.Invoke();
            yield return null;
            var panel = (RectTransform)Object.FindAnyObjectByType<PausePanel>(FindObjectsInactive.Include).transform.Find("Panel");

            Assert.AreEqual(PausePanel.SettingsHeight, panel.rect.height, 0.5f, "as settings");

            AppTestKit.ButtonNamed<PausePanel>("Resume").onClick.Invoke();
            yield return null;
            AppTestKit.ButtonNamed<HomeScreen>("Play").onClick.Invoke();
            yield return null;
            AppTestKit.ButtonNamed<Hud>("Pause").onClick.Invoke();
            yield return null;

            Assert.AreEqual(PausePanel.InGameHeight, panel.rect.height, 0.5f, "in game");
        }

        [UnityTest]
        public IEnumerator Pause_RestoreIsATextLink()
        {
            yield return AppTestKit.LaunchAndPlay();
            AppTestKit.ButtonNamed<Hud>("Pause").onClick.Invoke();
            yield return null;

            var restore = AppTestKit.ButtonNamed<PausePanel>("Restore");
            Assert.IsNull(restore.transform.Find("Face"), "no candy face");
            Assert.IsTrue(restore.gameObject.activeInHierarchy);
            // No privacy URL yet, so Privacy is hidden and Restore takes the whole row.
            Assert.IsFalse(AppTestKit.ButtonNamed<PausePanel>("Privacy").gameObject.activeSelf);
            var row = (RectTransform)restore.transform;
            Assert.AreEqual(0f, row.anchorMin.x, 0.001f);
            Assert.AreEqual(1f, row.anchorMax.x, 0.001f, "Restore is centred when it is alone");
        }

        /// <summary>UI/UX polish: the text links keep Apple's 44 pt minimum tap height (110 reference px on a
        /// 390 pt-wide iPhone, whose canvas is about 979 reference px wide).</summary>
        [UnityTest]
        public IEnumerator Pause_LinksAreTallEnoughToTap()
        {
            yield return AppTestKit.LaunchAndPlay();
            AppTestKit.ButtonNamed<Hud>("Pause").onClick.Invoke();
            yield return null;

            var restore = (RectTransform)AppTestKit.ButtonNamed<PausePanel>("Restore").transform;
            Assert.GreaterOrEqual(restore.rect.height, MinTapHeight);
        }

        /// <summary>UI/UX polish: every panel's ribbon (it overhangs the card) fits a tall iPhone's canvas with a gutter,
        /// so nothing runs off the screen's sides.</summary>
        [UnityTest]
        public IEnumerator Panels_RibbonsFitATallIPhone()
        {
            yield return SceneManager.LoadSceneAsync("Game");

            int ribbons = 0;
            foreach (var ribbon in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include))
            {
                if (ribbon.name != "Ribbon") continue;
                ribbons++;
                // Widths at the iPhone's canvas, not this run's window: panels sit in full-screen dims.
                float panel = WidthIn((RectTransform)ribbon.parent, TallIPhoneCanvasWidth);
                Assert.LessOrEqual(WidthIn(ribbon, panel), TallIPhoneCanvasWidth - 2f * Gutter, ribbon.parent.parent.name);
            }
            Assert.Greater(ribbons, 0);
        }

        private static float WidthIn(RectTransform rect, float parentWidth) =>
            (rect.anchorMax.x - rect.anchorMin.x) * parentWidth + rect.sizeDelta.x;

        // 1170x2532 under the 1080x1920 scaler matching 0.5: sqrt(1080 * 1920 * 1170 / 2532) ≈ 979.
        private const float TallIPhoneCanvasWidth = 979f;
        private const float Gutter = 16f;
        private const float MinTapHeight = 110f;

        /// <summary>On the lose screen the HUD's Pause stays tappable, so a player with no ad to watch can still go Home.</summary>
        [UnityTest]
        public IEnumerator LoseScreen_PauseStillTappable()
        {
            yield return AppTestKit.LaunchAndPlay();
            yield return AppTestKit.Lose();
            var pause = (RectTransform)AppTestKit.ButtonNamed<Hud>("Pause").transform;
            var corners = new Vector3[4];
            pause.GetWorldCorners(corners);
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();

            UnityEngine.EventSystems.EventSystem.current.RaycastAll(
                new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = (corners[0] + corners[2]) / 2f },
                hits);

            Assert.IsNotEmpty(hits);
            Assert.IsTrue(hits[0].gameObject.transform.IsChildOf(pause), $"the tap lands on {hits[0].gameObject.name}");
        }

        [UnityTest]
        public IEnumerator Hud_PauseIsAnIcon()
        {
            yield return AppTestKit.LaunchAndPlay();

            var pause = AppTestKit.ButtonNamed<Hud>("Pause");
            Assert.IsEmpty(pause.GetComponentsInChildren<Text>(true));
        }
    }
}
