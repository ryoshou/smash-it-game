using System.Collections.Generic;
using Game.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Two props can't start inside each other: physics would shove them apart the moment the level loads.</summary>
    public sealed class SpawnOverlapRuleTests
    {
        private const float BoxSize = 0.2f;
        private const float LongSide = 0.6f;

        private static PropSpec Spec(PropKind kind)
        {
            switch (kind)
            {
                case PropKind.Baguette: return new PropSpec { kind = kind, size = new Vector3(BoxSize, BoxSize, LongSide) };
                case PropKind.Bowl:
                    return new PropSpec { kind = kind, size = Vector3.one * BoxSize, collider = PropColliderShape.ConvexMesh };
                default: return new PropSpec { kind = kind, size = Vector3.one * BoxSize };
            }
        }

        private static PropPlacement At(PropKind kind, float x, float y, float z, float yaw = 0f, int desk = 0) =>
            new PropPlacement { kind = kind, basePosition = new Vector3(x, y, z), yawDegrees = yaw, desk = desk };

        private static IReadOnlyList<SpawnOverlap> Find(params PropPlacement[] props) => SpawnOverlapRule.Find(props, Spec);

        [Test]
        public void BoxesInsideEachOther_AreFoundWithTheirDepth()
        {
            var found = Find(At(PropKind.Tomato, 0f, 0f, 0f), At(PropKind.Tomato, 0.17f, 0f, 0.05f));

            Assert.AreEqual(1, found.Count);
            Assert.AreEqual(0, found[0].firstIndex);
            Assert.AreEqual(1, found[0].secondIndex);
            Assert.AreEqual(0.03f, found[0].depth, 1e-4f);
        }

        [Test]
        public void BoxesTouchingSideBySide_AreFine() =>
            Assert.IsEmpty(Find(At(PropKind.Tomato, 0f, 0f, 0f), At(PropKind.Tomato, BoxSize, 0f, 0f)));

        [Test]
        public void BoxOnTopOfAnother_IsFine() =>
            Assert.IsEmpty(Find(At(PropKind.Tomato, 0f, 0f, 0f), At(PropKind.Tomato, 0f, BoxSize, 0f)));

        [Test]
        public void SamePlaceOnTheOtherDesk_IsFine() =>
            Assert.IsEmpty(Find(At(PropKind.Tomato, 0f, 0f, 0f), At(PropKind.Tomato, 0f, 0f, 0f, desk: LevelDef.BackDesk)));

        [Test]
        public void TurnedBox_ReachesWhereItPoints() =>
            Assert.AreEqual(1, Find(At(PropKind.Baguette, 0f, 0f, 0f, yaw: 90f), At(PropKind.Tomato, 0.35f, 0f, 0f)).Count);

        [Test]
        public void TurnedBox_ClearsWhereItNoLongerIs() =>
            Assert.IsEmpty(Find(At(PropKind.Baguette, 0f, 0f, 0f, yaw: 90f), At(PropKind.Tomato, 0f, 0f, 0.35f)));

        [Test]
        public void DiagonalNeighbour_OutsideTheTurnedBox_IsFine() =>
            Assert.IsEmpty(Find(At(PropKind.Baguette, 0f, 0f, 0f, yaw: 45f), At(PropKind.Tomato, -0.2f, 0f, 0.2f)));

        [Test]
        public void TurnedBox_ReachesTheDiagonalItPointsAt() =>
            Assert.AreEqual(1, Find(At(PropKind.Baguette, 0f, 0f, 0f, yaw: 45f), At(PropKind.Tomato, 0.2f, 0f, 0.2f)).Count);

        /// <summary>A hull is smaller than its size box, so the box can't say whether two of them touch.</summary>
        [Test]
        public void ConvexProp_IsNotJudged() =>
            Assert.IsEmpty(Find(At(PropKind.Bowl, 0f, 0f, 0f), At(PropKind.Tomato, 0.05f, 0f, 0f)));
    }
}
