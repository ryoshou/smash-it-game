using System.Collections.Generic;
using Game.Core;
using Game.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Honest-stacks spec §1: a prop may only rest on props with a flat top.</summary>
    public sealed class StackRuleTests
    {
        private const float Tomato = 0.07f, Plate = 0.02f, Book = 0.04f;

        private static PropSpec Spec(PropKind kind)
        {
            switch (kind)
            {
                case PropKind.Tomato: return new PropSpec { kind = kind, size = Vector3.one * Tomato, hasFlatTop = false };
                case PropKind.Plate: return new PropSpec { kind = kind, size = new Vector3(0.2f, Plate, 0.2f), hasFlatTop = true };
                default: return new PropSpec { kind = kind, size = new Vector3(0.15f, Book, 0.2f), hasFlatTop = true };
            }
        }

        private static PropPlacement At(PropKind kind, float x, float y, float z, int desk = 0) =>
            new PropPlacement { kind = kind, basePosition = new Vector3(x, y, z), desk = desk };

        private static IReadOnlyList<StackViolation> Find(params PropPlacement[] props) =>
            StackRule.FindRoundSupports(props, Spec);

        [Test]
        public void TomatoOnTomato_IsAViolation()
        {
            var found = Find(At(PropKind.Tomato, 0f, 0f, 0f), At(PropKind.Tomato, 0f, Tomato, 0f));

            Assert.AreEqual(1, found.Count);
            Assert.AreEqual(1, found[0].topIndex);
            Assert.AreEqual(0, found[0].baseIndex);
        }

        [Test]
        public void TomatoOnPlate_IsFine() =>
            Assert.IsEmpty(Find(At(PropKind.Plate, 0f, 0f, 0f), At(PropKind.Tomato, 0f, Plate, 0f)));

        [Test]
        public void PlateOnTwoBooks_IsFine() =>
            Assert.IsEmpty(Find(At(PropKind.Book, -0.08f, 0f, 0f), At(PropKind.Book, 0.08f, 0f, 0f),
                At(PropKind.Plate, 0f, Book, 0f)));

        [Test]
        public void PropOnRoundOnTheOtherDesk_IsFine() =>
            Assert.IsEmpty(Find(At(PropKind.Tomato, 0f, 0f, 0f, desk: 0), At(PropKind.Tomato, 0f, Tomato, 0f, desk: 1)));

        [Test]
        public void PropBesideARoundProp_IsFine() =>
            Assert.IsEmpty(Find(At(PropKind.Tomato, 0f, 0f, 0f), At(PropKind.Book, (Tomato + 0.15f) / 2f, Tomato, 0f)));

        [Test]
        public void FloatingPropWithNothingUnder_IsFine() =>
            Assert.IsEmpty(Find(At(PropKind.Tomato, 0f, 0f, 0f), At(PropKind.Tomato, 0.5f, Tomato, 0f)));
    }
}
