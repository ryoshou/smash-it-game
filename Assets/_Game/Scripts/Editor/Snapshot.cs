using System;
using System.IO;
using System.Linq;
using Game.Juice;
using Game.Levels;
using Game.Meta;
using Game.UI;
using Game.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Game.Editor
{
    /// <summary>
    /// Headless visual checks (the GUI editor is not needed): renders the Game scene's camera to a PNG with a level's
    /// props placed, optionally staging a break (shards spread, effects mid-burst). Run via tools/unity/snapshot.sh.
    /// </summary>
    public static class Snapshot
    {
        private const int DefaultWidth = 1170;
        private const int DefaultHeight = 2532;
        private static int Width = DefaultWidth;
        private static int Height = DefaultHeight;
        private const float ShardSpread = 0.18f;
        /// <summary>The bonus set `--set` asked for; the levels screen shows its picker instead of a room's.</summary>
        private static BonusSet ScreenSet;
        /// <summary>`--hat-test`: a placeholder hat (a HAT_WIDTH cube) on the shown cat, to check where the HatSpot sits.</summary>
        private static bool HatTest;
        /// <summary>`--hat <id>`: that catalog hat (CosmeticCatalog) on the shown cat, through the wardrobe.</summary>
        private static string HatId;

        /// <summary>Command line: -snapshotOut path.png [-snapshotLevel n] [-snapshotBreak] [-snapshotCatPose Take:seconds]
        /// [-snapshotScreen home|pause|rooms] [-snapshotRoom n] [-snapshotTheme path] (show the level in room n's backdrop, or that RoomTheme's, instead of its own)
        /// [-snapshotSize WxH] (another device's pixels, e.g. 1536x2048 for an iPad) [-snapshotSkin Cat_Calico] (show that cat) [-snapshotEyesShut] (its blink)
        /// [-snapshotSheet a,b,c] (those levels side by side in one image, SheetColumns wide, each SheetCell pixels).</summary>
        public static void FromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            string output = Arg(args, "-snapshotOut") ?? throw new ArgumentException("-snapshotOut is required");
            int level = int.TryParse(Arg(args, "-snapshotLevel"), out int n) ? n : 0;
            bool stageBreak = Array.IndexOf(args, "-snapshotBreak") >= 0;
            bool stageWin = Array.IndexOf(args, "-snapshotWin") >= 0;
            int room = int.TryParse(Arg(args, "-snapshotRoom"), out int r) ? r : 0;
            string theme = Arg(args, "-snapshotTheme") ?? (room > 0 ? GameLevelListBuilder.ThemePath(room) : null);
            (Width, Height) = ParseSize(Arg(args, "-snapshotSize"));
            string sheet = Arg(args, "-snapshotSheet");
            var set = FindSet(Arg(args, "-snapshotSet"));
            ScreenSet = set;
            HatTest = Array.IndexOf(args, "-snapshotHatTest") >= 0;
            HatId = Arg(args, "-snapshotHat");
            if (sheet != null)
            {
                CaptureSheet(output, Array.ConvertAll(sheet.Split(','), int.Parse), set);
                return;
            }
            if (set != null)
            {
                // The level argument is the number inside the set (1-based).
                Capture(output, 0, set.At(level - 1), stageBreak, Arg(args, "-snapshotCatPose"), Arg(args, "-snapshotScreen"));
                return;
            }
            Capture(output, level, null, stageBreak, Arg(args, "-snapshotCatPose"), Arg(args, "-snapshotScreen"), theme, stageWin,
                Arg(args, "-snapshotSkin"), Array.IndexOf(args, "-snapshotEyesShut") >= 0);
        }

        public static void Capture(string output, int levelIndex, bool stageBreak, string catPose = null, string screen = null) =>
            Capture(output, levelIndex, null, stageBreak, catPose, screen);

        /// <summary>Renders an unsaved layout (a level being designed) instead of one from the list.</summary>
        public static void Capture(string output, LevelDef layout) => Capture(output, 0, layout, false, null, null);

        private static void Capture(string output, int levelIndex, LevelDef layout, bool stageBreak, string catPose, string screen,
            string themeOverride = null, bool stageWin = false, string skin = null, bool eyesShut = false)
        {
            // Opening the scene destroys an unsaved level, so carry it across as JSON.
            string layoutJson = layout != null ? JsonUtility.ToJson(layout) : null;
            EditorSceneManager.OpenScene(PrototypeSceneBuilder.ScenePath, OpenSceneMode.Single);
            if (layoutJson != null)
            {
                layout = ScriptableObject.CreateInstance<LevelDef>();
                JsonUtility.FromJsonOverwrite(layoutJson, layout);
            }
            var bootstrap = UnityEngine.Object.FindAnyObjectByType<GameBootstrap>();
            var so = new SerializedObject(bootstrap);
            var levels = (LevelList)so.FindProperty("levels").objectReferenceValue;
            var catalog = (PropCatalog)so.FindProperty("catalog").objectReferenceValue;
            var level = layout != null ? layout : levels.At(levelIndex);
            ApplyRoom(themeOverride != null ? AssetDatabase.LoadAssetAtPath<RoomTheme>(themeOverride) : level.room);
            PlaceProps(level, catalog);
            if (stageBreak) StageBreak(catalog);
            if (stageWin) Burst(VfxBuilder.LoadConfetti().gameObject, WinConfettiAt, WinConfettiSeconds);
            var cat = ShowCat(skin);
            if (HatTest) WearTestHat(cat);
            if (HatId != null) WearCatalogHat(cat, HatId);
            if (catPose != null) PoseCat(cat, catPose);
            if (eyesShut) cat.CurrentAnimator.GetComponent<Game.Juice.CatBlink>().Show(true);
            if (screen != null) ShowScreen(screen, levelIndex, levels);
            DrawBands();
            Render(Camera.main, output);
            Debug.Log($"[Snapshot] wrote {output}");
        }

        /// <summary>What RoomPresenter does at runtime: the level's room (or the scene fallback) and its background.</summary>
        private static void ApplyRoom(RoomTheme room)
        {
            var presenter = UnityEngine.Object.FindAnyObjectByType<Game.View.RoomPresenter>();
            var theme = room != null ? room : (RoomTheme)new SerializedObject(presenter).FindProperty("fallback").objectReferenceValue;
            if (theme == null) return;
            if (theme.backdropPrefab != null) UnityEngine.Object.Instantiate(theme.backdropPrefab);
            Camera.main.backgroundColor = theme.background;
        }

        private static void PlaceProps(LevelDef level, PropCatalog catalog)
        {
            var spawner = UnityEngine.Object.FindAnyObjectByType<LevelSpawner>();
            var backDesk = (GameObject)new SerializedObject(spawner).FindProperty("backDesk").objectReferenceValue;
            if (backDesk != null) backDesk.SetActive(level.hasBackDesk);
            foreach (var placement in level.props)
            {
                var spec = catalog.Get(placement.kind);
                var position = LevelSpawner.DeskTop(placement.desk) + placement.basePosition + Vector3.up * (spec.size.y / 2f);
                UnityEngine.Object.Instantiate(spec.Variant(placement.variant).prefab, position, Quaternion.Euler(0f, placement.yawDegrees, 0f));
            }
        }

        /// <summary>
        /// A mug mid-shatter on the floor beside the desk, with the shard sparkle and a dust puff, and a donut splashing
        /// beside it (chunks, droplets and its splat on the floor).
        /// </summary>
        /// <summary>The bands are line renderers SlingshotView places every frame; edit mode runs no frames, so place them once.</summary>
        private static void DrawBands()
        {
            var view = UnityEngine.Object.FindAnyObjectByType<Game.View.SlingshotView>();
            typeof(Game.View.SlingshotView)
                .GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(view, null);
        }

        /// <summary>Where the scene's Confetti Anchor sits, and the moment the win snapshot freezes the cannons.</summary>
        private static readonly Vector3 WinConfettiAt = new Vector3(0f, LevelSpawner.DeskTopY + 0.2f, 0f);
        private const float WinConfettiSeconds = 0.9f;

        /// <summary>
        /// The honest-stacks reactions mid-burst: mug shards (china), a tomato splat with its stain (soft food), a pumpkin
        /// split into chunks (firm food), and a toy's chips from a hard hit.
        /// </summary>
        private static void StageBreak(PropCatalog catalog)
        {
            var at = new Vector3(0.5f, 0.2f, -1.5f);
            Spread(catalog.Get(PropKind.Mug).Variant(0).brokenPrefab, at);
            Burst(Vfx("ShardSparkle"), at, 0.12f);
            var splashAt = new Vector3(0.3f, 0.015f, -0.95f);
            Burst(Vfx("TomatoSplat"), splashAt, 0.15f);
            var pumpkinAt = new Vector3(-0.6f, 0.25f, -1.2f);
            Spread(catalog.Get(PropKind.Pumpkin).Variant(0).brokenPrefab, pumpkinAt);
            Burst(Vfx("PumpkinCrumbs"), pumpkinAt, 0.15f);
            Burst(Vfx("ToyChips"), at + new Vector3(-1.1f, 0.6f, 0.5f), 0.1f);
        }

        private static GameObject Vfx(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{VfxBuilder.VfxFolder}/{name}.prefab")
            ?? throw new InvalidOperationException($"no effect {name} in {VfxBuilder.VfxFolder}");

        private static void Spread(GameObject brokenPrefab, Vector3 at)
        {
            var broken = UnityEngine.Object.Instantiate(brokenPrefab, at, Quaternion.identity);
            broken.SetActive(true);
            foreach (var body in broken.GetComponentsInChildren<Rigidbody>())
            {
                var outward = body.transform.position - at;
                body.transform.position += outward.normalized * ShardSpread;
            }
        }

        /// <summary>Shows that cat (default: the scene's own, orange) and returns the roster.</summary>
        private static CatRoster ShowCat(string skinName)
        {
            var roster = UnityEngine.Object.FindAnyObjectByType<CatRoster>();
            if (skinName == null) return roster;
            for (int i = 0; i < roster.Count; i++)
            {
                if (roster.NameOf(i) != skinName) continue;
                roster.Show(i);
                return roster;
            }
            throw new ArgumentException($"unknown cat '{skinName}'; known: {string.Join(", ", CatAnimatorBuilder.Skins)}");
        }

        private const string HatWidthKey = "HAT_WIDTH";
        private const string PropsScript = "tools/blender/meshy/props.py";
        private const float TestHatHeightShare = 0.5f;

        /// <summary>
        /// Puts a cube as wide as the standard hat (HAT_WIDTH in props.py) on the shown cat's HatSpot, through the wardrobe,
        /// its base on the spot (a hat model's origin is its base).
        /// </summary>
        private static void WearTestHat(CatRoster roster)
        {
            var match = System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText(PropsScript),
                @"^" + HatWidthKey + @"\s*=\s*([0-9.]+)", System.Text.RegularExpressions.RegexOptions.Multiline);
            float width = match.Success ? float.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)
                : throw new InvalidOperationException($"{HatWidthKey} not found in {PropsScript}");
            var hat = new GameObject("Test Hat");
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(cube.GetComponent<Collider>());
            cube.transform.SetParent(hat.transform, false);
            cube.transform.localScale = new Vector3(width, width * TestHatHeightShare, width);
            cube.transform.localPosition = Vector3.up * (width * TestHatHeightShare / 2f);
            roster.GetComponent<Game.Juice.CatWardrobe>().Apply(roster.CurrentName, hat);
            UnityEngine.Object.DestroyImmediate(hat);
        }

        private static void WearCatalogHat(CatRoster roster, string id)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CosmeticCatalog>(MetaAssetBuilder.CosmeticCatalogPath);
            var item = catalog != null ? catalog.Find(id) : null;
            if (item == null || item.kind != CosmeticKind.Hat || item.hatPrefab == null)
                throw new ArgumentException($"--hat {id}: no hat with a prefab in the catalog (run Smash/Build Cosmetic Catalog)");
            roster.GetComponent<Game.Juice.CatWardrobe>().Apply(roster.CurrentName, item.hatPrefab);
        }

        /// <summary>"Take:seconds" — samples one of the cat's takes onto the shown cat (edit mode cannot run the Animator).</summary>
        private static void PoseCat(CatRoster roster, string pose)
        {
            string[] parts = pose.Split(':');
            float seconds = parts.Length > 1 && float.TryParse(parts[1], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float s) ? s : 0f;
            CatAnimatorBuilder.Clip(roster.CurrentName, parts[0]).SampleAnimation(roster.CurrentAnimator.gameObject, seconds);
        }

        /// <summary>Shows a UI screen as AppController would, and moves the canvases onto the camera so the render has them.</summary>
        private static void ShowScreen(string screen, int levelIndex, LevelList levels)
        {
            var strings = MetaAssetBuilder.LoadStrings();
            UnityEngine.Object.FindAnyObjectByType<Game.UI.SplashScreen>(FindObjectsInactive.Include).Hide();
            UnityEngine.Object.FindAnyObjectByType<DebugTuningPanel>().gameObject.SetActive(false); // hidden at runtime
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud>(FindObjectsInactive.Include);
            hud.Bind(strings, () => { });
            hud.SetLevel(levelIndex + 1, Difficulty.Normal);
            hud.SetShots(6);
            switch (screen)
            {
                case "home":
                    hud.gameObject.SetActive(false);
                    var home = UnityEngine.Object.FindAnyObjectByType<HomeScreen>(FindObjectsInactive.Include);
                    home.Bind(strings);
                    home.Show(levelIndex + 1, true,
                        () => { }, () => { }, () => { }, () => { }, DemoStars, () => { });
                    break;
                case "pause":
                case "pause-gdpr": // as a player in the EEA/UK sees it: with the Privacy choices link
                case "pause-denied": // the Reminders switch turned on while the phone blocks notifications
                    var pause = UnityEngine.Object.FindAnyObjectByType<PausePanel>(FindObjectsInactive.Include);
                    pause.Bind(strings, _ => { }, _ => { }, _ => { }, () => { }, () => { }, () => { }, () => { }, () => { },
                        () => { }, _ => { });
                    pause.Show(true, new SaveData { music = false }, screen == "pause-gdpr");
                    if (screen == "pause-denied") pause.ShowMessage(strings.remindersDenied);
                    break;
                case "rooms":
                    hud.gameObject.SetActive(false);
                    var map = UnityEngine.Object.FindAnyObjectByType<RoomMapPanel>(FindObjectsInactive.Include);
                    var bonusSets = UnityEngine.Object.FindAnyObjectByType<GameBootstrap>()?.BonusSets;
                    map.Show(BonusMap.Entries(levels, bonusSets, DemoSave(levels, levelIndex)), strings, _ => { },
                        _ => { }, () => { });
                    break;
                case "levels":
                    // The level picker: the room holding the level, or (with --set) a finished bonus set.
                    hud.gameObject.SetActive(false);
                    var picker = UnityEngine.Object.FindAnyObjectByType<LevelPickerPanel>(FindObjectsInactive.Include);
                    var pickerSave = DemoSave(levels, levelIndex);
                    if (ScreenSet != null)
                    {
                        BonusProgress.RecordWin(pickerSave, ScreenSet.id, ScreenSet.Count - 1);
                        picker.Show(strings.SetName(ScreenSet.id), LevelPicker.SetCells(ScreenSet, pickerSave), strings, _ => { }, () => { });
                        break;
                    }
                    var room = RoomProgress.Rooms(levels, levelIndex).Find(r => levelIndex >= r.FirstIndex && levelIndex <= r.LastIndex);
                    picker.Show(string.Format(strings.levelsTitleFormat, strings.RoomName(room.Number)),
                        LevelPicker.RoomCells(levels, room, pickerSave), strings, _ => { }, () => { });
                    break;
                case "closet":
                case "closet-hats":
                case "closet-confirm":
                    // The Closet over home's desk, as a player with 100 stars and a worn Party hat sees it.
                    hud.gameObject.SetActive(false);
                    var closet = UnityEngine.Object.FindAnyObjectByType<ClosetPanel>(FindObjectsInactive.Include);
                    var catalog = AssetDatabase.LoadAssetAtPath<CosmeticCatalog>(MetaAssetBuilder.CosmeticCatalogPath);
                    var closetSave = new SaveData { stars = DemoStars, owned = new[] { "PartyHat" }, wornHat = "PartyHat" };
                    closet.Show(catalog, closetSave, strings, _ => { }, _ => { }, _ => { }, () => { }, () => { });
                    if (screen == "closet-hats") closet.GetComponentsInChildren<Button>(true).First(b => b.name == "Hats Tab").onClick.Invoke();
                    if (screen == "closet-confirm") closet.GetComponentsInChildren<Button>(true).First(b => b.name == "Item 2 Action").onClick.Invoke();
                    break;
                case "lose":
                    var result = UnityEngine.Object.FindAnyObjectByType<ResultPanel>(FindObjectsInactive.Include);
                    result.Bind(strings, 0f);
                    result.ShowLose(true, () => { }, () => { }, () => { });
                    break;
                case "win":
                case "win-plain": // the same win with no double offer (a replay, or no rewarded ad ready)
                    // The room-cleared variant, with the reveal bar part way.
                    var win = UnityEngine.Object.FindAnyObjectByType<ResultPanel>(FindObjectsInactive.Include);
                    win.Bind(strings, 0f);
                    win.ShowWin("Home Office cleared!", "Enter the Kitchen", new Reveal(true, PropKind.Mug, 0.6f),
                        new WinResult(2, 2, 14), strings.PropName(PropKind.Mug), () => { }, () => { }, () => { });
                    if (screen == "win") win.ShowDoubleOffer(2, () => { });
                    break;
                case "set-win":
                    // The last level of a bonus set: "Set complete!" with a way back to the room map.
                    var setWin = UnityEngine.Object.FindAnyObjectByType<ResultPanel>(FindObjectsInactive.Include);
                    setWin.Bind(strings, 0f);
                    setWin.ShowWin(strings.setCompleteTitle, strings.backToMap, Reveal.None, new WinResult(3, 1, 40), "", () => { }, () => { },
                        () => { });
                    break;
                case "coach":
                case "coach-flight":
                    // The first-play guide, frozen at full pull or with the ghost ball mid-flight.
                    var coach = UnityEngine.Object.FindAnyObjectByType<CoachOverlay>(FindObjectsInactive.Include);
                    coach.Show(strings.coachTitle, strings.coachHint);
                    break;
                default: throw new ArgumentException($"unknown screen '{screen}' (home|pause|pause-denied|rooms|levels|closet|closet-hats|closet-confirm|lose|win|win-plain|set-win|coach|coach-flight)");
            }
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>())
            {
                if (!canvas.isRootCanvas) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = Camera.main;
                canvas.planeDistance = 0.5f;
            }
            Canvas.ForceUpdateCanvases();
            if (screen.StartsWith("coach"))
            {
                Camera.main.aspect = (float)Width / Height;
                float t = screen == "coach" ? (CoachTimeline.DragEnd + CoachTimeline.Release) / 2f
                    : CoachTimeline.Release + CoachTimeline.FlightSeconds * 0.7f;
                UnityEngine.Object.FindAnyObjectByType<CoachOverlay>().Pose(t);
                UnityEngine.Object.FindAnyObjectByType<CoachOverlay>().GetComponent<CanvasGroup>().alpha = 1f;
            }
        }

        /// <summary>A player at `levelIndex` who earned 1–3 stars (in a 3, 2, 3, 1 rhythm) on every level before it.</summary>
        private const int DemoStars = 100;

        private static SaveData DemoSave(LevelList levels, int levelIndex)
        {
            var save = new SaveData { levelIndex = levelIndex };
            int[] pattern = { 3, 2, 3, 1 };
            for (int i = 0; i < levelIndex && i < levels.Count; i++)
                StarLedger.RecordWin(save, levels.levels[i].id, pattern[i % pattern.Length]);
            return save;
        }

        private static void Burst(GameObject prefab, Vector3 at, float seconds)
        {
            var system = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity).GetComponent<ParticleSystem>();
            system.Simulate(seconds, true, true);
        }

        private static void Render(Camera camera, string output)
        {
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.aspect = (float)Width / Height;
            // A one-off edit-mode render with the SRP Batcher on draws every lit object with the first material's
            // properties; turn it off for the snapshot only (not saved).
            var pipeline = GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (pipeline != null) pipeline.useSRPBatcher = false;
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
            else
            {
                camera.targetTexture = target;
                camera.Render();
            }
            RenderTexture.active = target;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            image.Apply();
            camera.targetTexture = null;
            RenderTexture.active = null;
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllBytes(output, image.EncodeToPNG());
        }

        private static (int, int) ParseSize(string size)
        {
            if (size == null) return (DefaultWidth, DefaultHeight);
            string[] parts = size.Split('x');
            if (parts.Length == 2 && int.TryParse(parts[0], out int w) && int.TryParse(parts[1], out int h) && w > 0 && h > 0)
                return (w, h);
            throw new ArgumentException($"-snapshotSize must be WxH, got '{size}'");
        }

        private const int SheetColumns = 4;
        private const int SheetCellWidth = 390;
        private const int SheetCellHeight = 844;

        /// <summary>Several levels in one image, left to right then down, to check a room's layouts at a glance.</summary>
        /// <summary>A bonus set by id (bonus sets spec), or null when none is asked for.</summary>
        private static BonusSet FindSet(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var list = AssetDatabase.LoadAssetAtPath<BonusSetList>(BonusSetListBuilder.ListPath);
            var set = list != null ? Array.Find(list.sets, s => s != null && s.id == id) : null;
            return set != null ? set : throw new ArgumentException($"no bonus set '{id}' in {BonusSetListBuilder.ListPath}");
        }

        private static void CaptureSheet(string output, int[] levels, BonusSet set = null)
        {
            (Width, Height) = (SheetCellWidth, SheetCellHeight);
            int rows = (levels.Length + SheetColumns - 1) / SheetColumns;
            int sheetWidth = SheetColumns * Width;
            // Plain pixels, not a texture: opening each level's scene unloads textures made in memory.
            var pixels = new Color32[sheetWidth * rows * Height];
            string cell = Path.Combine(Path.GetDirectoryName(output), "sheet_cell.png");
            for (int i = 0; i < levels.Length; i++)
            {
                if (set != null) Capture(cell, set.At(levels[i] - 1));
                else Capture(cell, levels[i], false);
                var image = new Texture2D(2, 2);
                image.LoadImage(File.ReadAllBytes(cell));
                var cellPixels = image.GetPixels32();
                int left = i % SheetColumns * Width, bottom = (rows - 1 - i / SheetColumns) * Height;
                for (int y = 0; y < Height; y++)
                    Array.Copy(cellPixels, y * Width, pixels, (bottom + y) * sheetWidth + left, Width);
            }
            File.Delete(cell);
            var sheet = new Texture2D(sheetWidth, rows * Height, TextureFormat.RGB24, false);
            sheet.SetPixels32(pixels);
            File.WriteAllBytes(output, sheet.EncodeToPNG());
            Debug.Log($"[Snapshot] wrote sheet {output}");
        }

        private static string Arg(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
