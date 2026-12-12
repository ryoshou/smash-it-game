using System;

namespace Game.Core
{
    /// <summary>Which cat comes next when the debug switch cycles the cats: the following one, wrapping to the first.</summary>
    public static class CatChoice
    {
        public static int Next(int current, int count)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count), count, "need at least one cat");
            if (current < 0 || current >= count)
                throw new ArgumentOutOfRangeException(nameof(current), current, $"cat index must be in [0, {count})");
            return (current + 1) % count;
        }
    }
}
