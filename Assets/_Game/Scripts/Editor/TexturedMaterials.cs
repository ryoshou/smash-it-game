using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>Materials for the Meshy models that keep their own painted texture instead of a shared atlas:
    /// the cats, the yarn ball and the slingshot. URP Lit, <c>Generated/&lt;name&gt;.png</c> as the base map.</summary>
    internal static class TexturedMaterials
    {
        private const float Smoothness = 0.3f; // Meshy's soft toy finish: a little sheen, no plastic shine

        public static string TexturePathOf(string name) => $"Assets/_Game/Art/Generated/{name}.png";
        private static string MaterialPathOf(string name) => $"Assets/_Game/Art/Materials/{name}.mat";

        /// <summary>Creates or refreshes the material for <paramref name="name"/>; <paramref name="rebuildHint"/> says
        /// which build writes the texture when it is missing.</summary>
        public static Material Load(string name, string rebuildHint) =>
            Load(TexturePathOf(name), MaterialPathOf(name), rebuildHint);

        /// <summary>Same, for a texture and material at paths of their own (the hats live in Generated/Hats/).</summary>
        public static Material Load(string texturePath, string path, string rebuildHint)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath)
                ?? throw new FileNotFoundException($"{texturePath} missing (run {rebuildHint})");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", Smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
