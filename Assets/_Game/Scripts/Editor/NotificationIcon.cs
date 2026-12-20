using System;
using System.IO;
using Unity.Notifications;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// The Android status-bar icon for reminders: a white silhouette of the cat cut from the app icon's foreground (the
    /// pixels that differ from its flat background), registered in the notifications package's settings under
    /// <see cref="Id"/>. ReleaseSettings runs it before every build; it only writes what is missing.
    /// </summary>
    public static class NotificationIcon
    {
        /// <summary>The drawable name AndroidNotificationService asks for.</summary>
        public const string Id = "icon_reminder";
        public const string Path = AppIconBuilder.IconFolder + "/" + Id + ".png";

        private const string PackageSettingsPath = "ProjectSettings/NotificationsSettings.asset";
        private const int Size = 192;
        // The cat (head, raised paws, upper body) inside the 432 px adaptive foreground: left edge, top edge (from the
        // top of the image) and side of a square crop.
        private const int CropLeft = 80;
        private const int CropTop = 180;
        private const int CropSide = 170;
        // Colour distance from the flat background where the silhouette starts (alpha 0) and is solid (alpha 1).
        private const float EdgeStart = 0.04f;
        private const float EdgeSolid = 0.12f;

        public static void Ensure()
        {
            if (!File.Exists(Path)) Write();
            if (!IsRegistered()) Register();
        }

        /// <summary>Cuts the silhouette out of the foreground render; pure pixel work, testable without the package.</summary>
        public static Color32[] Silhouette(Color32[] source, int width, int left, int top, int side, int size)
        {
            if (source == null || source.Length == 0 || width <= 0) throw new ArgumentException("no source pixels");
            int height = source.Length / width;
            if (left < 0 || top < 0 || left + side > width || top + side > height)
                throw new ArgumentException($"crop {left},{top},{side} is outside the {width}x{height} source");
            Color background = source[0];
            var result = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Texture rows run bottom-up; `top` counts from the top of the image.
                    int sx = left + x * side / size;
                    int sy = height - 1 - (top + (size - 1 - y) * side / size);
                    float alpha = Mathf.InverseLerp(EdgeStart, EdgeSolid, Distance(source[sy * width + sx], background));
                    result[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            return result;
        }

        private static float Distance(Color32 a, Color b) =>
            Mathf.Max(Mathf.Abs(a.r / 255f - b.r), Mathf.Abs(a.g / 255f - b.g), Mathf.Abs(a.b / 255f - b.b));

        private static void Write()
        {
            var foreground = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!foreground.LoadImage(File.ReadAllBytes(AppIconBuilder.AdaptiveForegroundPath)))
                throw new InvalidOperationException($"[NotificationIcon] cannot read {AppIconBuilder.AdaptiveForegroundPath}: run Smash/Render App Icon.");
            var icon = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            icon.SetPixels32(Silhouette(foreground.GetPixels32(), foreground.width, CropLeft, CropTop, CropSide, Size));
            icon.Apply();
            File.WriteAllBytes(Path, icon.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(foreground);
            UnityEngine.Object.DestroyImmediate(icon);
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.isReadable = true; // the package reads the pixels when it builds the drawables
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        /// <summary>The package keeps its drawable list in its settings file; a second Register would add a duplicate.</summary>
        private static bool IsRegistered() =>
            File.Exists(PackageSettingsPath) && File.ReadAllText(PackageSettingsPath).Contains($"\"{Id}\"");

        private static void Register()
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Path)
                ?? throw new InvalidOperationException($"[NotificationIcon] {Path} did not import.");
            NotificationSettings.AndroidSettings.AddDrawableResource(Id, texture, NotificationIconType.Small);
        }
    }
}
