using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// The UI's sprites. Pieces and most icons come from dobo_ui's Vector UI Pack, copied by import-packs.sh into
    /// DoboFolder, which is git-ignored (its licence forbids redistribution; this repo is public). Replay and the
    /// guide's finger stay Kenney and No Ads stays drawn until the owner picks alternatives (flagged 2026-12-04).
    /// A few plain shapes (dims, the guide's ring and spotlight) are still drawn here, white, at most 128 px.
    /// </summary>
    public static class UiSprites
    {
        private const string Folder = "Assets/_Game/Art/Generated/Ui";
        public const string PackFolder = "Assets/_Game/Art/Packs/KenneyIcons";
        public const string DoboFolder = "Assets/_Game/Art/Packs/DoboVectorUi";
        /// <summary>The pack files' tracked .meta files (GUIDs and borders, no pixels); import-packs.sh copies them in.</summary>
        public const string DoboMetaSource = "tools/assets/dobo-meta";
        private const int DoboMaxSize = 1024;
        private const int Size = 128;
        private const int Radius = 40;
        private const float RingRadius = 58f;
        private const float RingHalfWidth = 4f;
        private const float SpotlightSoftness = 24f;  // px over which the hole's edge fades into the dim

        // 9-slice borders in source pixels (left, bottom, right, top), by file-name prefix: the outline, the rounded
        // corners and the baked lip stay in the border. Longest prefix first. Unlisted files (icons) are not sliced.
        private static readonly (string prefix, Vector4 border)[] DoboBorders =
        {
            // The paper's middle is tiled: it starts on a grid line and spans whole cells (4 x 6) so tiles join cleanly;
            // the torn notch (right) and bump (bottom left) sit in the corners, which are never tiled.
            ("notebookModal_", new Vector4(253f, 263f, 191f, 108f)),
            ("notebook_", new Vector4(200f, 0f, 200f, 0f)),  // the rings stay in the ends
            // The ribbon's wings and feet stay in the side slices; only the flat banner stretches.
            ("headerAsim_", new Vector4(150f, 60f, 150f, 40f)),
            // The tab: the top highlight and the bottom lip stay in the border; the flat yellow between stretches.
            ("header_", new Vector4(40f, 35f, 40f, 90f)),
            ("buttonCircle_", Vector4.zero),
            ("button_", new Vector4(40f, 48f, 40f, 40f)),
            ("cardContainer_", new Vector4(40f, 40f, 40f, 100f)),
            ("progressBarBase_", new Vector4(46f, 0f, 46f, 0f)),
            ("progressBar_", new Vector4(29f, 0f, 29f, 0f)),
        };

        public static Sprite Rounded => Ensure("Rounded", () => Shape(RoundedBox(Radius)), Radius);
        public static Sprite Circle => Ensure("Circle", () => Shape(p => Disc(p, Centre, Size / 2f)), 0);

        public static Sprite ButtonFace(PackColour colour) => Dobo($"button_{Suffix(colour)}.png");
        public static Sprite CircleFace(PackColour colour) => Dobo($"buttonCircle_{Suffix(colour)}.png");
        public static Sprite CardCream => Dobo("cardContainer_cream.png");
        /// <summary>The room map's current room.</summary>
        public static Sprite CardCurrent => Dobo("cardContainer_yellow.png");
        public static Sprite BarBase => Dobo("progressBarBase_black.png");
        public static Sprite BarFill => Dobo("progressBar_yellow.png");
        /// <summary>Squared paper in a dark frame (the notebook's page, no spiral strip).</summary>
        public static Sprite NotebookPaper => Dobo("notebookModal_v2.png");
        /// <summary>The paper's grid pitch in source pixels.</summary>
        public const float NotebookCell = 118.6f;
        /// <summary>The yellow spiral strip across a notebook's top, rings standing above it.</summary>
        public static Sprite NotebookStrip => Dobo("notebook_yellow.png");
        /// <summary>Yellow rays fading out: turns behind the win.</summary>
        public static Sprite Sunburst => Dobo("effect_yellow.png");
        /// <summary>A yellow rounded tab: the HUD's Level label and the Shots tile's title.</summary>
        public static Sprite HeaderTab => Dobo("header_yellow.png");
        /// <summary>A yellow ribbon with folded ends: the room's name over the home Play button.</summary>
        public static Sprite Ribbon => Dobo("headerAsim_yellow.png");
        public static Sprite SwitchTrackOn => ButtonFace(PackColour.Green);
        public static Sprite SwitchTrackOff => ButtonFace(PackColour.Cream);
        public static Sprite SwitchKnob => Dobo("buttonCircle_white.png");

        public static Sprite IconGear => Dobo("settings_icon_256px.png");  // settings, and the in-play button (owner: no pause icon)
        /// <summary>Points up in the pack: turned −90° where it means Next.</summary>
        public static Sprite IconNext => Dobo("arrow_white.png");
        public static Sprite IconHome => Dobo("shop_icon_256px.png");  // FLAG: stand-in, the pack has no home icon
        public static Sprite IconLock => Dobo("key_icon_256px.png");  // FLAG: stand-in, the pack has no lock
        public static Sprite IconAd => Dobo("energy_icon_256px.png");  // FLAG: stand-in for "watch a video" on +3 shots
        public static Sprite IconReplay => Pack("return");  // FLAG: no replay icon in the pack
        public static Sprite IconPointer => Pack("pointer");  // FLAG: the first-play guide's finger, no pack match
        /// <summary>A thin ring: the guide's pulse around the pouch.</summary>
        public static Sprite Ring => Ensure("Ring", () => Shape(p => Mathf.Abs(Disc(p, Centre, RingRadius)) - RingHalfWidth), 0);
        /// <summary>Solid but for a soft-edged round hole: the guide's dim, with the slingshot showing through.</summary>
        public static Sprite Spotlight => Ensure("Spotlight", () => Paint((p, _) =>
            (1f, Mathf.Clamp01((Vector2.Distance(p, Centre) - (Size / 2f - SpotlightSoftness)) / SpotlightSoftness))), 0);
        /// <summary>FLAG: drawn, the pack has no star. White, tinted by its user (StarsRow).</summary>
        public static Sprite IconStar => Ensure("IconStar", () => Paint((p, _) => (1f, StarCoverage(p))), 0);
        /// <summary>FLAG: still drawn, no pack has a no-ads sign.</summary>
        public static Sprite IconNoAds => Ensure("IconNoAds", () => Shape(NoAds), 0);

        /// <summary>
        /// A Vector UI Pack file, imported as an unmipped sprite with its 9-slice border the first time it is asked for.
        /// </summary>
        public static Sprite Dobo(string fileName)
        {
            string path = $"{DoboFolder}/{fileName}";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path)
                ?? throw new FileNotFoundException($"{path} is missing: the Vector UI Pack is not in git; run tools/assets/import-packs.sh");
            var border = BorderOf(fileName);
            if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled || importer.spriteBorder != border
                || importer.maxTextureSize != DoboMaxSize)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = DoboMaxSize;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Throws, naming import-packs.sh, when the pack has not been copied in (a build would ship white boxes).</summary>
        public static void RequirePack() => Dobo("button_green.png");

        private static Vector4 BorderOf(string fileName)
        {
            foreach (var (prefix, border) in DoboBorders)
                if (fileName.StartsWith(prefix)) return border;
            return Vector4.zero;
        }

        private static string Suffix(PackColour colour) => colour.ToString().ToLowerInvariant();

        private static readonly Vector2 Centre = new Vector2(Size / 2f, Size / 2f);

        /// <summary>A pack icon, imported as an unmipped sprite the first time it is asked for.</summary>
        private static Sprite Pack(string name)
        {
            string path = $"{PackFolder}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path)
                ?? throw new FileNotFoundException($"{path} is missing: run tools/assets/import-packs.sh");
            if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite Ensure(string name, Func<Texture2D> draw, int border)
        {
            string path = $"{Folder}/{name}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(path, draw().EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.spriteBorder = Vector4.one * border;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>White where the distance is negative, with a one-pixel anti-aliased edge.</summary>
        private static Texture2D Shape(Func<Vector2, float> distance) => Paint((p, _) => (1f, Coverage(distance(p))));

        private static Texture2D Paint(Func<Vector2, float, (float light, float alpha)> pixel)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var (light, alpha) = pixel(new Vector2(x + 0.5f, y + 0.5f), (y + 0.5f) / Size);
                byte grey = (byte)(light * 255f);
                pixels[y * Size + x] = new Color32(grey, grey, grey, (byte)(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static float Coverage(float distance) => Mathf.Clamp01(0.5f - distance);

        private static Func<Vector2, float> RoundedBox(int radius) => p => Box(p, Centre, Vector2.one * (Size / 2f), radius);

        // The one drawn icon, in a 128 box with a clear margin.

        /// <summary>A prohibition sign: a ring with a diagonal bar.</summary>
        private static float NoAds(Vector2 p)
        {
            float ring = Mathf.Max(Disc(p, Centre, 46f), -Disc(p, Centre, 34f));
            var d = p - Centre;
            float bar = Mathf.Abs(d.x + d.y) / Mathf.Sqrt(2f) - 6f;
            return Mathf.Min(ring, Mathf.Max(bar, Disc(p, Centre, 36f)));
        }

        private const int StarPoints = 5;
        private const float StarOuter = 58f;
        private const float StarInner = 26f;
        private const int StarSamples = 4;  // per axis, for the anti-aliased edge

        /// <summary>A five-pointed star standing on two feet, its coverage by supersampling.</summary>
        private static float StarCoverage(Vector2 p)
        {
            int hits = 0;
            for (int sy = 0; sy < StarSamples; sy++)
            for (int sx = 0; sx < StarSamples; sx++)
            {
                var q = p + new Vector2((sx + 0.5f) / StarSamples - 0.5f, (sy + 0.5f) / StarSamples - 0.5f);
                if (InsideStar(q)) hits++;
            }
            return hits / (float)(StarSamples * StarSamples);
        }

        private static bool InsideStar(Vector2 q)
        {
            var d = q - Centre - new Vector2(0f, 3f);  // the star's optical centre sits a little below its box's
            // Fold into one point's wedge, then test against the edge from the tip to the inner corner.
            float sector = Mathf.PI * 2f / StarPoints;
            float angle = Mathf.Atan2(d.x, d.y);  // 0 = straight up
            angle = Mathf.Abs(Mathf.Repeat(angle + sector / 2f, sector) - sector / 2f);
            var local = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * d.magnitude;
            var tip = new Vector2(0f, StarOuter);
            var inner = new Vector2(Mathf.Sin(sector / 2f), Mathf.Cos(sector / 2f)) * StarInner;
            var edge = inner - tip;
            var rel = local - tip;
            return edge.x * rel.y - edge.y * rel.x <= 0f;
        }

        // Signed distances: negative inside.

        private static float Disc(Vector2 p, Vector2 centre, float radius) => Vector2.Distance(p, centre) - radius;

        private static float Box(Vector2 p, Vector2 centre, Vector2 half, float radius)
        {
            var q = new Vector2(Mathf.Abs(p.x - centre.x), Mathf.Abs(p.y - centre.y)) - half + Vector2.one * radius;
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }
    }
}
