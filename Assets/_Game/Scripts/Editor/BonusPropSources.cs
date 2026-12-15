using System.Collections.Generic;
using Game.Core;
using Game.Levels;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Bonus sets' kinds (bonus sets spec, Birthday Bash props): Meshy models turned into atlas props by
    /// tools/blender/meshy (build.sh meshy-props), already at game size (heights in meshy/props.py; the mug is 0.35), so no
    /// visual scale. Gift boxes and cakes get boxes so things stack on their flat tops; cakes and the piñata split into
    /// pieces (the piñata's candy is the crumb burst); the rest pop whole.
    /// </summary>
    internal static class BonusPropSources
    {
        private const string Atlas = "TinyTreats";
        private const string Bonus = PropPrefabBuilder.Art + "Generated/Bonus/";

        internal static IEnumerable<PropPrefabBuilder.Source> All()
        {
            var food = PropPrefabBuilder.WritePhysicsMaterial("Food", 0.45f, 0.55f, 0.02f);
            var paper = PropPrefabBuilder.WritePhysicsMaterial("Card", 0.6f, 0.7f, 0.02f);
            var cup = PropPrefabBuilder.WritePhysicsMaterial("PaperCup", 0.4f, 0.4f, 0.3f);
            yield return Prop(PropKind.GiftBoxSmall, "GiftBoxSmall", 0.15f, paper, BreakMode.Pop, PropColliderShape.Box);
            yield return Prop(PropKind.GiftBoxTall, "GiftBoxTall", 0.25f, paper, BreakMode.Pop, PropColliderShape.Box);
            yield return Prop(PropKind.CakeBig, "CakeBig", 0.5f, food, BreakMode.Shatter, PropColliderShape.Box);
            yield return Prop(PropKind.CakeSmall, "CakeSmall", 0.3f, food, BreakMode.Shatter, PropColliderShape.Box);
            yield return Prop(PropKind.PartyCup, "PartyCup", 0.08f, cup, BreakMode.Pop, PropColliderShape.ConvexMesh);
            yield return Prop(PropKind.PartyHat, "PartyHat", 0.06f, paper, BreakMode.Pop, PropColliderShape.ConvexMesh);
            yield return Prop(PropKind.Pinata, "Pinata", 0.3f, paper, BreakMode.Shatter, PropColliderShape.ConvexMesh);
        }

        private static PropPrefabBuilder.Source Prop(PropKind kind, string model, float mass, PhysicsMaterial physics,
            BreakMode mode, PropColliderShape collider) => new PropPrefabBuilder.Source
        {
            kind = kind, atlas = Atlas, collider = collider, mass = mass, physics = physics, breakMode = mode,
            variants = new[] { Bonus + model + ".fbx" },
            broken = mode == BreakMode.Shatter ? new[] { Bonus + model + "_broken.fbx" } : null,
        };
    }
}
