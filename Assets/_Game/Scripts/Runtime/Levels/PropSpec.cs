using System;
using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>How a prop kind spawns and behaves: its looks, collider size and shape, mass, physics material, break.</summary>
    [Serializable]
    public struct PropSpec
    {
        public PropKind kind;
        public PropVariant[] variants;
        public Vector3 size;
        public float mass;
        public PhysicsMaterial material;
        public PropColliderShape collider;
        public BreakMode breakMode;
        /// <summary>Splashes the moment the ball (or a hard hit) touches it, not only on the floor.</summary>
        public bool splashesOnTouch;
        /// <summary>What it is made of (how hard a hit breaks it, how it reacts).</summary>
        public PropMaterial propMaterial;
        /// <summary>Its top is flat enough for another prop to rest on (StackRule).</summary>
        public bool hasFlatTop;

        /// <summary>The variant at index, or the first one when the index is out of range.</summary>
        public PropVariant Variant(int index) => variants[VariantIndex(index)];

        /// <summary>How tall the look at index is (the kind's height when the look has none of its own).</summary>
        public float Height(int index)
        {
            float own = Variant(index).height;
            return own > 0f ? own : size.y;
        }

        public int VariantIndex(int index) => index >= 0 && index < variants.Length ? index : 0;
    }
}
