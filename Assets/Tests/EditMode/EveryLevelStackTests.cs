using System.Collections.Generic;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>Honest-stacks spec §1, across the whole game: nothing in any level rests on a round top.</summary>
    public sealed class EveryLevelStackTests
    {
        [Test]
        public void EveryLevel_HasNoPropOnARoundTop()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<PropCatalog>(PrototypeAssetBuilder.CatalogPath)
                ?? throw new AssertionException($"no catalog at {PrototypeAssetBuilder.CatalogPath}");
            var list = AssetDatabase.LoadAssetAtPath<LevelList>(GameLevelListBuilder.ListPath)
                ?? throw new AssertionException($"no game level list at {GameLevelListBuilder.ListPath}");
            var found = new List<string>();

            foreach (var level in list.levels)
                foreach (var violation in StackRule.FindRoundSupports(level.props, catalog.Get))
                    found.Add($"{level.name}: {level.props[violation.topIndex].kind} on {level.props[violation.baseIndex].kind}");

            Assert.IsEmpty(found, string.Join("\n", found));
        }
    }
}
