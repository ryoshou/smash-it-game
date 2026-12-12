using System;
using System.Collections.Generic;

namespace Game.Levels
{
    /// <summary>A prop (topIndex) resting on a prop without a flat top (baseIndex), indices into the level's props.</summary>
    public readonly struct StackViolation
    {
        public readonly int topIndex;
        public readonly int baseIndex;

        public StackViolation(int topIndex, int baseIndex)
        {
            this.topIndex = topIndex;
            this.baseIndex = baseIndex;
        }
    }

    /// <summary>
    /// Honest stacks (spec §1): a prop may only rest on props with a flat top. A prop rests on another on the same desk
    /// when its base sits at the other's top (within RestTolerance) and their footprints overlap.
    /// </summary>
    public static class StackRule
    {
        public const float RestTolerance = 0.02f;
        private const float OnDeskY = 0.005f;

        public static IReadOnlyList<StackViolation> FindRoundSupports(IReadOnlyList<PropPlacement> props, Func<PropKind, PropSpec> spec)
        {
            var found = new List<StackViolation>();
            for (int top = 0; top < props.Count; top++)
            {
                if (props[top].basePosition.y <= OnDeskY) continue;
                var topSpec = spec(props[top].kind);
                for (int under = 0; under < props.Count; under++)
                {
                    if (under == top) continue;
                    var underSpec = spec(props[under].kind);
                    if (underSpec.hasFlatTop || !RestsOn(props[top], topSpec, props[under], underSpec)) continue;
                    found.Add(new StackViolation(top, under));
                }
            }
            return found;
        }

        private static bool RestsOn(PropPlacement top, PropSpec topSpec, PropPlacement under, PropSpec underSpec)
        {
            if (top.desk != under.desk) return false;
            float underTop = under.basePosition.y + underSpec.size.y;
            if (Math.Abs(top.basePosition.y - underTop) > RestTolerance) return false;
            return Overlaps(top.basePosition.x, topSpec.size.x, under.basePosition.x, underSpec.size.x)
                && Overlaps(top.basePosition.z, topSpec.size.z, under.basePosition.z, underSpec.size.z);
        }

        /// <summary>Strict overlap of two centred spans: spans that only touch at an edge don't count.</summary>
        private static bool Overlaps(float a, float aSize, float b, float bSize) =>
            Math.Abs(a - b) < (aSize + bSize) / 2f - 1e-4f;
    }
}
