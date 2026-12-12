using Game.Core;
using UnityEngine;

namespace Game.Juice
{
    /// <summary>
    /// Drives the standing cat's Animator from gameplay events (owner 2026-12-12): it rests sitting on the floor, gets
    /// up into a boxing guard while the player pulls, cheers with both paws while the ball flies, then cheers, dances
    /// or stomps at the result. <see cref="CatIdleClock"/> sits it back down and later lets it doze.
    /// </summary>
    public sealed class CatReactions : MonoBehaviour
    {
        private static readonly int Sitting = Animator.StringToHash("Sitting");
        private static readonly int Dozing = Animator.StringToHash("Dozing");
        private static readonly int Aiming = Animator.StringToHash("Aiming");
        private static readonly int Cheering = Animator.StringToHash("Cheering");
        private static readonly int Celebrate = Animator.StringToHash("Celebrate");
        private static readonly int Dance = Animator.StringToHash("Dance");
        private static readonly int Annoyed = Animator.StringToHash("Annoyed");

        private GameEvents events;
        private Animator animator;
        private CatIdleClock posture;

        public void Bind(GameEvents gameEvents, Animator catAnimator, JuiceConfig juice)
        {
            Unbind();
            events = gameEvents;
            animator = catAnimator;
            posture = new CatIdleClock(juice.catSitDelaySeconds, juice.catDozeSeconds);
            events.PullChanged += OnPullChanged;
            events.Fired += OnFired;
            events.ShotResolved += OnShotResolved;
            events.RoundEnded += OnRoundEnded;
        }

        private void Update()
        {
            if (posture == null) return;
            var action = posture.Tick(Time.deltaTime);
            if (action == CatIdleAction.SitDown) animator.SetBool(Sitting, true);
            else if (action == CatIdleAction.Doze) animator.SetBool(Dozing, true);
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (events == null) return;
            events.PullChanged -= OnPullChanged;
            events.Fired -= OnFired;
            events.ShotResolved -= OnShotResolved;
            events.RoundEnded -= OnRoundEnded;
            events = null;
        }

        private void OnPullChanged(float power01)
        {
            bool isPulling = power01 > 0f;
            if (isPulling) Stand();
            posture.SetBusy(isPulling);
            animator.SetBool(Aiming, isPulling);
        }

        private void OnFired(Vector3 velocity)
        {
            Stand();
            posture.SetBusy(true);
            animator.SetBool(Aiming, false);
            animator.SetBool(Cheering, true);
        }

        private void OnShotResolved(int cleared) => EndShot(CatReactionRule.For(cleared, RoundState.Playing));

        private void OnRoundEnded(RoundState state) => EndShot(CatReactionRule.For(0, state));

        private void Stand()
        {
            posture.Stand();
            animator.SetBool(Sitting, false);
            animator.SetBool(Dozing, false);
        }

        private void EndShot(CatReaction reaction)
        {
            posture.SetBusy(false);
            animator.SetBool(Cheering, false);
            if (reaction == CatReaction.Celebrate) animator.SetTrigger(Celebrate);
            else if (reaction == CatReaction.Dance) animator.SetTrigger(Dance);
            else if (reaction == CatReaction.Annoyed) animator.SetTrigger(Annoyed);
        }
    }
}
