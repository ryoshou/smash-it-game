# smash-it-game — portrait mobile physics game (cat + slingshot knocks things off a desk), Unity 6000.6 (3D URP)

## Goal right now
Google Play soft launch of **Kitty Knockout** v1.0.0 per `docs/superpowers/specs/2026-12-04-play-soft-launch-design.md`
(plan: `docs/superpowers/plans/2026-12-07-play-soft-launch.md`): Android first, a few English-speaking non-EU countries,
no purchase (`AppConfig.purchasesEnabled` off), Firebase crash reports + play events, the Meshy standing cat ships (rigged and animated by Meshy, `tools/blender/cat/PROMPT.md`; orange by default, calico and happy-coat variants switchable from the debug panel until the owner picks; each cat keeps Meshy's own texture on its own material, the one model off the shared atlas, and plays its own Meshy moves; it blinks by showing an eyes-shut copy of that texture, `tools/blender/cat/blink.py` + `CatBlink`). iOS store
release later (no Apple developer account yet); iOS builds must keep working. 300 levels in 12 rooms: Home Office 1–25,
Kitchen 26–50, Café 51–75, Library 76–100, Gaming Den 101–125, Garden 126–150, Game Night 151–175, Haunted Hall
176–200, Diner 201–225, Bakery 226–250, Toy Room 251–275, Farmers' Market 276–300; after 300 play wraps to 1. Bonus sets (`docs/superpowers/specs/2026-12-13-bonus-sets-design.md`): optional ~10-level side trips on the room map, opened by main-path progress, saved apart (save v2); Birthday Bash (after the Kitchen) ships in v1.0.0 with Meshy-made props. Stars, the Closet and reminders ship in v1.0.0 too (`docs/superpowers/specs/2026-12-18-stars-closet-reminders-design.md`): a win earns 1–3 stars (shots left, `StarRule` + generated `StarTable`), stars buy cats and hats in the Closet, the level picker replays any open level, a rewarded ad doubles a win's stars, and local reminders (Android) call the player back. Approved feel is frozen: don't change existing ShotTuning defaults, keycap
colliders/masses, camera, pouch, ball physics, Room 1 layouts or the back desk's position. A prop resting with its centre
over no desk top (between the desks, or beside or behind one, leaning on a wall) for `wedgeStuckSeconds` is let through
the desks to fall, and the round waits for it (`WedgeRule`, owner 2026-11-10 and 2026-12-29: nothing may stay stuck). Player settings are code (`ReleaseSettings`), applied by every build.

## Layout
- `Assets/_Game/Scripts/Runtime/` → `Game.Runtime.asmdef`
  - `Core/` pure rules: ShotTuning, SlingshotMath, SlingshotGesture, TrajectoryMath, ImpactMath, SettleMath,
    ClearRule, BallLife, ShotBudget, RoundJudge, GameEvents, FizzRule, StackRule (nothing rests on a prop without a flat
    top), BreakRule + Hitter (props break on impact per material: ShotTuning break speeds, the ball's hits at
    `ballHitWeight`, shards never), ChainCounter (breaks close together make a chain: rising pitch, ×N, slow-mo at ×4)
  - `Meta/` pure app rules: SaveData/SaveCodec/Profile (save), AppFlow (screens), AdPacing, AppConfig, UiStrings (all
    player-visible text; the UI font has no ★ or →: stars are drawn icons beside the number, `StarLabels`/`StarMark`, and `UiStrings_UsesOnlyGlyphsTheShippedFontsHave` guards it), AnalyticsEvents + AnalyticsGate (Firebase play events, sent only after consent allows ads), StarLedger (best per level + balance), DoubleStars, LevelPicker, CosmeticCatalog + Closet (cats and hats bought with stars, worn state), ReminderPlan (which local reminders, when, quiet hours) · `Notifications/` INotificationService (Android package; Null for editor and iOS) · `Runtime/ReminderScheduler.cs` beside AppController (when to plan, drop, ask; ends the permission wait on resume or after 60 s) · `Monetization/` IAdService/IPurchaseService + simulated implementations (editor); AdMobAdService (device: UMP consent → init → AdMob Preloading API for one interstitial + one rewarded unit, ready checked only on level end / lose, never per frame; development builds use Google test units, release builds the live ids in AppConfig); FirebaseAnalyticsService (device) / LogAnalyticsService (editor) behind IAnalytics; dev builds send nothing to Firebase unless the tuning panel's Firebase switch is on
  - `Levels/` LevelDef, LevelList, PropCatalog, PrototypeLevels, RoomTheme (backdrop, music, `accent` colour; the UI no longer reads it), RoomProgress (room map, which room a level is in), BonusSet/BonusSetList/BonusMap (bonus sets on the room map), StarThresholds + StarTable (per-level star thresholds, generated, fingerprint-guarded) · `World/` DeskObject, FizzFuse, YarnBall, BallPool, LevelSpawner
  - `Controls/` SlingshotInput · `View/` SlingshotView · `UI/` Hud, ResultPanel, HomeScreen, RoomMapPanel, PausePanel, ScreenFade (cream flash-in on level loads), CoachOverlay (first-play guide: finger + ghost ball over the slingshot, shown while `FirstPlayCoach.IsDue`, posed by CoachTimeline), DebugTuningPanel
  - `Juice/` feedback (listens to GameEvents, never referenced by gameplay; `CatWardrobe` shows the worn cat and puts the hat on its `HatSpot`) · `Audio/` sfxr synth (ported from ant-game)
  - `GameBootstrap.cs` owns and ticks the round · `AppController.cs` owns the app around it (flow, save, panels, ads)
- `Assets/_Game/Scripts/Editor/` → `Game.Editor.asmdef`: PrototypeSceneBuilder, BuildScripts, ReleaseSettings (player settings + icons), AppIconBuilder (`Smash/Render App Icon`: icon + Play feature graphic from the game), prop sources (PropPrefabBuilder, KitchenPropSources, RoomPropSources for rooms 6–8, MorePropSources for rooms 9–12); UI look in UiStyle (buttons,
  badges, every popup as the pack's spiral notebook, row cards, bars; fixed CandyLook colours, no per-room tint; the in-play HUD floats over the room — Shots tile under its tab, Level label, bare gear; the result's main button sits mid-screen; home shows Play under a ribbon with the level (no room name); the win has a turning sunburst — `Spin`) over UiSprites (dobo_ui Vector UI
  Pack in `Art/Packs/DoboVectorUi/` — git-ignored, its licence forbids redistribution and the repo is public, so run
  `tools/assets/import-packs.sh` after cloning (it also copies the pack's tracked `.meta` files from `tools/assets/dobo-meta/`,
  keeping the scene's sprite GUIDs; builds refuse to run without the pack); replay + guide finger still Kenney, no-ads still drawn: flagged stand-ins); `Rooms/` (RoomKit + one
  builder per room); `Levels/` (LayoutKit, MoreLayoutKit, Room<N>Layouts, Room<N>LevelBuilder, GameLevelListBuilder)
- `Assets/_Game/Config/` ScriptableObject assets · `Assets/_Game/Levels/` level data · `Assets/_Game/Scenes/Game.unity`
- `Assets/_Game/Art/` Packs/ (copied by `tools/assets/import-packs.sh` from `pack-manifest.txt`), Generated/ (Blender output), Materials/
  — every file needs a row in `docs/asset-licenses.md`; `ArtPostprocessor` + `ArtCheck` enforce budgets on import
- `Assets/Tests/EditMode|PlayMode/` test asmdefs · `tools/unity/*.sh` CLI helpers (compile, tests, build)
- Not in git: `download-assets/` (CC0 packs, source for M2), the original game's APK and videos (untrusted, never run).

## Architecture
- Game rules are plain C# in `Core/` and `Levels/`, driven by EditMode tests. MonoBehaviours only own Rigidbodies,
  route input, render and play feedback.
- Every gameplay number lives in `Config/ShotTuning.asset` (feel in `JuiceConfig.asset`). `GameBootstrap` clones it at
  runtime so the debug panel never edits the asset. Never hardcode gameplay numbers.
- Scene, prefabs and prototype levels are generated by editor scripts (`Smash/…` menus). Rebuild, don't hand-edit.
- World: 1 unit = 1 m. Desk top at y = 1.0, desk centered at the origin, +z points away from the player.

## Code conventions
- Namespace `Game.<Folder>`. Never a `Game.Physics` namespace (shadows `UnityEngine.Physics`). One MonoBehaviour per file.
- `[SerializeField] private` over public fields (ScriptableObject tuning fields may be public).
- No `GameObject.Find` / `FindObjectOfType` at runtime; no allocations in `Update`/`FixedUpdate`.
- New scripts go in the correct asmdef folder — never in `Assets/` root.

## Tool routing (MUST follow)
| Task | Route |
|---|---|
| Write/edit C# | Edit files directly, then `tools/unity/compile.sh` and `unity command console --level error` before saying done |
| Scenes, GameObjects, prefabs, assets | Editor scripts or `unity command eval_file --file <scratch.cs>` (body-only). NEVER hand-edit `.unity` / `.prefab` / `.asset` / `.meta` YAML |
| Packages | `unity command package_add` / `package_remove`, then wait for domain reload |
| Tests | `tools/unity/edit-tests.sh [Fixture]`, `tools/unity/playmode.sh` (editor open); `tools/unity/batch-tests.sh editmode|playmode [--coverage]` (editor closed) |
| Pack models | add a line to `tools/assets/pack-manifest.txt`, run `tools/assets/import-packs.sh`, add the license row |
| Generated models | edit `tools/blender/…` scripts, run `tools/blender/build.sh [name]` (never hand-edit fbx); the cats: `build.sh cat-rig` builds every cat in `build_rigged.CATS` from the Meshy files; the yarn ball and slingshot: `build.sh meshy` (`tools/blender/meshy/`, own textures like the cats); bonus-set props: generate in Meshy (prompts, task ids and credits in `tools/blender/meshy/BONUS.md`), save the GLB under `download-assets/ai/bonus/`, add a row to `meshy/props.py`, run `build.sh meshy-props` |
| Build | `tools/unity/build.sh android` (development APK for the emulator, test ads) or `android-release` (signed .aab for Play, live ads; needs `SMASH_KEYSTORE_PATH/_PASS`, `SMASH_KEY_ALIAS/_PASS`; commit ProjectSettings after, the version code moved on); `ios` / `ios-release` (Xcode project). Release builds refuse without the platform's AdMob ids in AppConfig |
| Visual check | `tools/unity/snapshot.sh out.png [level] [--break] [--cat Take:s] [--skin Cat_Calico\|Cat_Happy] [--screen home\|pause\|pause-gdpr\|pause-denied\|rooms\|levels\|closet\|lose\|win\|win-plain\|set-win\|coach\|coach-flight] [--hat <id>\|--hat-test] [--size WxH] [--sheet i,j,k] [--set <id>]` (editor closed; `--set birthday` makes the level and `--sheet` numbers count inside that bonus set; `--size 1536x2048` iPad, `750x1334` iPhone SE; `--sheet` puts several levels in one image) or `unity command capture_game_view` |
| Star table | after the playtest bot (or any layout change) run `tools/unity/run-method.sh Game.Editor.StarTableBuilder.Rebuild` (menu `Smash/Build Star Table`); `StarTableTests` fails while the table is stale |
| Hats | generate in Meshy (`tools/blender/meshy/HATS.md`), then `tools/blender/build.sh meshy-hats` |
| Level balance | `tools/unity/playtest-bot.sh` (editor closed; `SMASH_BOT_ROOMS="2 3"` picks rooms, `SMASH_BOT_LEVELS="26,27"` re-plays global level numbers; `SMASH_BOT_SETS=birthday` plays a bonus set instead) rewrites `docs/playtest/room<N>-report.*` / `bonus-<id>-report.*`; re-run after any layout change or `PlaytestReportTests` fails |
| Editor builders | `tools/unity/run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild` rebuilds props, vfx, sounds, rooms (`Editor/Rooms/`), cat, levels (`Editor/Levels/`, joined by `GameLevelListBuilder`) and the scene |
| Blender tests | `tools/blender/build.sh --tests`; authored models: Blender +Y = Unity +Z (export bakes the turn) |

- Always pass `--caller plugin --skill <skill>` on `unity command` calls; `--format json` when parsing.
- After package/asmdef changes the Editor domain-reloads; poll `unity command editor_status` until it answers.

## Testing
- TDD with EditMode tests for all pure logic; ≥ 80% line coverage of `Game.Core` and `Game.Levels`.
- PlayMode tests: spawn stability, preview-vs-flight, the game loop. No tests for feel, VFX or UI look.

## Don'ts
- Don't copy anything from the original game (art, audio, levels, code). Never install or run its APK.
- Don't add packages or SDKs without asking. Don't change ProjectSettings unless a plan says so.
- Don't commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/`, `.superpowers/`, `download-assets/`.
- Binary art/audio/fonts/models go through Git LFS (patterns in `.gitattributes`).
