using System.Collections;
using Game.Meta;
using Game.UI;
using NUnit.Framework;
using UnityEngine.TestTools;
using static Game.Tests.AppTestKit;

namespace Game.Tests
{
    /// <summary>The room map and Pause → Home, against the real Game scene and a real save.</summary>
    public sealed class RoomMapPlayTests
    {
        private const int SavedInKitchen = 30; // level 31, Kitchen

        [SetUp]
        public void SetUp() => ClearSave();

        [TearDown]
        public void TearDown() => ClearSave();

        private static void Tap<T>(string button) where T : UnityEngine.Component => ButtonNamed<T>(button).onClick.Invoke();

        [UnityTest]
        public IEnumerator Rooms_ShowsProgress_LaterRoomsLocked()
        {
            yield return Launch(SavedInKitchen);

            Tap<HomeScreen>("Rooms");
            yield return null;

            Assert.IsTrue(IsShown<RoomMapPanel>());
            Assert.IsTrue(ShowsText<RoomMapPanel>("Home Office"));
            Assert.IsTrue(ShowsText<RoomMapPanel>("Replay"));
            Assert.IsTrue(ShowsText<RoomMapPanel>("Levels 26–50  ·  5 / 25"));
            Assert.IsFalse(ButtonNamed<RoomMapPanel>("Room 3").interactable, "the Café is locked");
        }

        [UnityTest]
        public IEnumerator DoneRoom_PlaysItsFirstLevel_SaveKeepsHighest()
        {
            yield return Launch(SavedInKitchen);
            Tap<HomeScreen>("Rooms");
            yield return null;

            Tap<RoomMapPanel>("Room 1");
            yield return null;
            Assert.IsTrue(IsShown<LevelPickerPanel>(), "a room card opens its level picker");
            Assert.IsFalse(IsShown<RoomMapPanel>());
            Tap<LevelPickerPanel>("Level 1");
            yield return null;

            Assert.AreEqual(AppScreen.Playing, App.Screen);
            Assert.IsFalse(IsShown<LevelPickerPanel>());
            Assert.AreEqual(0, Bootstrap.LevelIndex);
            Assert.AreEqual(SavedInKitchen, Saved.levelIndex);
        }

        [UnityTest]
        public IEnumerator CurrentRoom_ContinuesFromTheSavedLevel()
        {
            yield return Launch(SavedInKitchen);
            Tap<HomeScreen>("Rooms");
            yield return null;

            Tap<RoomMapPanel>("Room 2");
            yield return null;
            Assert.IsFalse(ButtonNamed<LevelPickerPanel>($"Level {SavedInKitchen - 25 + 2}").interactable, "levels past the saved one are locked");
            Tap<LevelPickerPanel>($"Level {SavedInKitchen - 25 + 1}");
            yield return null;

            Assert.AreEqual(SavedInKitchen, Bootstrap.LevelIndex);
        }

        /// <summary>Room identity: a locked room shows a lock, not a button label that looks tappable.</summary>
        [UnityTest]
        public IEnumerator LockedRoom_ShowsALock_NotAButtonLabel()
        {
            yield return Launch(SavedInKitchen);
            Tap<HomeScreen>("Rooms");
            yield return null;

            Assert.IsFalse(ShowsText<RoomMapPanel>("Locked"));
            Assert.IsTrue(ButtonNamed<RoomMapPanel>("Room 3").transform.Find("Status/Face/Icon").gameObject.activeInHierarchy, "the Café's lock");
            Assert.IsFalse(ButtonNamed<RoomMapPanel>("Room 2").transform.Find("Status/Face/Icon").gameObject.activeInHierarchy, "the Kitchen has no lock");
        }

        /// <summary>One UI look, no room colours (owner, 2026-12-04): the current room's card is the yellow pack card,
        /// the status badge shows the state (green Play, blue Replay, black locked), bars fill in the pack's yellow.</summary>
        [UnityTest]
        public IEnumerator CurrentRoom_UsesTheYellowCard_StatusShowsState()
        {
            yield return Launch(SavedInKitchen);
            Tap<HomeScreen>("Rooms");
            yield return null;

            Assert.AreEqual("cardContainer_yellow", CardSprite("Room 2"), "the current room");
            Assert.AreEqual("cardContainer_cream", CardSprite("Room 1"), "a done room");
            Assert.AreEqual("button_blue", StatusSprite("Room 1"), "done: Replay");
            Assert.AreEqual("button_green", StatusSprite("Room 2"), "current: Play");
            Assert.AreEqual("button_black", StatusSprite("Room 3"), "locked");
            Assert.AreEqual("progressBar_yellow", FillSprite("Room 1"));
            Assert.AreEqual(UnityEngine.Color.white, Image("Room 2", "Bar/Fill").color, "no room tint");
            Assert.IsNull(ButtonNamed<RoomMapPanel>("Room 1").transform.Find("Stripe"));
        }

        private static UnityEngine.UI.Image Image(string card, string path) =>
            ButtonNamed<RoomMapPanel>(card).transform.Find(path).GetComponent<UnityEngine.UI.Image>();

        private static string CardSprite(string card) => ButtonNamed<RoomMapPanel>(card).GetComponent<UnityEngine.UI.Image>().sprite.name;

        private static string StatusSprite(string card) => Image(card, "Status/Face").sprite.name;

        private static string FillSprite(string card) => Image(card, "Bar/Fill").sprite.name;

        /// <summary>Rooms 9–12 spec §7: twelve room cards in a scroll view, in a panel that fits an iPad's ~1662-tall
        /// canvas with room for its status bar.</summary>
        [UnityTest]
        public IEnumerator Map_HasTwelveCards_AndFitsAnIPad()
        {
            yield return Launch(SavedInKitchen);
            var map = UnityEngine.Object.FindAnyObjectByType<RoomMapPanel>(UnityEngine.FindObjectsInactive.Include);

            for (int room = 1; room <= 12; room++)
                Assert.IsNotNull(ButtonNamed<RoomMapPanel>($"Room {room}"), $"Room {room}");
            Assert.IsNotNull(map.GetComponentInChildren<UnityEngine.UI.ScrollRect>(true), "the cards scroll");
            var panel = (UnityEngine.RectTransform)map.transform.Find("Panel");
            Assert.LessOrEqual(panel.sizeDelta.y, IPadCanvasHeight - IPadStatusBar);
        }

        /// <summary>Rooms 9–12 spec §7: the map opens scrolled so the current room's card is in view.</summary>
        [UnityTest]
        public IEnumerator Map_OpensScrolledToTheCurrentRoom()
        {
            yield return Launch(SavedInMarket);
            Tap<HomeScreen>("Rooms");
            yield return null;
            UnityEngine.Canvas.ForceUpdateCanvases();

            // Eight cards fill the viewport exactly, so the last room's card is only on screen if the map scrolled.
            var scroll = UnityEngine.Object.FindAnyObjectByType<RoomMapPanel>().GetComponentInChildren<UnityEngine.UI.ScrollRect>();
            var card = (UnityEngine.RectTransform)ButtonNamed<RoomMapPanel>("Room 12").transform;
            var view = WorldRect(scroll.viewport);
            var shown = WorldRect(card);
            Assert.Less(scroll.verticalNormalizedPosition, 1f, "scrolled down from the top");
            Assert.GreaterOrEqual(shown.yMin, view.yMin - 1f, "card bottom inside the viewport");
            Assert.LessOrEqual(shown.yMax, view.yMax + 1f, "card top inside the viewport");
        }

        private const int SavedInMarket = 280; // level 281, room 12

        private static UnityEngine.Rect WorldRect(UnityEngine.RectTransform rect)
        {
            var corners = new UnityEngine.Vector3[4];
            rect.GetWorldCorners(corners);
            return UnityEngine.Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        // 1536x2048 under the 1080x1920 scaler matching 0.5: 2048 / sqrt(1536 / 1080 * 2048 / 1920) ≈ 1662.
        private const float IPadCanvasHeight = 1662f;
        private const float IPadStatusBar = 60f;

        [UnityTest]
        public IEnumerator Back_ClosesTheMap_StaysHome()
        {
            yield return Launch(SavedInKitchen);
            Tap<HomeScreen>("Rooms");
            yield return null;

            Tap<RoomMapPanel>("Back");
            yield return null;

            Assert.IsFalse(IsShown<RoomMapPanel>());
            Assert.AreEqual(AppScreen.Home, App.Screen);
        }

        [UnityTest]
        public IEnumerator PauseHome_AfterAReplay_HomeOffersTheSavedLevelAgain()
        {
            yield return Launch(SavedInKitchen);
            Tap<HomeScreen>("Rooms");
            yield return null;
            Tap<RoomMapPanel>("Room 1");
            yield return null;
            Tap<LevelPickerPanel>("Level 1");
            yield return null;
            Tap<Hud>("Pause");
            yield return null;

            Tap<PausePanel>("Home");
            yield return null;

            Assert.AreEqual(AppScreen.Home, App.Screen);
            Assert.AreEqual(SavedInKitchen, Bootstrap.LevelIndex);
            Assert.IsTrue(ShowsText<HomeScreen>("Level 31"));
            Assert.AreEqual(1f, UnityEngine.Time.timeScale);
        }

        /// <summary>Stars spec, goal 1.5: a win on a level picked below the saved one goes back to its picker.</summary>
        [UnityTest]
        public IEnumerator ReplayWin_ReturnsToThePicker_SaveStays()
        {
            yield return Launch(SavedInKitchen);
            Tap<HomeScreen>("Rooms");
            yield return null;
            Tap<RoomMapPanel>("Room 1");
            yield return null;
            Tap<LevelPickerPanel>("Level 1");
            yield return null;

            yield return Win();

            Assert.IsTrue(ShowsText<ResultPanel>("Levels"));
            Tap<ResultPanel>("Primary");
            yield return null;
            Assert.IsTrue(IsShown<LevelPickerPanel>());
            Assert.AreEqual(AppScreen.Home, App.Screen);
            Assert.AreEqual(SavedInKitchen, Saved.levelIndex);
        }

        [UnityTest]
        public IEnumerator SettingsFromHome_HasNoHomeButton()
        {
            yield return Launch(SavedInKitchen);

            Tap<HomeScreen>("Settings");
            yield return null;

            Assert.IsFalse(ButtonNamed<PausePanel>("Home").gameObject.activeSelf);
        }

        // Bonus sets spec, goal 3: a bonus card right below the room it follows.
        private static IEnumerator LaunchWithSet(int savedLevel)
        {
            yield return Launch(savedLevel);
            var bootstrap = Bootstrap;
            var set = UnityEngine.ScriptableObject.CreateInstance<Game.Levels.BonusSet>();
            set.id = "birthday";
            set.afterRoom = 2;
            set.levels = new[] { bootstrap.Levels.At(0), bootstrap.Levels.At(1), bootstrap.Levels.At(2) };
            set.theme = set.levels[0].room;
            var list = UnityEngine.ScriptableObject.CreateInstance<Game.Levels.BonusSetList>();
            list.sets = new[] { set };
            bootstrap.SetBonusSetsForTest(list);
            Tap<HomeScreen>("Rooms");
            yield return null;
        }

        [UnityTest]
        public IEnumerator RoomMap_ShowsBonusCardAfterKitchen()
        {
            yield return LaunchWithSet(60);

            var bonus = ButtonNamed<RoomMapPanel>("Bonus 1");
            Assert.IsTrue(bonus.gameObject.activeInHierarchy);
            Assert.AreEqual(ButtonNamed<RoomMapPanel>("Room 2").transform.GetSiblingIndex() + 1, bonus.transform.GetSiblingIndex());
            Assert.IsTrue(ShowsText<RoomMapPanel>("Birthday Bash"));
            Assert.IsTrue(ShowsText<RoomMapPanel>("Bonus"));
            Assert.IsTrue(bonus.interactable);
        }

        [UnityTest]
        public IEnumerator RoomMap_LockedBonus_SaysFinishKitchen()
        {
            yield return LaunchWithSet(SavedInKitchen);

            Assert.IsTrue(ShowsText<RoomMapPanel>("Finish Kitchen"));
            Assert.IsFalse(ButtonNamed<RoomMapPanel>("Bonus 1").interactable);
        }

        [UnityTest]
        public IEnumerator RoomMap_TapOpenBonus_PlaysSet()
        {
            yield return LaunchWithSet(60);

            Tap<RoomMapPanel>("Bonus 1");
            yield return null;

            Assert.AreEqual(AppScreen.Playing, App.Screen);
            Assert.AreEqual("birthday", Bootstrap.CurrentSet.id);
            Assert.IsFalse(IsShown<RoomMapPanel>());
        }

        [UnityTest]
        public IEnumerator RoomMap_NoSets_HidesBonusCards()
        {
            yield return Launch(60);
            Bootstrap.SetBonusSetsForTest(null);
            Tap<HomeScreen>("Rooms");
            yield return null;

            Assert.IsFalse(ButtonNamed<RoomMapPanel>("Bonus 1").gameObject.activeSelf);
        }
    }
}
