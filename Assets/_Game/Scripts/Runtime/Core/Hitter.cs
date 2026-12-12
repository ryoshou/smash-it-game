namespace Game.Core
{
    /// <summary>What hit a prop, which decides how much the hit counts toward breaking it (honest-stacks spec §2).</summary>
    public enum Hitter
    {
        /// <summary>Another prop, the desk or the floor: counts in full.</summary>
        Prop,
        /// <summary>The soft yarn ball: counts at ShotTuning.ballHitWeight.</summary>
        Ball,
        /// <summary>A shard from a broken prop: too light to break anything.</summary>
        Debris
    }
}
