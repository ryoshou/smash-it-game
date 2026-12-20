using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// One prefab per Closet hat: the Meshy model (own texture on its own material) at scale 1, its origin the hat's base.
    /// Every hat is one standard size (HAT_WIDTH in tools/blender/meshy/props.py), so CatWardrobe parents it at a cat's
    /// HatSpot with no scale or offset. The catalog item of the same id points at the prefab.
    /// </summary>
    internal static class HatPrefabBuilder
    {
        public const string PrefabsFolder = PrototypeSceneBuilder.PrefabsFolder + "/Hats";
        private const string ModelFolder = "Assets/_Game/Art/Generated/Hats";
        private const string MaterialsFolder = "Assets/_Game/Art/Materials/Hats";
        private const string RebuildHint = "tools/blender/build.sh meshy-hats";

        /// <summary>Creates or refreshes the prefab of hat <paramref name="id"/> and returns it.</summary>
        public static GameObject Build(string id)
        {
            string modelPath = $"{ModelFolder}/{id}.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath)
                ?? throw new FileNotFoundException($"{modelPath} missing (run {RebuildHint})");
            Directory.CreateDirectory(PrefabsFolder);
            Directory.CreateDirectory(MaterialsFolder);
            var material = TexturedMaterials.Load($"{ModelFolder}/{id}.png", $"{MaterialsFolder}/{id}.mat", RebuildHint);
            var root = new GameObject(id);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            visual.name = "Visual";
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/{id}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
