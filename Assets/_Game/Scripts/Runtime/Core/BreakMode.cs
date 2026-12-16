namespace Game.Core
{
    /// <summary>What a prop does when it hits the floor. Assets store this as a number: append, never reorder.</summary>
    public enum BreakMode
    {
        /// <summary>Stays whole (fixed or decorative props).</summary>
        None,

        /// <summary>A puff, then the prop itself shrinks away (keycaps, books).</summary>
        Pop,

        /// <summary>Swaps to its pre-fractured pieces, which fade away (mugs, pots).</summary>
        Shatter,

        /// <summary>Bursts with a push when knocked over (the fizzy soda, FizzFuse); the floor alone never breaks it.</summary>
        Burst,

        /// <summary>Explodes at once into juice and chunks in its own colour; stains only a surface right under it (food).</summary>
        Splash,
    }
}
