using System.Collections;
using System.Linq;
using Game.Core;
using Game.Juice;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class CatPlayTests
    {
        private const float ReactSeconds = 0.5f;
        private const float BlendSeconds = 1f; // any blend between standing takes, with room to spare

        private GameBootstrap bootstrap;
        private Animator cat;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            AppTestKit.ClearSave(); // the debug cat switch writes the worn cat into the save
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            cat = GameObject.Find("Cat").GetComponentInChildren<Animator>();
            Assert.IsNotNull(cat, "scene has no cat");
        }

        [TearDown]
        public void TearDown() => AppTestKit.ClearSave();

        [UnityTest]
        public IEnumerator NewRound_CatStandsIdle()
        {
            yield return WaitForState("Idle", ReactSeconds);
        }

        [UnityTest]
        public IEnumerator PullAtRest_ReachesGuard()
        {
            bootstrap.Events.RaisePullChanged(0.6f);

            yield return WaitForState("Guard", BlendSeconds);
        }

        [UnityTest]
        public IEnumerator Fired_AtRest_CatCheers()
        {
            bootstrap.Events.RaiseFired(Vector3.forward);

            yield return WaitForState("Cheer", BlendSeconds);
        }

        [UnityTest]
        public IEnumerator RoundWon_WhileCheering_CatDances()
        {
            bootstrap.Events.RaiseFired(Vector3.forward);
            yield return WaitForState("Cheer", BlendSeconds);

            bootstrap.Events.RaiseRoundEnded(RoundState.Won);

            yield return WaitForState("Dance", ReactSeconds);
        }

        [UnityTest]
        public IEnumerator MissedShot_CatEntersAnnoyed()
        {
            // Straight up and as far sideways as the cone allows: nothing on the desk is in the way.
            bootstrap.FireForTest(new Vector2(0.24f, -0.05f));

            yield return WaitForState("Annoyed", bootstrap.Tuning.ballLifetimeSeconds + 1f);
        }

        [UnityTest]
        public IEnumerator PullReleasedWithoutShot_CatBackToIdle()
        {
            bootstrap.Events.RaisePullChanged(0.6f);
            yield return WaitForState("Guard", BlendSeconds);

            bootstrap.Events.RaisePullChanged(0f);

            yield return WaitForState("Idle", BlendSeconds);
        }

        [UnityTest]
        public IEnumerator LeftAlone_CatDozes_PullWakesItIntoGuard()
        {
            yield return WaitForState("Doze", bootstrap.Juice.catSitDelaySeconds + bootstrap.Juice.catDozeSeconds + BlendSeconds);

            bootstrap.Events.RaisePullChanged(0.6f);

            yield return WaitForState("Guard", BlendSeconds + 1f);
        }

        [UnityTest]
        public IEnumerator RetryWhileTheBallFlies_CatBackToIdle()
        {
            bootstrap.Events.RaiseFired(Vector3.forward);
            yield return WaitForState("Cheer", BlendSeconds);

            bootstrap.Retry();

            yield return WaitForState("Idle", BlendSeconds);
        }

        [UnityTest]
        public IEnumerator Scene_HoldsEveryCat_ShowsOrange()
        {
            var roster = Object.FindAnyObjectByType<CatRoster>();
            yield return null;

            Assert.IsNotNull(roster, "scene has no cat roster");
            Assert.AreEqual(3, roster.Count);
            Assert.AreEqual("Cat", roster.CurrentName);
            Assert.AreEqual(new[] { "Cat" }, ActiveCats(roster));
        }

        [UnityTest]
        public IEnumerator NextCat_ShowsOnlyTheNextCat()
        {
            var roster = Object.FindAnyObjectByType<CatRoster>();

            string shown = Object.FindAnyObjectByType<AppController>().DebugNextCat();
            yield return null;

            Assert.AreEqual("Cat_Calico", shown);
            Assert.AreEqual(new[] { "Cat_Calico" }, ActiveCats(roster));
        }

        [UnityTest]
        public IEnumerator NextCat_NewCatReachesGuardOnPull()
        {
            Object.FindAnyObjectByType<AppController>().DebugNextCat();
            cat = Object.FindAnyObjectByType<CatRoster>().CurrentAnimator;

            bootstrap.Events.RaisePullChanged(0.6f);

            yield return WaitForState("Guard", BlendSeconds);
        }

        [UnityTest]
        public IEnumerator NextCat_WhileCheering_NewCatRests()
        {
            bootstrap.Events.RaiseFired(Vector3.forward);
            yield return WaitForState("Cheer", BlendSeconds);

            Object.FindAnyObjectByType<AppController>().DebugNextCat();
            cat = Object.FindAnyObjectByType<CatRoster>().CurrentAnimator;

            yield return WaitForState("Idle", ReactSeconds);
            yield return new WaitForSeconds(bootstrap.Juice.catSitDelaySeconds + 0.5f);
            Assert.IsTrue(cat.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "the new cat should stay at rest");
        }

        private static string[] ActiveCats(CatRoster roster) =>
            roster.GetComponentsInChildren<Animator>(true).Where(a => a.gameObject.activeInHierarchy)
                .Select(a => a.transform.parent.name).ToArray();

        private IEnumerator WaitForState(string state, float seconds)
        {
            float deadline = Time.time + seconds;
            while (Time.time < deadline && !cat.GetCurrentAnimatorStateInfo(0).IsName(state)) yield return null;
            Assert.IsTrue(cat.GetCurrentAnimatorStateInfo(0).IsName(state), $"the cat should be in {state}");
        }
    }
}
