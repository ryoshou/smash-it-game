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

            Assert.AreEqual(AppScreen.Playing, App.Screen);
            Assert.IsFalse(IsShown<RoomMapPanel>());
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

        /// <summary>Room identity: the current room's card is rimmed in its accent; every stripe takes its room's accent.</summary>
        [UnityTest]
        public IEnumerator CurrentRoom_RimAndStripeTakeTheAccent()
        {
            yield return Launch(SavedInKitchen);
            Tap<HomeScreen>("Rooms");
            yield return null;

            var kitchen = Bootstrap.Levels.At(SavedInKitchen).room.accent;
            var office = Bootstrap.Levels.At(0).room.accent;
            Assert.AreEqual(kitchen, Rim("Room 2"), "the current room's rim");
            Assert.AreEqual(kitchen, Stripe("Room 2"));
            Assert.AreEqual(office, Stripe("Room 1"));
            Assert.AreNotEqual(office, Rim("Room 1"), "a done room keeps the cream rim");
        }

        /// <summary>UI/UX polish: each room's progress bar fills in that room's accent.</summary>
        [UnityTest]
        public IEnumerator ProgressBars_FillInTheRoomAccent()
        {
            yield return Launch(SavedInKitchen);
            Tap<HomeScreen>("Rooms");
            yield return null;

            Assert.AreEqual(Bootstrap.Levels.At(0).room.accent, Fill("Room 1"));
            Assert.AreEqual(Bootstrap.Levels.At(SavedInKitchen).room.accent, Fill("Room 2"));
        }

        private static UnityEngine.Color Fill(string card) =>
            ButtonNamed<RoomMapPanel>(card).transform.Find("Bar/Fill").GetComponent<UnityEngine.UI.Image>().color;

        /// <summary>Rooms 6–8 spec §7: eight room cards, in a panel that fits an iPad's ~1662-tall canvas with room
        /// for its status bar.</summary>
        [UnityTest]
        public IEnumerator Map_HasEightCards_AndFitsAnIPad()
        {
            yield return Launch(SavedInKitchen);
            var map = UnityEngine.Object.FindAnyObjectByType<RoomMapPanel>(UnityEngine.FindObjectsInactive.Include);

            for (int room = 1; room <= 8; room++)
                Assert.IsNotNull(map.transform.Find($"Panel/Room {room}"), $"Room {room}");
            var panel = (UnityEngine.RectTransform)map.transform.Find("Panel");
            Assert.LessOrEqual(panel.sizeDelta.y, IPadCanvasHeight - IPadStatusBar);
        }

        // 1536x2048 under the 1080x1920 scaler matching 0.5: 2048 / sqrt(1536 / 1080 * 2048 / 1920) ≈ 1662.
        private const float IPadCanvasHeight = 1662f;
        private const float IPadStatusBar = 60f;

        private static UnityEngine.Color Rim(string card) =>
            ButtonNamed<RoomMapPanel>(card).transform.Find("Rim").GetComponent<UnityEngine.UI.Image>().color;

        private static UnityEngine.Color Stripe(string card) =>
            ButtonNamed<RoomMapPanel>(card).transform.Find("Stripe").GetComponent<UnityEngine.UI.Image>().color;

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
            Tap<Hud>("Pause");
            yield return null;

            Tap<PausePanel>("Home");
            yield return null;

            Assert.AreEqual(AppScreen.Home, App.Screen);
            Assert.AreEqual(SavedInKitchen, Bootstrap.LevelIndex);
            Assert.IsTrue(ShowsText<HomeScreen>("Level 31"));
            Assert.AreEqual(1f, UnityEngine.Time.timeScale);
        }

        [UnityTest]
        public IEnumerator SettingsFromHome_HasNoHomeButton()
        {
            yield return Launch(SavedInKitchen);

            Tap<HomeScreen>("Settings");
            yield return null;

            Assert.IsFalse(ButtonNamed<PausePanel>("Home").gameObject.activeSelf);
        }
    }
}
