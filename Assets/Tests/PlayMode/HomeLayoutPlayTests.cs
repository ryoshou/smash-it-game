using System.Collections;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Game.Tests.AppTestKit;

namespace Game.Tests
{
    /// <summary>The owner's home layout (2026-11-12): gear top right with No Ads under it, Rooms centred under Play;
    /// "Play" under the level's ribbon (2026-12-14).</summary>
    public sealed class HomeLayoutPlayTests
    {
        [SetUp]
        public void SetUp() => ClearSave();

        [TearDown]
        public void TearDown() => ClearSave();

        [UnityTest]
        public IEnumerator Home_GearTopRight_NoAdsUnderIt()
        {
            yield return Launch(savedLevel: 3);
            var settings = Bounds("Settings");
            var noAds = Bounds("Remove Ads");

            Assert.Greater(settings.center.x, Screen.width * 0.8f, "the gear sits on the right");
            Assert.IsEmpty(ButtonNamed<HomeScreen>("Settings").GetComponentsInChildren<Text>(true), "settings is an icon");
            Assert.Less(noAds.yMax, settings.yMin, "No Ads sits under the gear");
            Assert.AreEqual(settings.xMax, noAds.xMax, Screen.width * 0.02f, "their right edges line up");
        }

        [UnityTest]
        public IEnumerator Home_RoomsCentredUnderPlay()
        {
            yield return Launch(savedLevel: 3);
            var play = Bounds("Play");
            var rooms = Bounds("Rooms");

            Assert.AreEqual(play.center.x, rooms.center.x, 5f, "Rooms is centred under Play");
            Assert.Less(rooms.yMax, play.yMin, "Rooms is under Play");
        }

        /// <summary>Home shows the level on its ribbon and no room name (owner, 2026-12-14), in the one pack look in every
        /// room (owner, 2026-12-04); see UiLayoutPlayTests.Home_PlaySaysPlay_RibbonShowsTheLevel.</summary>
        [UnityTest]
        public IEnumerator Home_ShowsTheLevelNotTheRoom_RibbonUntinted()
        {
            yield return Launch(savedLevel: 30); // Kitchen

            Assert.IsTrue(ShowsText<HomeScreen>("Level 31"));
            Assert.IsFalse(ShowsText<HomeScreen>("Kitchen"));
            var home = Object.FindAnyObjectByType<HomeScreen>();
            Assert.AreEqual(Color.white, home.transform.Find("Level Ribbon").GetComponent<Image>().color, "the level ribbon");
            Assert.AreEqual(Color.white, ButtonNamed<HomeScreen>("Play").transform.Find("Face").GetComponent<Image>().color, "Play");
        }

        /// <summary>The owner (2026-12-04): the Rooms button is text only, no door icon.</summary>
        [UnityTest]
        public IEnumerator RoomsButton_HasNoIcon()
        {
            yield return Launch(savedLevel: 3);

            Assert.IsNull(ButtonNamed<HomeScreen>("Rooms").transform.Find("Face/Icon"));
        }

        [UnityTest]
        public IEnumerator Home_NoAdsBought_GearStaysPut()
        {
            yield return Launch(savedLevel: 3);
            var before = Bounds("Settings");

            Object.FindAnyObjectByType<HomeScreen>().SetRemoveAdsVisible(false);
            Canvas.ForceUpdateCanvases();

            Assert.AreEqual(before, Bounds("Settings"));
        }

        /// <summary>A home button's screen rectangle (the overlay canvas maps world corners to pixels).</summary>
        private static Rect Bounds(string button)
        {
            var corners = new Vector3[4];
            ((RectTransform)ButtonNamed<HomeScreen>(button).transform).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
    }
}
