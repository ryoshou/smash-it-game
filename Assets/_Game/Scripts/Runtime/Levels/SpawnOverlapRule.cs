using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>Two props of a level that start inside each other (indices into its props), and how deep.</summary>
    public readonly struct SpawnOverlap
    {
        public readonly int firstIndex;
        public readonly int secondIndex;
        public readonly float depth;

        public SpawnOverlap(int firstIndex, int secondIndex, float depth)
        {
            this.firstIndex = firstIndex;
            this.secondIndex = secondIndex;
            this.depth = depth;
        }
    }

    /// <summary>
    /// No two props start inside each other: physics would shove them apart the moment the level loads. Judges props with a
    /// box collider only, where the spec's size is the collider; a convex hull is smaller than its size box.
    /// </summary>
    public static class SpawnOverlapRule
    {
        /// <summary>Shallower than this is rounding in the layouts, not a prop inside another.</summary>
        public const float Tolerance = 0.01f;

        public static IReadOnlyList<SpawnOverlap> Find(IReadOnlyList<PropPlacement> props, Func<PropKind, PropSpec> spec)
        {
            var found = new List<SpawnOverlap>();
            for (int first = 0; first < props.Count; first++)
            {
                var firstSpec = spec(props[first].kind);
                if (firstSpec.collider != PropColliderShape.Box) continue;
                for (int second = first + 1; second < props.Count; second++)
                {
                    var secondSpec = spec(props[second].kind);
                    if (secondSpec.collider != PropColliderShape.Box || props[first].desk != props[second].desk) continue;
                    float depth = Depth(props[first], firstSpec.size, props[second], secondSpec.size);
                    if (depth > Tolerance) found.Add(new SpawnOverlap(first, second, depth));
                }
            }
            return found;
        }

        /// <summary>The shortest way out of each other (separating axes of two upright boxes); 0 or less when apart.</summary>
        private static float Depth(PropPlacement a, Vector3 aSize, PropPlacement b, Vector3 bSize)
        {
            float vertical = Mathf.Min(a.basePosition.y + aSize.y, b.basePosition.y + bSize.y)
                - Mathf.Max(a.basePosition.y, b.basePosition.y);
            var offset = new Vector2(b.basePosition.x - a.basePosition.x, b.basePosition.z - a.basePosition.z);
            var aRight = Right(a.yawDegrees);
            var bRight = Right(b.yawDegrees);
            float depth = vertical;
            foreach (var axis in new[] { aRight, Forward(aRight), bRight, Forward(bRight) })
                depth = Mathf.Min(depth, Reach(aRight, aSize, axis) + Reach(bRight, bSize, axis) - Mathf.Abs(Vector2.Dot(offset, axis)));
            return depth;
        }

        /// <summary>How far a box of this size, turned to right, reaches from its centre along axis.</summary>
        private static float Reach(Vector2 right, Vector3 size, Vector2 axis) =>
            (Mathf.Abs(Vector2.Dot(right, axis)) * size.x + Mathf.Abs(Vector2.Dot(Forward(right), axis)) * size.z) / 2f;

        /// <summary>A yawed prop's own +x on the desk, as (x, z).</summary>
        private static Vector2 Right(float yawDegrees)
        {
            float yaw = yawDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw));
        }

        /// <summary>A yawed prop's own +z, a quarter turn from its right.</summary>
        private static Vector2 Forward(Vector2 right) => new Vector2(-right.y, right.x);
    }
}
