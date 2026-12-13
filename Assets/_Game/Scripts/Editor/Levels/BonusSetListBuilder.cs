using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>Joins the bonus sets (bonus sets spec) into the list the game reads; each set is built by its own builder.</summary>
    public static class BonusSetListBuilder
    {
        public const string ListPath = "Assets/_Game/Levels/Bonus/BonusSetList.asset";

        [MenuItem("Smash/Build Bonus Sets")]
        public static BonusSetList Build()
        {
            var sets = new[] { BirthdayBashLevelBuilder.BuildAll() }; // each set makes its folder under Bonus/ first
            var list = LevelAssetWriter.LoadOrCreate<BonusSetList>(ListPath);
            list.sets = sets;
            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();
            return list;
        }
    }
}
