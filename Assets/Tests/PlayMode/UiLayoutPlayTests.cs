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
            hud.SetLevel(137, Difficulty.Feast);
            Canvas.ForceUpdateCanvases();

            var label = hud.transform.Find("Level/Label").GetComponent<Text>();
            Assert.AreEqual(label.text.Length, label.cachedTextGenerator.characterCountVisible, label.text);
        }

        /// <summary>Owner feedback (2026-12-10): no bar behind the HUD; Shots left, Level in the middle, the bare gear right.</summary>
        [UnityTest]
        public IEnumerator Hud_FloatsWithoutABar_GearOnTheRight()
        {
            yield return AppTestKit.LaunchAndPlay(30);
            var hud = Object.FindAnyObjectByType<Hud>().transform;

            Assert.IsNull(hud.Find("Top Bar"));
            Assert.IsNull(hud.GetComponent<Image>(), "nothing behind the pieces");
            var pause = (RectTransform)hud.Find("Pause");
            var level = (RectTransform)hud.Find("Level");
            var shots = (RectTransform)hud.Find("Shots");
            Assert.Greater(pause.position.x, level.position.x, "gear right of Level");
            Assert.Greater(level.position.x, shots.position.x, "Shots on the left");
            Assert.AreEqual(2, pause.GetComponentsInChildren<Image>(true).Length, "the gear's face and icon only: no square behind it");
        }

        /// <summary>Owner feedback (2026-12-10): shots left is a big number on a tile under a small "Shots" tab.</summary>
        [UnityTest]
        public IEnumerator Hud_ShotsIsANumberUnderAShotsTab()
        {
            yield return AppTestKit.LaunchAndPlay(3);
            var hud = Object.FindAnyObjectByType<Hud>();
            hud.SetShots(20);
            Canvas.ForceUpdateCanvases();

            var shots = hud.transform.Find("Shots");
            var number = shots.Find("Label").GetComponent<Text>();
            Assert.AreEqual("20", number.text);
            Assert.AreEqual(2, number.cachedTextGenerator.characterCountVisible, "both digits show");
            // The generator works in screen pixels: divide by the canvas scale to get reference px.
            float size = number.cachedTextGenerator.fontSizeUsedForBestFit / number.canvas.scaleFactor;
            Assert.GreaterOrEqual(size, 60f, "big enough to read at a glance");
            Assert.AreEqual("Shots", shots.Find("Tab/Label").GetComponent<Text>().text);
            Assert.AreEqual("cardContainer_cream", shots.Find("Tile").GetComponent<Image>().sprite.name);
            Assert.AreEqual("header_yellow", shots.Find("Tab").GetComponent<Image>().sprite.name);
            var tile = Corners((RectTransform)shots.Find("Tile"));
            var tab = Corners((RectTransform)shots.Find("Tab"));
            Assert.Greater(tab[1].y, tile[1].y, "the tab rises above the tile");
            Assert.Less(tab[0].y, tile[1].y, "and overlaps its top edge");
        }

        /// <summary>Owner feedback (2026-12-10): the level sits on a small yellow label, no button face.</summary>
        [UnityTest]
        public IEnumerator Hud_LevelSitsOnAYellowLabel()
        {
            yield return AppTestKit.LaunchAndPlay(3);
            var level = Object.FindAnyObjectByType<Hud>().transform.Find("Level");

            Assert.AreEqual("header_yellow", level.GetComponent<Image>().sprite.name);
            Assert.IsNull(level.Find("Face"));
        }

        /// <summary>Owner feedback (2026-12-14): Play says "Play"; a yellow ribbon over its top edge shows the level. The
        /// room's name is not on home. Nothing left in the top-left corner.</summary>
        [UnityTest]
        public IEnumerator Home_PlaySaysPlay_RibbonShowsTheLevel()
        {
            yield return AppTestKit.Launch(savedLevel: 3);
            var home = Object.FindAnyObjectByType<HomeScreen>().transform;

            var play = (RectTransform)AppTestKit.ButtonNamed<HomeScreen>("Play").transform;
            Assert.AreEqual("Play", play.GetComponentInChildren<Text>().text);
            var ribbon = (RectTransform)home.Find("Level Ribbon");
            Assert.AreEqual("Level 4", ribbon.Find("Label").GetComponent<Text>().text);
            Assert.AreEqual("headerAsim_yellow", ribbon.GetComponent<Image>().sprite.name);
            var r = Corners(ribbon);
            var p = Corners(play);
            Assert.Less(r[0].y, p[1].y, "the ribbon overlaps Play's top edge");
            Assert.Greater(r[1].y, p[1].y, "and rises above it");
            Assert.Greater(ribbon.GetSiblingIndex(), play.GetSiblingIndex(), "drawn over Play");
            Assert.IsNull(home.Find("Room Ribbon"));
            Assert.IsNull(home.Find("Level"));
            Assert.IsNull(home.Find("Room"));
        }

        /// <summary>The longest level label ("Level 300") fits the ribbon on one line.</summary>
        [UnityTest]
        public IEnumerator Home_LongestLevelFitsTheRibbon()
        {
            yield return AppTestKit.Launch();
            var home = Object.FindAnyObjectByType<HomeScreen>();
            home.Show(300, true, () => { }, () => { }, () => { }, () => { }, 0, () => { });
            Canvas.ForceUpdateCanvases();

            var label = home.transform.Find("Level Ribbon/Label").GetComponent<Text>();
            Assert.AreEqual("Level 300", label.text);
            Assert.AreEqual(label.text.Length, label.cachedTextGenerator.characterCountVisible, label.text);
            Assert.AreEqual(1, label.cachedTextGenerator.lineCount, label.text);
        }

        private static Vector3[] Corners(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return corners;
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

        /// <summary>v1 ships without purchases: settings has nothing to restore, so Restore is hidden and the privacy
        /// policy link takes the row.</summary>
        [UnityTest]
        public IEnumerator Pause_RestoreHiddenWhilePurchasesAreOff()
        {
            yield return AppTestKit.LaunchAndPlay();
            AppTestKit.ButtonNamed<Hud>("Pause").onClick.Invoke();
            yield return null;

            Assert.IsFalse(AppTestKit.ButtonNamed<PausePanel>("Restore").gameObject.activeSelf);
            var privacy = AppTestKit.ButtonNamed<PausePanel>("Privacy");
            Assert.IsTrue(privacy.gameObject.activeSelf, "the privacy policy link shows");
            var row = (RectTransform)privacy.transform;
            Assert.AreEqual(0f, row.anchorMin.x, 0.001f, "Privacy takes the whole row when it is alone");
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

        /// <summary>The longest pause message (notifications are blocked) wraps inside the column the buttons use, clear of
        /// the page's torn edges, and is not cut.</summary>
        [UnityTest]
        public IEnumerator Pause_MessageStaysInsideTheButtonsColumn()
        {
            yield return AppTestKit.LaunchAndPlay();
            AppTestKit.ButtonNamed<Hud>("Pause").onClick.Invoke();
            yield return null;
            var pause = Object.FindAnyObjectByType<PausePanel>();
            pause.ShowMessage(ScriptableObject.CreateInstance<Game.Meta.UiStrings>().remindersDenied);
            Canvas.ForceUpdateCanvases();

            var message = pause.transform.Find("Panel/Message").GetComponent<Text>();
            var column = Corners((RectTransform)AppTestKit.ButtonNamed<PausePanel>("Resume").transform);
            var text = Corners(message.rectTransform);
            Assert.GreaterOrEqual(text[0].x, column[0].x - 0.5f, "left");
            Assert.LessOrEqual(text[2].x, column[2].x + 0.5f, "right");
            Assert.AreEqual(message.text.Length, message.cachedTextGenerator.characterCountVisible, "cut");
        }

        /// <summary>The ad offer's label fits beside its icon at a size as easy to read as Retry's under it.</summary>
        [UnityTest]
        public IEnumerator LoseScreen_AdOfferFitsItsButton()
        {
            yield return AppTestKit.LaunchAndPlay();
            yield return AppTestKit.Lose();
            Canvas.ForceUpdateCanvases();

            var label = AppTestKit.ButtonNamed<ResultPanel>("Primary").transform.Find("Face/Label").GetComponent<Text>();
            StringAssert.StartsWith("Watch ", label.text);
            Assert.AreEqual(label.text.Length, label.cachedTextGenerator.characterCountVisible, label.text);
            Assert.AreEqual(1, label.cachedTextGenerator.lineCount, "one line");
            Assert.GreaterOrEqual(label.cachedTextGenerator.fontSizeUsedForBestFit / label.pixelsPerUnit, 48f, "size");
        }

        /// <summary>UI/UX polish: every popup's spiral strip (it spans the card) fits a tall iPhone's canvas with a gutter,
        /// so nothing runs off the screen's sides.</summary>
        [UnityTest]
        public IEnumerator Panels_StripsFitATallIPhone()
        {
            yield return SceneManager.LoadSceneAsync("Game");

            int strips = 0;
            foreach (var strip in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include))
            {
                if (strip.name != "Strip") continue;
                strips++;
                // Widths at the iPhone's canvas, not this run's window: panels sit in full-screen dims.
                float panel = WidthIn((RectTransform)strip.parent, TallIPhoneCanvasWidth);
                Assert.LessOrEqual(WidthIn(strip, panel), TallIPhoneCanvasWidth - 2f * Gutter, strip.parent.parent.name);
            }
            Assert.Greater(strips, 0);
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
