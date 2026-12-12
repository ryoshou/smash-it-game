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
        private const float StandUpSeconds = 2.5f; // the StandUp take's length at normal speed, with room to spare
        private const float PullToGuardSeconds = 2.5f; // a pull mid sit-down must not wait for the sit to finish

        private GameBootstrap bootstrap;
        private Animator cat;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            cat = GameObject.Find("Cat").GetComponentInChildren<Animator>();
            Assert.IsNotNull(cat, "scene has no cat");
        }

        [UnityTest]
        public IEnumerator NewRound_CatSits()
        {
            yield return WaitForState("Sit", ReactSeconds);
        }

        [UnityTest]
        public IEnumerator PullWhileSitting_ReachesGuard()
        {
            bootstrap.Events.RaisePullChanged(0.6f);

            yield return WaitForState("Guard", StandUpSeconds + 1f);
        }

        [UnityTest]
        public IEnumerator Fired_FromSitting_CatCheers()
        {
            bootstrap.Events.RaiseFired(Vector3.forward);

            yield return WaitForState("Cheer", StandUpSeconds + 1f);
        }

        [UnityTest]
        public IEnumerator RoundWon_WhileCheering_CatDances()
        {
            bootstrap.Events.RaiseFired(Vector3.forward);
            yield return WaitForState("Cheer", StandUpSeconds + 1f);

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
        public IEnumerator PullReleasedWithoutShot_CatSitsBackDown()
        {
            bootstrap.Events.RaisePullChanged(0.6f);
            yield return WaitForState("Guard", StandUpSeconds + 1f);

            bootstrap.Events.RaisePullChanged(0f);

            yield return WaitForState("Sit", bootstrap.Juice.catSitDelaySeconds + StandUpSeconds + 1f);
        }

        [UnityTest]
        public IEnumerator RetryWhileTheBallFlies_CatSitsAgain()
        {
            bootstrap.Events.RaiseFired(Vector3.forward);
            yield return WaitForState("Cheer", StandUpSeconds + 1f);

            bootstrap.Retry();

            yield return WaitForState("Sit", bootstrap.Juice.catSitDelaySeconds + StandUpSeconds + 1f);
        }

        [UnityTest]
        public IEnumerator PullDuringSitDown_ReachesGuardQuickly()
        {
            bootstrap.Events.RaisePullChanged(0.6f);
            yield return WaitForState("Guard", StandUpSeconds + 1f);
            bootstrap.Events.RaisePullChanged(0f);
            yield return WaitForState("SitDown", bootstrap.Juice.catSitDelaySeconds + 1f);

            bootstrap.Events.RaisePullChanged(0.6f);

            yield return WaitForState("Guard", PullToGuardSeconds);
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

            string shown = bootstrap.NextCat();
            yield return null;

            Assert.AreEqual("Cat_Calico", shown);
            Assert.AreEqual(new[] { "Cat_Calico" }, ActiveCats(roster));
        }

        [UnityTest]
        public IEnumerator NextCat_NewCatReachesGuardOnPull()
        {
            bootstrap.NextCat();
            cat = Object.FindAnyObjectByType<CatRoster>().CurrentAnimator;

            bootstrap.Events.RaisePullChanged(0.6f);

            yield return WaitForState("Guard", StandUpSeconds + 1f);
        }

        [UnityTest]
        public IEnumerator NextCat_WhileCheering_NewCatSits()
        {
            bootstrap.Events.RaiseFired(Vector3.forward);
            yield return WaitForState("Cheer", StandUpSeconds + 1f);

            bootstrap.NextCat();
            cat = Object.FindAnyObjectByType<CatRoster>().CurrentAnimator;

            yield return WaitForState("Sit", ReactSeconds);
            yield return new WaitForSeconds(bootstrap.Juice.catSitDelaySeconds + 0.5f);
            Assert.IsTrue(cat.GetCurrentAnimatorStateInfo(0).IsName("Sit"), "the new cat should stay sitting");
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
