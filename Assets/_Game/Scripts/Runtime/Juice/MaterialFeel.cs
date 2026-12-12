using System;
using Game.Core;
using UnityEngine;

namespace Game.Juice
{
    /// <summary>How a material reacts to a hard hit that doesn't break it: chips, a dent's dust, scraps (honest-stacks spec §3).</summary>
    [Serializable]
    public struct MaterialFeel
    {
        public PropMaterial material;
        public ParticleSystem hitVfx;
        [Tooltip("Hits slower than this (m/s) make no reaction.")]
        public float minSpeed;
    }
}
