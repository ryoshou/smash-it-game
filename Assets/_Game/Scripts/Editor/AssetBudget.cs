using System.IO;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>The art budget for one model, chosen by its path (spec §12.2).</summary>
    public sealed class AssetBudget
    {
        public const int PropTriangles = 1500;
        public const int KeyboardTriangles = 2500;
        public const int CatTriangles = 12000; // Meshy's cats kept whole, about 10,400 (owner 2026-12-13)
        public const int MeshyPropTriangles = 4000; // the Meshy yarn ball (~2,000) and slingshot (~3,600), spec 2026-12-13
        public const int HatTriangles = 800; // a Closet hat (Meshy, own texture), tools/blender/meshy/props.py HAT_BUDGET
        public const float RoomMaxSize = 8.5f; // an 8 m room plus wall thickness
        public const float SceneryMaxSize = 5f; // park- and hall-scale backdrop pieces, scaled down when placed
        // Rooms 6–8 backdrop pieces built bigger than 3 m in their packs (a tree, a lamp post, a stone pillar, a couch).
        private static readonly string[] Scenery = { "tree", "street_lantern", "pillar", "tree_dead_medium", "couch_pillows", "tree_large" };
        // Generated props made in Meshy: their own painted texture, like the cats.
        private static readonly string[] MeshyProps = { "YarnBall", "Slingshot" };
        public static readonly Vector2Int TinyTreatsGrid = new Vector2Int(8, 4);

        public int maxTriangles = PropTriangles;
        public bool requireAtlasCells;
        public Vector2Int atlasGrid = TinyTreatsGrid;
        public float minSize = 0.02f;
        public float maxSize = 3f;

        public static AssetBudget For(string assetPath)
        {
            string path = assetPath.Replace('\\', '/');
            string name = Path.GetFileNameWithoutExtension(path);
            bool isGenerated = path.Contains("/Art/Generated/");
            // Broken sets cut from pack models keep the pack's own UVs (pack atlases merge cells), so only the
            // budget applies to them; fracture tests check the cut faces' cells.
            bool isPackDerived = name.EndsWith("_broken");
            // The cats keep Meshy's painted texture on a material of their own (spec 2026-12-13-cat-looks-design).
            bool isCat = isGenerated && name.StartsWith("Cat");
            bool isHat = isGenerated && path.Contains("/Generated/Hats/");
            bool isMeshyProp = isGenerated && System.Array.IndexOf(MeshyProps, name) >= 0;
            var budget = new AssetBudget { requireAtlasCells = isGenerated && !isPackDerived && !isCat && !isMeshyProp && !isHat };
            if (isGenerated && name.StartsWith("Keyboard")) budget.maxTriangles = KeyboardTriangles;
            else if (isCat) budget.maxTriangles = CatTriangles;
            else if (isHat) budget.maxTriangles = HatTriangles;
            else if (isMeshyProp) budget.maxTriangles = MeshyPropTriangles;
            if (name.StartsWith("RoomShell")) budget.maxSize = RoomMaxSize;
            else if (path.Contains("/Art/Packs/") && System.Array.IndexOf(Scenery, name) >= 0) budget.maxSize = SceneryMaxSize;
            return budget;
        }
    }
}
