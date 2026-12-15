using System.Collections;
using System.Linq;
using Game.Levels;
using Game.Meta;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Game.Tests.AppTestKit;

namespace Game.Tests
{
    /// <summary>Playing a bonus set (bonus sets spec, goals 4–6): its own progress, never the main path's.</summary>
    public sealed class BonusSetPlayTests
    {
        private const string SetId = "testset";
        private BonusSet set;
        private float clock;

        [SetUp]
        public void SetUp() => ClearSave();

        [TearDown]
        public void TearDown()
        {
            ClearSave();
            if (set != null) Object.Destroy(set);
        }

        /// <summary>A set of the first `count` main levels, so the test needs no built set.</summary>
        private IEnumerator LaunchWithSet(int savedLevel, int cleared = 0, int count = 3)
        {
            if (cleared > 0) new Profile(new PlayerPrefsSaveStore()).RecordSetWin(SetId, cleared - 1);
            yield return Launch(savedLevel);
            set = ScriptableObject.CreateInstance<BonusSet>();
            set.id = SetId;
            set.afterRoom = 2;
            set.levels = Enumerable.Range(0, count).Select(i => Bootstrap.Levels.At(i)).ToArray();
            set.theme = set.levels[0].room;
            clock = 0f;
            App.SetClockForTest(() => clock);
        }

        private IEnumerator PlaySet()
        {
            App.PlaySet(set);
            yield return null;
        }

        private static void Tap(string button) => ButtonNamed<ResultPanel>(button).onClick.Invoke();

        [UnityTest]
        public IEnumerator PlaySet_LoadsFirstLevelOfSet()
        {
            yield return LaunchWithSet(60);
            yield return PlaySet();

            Assert.AreSame(set, Bootstrap.CurrentSet);
            Assert.AreEqual(0, Bootstrap.LevelIndex);
            Assert.AreEqual(AppScreen.Playing, App.Screen);
            Assert.IsTrue(ShowsText<Hud>("testset 1"));
        }

        [UnityTest]
        public IEnumerator SetWin_NextIsSetsNextLevel_MainIndexUnchanged()
        {
            yield return LaunchWithSet(60);
            yield return PlaySet();
            Ads.Offline = true;
            yield return Win();

            Tap("Primary");
            yield return null;

            Assert.AreSame(set, Bootstrap.CurrentSet);
            Assert.AreEqual(1, Bootstrap.LevelIndex);
            Assert.AreEqual(60, Saved.levelIndex);
            Assert.AreEqual(1, BonusProgress.Cleared(Saved, SetId));
        }

        [UnityTest]
        public IEnumerator SetLevel_RetryStaysInSet()
        {
            yield return LaunchWithSet(60, cleared: 1);
            yield return PlaySet();
            yield return Lose();
            yield return WaitFor(IsShown<ResultPanel>);

            Tap("Secondary");
            yield return null;

            Assert.AreSame(set, Bootstrap.CurrentSet);
            Assert.AreEqual(1, Bootstrap.LevelIndex);
        }

        [UnityTest]
        public IEnumerator LastSetLevelWin_ShowsSetComplete()
        {
            yield return LaunchWithSet(60, cleared: 2);
            yield return PlaySet();
            Assert.AreEqual(2, Bootstrap.LevelIndex);
            yield return Win();

            Assert.IsTrue(ShowsText<ResultPanel>("Set complete!"));
            Assert.IsTrue(ShowsText<ResultPanel>("Back to map"));
            Assert.AreEqual(3, BonusProgress.Cleared(Saved, SetId));
            Tap("Primary");
            yield return null;
            Assert.IsTrue(IsShown<RoomMapPanel>());
        }

        [UnityTest]
        public IEnumerator DoneSet_ReplaysFromFirstLevel()
        {
            yield return LaunchWithSet(60, cleared: 3);
            yield return PlaySet();

            Assert.AreEqual(0, Bootstrap.LevelIndex);
            Ads.Offline = true;
            yield return Win();
            Assert.AreEqual(3, BonusProgress.Cleared(Saved, SetId));
        }

        /// <summary>Level 7 of the set, but the player is on main level 1: no interstitial yet (first is after level 6).</summary>
        [UnityTest]
        public IEnumerator SetWin_PacesAdsByMainLevel()
        {
            yield return LaunchWithSet(0, cleared: 6, count: 8);
            yield return PlaySet();
            Assert.AreEqual(6, Bootstrap.LevelIndex);
            clock = 100f;
            yield return Win();

            Tap("Primary");

            Assert.IsFalse(Ads.IsShowing);
            Assert.AreEqual(7, Bootstrap.LevelIndex);
        }

        [UnityTest]
        public IEnumerator SetLevel_NoRevealNoCoach()
        {
            yield return LaunchWithSet(0);
            yield return PlaySet();

            Assert.IsFalse(Object.FindAnyObjectByType<CoachOverlay>(FindObjectsInactive.Include).IsShown);
            yield return Win();
            Assert.IsFalse(Object.FindAnyObjectByType<ResultPanel>(FindObjectsInactive.Include)
                .GetComponentsInChildren<UnityEngine.UI.Text>().Any(t => t.text.StartsWith("New thing")));
        }

        [UnityTest]
        public IEnumerator HomePlay_AfterSet_PlaysMainLevel()
        {
            yield return LaunchWithSet(1);
            yield return PlaySet();
            yield return Win();

            Tap("Home");
            yield return null;
            ButtonNamed<HomeScreen>("Play").onClick.Invoke();
            yield return null;

            Assert.IsNull(Bootstrap.CurrentSet);
            Assert.AreEqual(1, Bootstrap.LevelIndex);
        }
    }
}
