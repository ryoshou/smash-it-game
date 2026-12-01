using Game.Meta;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// The first-play guide: only a brand-new player on level 1 sees it, until their first shot; its looping finger and
    /// ghost-ball demo press, pull back, hold, let go, then fly the ball.
    /// </summary>
    public sealed class FirstPlayCoachTests
    {
        [Test]
        public void IsDue_NewPlayerOnLevel1() => Assert.IsTrue(FirstPlayCoach.IsDue(new SaveData(), 0));

        [Test]
        public void IsDue_NotOnceCoached() => Assert.IsFalse(FirstPlayCoach.IsDue(new SaveData { coachDone = true }, 0));

        [Test]
        public void IsDue_NotForAReturningPlayerReplayingLevel1() =>
            Assert.IsFalse(FirstPlayCoach.IsDue(new SaveData { levelIndex = 12 }, 0));

        [Test]
        public void IsDue_NotOnOtherLevels() => Assert.IsFalse(FirstPlayCoach.IsDue(new SaveData(), 3));

        [Test]
        public void Start_NothingShownYet()
        {
            var pose = CoachTimeline.At(0f);

            Assert.AreEqual(0f, pose.Pull01, 0.001f);
            Assert.AreEqual(0f, pose.FingerAlpha, 0.001f);
            Assert.AreEqual(0f, pose.BallAlpha, 0.001f);
        }

        [Test]
        public void Drag_PullGrowsSmoothly()
        {
            float early = CoachTimeline.At(CoachTimeline.DragStart + 0.2f).Pull01;
            float late = CoachTimeline.At(CoachTimeline.DragEnd - 0.2f).Pull01;

            Assert.Greater(early, 0f);
            Assert.Greater(late, early);
            Assert.Less(late, 1f);
            Assert.AreEqual(1f, CoachTimeline.At(CoachTimeline.DragStart).FingerAlpha, 0.001f, "fully landed before it pulls");
        }

        [Test]
        public void Hold_FullPull_BallHeldUnderTheFinger()
        {
            var pose = CoachTimeline.At((CoachTimeline.DragEnd + CoachTimeline.Release) / 2f);

            Assert.AreEqual(1f, pose.Pull01, 0.001f);
            Assert.AreEqual(1f, pose.FingerAlpha, 0.001f);
            Assert.AreEqual(1f, pose.BallAlpha, 0.001f, "the ghost ball is pulled back with the finger");
            Assert.AreEqual(0f, pose.Flight01, 0.001f);
        }

        [Test]
        public void AfterRelease_BallFlies_FingerLifts()
        {
            var pose = CoachTimeline.At(CoachTimeline.Release + CoachTimeline.FlightSeconds / 2f);

            Assert.AreEqual(0.5f, pose.Flight01, 0.001f);
            Assert.AreEqual(1f, pose.BallAlpha, 0.001f);
            Assert.Less(pose.FingerAlpha, 1f);
            Assert.Greater(pose.FingerScale, 1f);
        }

        [Test]
        public void Rest_EverythingGone()
        {
            var pose = CoachTimeline.At(CoachTimeline.Period - 0.05f);

            Assert.AreEqual(0f, pose.FingerAlpha, 0.001f);
            Assert.AreEqual(0f, pose.BallAlpha, 0.001f);
        }

        [Test]
        public void Loops() =>
            Assert.AreEqual(CoachTimeline.At(1.3f).Pull01, CoachTimeline.At(CoachTimeline.Period * 3f + 1.3f).Pull01, 0.001f);

        [Test]
        public void Arc_RunsEndToEnd_BowingUp()
        {
            var from = new Vector2(0f, 0f);
            var to = new Vector2(100f, 400f);

            Assert.AreEqual(from, CoachTimeline.Arc(from, to, 120f, 0f));
            Assert.AreEqual(to, CoachTimeline.Arc(from, to, 120f, 1f));
            Assert.AreEqual(260f, CoachTimeline.Arc(from, to, 120f, 0.5f).y, 0.001f, "the midpoint rises height/2 above the chord");
        }
    }
}
