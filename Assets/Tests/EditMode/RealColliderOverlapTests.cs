using System.Collections.Generic;
using System.Linq;
using Game.Editor;
using Game.Levels;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// No prop starts inside another, measured with the props' real colliders (mugs, candles and controllers included):
    /// physics shoves such pairs apart as the level loads and can leave them leaning. Covers the rooms cleaned up so far.
    /// </summary>
    public sealed class RealColliderOverlapTests
    {
        private const float MaxDepth = 0.004f; // touching neighbours; deeper than this shows as a shove

        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        public void Room_SpawnsNoPropInsideAnother(int room)
        {
            string path = GameLevelListBuilder.RoomListPath(room);
            var list = AssetDatabase.LoadAssetAtPath<LevelList>(path) ?? throw new AssertionException($"no level list at {path}");
            var catalog = AssetDatabase.LoadAssetAtPath<PropCatalog>(PrototypeAssetBuilder.CatalogPath)
                ?? throw new AssertionException($"no catalog at {PrototypeAssetBuilder.CatalogPath}");

            var found = list.levels.SelectMany(level => Overlaps(level, catalog)).ToList();

            Assert.IsEmpty(found, string.Join("\n", found));
        }

        private static List<string> Overlaps(LevelDef level, PropCatalog catalog)
        {
            var found = new List<string>();
            var props = level.props.Select(placement => Spawn(placement, catalog)).ToArray();
            try
            {
                for (int a = 0; a < props.Length; a++)
                    for (int b = a + 1; b < props.Length; b++)
                    {
                        float depth = Depth(props[a], props[b]);
                        if (depth > MaxDepth)
                            found.Add($"{level.id}: {level.props[a].kind} #{a} in {level.props[b].kind} #{b}, {depth:0.000} m");
                    }
            }
            finally
            {
                foreach (var prop in props) Object.DestroyImmediate(prop);
            }
            return found;
        }

        /// <summary>The prop posed as LevelSpawner.Load poses it.</summary>
        private static GameObject Spawn(PropPlacement placement, PropCatalog catalog)
        {
            var spec = catalog.Get(placement.kind);
            var position = LevelSpawner.DeskTop(placement.desk) + placement.basePosition + Vector3.up * (spec.size.y / 2f);
            return Object.Instantiate(spec.Variant(placement.variant).prefab, position, Quaternion.Euler(0f, placement.yawDegrees, 0f));
        }

        private static float Depth(GameObject a, GameObject b)
        {
            float deepest = 0f;
            foreach (var mine in a.GetComponentsInChildren<Collider>())
                foreach (var other in b.GetComponentsInChildren<Collider>())
                    if (Physics.ComputePenetration(mine, mine.transform.position, mine.transform.rotation,
                            other, other.transform.position, other.transform.rotation, out _, out float depth))
                        deepest = Mathf.Max(deepest, depth);
            return deepest;
        }
    }
}
