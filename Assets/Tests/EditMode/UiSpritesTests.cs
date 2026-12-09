using Game.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// The UI's sprites: pieces and most icons from dobo_ui's Vector UI Pack (git-ignored, copied by import-packs.sh),
    /// a few drawn helpers, and the flagged stand-ins the owner reviews (2026-12-04).
    /// </summary>
    public sealed class UiSpritesTests
    {
        private static Sprite[] Drawn => new[]
        {
            UiSprites.Rounded, UiSprites.Circle, UiSprites.IconNoAds, UiSprites.Ring, UiSprites.Spotlight,
        };

        private static Sprite[] PackPieces => new[]
        {
            UiSprites.ButtonFace(PackColour.Green), UiSprites.CircleFace(PackColour.Yellow),
            UiSprites.CardCream, UiSprites.CardCurrent, UiSprites.BarBase, UiSprites.BarFill,
            UiSprites.SwitchTrackOn, UiSprites.SwitchTrackOff, UiSprites.SwitchKnob,
            UiSprites.IconGear, UiSprites.IconNext, UiSprites.IconHome, UiSprites.IconLock, UiSprites.IconAd,
            UiSprites.NotebookPaper, UiSprites.NotebookStrip, UiSprites.Sunburst, UiSprites.HeaderTab, UiSprites.Ribbon,
        };

        [Test]
        public void DrawnSprites_AreGeneratedAndSmall()
        {
            foreach (var sprite in Drawn)
            {
                Assert.IsNotNull(sprite);
                Assert.LessOrEqual(sprite.texture.width, 128, sprite.name);
                Assert.LessOrEqual(sprite.texture.height, 128, sprite.name);
                Assert.AreEqual(1, sprite.texture.mipmapCount, $"{sprite.name} has mipmaps");
            }
        }

        [Test]
        public void PackPieces_ComeFromTheDoboPack()
        {
            foreach (var sprite in PackPieces)
            {
                StringAssert.StartsWith(UiSprites.DoboFolder + "/", AssetDatabase.GetAssetPath(sprite), sprite.name);
                Assert.AreEqual(1, sprite.texture.mipmapCount, $"{sprite.name} has mipmaps");
            }
        }

        [Test]
        public void SlicedPieces_HaveBorders()
        {
            foreach (var sprite in new[] { UiSprites.ButtonFace(PackColour.Blue), UiSprites.CardCream, UiSprites.BarFill,
                         UiSprites.NotebookPaper, UiSprites.NotebookStrip, UiSprites.HeaderTab, UiSprites.Ribbon })
                Assert.Greater(sprite.border.x, 0f, sprite.name);
        }

        /// <summary>The paper's middle is tiled, not stretched: it must be whole grid cells, or the joins show seams.</summary>
        [Test]
        public void NotebookPaper_TilesAWholeNumberOfCells()
        {
            var paper = UiSprites.NotebookPaper;
            var b = paper.border;
            // The import cap (1024) can shrink the page: the cell shrinks with it.
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(paper));
            importer.GetSourceTextureWidthAndHeight(out int sourceWidth, out _);
            float cell = UiSprites.NotebookCell * paper.rect.width / sourceWidth;
            float cellsWide = (paper.rect.width - b.x - b.z) / cell;
            float cellsHigh = (paper.rect.height - b.y - b.w) / cell;

            Assert.AreEqual(Mathf.Round(cellsWide), cellsWide, 0.05f, "width");
            Assert.AreEqual(Mathf.Round(cellsHigh), cellsHigh, 0.05f, "height");
            Assert.GreaterOrEqual(Mathf.Round(cellsWide), 1f);
        }

        /// <summary>
        /// Final review: the paper's torn notch (right edge) and bump (bottom left) must sit in never-tiled corners, or
        /// they repeat down the edges of tall popups. Inside the tiled spans every row and column is plain paper and
        /// grid line only, so two colours cover at least 97% of it.
        /// </summary>
        [Test]
        public void NotebookPaper_TiledSpansHoldOnlyPaperAndGrid()
        {
            var paper = UiSprites.NotebookPaper;
            var source = new Texture2D(2, 2);
            source.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(paper)));
            float shrink = source.width / paper.rect.width;  // borders are in imported px; the 1024 cap may have shrunk them
            var b = paper.border * shrink;
            int left = Mathf.RoundToInt(b.x), bottom = Mathf.RoundToInt(b.y);
            int right = source.width - Mathf.RoundToInt(b.z), top = source.height - Mathf.RoundToInt(b.w);

            for (int x = 0; x < source.width; x++)
                AssertTwoColours(source, x, bottom, x, top - 1, $"column {x}");
            for (int y = 0; y < source.height; y++)
                AssertTwoColours(source, left, y, right - 1, y, $"row {y}");
            Object.DestroyImmediate(source);
        }

        private static void AssertTwoColours(Texture2D texture, int x0, int y0, int x1, int y1, string where)
        {
            var counts = new System.Collections.Generic.Dictionary<int, int>();
            int total = 0;
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Color32 c = texture.GetPixel(x, y);
                int key = (c.r >> 4) | (c.g >> 4) << 4 | (c.b >> 4) << 8 | (c.a >> 4) << 12;
                counts.TryGetValue(key, out int n);
                counts[key] = n + 1;
                total++;
            }
            var sorted = new System.Collections.Generic.List<int>(counts.Values);
            sorted.Sort((a, c) => c.CompareTo(a));
            int covered = sorted[0] + (sorted.Count > 1 ? sorted[1] : 0);
            Assert.GreaterOrEqual(covered / (float)total, 0.97f, where);
        }

        [Test]
        public void EveryPackColour_HasAButton()
        {
            foreach (PackColour colour in System.Enum.GetValues(typeof(PackColour)))
                Assert.IsNotNull(UiSprites.ButtonFace(colour), colour.ToString());
        }

        /// <summary>No pack has these; the owner reviews each stand-in once the rest is done (2026-12-04).</summary>
        [Test]
        public void FlaggedIcons_KeepTheirStandIns()
        {
            StringAssert.EndsWith("/shop_icon_256px.png", AssetDatabase.GetAssetPath(UiSprites.IconHome));
            StringAssert.EndsWith("/key_icon_256px.png", AssetDatabase.GetAssetPath(UiSprites.IconLock));
            StringAssert.EndsWith("/energy_icon_256px.png", AssetDatabase.GetAssetPath(UiSprites.IconAd));
            StringAssert.EndsWith("KenneyIcons/return.png", AssetDatabase.GetAssetPath(UiSprites.IconReplay));
            StringAssert.EndsWith("KenneyIcons/pointer.png", AssetDatabase.GetAssetPath(UiSprites.IconPointer));
        }

        /// <summary>A fresh clone has no pack files (they are not in git): the error says how to get them.</summary>
        [Test]
        public void PackSprite_Missing_NamesImportScript()
        {
            var error = Assert.Throws<System.IO.FileNotFoundException>(() => UiSprites.Dobo("nope.png"));

            StringAssert.Contains("tools/assets/import-packs.sh", error.Message);
        }

        /// <summary>
        /// The pack's PNGs are not in git, but their .meta files (GUIDs + 9-slice borders, no pixels) are, under
        /// tools/assets/dobo-meta/, and import-packs.sh copies them in: every checkout gets the GUIDs the scene uses.
        /// </summary>
        [Test]
        public void DoboMetas_AreTrackedWithTheSameGuids()
        {
            var pngs = System.IO.Directory.GetFiles(UiSprites.DoboFolder, "*.png");
            Assert.IsNotEmpty(pngs);
            foreach (string png in pngs)
            {
                string tracked = $"{UiSprites.DoboMetaSource}/{System.IO.Path.GetFileName(png)}.meta";
                Assert.IsTrue(System.IO.File.Exists(tracked), $"{tracked} is missing");
                Assert.AreEqual(AssetDatabase.AssetPathToGUID(png.Replace('\\', '/')), GuidIn(tracked), png);
            }
        }

        [Test]
        public void RequirePack_PassesWhenImported() => Assert.DoesNotThrow(UiSprites.RequirePack);

        private static string GuidIn(string metaPath)
        {
            foreach (string line in System.IO.File.ReadAllLines(metaPath))
                if (line.StartsWith("guid: ")) return line.Substring("guid: ".Length).Trim();
            return null;
        }

        [Test]
        public void Spotlight_ClearInTheMiddle_SolidInTheCorners()
        {
            var spot = Readable(UiSprites.Spotlight);

            Assert.AreEqual(0f, spot.GetPixel(spot.width / 2, spot.height / 2).a, 0.01f, "the slingshot shows through");
            Assert.AreEqual(1f, spot.GetPixel(0, 0).a, 0.01f, "the dim reaches the corners, where its side panels join");
        }

        [Test]
        public void NoAds_HasInkAndClearCorners()
        {
            var texture = Readable(UiSprites.IconNoAds);

            Assert.That(System.Array.Exists(texture.GetPixels(), p => p.a > 0.5f), Is.True, "empty");
            Assert.AreEqual(0f, texture.GetPixel(0, 0).a, 0.01f, "corner is not clear");
        }

        /// <summary>The UI pack folders sit under Packs/ but hold UI sprites, not a model atlas.</summary>
        [Test]
        public void AtlasMaterials_SkipTheUiPacks()
        {
            AtlasMaterialBuilder.BuildAll();

            Assert.IsNull(AtlasMaterialBuilder.Load("KenneyIcons"));
            Assert.IsNull(AtlasMaterialBuilder.Load("DoboVectorUi"));
            Assert.IsNotNull(AtlasMaterialBuilder.Load("TinyTreats"));
        }

        /// <summary>A CPU copy of the sprite's texture (imported sprites aren't readable).</summary>
        private static Texture2D Readable(Sprite sprite)
        {
            var source = sprite.texture;
            var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(source, target);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, true);
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            copy.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            return copy;
        }
    }
}
