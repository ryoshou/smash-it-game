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
        private static readonly int SitDownState = Animator.StringToHash("SitDown");
        private static readonly int StandUpState = Animator.StringToHash("StandUp");
        private const float InterruptBlendSeconds = 0.15f;

        private GameEvents events;
        private Animator animator;
        private CatIdleClock posture;
        private JuiceConfig config;

        public void Bind(GameEvents gameEvents, Animator catAnimator, JuiceConfig juice)
        {
            Unbind();
            events = gameEvents;
            config = juice;
            UseAnimator(catAnimator);
            events.PullChanged += OnPullChanged;
            events.Fired += OnFired;
            events.ShotResolved += OnShotResolved;
            events.RoundEnded += OnRoundEnded;
        }

        /// <summary>Another cat is shown (debug switch): it starts sitting, whatever the previous cat was doing.</summary>
        public void UseAnimator(Animator catAnimator)
        {
            animator = catAnimator;
            posture = new CatIdleClock(config.catSitDelaySeconds, config.catDozeSeconds);
            ResetRound();
        }

        /// <summary>A level (re)loaded: any shot or pull in play is gone, so the cat stops cheering and may sit again.</summary>
        public void ResetRound()
        {
            if (posture == null) return;
            posture.SetBusy(false);
            animator.SetBool(Aiming, false);
            animator.SetBool(Cheering, false);
            animator.ResetTrigger(Celebrate);
            animator.ResetTrigger(Dance);
            animator.ResetTrigger(Annoyed);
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
            InterruptSitDown();
            posture.Stand();
            animator.SetBool(Sitting, false);
            animator.SetBool(Dozing, false);
        }

        /// <summary>SitDown is StandUp reversed: a pull mid sit-down gets up from the same pose instead of finishing the sit.</summary>
        private void InterruptSitDown()
        {
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash != SitDownState || animator.IsInTransition(0)) return;
            float progress = Mathf.Clamp01(state.normalizedTime);
            animator.CrossFade(StandUpState, InterruptBlendSeconds, 0, 1f - progress);
        }

        /// <summary>A long chain (honest-stacks spec §4): the cat celebrates on the spot.</summary>
        public void Cheer()
        {
            if (animator == null) return;
            Stand();
            animator.SetTrigger(Celebrate);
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
