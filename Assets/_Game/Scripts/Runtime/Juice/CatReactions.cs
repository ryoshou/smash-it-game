using Game.Core;
using UnityEngine;

namespace Game.Juice
{
    /// <summary>
    /// Drives the cat's Animator from gameplay events: lean back while pulling, release, cheer (a bouncy two-paw wave)
    /// while the ball flies, smug or annoyed at the result. Left alone it licks a paw or shadow-boxes, then dozes off
    /// (<see cref="CatIdleClock"/>); any pull or shot wakes it.
    /// </summary>
    public sealed class CatReactions : MonoBehaviour
    {
        private static readonly int Aiming = Animator.StringToHash("Aiming");
        private static readonly int Pull = Animator.StringToHash("Pull");
        private static readonly int Release = Animator.StringToHash("Release");
        private static readonly int Celebrate = Animator.StringToHash("Celebrate");
        private static readonly int Annoyed = Animator.StringToHash("Annoyed");
        private static readonly int Cheering = Animator.StringToHash("Cheering");
        private static readonly int Dozing = Animator.StringToHash("Dozing");
        private static readonly int Lick = Animator.StringToHash("Lick");
        private static readonly int Box = Animator.StringToHash("Box");

        private GameEvents events;
        private Animator animator;
        private CatIdleClock idle;

        public void Bind(GameEvents gameEvents, Animator catAnimator, JuiceConfig juice)
        {
            Unbind();
            events = gameEvents;
            animator = catAnimator;
            idle = new CatIdleClock(juice.catFidgetSeconds, juice.catDozeSeconds);
            events.PullChanged += OnPullChanged;
            events.Fired += OnFired;
            events.ShotResolved += OnShotResolved;
            events.RoundEnded += OnRoundEnded;
        }

        private void Update()
        {
            if (idle == null) return;
            var action = idle.Tick(Time.deltaTime);
            if (action == CatIdleAction.Lick) animator.SetTrigger(Lick);
            else if (action == CatIdleAction.Box) animator.SetTrigger(Box);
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
            WakeUp();
            animator.SetBool(Aiming, power01 > 0f);
            animator.SetFloat(Pull, power01);
        }

        private void OnFired(Vector3 velocity)
        {
            SetShotInPlay(true);
            animator.SetBool(Aiming, false);
            animator.SetTrigger(Release);
        }

        private void OnShotResolved(int cleared)
        {
            SetShotInPlay(false);
            React(CatReactionRule.For(cleared, RoundState.Playing));
        }

        private void OnRoundEnded(RoundState state)
        {
            SetShotInPlay(false);
            React(CatReactionRule.For(0, state));
        }

        private void SetShotInPlay(bool inPlay)
        {
            idle.SetBusy(inPlay);
            animator.SetBool(Dozing, false);
            animator.SetBool(Cheering, inPlay);
        }

        private void WakeUp()
        {
            idle.Wake();
            animator.SetBool(Dozing, false);
            animator.ResetTrigger(Lick);
            animator.ResetTrigger(Box);
        }

        /// <summary>A long chain (honest-stacks spec §4): the cat celebrates on the spot.</summary>
        public void Cheer()
        {
            if (animator == null) return;
            WakeUp();
            animator.SetTrigger(Celebrate);
        }

        private void React(CatReaction reaction)
        {
            if (reaction == CatReaction.Celebrate) animator.SetTrigger(Celebrate);
            else if (reaction == CatReaction.Annoyed) animator.SetTrigger(Annoyed);
        }
    }
}
