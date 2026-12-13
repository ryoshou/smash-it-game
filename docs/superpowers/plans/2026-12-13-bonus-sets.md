# Bonus Sets + Birthday Bash Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Optional 10-level bonus sets that unlock along the room map, and the first set, Birthday Bash, built from Meshy props.

**Architecture:** Pure rules (`BonusProgress`, `BonusMap`) in `Levels/` and `Meta/` with EditMode tests. `GameBootstrap` gains a
level source (main path or a set), and `AppController` routes win/Next/Set-complete through it. Bonus sets are
ScriptableObjects written by editor builders like rooms. Meshy GLBs become atlas-coloured FBX props through a new
Blender script that reuses the cat's recolour code.

**Tech Stack:** Unity 6000.6 URP, C# (NUnit EditMode/PlayMode), Blender 4 Python, Meshy CLI 0.4.0.

**Spec:** `docs/superpowers/specs/2026-12-13-bonus-sets-design.md`

## Global Constraints

- Approved feel is frozen: no change to ShotTuning defaults, camera, pouch, ball, desk position/size, or any main-path level.
- Main `SaveData.levelIndex` never changes while playing a set; Home's Play always plays the main path.
- `SaveCodec.Version` 1 → 2; a v1 save loads with empty bonus progress and keeps its level.
- Scenes, prefabs, assets are built by editor scripts (`Smash/…`, `PrototypeSceneBuilder.Rebuild`); never hand-edit YAML.
- Every art file gets a row in `docs/asset-licenses.md`; generated FBX pass `ArtCheck` (atlas cells, one material, budget).
- `StackRule`: nothing rests on a prop without a flat top. Set levels have 5–10 shots.
- No allocations per frame; no `GameObject.Find`; namespaces `Game.<Folder>`; one MonoBehaviour per file.
- Meshy: `npm exec --yes --package=meshy-cli@0.4.0 -- meshy …`; record prompt, task id and credits in `tools/blender/meshy/PROMPT.md`; source GLBs in `download-assets/ai/bonus/birthday/` (git-ignored).
- Ships in v1.0.0 (owner 2026-12-13).
- Commit with `git commit -q -F -`; footer `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. Save with `bonusIds`/`bonusCleared` of different lengths, or an id no set has → no crash; unknown ids are kept but ignored, and lengths are trimmed to the shorter (Task 1 test `Read_MismatchedBonusArrays_TrimsToShorter`).
2. Interstitial pacing on a set win → uses the player's main level number (`levelIndex + 1`), so a new player can't get ads early through a set (Task 4 test `SetWin_PacesAdsByMainLevel`).
3. Retry, Continue (+3 shots) and Home from a set level → Retry/Continue stay on the same set level; Home shows the main level (Task 4 test `SetLevel_RetryStaysInSet`).
4. Replaying a finished set → starts at level 1 and ends with Set complete again, without lowering saved progress (Task 1 test `RecordWin_KeepsHighest`, Task 4 test `DoneSet_ReplaysFromFirstLevel`).
5. First-play coach and the "new thing to knock over" reveal never show inside a set (Task 4 test `SetLevel_NoRevealNoCoach`).

---

### Task 1: Save v2 and BonusProgress

**Files:**
- Modify: `Assets/_Game/Scripts/Runtime/Meta/SaveData.cs`, `Assets/_Game/Scripts/Runtime/Meta/SaveCodec.cs`, `Assets/_Game/Scripts/Runtime/Meta/Profile.cs`
- Create: `Assets/_Game/Scripts/Runtime/Meta/BonusProgress.cs`
- Test: `Assets/Tests/EditMode/BonusProgressTests.cs`, `Assets/Tests/EditMode/SaveCodecTests.cs` (add cases)

**Interfaces:**
- Produces: `SaveData.bonusIds : string[]`, `SaveData.bonusCleared : int[]` (default empty); `SaveCodec.Version = 2`.
- Produces: `static class BonusProgress` in `Game.Meta`:
  - `int Cleared(SaveData save, string setId)` → 0 when absent.
  - `void RecordWin(SaveData save, string setId, int levelInSet)` → cleared = max(cleared, levelInSet + 1).
  - `bool IsUnlocked(SaveData save, string setId, int unlockIndex)` → `save.levelIndex >= unlockIndex || Cleared(save, setId) > 0`.
  - `int PlayIndex(int cleared, int count)` → `cleared >= count ? 0 : cleared`.
- Produces: `Profile.RecordSetWin(string setId, int levelInSet)` (records and saves).

- [ ] **Step 1: Write failing tests** in `BonusProgressTests`: `Cleared_UnknownSet_IsZero`; `RecordWin_FirstWin_ClearsOne` (RecordWin(s,"birthday",0) → Cleared == 1); `RecordWin_KeepsHighest` (win 4 then 1 → 5); `IsUnlocked_AtBoundary` (unlockIndex 50: levelIndex 49 → false, 50 → true); `IsUnlocked_WithProgress_EvenIfIndexLower` (levelIndex 0, cleared 2 → true); `PlayIndex_FirstUnbeaten` (3,10 → 3); `PlayIndex_Done_ReplaysFromZero` (10,10 → 0). In `SaveCodecTests`: `Read_V1Save_HasEmptyBonusProgress` (json `{"version":1,"levelIndex":60}` → levelIndex 60, both arrays non-null and empty); `RoundTrip_KeepsBonusProgress`; `Read_MismatchedBonusArrays_TrimsToShorter` (ids 2, cleared 1 → both length 1); `Read_NegativeCleared_ClampsToZero`.
- [ ] **Step 2: Run** `tools/unity/test-filter.sh EditMode "BonusProgress|SaveCodec"` — Expected: compile FAIL (`BonusProgress` missing).
- [ ] **Step 3: Implement** the fields, `BonusProgress`, `Profile.RecordSetWin`; `SaveCodec.Read` nulls → empty, trims to the shorter length, clamps cleared to `[0, 99]`, writes `version = Version`.
- [ ] **Step 4: Run** the same filter — Expected: PASS.
- [ ] **Step 5: Commit** `feat: save v2 keeps bonus-set progress`.

### Task 2: BonusSet data and the room-map list

**Files:**
- Create: `Assets/_Game/Scripts/Runtime/Levels/BonusSet.cs`, `BonusSetList.cs`, `BonusMap.cs`
- Modify: `Assets/_Game/Scripts/Runtime/Levels/RoomProgress.cs` (add `static int LastIndexOfRoom(LevelList list, int room)`)
- Test: `Assets/Tests/EditMode/BonusMapTests.cs`

**Interfaces:**
- Produces: `sealed class BonusSet : ScriptableObject { string id; int afterRoom; RoomTheme theme; LevelDef[] levels; int Count; LevelDef At(int i) }` (`At` clamps, no wrap).
- Produces: `sealed class BonusSetList : ScriptableObject { BonusSet[] sets; }`.
- Produces: `enum MapEntryKind { Room, Bonus }`; `enum BonusState { Locked, Open, Done }`;
  `readonly struct BonusEntry { BonusSet Set; int Cleared; BonusState State; int AfterRoom; bool CanPlay }`;
  `readonly struct MapEntry { MapEntryKind Kind; RoomEntry Room; BonusEntry Bonus }`.
- Produces: `static class BonusMap`:
  - `int UnlockIndex(LevelList list, BonusSet set)` → `RoomProgress.LastIndexOfRoom(list, set.afterRoom) + 1`.
  - `List<MapEntry> Entries(LevelList list, BonusSetList sets, SaveData save, bool unlockAll = false)` (`unlockAll`: debug panel, every set reads Open or Done) → `RoomProgress.Rooms(list, save.levelIndex)` with each set inserted right after its `afterRoom`; `sets` may be null (rooms only).

- [ ] **Step 1: Write failing tests** with in-memory LevelList/BonusSet fixtures (3 rooms of 2 levels, one set after room 2 with 3 levels): `Entries_InsertsSetAfterItsRoom` (kinds Room,Room,Bonus,Room); `Entries_LockedBeforeRoomDone` (levelIndex 3 → Locked); `Entries_OpenAtUnlockIndex` (levelIndex 4 → Open, Cleared 0); `Entries_DoneWhenAllCleared` (cleared 3 → Done); `Entries_NullSets_RoomsOnly`; `UnlockIndex_IsFirstLevelAfterRoom` (→ 4).
- [ ] **Step 2: Run** `tools/unity/test-filter.sh EditMode "BonusMap"` — Expected: compile FAIL.
- [ ] **Step 3: Implement** the types; `BonusEntry.CanPlay => State != BonusState.Locked`.
- [ ] **Step 4: Run** — Expected: PASS.
- [ ] **Step 5: Commit** `feat: bonus sets and their place on the room map`.

### Task 3: Strings and analytics for sets

**Files:**
- Modify: `Assets/_Game/Scripts/Runtime/Meta/UiStrings.cs`, `Assets/_Game/Scripts/Runtime/Meta/AnalyticsEvents.cs`
- Test: `Assets/Tests/EditMode/AnalyticsEventsTests.cs`, `Assets/Tests/EditMode/UiStringsTests.cs` (add cases; create the latter if absent)

**Interfaces:**
- Produces in `UiStrings`: `setLevelFormat = "{0} {1}"` (title, number), `setCompleteTitle = "Set complete!"`, `backToMap = "Back to map"`, `bonusRibbon = "Bonus"`, `bonusLockedFormat = "Finish {0}"`, `setNames : string[]` with `"Birthday Bash"`, and `string SetName(string setId)` (falls back to the id).
- Produces in `AnalyticsEvents`: `LevelStart/LevelWin/LevelFail` gain a trailing `string set = Main` param (`const string Main = "main"`), sent as string param `"set"`; `static AnalyticsEvent SetComplete(string setId)` → event `"set_complete"` with string param `"set"`.
- `setNames` index order = `BonusSetList.sets` order; `SetName` is looked up by id via a parallel `setIds : string[] = { "birthday" }`.

- [ ] **Step 1: Write failing tests**: `LevelWin_InSet_CarriesSetParam` (set "birthday" → string param set=birthday, level=3); `LevelWin_Main_CarriesMain`; `SetComplete_NamesSet`; `SetName_Birthday` → "Birthday Bash"; `SetName_Unknown_FallsBackToId`.
- [ ] **Step 2: Run** `tools/unity/test-filter.sh EditMode "AnalyticsEvents|UiStrings"` — Expected: FAIL.
- [ ] **Step 3: Implement**; update the class comment (levels 1–300, rooms 1–12, `set`).
- [ ] **Step 4: Run** — Expected: PASS (existing analytics tests still pass).
- [ ] **Step 5: Commit** `feat: set names and set analytics`.

### Task 4: Playing a set (bootstrap source + app flow)

**Files:**
- Modify: `Assets/_Game/Scripts/Runtime/GameBootstrap.cs`, `Assets/_Game/Scripts/Runtime/AppController.cs`, `Assets/_Game/Scripts/Runtime/UI/Hud.cs`
- Create: `Assets/_Game/Scripts/Runtime/SetPlay.cs` (plain C# helper owned by AppController: set win/next/complete routing, keeps AppController under 500 lines)
- Test: `Assets/Tests/PlayMode/BonusSetPlayTests.cs`

**Interfaces:**
- Consumes: Task 1 `BonusProgress`, `Profile.RecordSetWin`; Task 2 `BonusSet`; Task 3 strings/analytics.
- Produces in `GameBootstrap`: `[SerializeField] BonusSetList bonusSets`; `BonusSetList BonusSets`; `BonusSet CurrentSet` (null on the main path); `void LoadSetLevel(BonusSet set, int indexInSet)`; `LoadLevel(int)` sets `CurrentSet = null`; `Next()`/`Retry()` stay in the current source; `LevelDef Level` as today; `int LevelIndex` = index within the current source.
- Produces in `Hud`: `void SetSetLevel(string setName, int number)` using `setLevelFormat`.
- Produces in `AppController`: `public void PlaySet(BonusSet set)` (loads `BonusProgress.PlayIndex(...)`), used by the room map (Task 5) and debug panel (Task 10); `public void UnlockBonusSets()` (debug: records nothing, sets a session flag passed as `unlockAll` to `BonusMap.Entries`).
- Rules: a set win → `profile.RecordSetWin`, no `profile.RecordWin`; interstitial pacing uses `profile.Data.levelIndex + 1`; last set level → `resultPanel.ShowWin(strings.setCompleteTitle, strings.backToMap, Reveal.None, "", ShowRoomMap, Restart, GoHomeTapped)` and `Report(AnalyticsEvents.SetComplete(id))`; otherwise winTitle/next with `Reveal.None`; `FirstPlayCoach` only when `CurrentSet == null`; level events pass `set.id` and the in-set number, room = `set.afterRoom`.
- If `Reveal.None` does not exist, add `static readonly Reveal None` to `UnlockReveal`'s `Reveal`.

- [ ] **Step 1: Write failing PlayMode tests** (load the game scene like `AppFlowPlayTests`, build a 3-level test `BonusSet` in memory from existing level assets): `PlaySet_LoadsFirstLevelOfSet`; `SetWin_NextIsSetsNextLevel_MainIndexUnchanged`; `SetLevel_RetryStaysInSet`; `LastSetLevelWin_ShowsSetComplete` (title "Set complete!"); `DoneSet_ReplaysFromFirstLevel`; `SetWin_PacesAdsByMainLevel` (simulated ads, levelIndex 0 → no interstitial after a set win); `SetLevel_NoRevealNoCoach`; `HomePlay_AfterSet_PlaysMainLevel`.
- [ ] **Step 2: Run** `tools/unity/test-filter.sh PlayMode "BonusSetPlay"` — Expected: compile FAIL.
- [ ] **Step 3: Implement** bootstrap source, `SetPlay`, HUD label, AppController wiring (OnRoundFinished, ShowWin, OnNextTapped, LevelNumber/RoomNumber, coach check).
- [ ] **Step 4: Run** the filter, then `tools/unity/test-filter.sh PlayMode "AppFlow|GameLoop"` — Expected: all PASS.
- [ ] **Step 5: Commit** `feat: play a bonus set without touching the main path`.

### Task 5: Bonus cards on the room map

**Files:**
- Modify: `Assets/_Game/Scripts/Runtime/UI/RoomMapPanel.cs`, `Assets/_Game/Scripts/Editor/MetaSceneParts.cs` (card count = 12 rooms + sets in `BonusSetList`; bonus card = pack card + ribbon + star badge), `Assets/_Game/Scripts/Runtime/AppController.cs` (`ShowRoomMap` uses `BonusMap.Entries`)
- Test: `Assets/Tests/PlayMode/RoomMapPlayTests.cs` (add cases)

**Interfaces:**
- Consumes: Task 2 `MapEntry`, Task 4 `AppController.PlaySet`.
- Produces: `RoomMapPanel.Show(IReadOnlyList<MapEntry> entries, UiStrings strings, Action<RoomEntry> onPickRoom, Action<BonusSet> onPickSet, Action onBack)`. Bonus card text: name = `SetName`, detail = Locked → `bonusLockedFormat` with the room name, else `roomProgressFormat` (cleared/count); status Play/Replay as rooms; ribbon shows `bonusRibbon`.

- [ ] **Step 1: Write failing tests**: `RoomMap_ShowsBonusCardAfterKitchen` (card 3 is the bonus card, name "Birthday Bash"); `RoomMap_LockedBonus_SaysFinishKitchen`; `RoomMap_TapOpenBonus_PlaysSet`.
- [ ] **Step 2: Run** `tools/unity/test-filter.sh PlayMode "RoomMap"` — Expected: FAIL.
- [ ] **Step 3: Implement** panel + builder; rebuild with `tools/unity/run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild`.
- [ ] **Step 4: Run** the filter — Expected: PASS. `tools/unity/snapshot.sh <scratch>/rooms.png 51 --screen rooms` shows the card.
- [ ] **Step 5: Commit** `feat: bonus cards on the room map`.

### Task 6: Meshy-to-game prop pipeline

**Files:**
- Create: `tools/blender/meshy/__init__.py`, `tools/blender/meshy/build_props.py`, `tools/blender/meshy/props.py` (one row per prop: name, glb, target height m, triangle budget, fracture pieces or 0), `tools/blender/meshy/PROMPT.md`, `tools/blender/tests/test_meshy_props.py`
- Modify: `tools/blender/build.sh` (`meshy` target → `build_props.py --out "$out/Bonus"`), `tools/blender/cat/build_rigged.py` only to move shared recolour helpers (`_texture`, `_sample_cells`, `merge_small_islands`, `smooth_cells`, `_repaint`, `_decimate`, `_weld`) into `tools/blender/lib/recolour.py` and import them back (no behaviour change; cat tests stay green).

**Interfaces:**
- Produces: `build_props.py` per row: import GLB → join → weld → decimate to budget → centre XY on bounds, base at z=0 → uniform scale to target height → sample texture per face → nearest atlas cell (`lib.colors.nearest_cell`) → merge small islands, smooth → repaint UVs onto cells, material `Atlas_TinyTreats` → export `<Name>.fbx` (via `lib.export`) → if pieces > 0, `lib.fracture` cuts `<Name>_Broken.fbx`.
- `props.py` rows are filled in Task 7; Task 6 ships with one fixture row used only by tests.

- [ ] **Step 1: Write failing Blender tests**: `test_grounds_and_scales` (a 2 m cube fixture → height 0.3, min z 0, centred); `test_decimates_to_budget` (ico sphere subdiv 5 → ≤ 300 tris); `test_faces_land_in_atlas_cells` (every UV inside a cell rect); `test_single_atlas_material`.
- [ ] **Step 2: Run** `tools/blender/build.sh --tests` — Expected: FAIL (module missing).
- [ ] **Step 3: Implement** `lib/recolour.py` move + `build_props.py`.
- [ ] **Step 4: Run** `tools/blender/build.sh --tests` — Expected: all OK, including `test_build_rigged`.
- [ ] **Step 5: Commit** `feat: Meshy props become atlas-coloured game props`.

### Task 7: Birthday Bash props

**Files:**
- Create (generated): `Assets/_Game/Art/Generated/Bonus/{GiftBoxSmall,GiftBoxTall,CakeBig,CakeSmall,PartyCup,PartyHat,Pinata,SodaBottle}.fbx` (+ `_Broken` for CakeBig, CakeSmall, Pinata, SodaBottle); decor `{Bunting,BalloonCluster,GiftPile}.fbx`
- Create: `Assets/_Game/Scripts/Editor/BonusPropSources.cs`
- Modify: `Assets/_Game/Scripts/Runtime/Levels/PropKind.cs` (append `GiftBoxSmall, GiftBoxTall, CakeBig, CakeSmall, PartyCup, PartyHat, Pinata, SodaBottle` at the end), `Assets/_Game/Scripts/Editor/PropTraits.cs`, `Assets/_Game/Scripts/Editor/PropPrefabBuilder.cs` (add `BonusPropSources.All()`), `Assets/_Game/Scripts/Runtime/Meta/UiStrings.cs` (`propNames` for the new kinds), `tools/blender/meshy/props.py`, `tools/blender/meshy/PROMPT.md`, `docs/asset-licenses.md`
- Test: `Assets/Tests/EditMode/CatalogTests.cs` (add), `Assets/Tests/PlayMode/SpawnStabilityTests.cs` (existing all-kinds test covers new kinds)

**Interfaces:**
- Traits (material / flat top): GiftBoxSmall paper/yes, GiftBoxTall paper/yes, CakeBig softFood/yes, CakeSmall softFood/yes, PartyCup plastic/no, PartyHat paper/no, Pinata paper/no, SodaBottle glass/no.
- Sizes (height, m; mug = 0.35): GiftBoxSmall 0.22 cube, GiftBoxTall 0.40×0.22×0.22, CakeBig 0.22 tall × 0.55 across, CakeSmall 0.16 × 0.34, PartyCup 0.30 × 0.22, PartyHat 0.34 × 0.20, Pinata 0.45 across (star, flat 0.18 deep), SodaBottle 0.55 × 0.18. Colliders: boxes for gift boxes and cakes (cylinder-ish → box keeps flat tops honest), capsule/convex for the rest. Masses: paper 0.15–0.3, cake 0.5/0.3, cup 0.08, bottle 0.6.
- Pinata break pieces: `_Broken` chunks plus existing debris; candy is a tinted reuse of the crumb debris (no new system).

- [ ] **Step 1: Write failing tests**: `Catalog_HasBirthdayKinds` (all 8 kinds present with the traits above); `Catalog_BirthdayPropsUseAtlas`.
- [ ] **Step 2: Run** `tools/unity/test-filter.sh EditMode "Catalog"` — Expected: FAIL.
- [ ] **Step 3: Generate** each model with Meshy text-to-3D (preview; refine only when the preview's shape is wrong), low-poly flat-colour prompts; record in `PROMPT.md`; save GLBs to `download-assets/ai/bonus/birthday/`; fill `props.py`; run `tools/blender/build.sh meshy`; add sources, kinds, traits, names, licence rows; `tools/unity/run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild`.
- [ ] **Step 4: Run** `tools/unity/test-filter.sh EditMode "Catalog|ArtCheck|AssetLicense"` and `tools/unity/test-filter.sh PlayMode "SpawnStability"` — Expected: PASS.
- [ ] **Step 5: Commit** `feat: Birthday Bash props made with Meshy`.

### Task 8: Party look (desk + backdrop + theme)

**Files:**
- Modify: `tools/blender/props/office_desk.py` (add `"PartyDesk"`: desk with a red-and-white check tablecloth draping 0.12 m over the edges, cells `red`/`white`)
- Create: `Assets/_Game/Scripts/Editor/Rooms/BirthdayBashBuilder.cs` (`ThemePath = "Assets/_Game/Config/Rooms/BirthdayBashTheme.asset"`, `Build()`), decor via `RoomKit.Place` (Bunting on the back wall, BalloonCluster in a back corner, GiftPile against a side wall, Tiny Treats Homely House pieces as fits); music `Assets/_Game/Audio/Music/cozy_puzzle_in-game_1_bpm118.ogg`
- Modify: `docs/asset-licenses.md`

- [ ] **Step 1:** Build the desk: `tools/blender/build.sh office_desk` — Expected: `wrote …/PartyDesk.fbx`.
- [ ] **Step 2:** Run the builder via `tools/unity/run-method.sh Game.Editor.BirthdayBashBuilder.Build` — Expected: theme + backdrop prefab written; `RoomKit` clearance checks pass (no exception).
- [ ] **Step 3:** `tools/unity/test-filter.sh EditMode "Room|ArtCheck|AssetLicense"` — Expected: PASS.
- [ ] **Step 4: Commit** `feat: Birthday Bash tablecloth and party backdrop`.

### Task 9: Birthday Bash levels and the set list

**Files:**
- Create: `Assets/_Game/Scripts/Editor/Levels/BirthdayBashLayouts.cs`, `BirthdayBashLevelBuilder.cs` (writes `Assets/_Game/Levels/Bonus/Birthday/BB_L01…BB_L10.asset` and `BirthdayBash.asset` (`BonusSet`, id `"birthday"`, afterRoom 2)), `BonusSetListBuilder.cs` (writes `Assets/_Game/Levels/Bonus/BonusSetList.asset`)
- Modify: `Assets/_Game/Scripts/Editor/PrototypeSceneBuilder.cs` (build sets, assign `bonusSets` on `GameBootstrap`)
- Test: `Assets/Tests/EditMode/BonusSetLevelTests.cs`

**Interfaces:**
- Shots and difficulty: L01 6 N, L02 6 N, L03 7 N, L04 7 N, L05 8 N, L06 8 N, L07 8 N, L08 7 H, L09 7 H, L10 9 H (finale: a gift-box tower with cake tiers and a bottle on top, chain-reaction stack).
- Every layout uses at least two Birthday Bash kinds; round/no-flat-top kinds only on the desk or on flat-top props.

- [ ] **Step 1: Write failing tests**: `BirthdayBash_HasTenLevels`; `BonusLevels_Validate`; `BonusLevels_PassStackRule`; `BonusLevels_ShotsFiveToTen`; `BonusLevels_UseBirthdayProps`; `BonusSetList_HasBirthdayAfterRoom2`.
- [ ] **Step 2: Run** `tools/unity/test-filter.sh EditMode "BonusSetLevel"` — Expected: FAIL.
- [ ] **Step 3: Implement** layouts and builders; `tools/unity/run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild`.
- [ ] **Step 4: Run** the filter — Expected: PASS.
- [ ] **Step 5: Commit** `feat: Birthday Bash, ten levels`.

### Task 10: Tools on sets + balance

**Files:**
- Modify: `Assets/Tests/PlayMode/PlaytestBot.cs` (add `PlaySet([Values("birthday")] string id)`, plays through `bootstrap.LoadSetLevel`), `Assets/_Game/Scripts/Runtime/Levels/PlaytestReport.cs` (`PathForSet(string id) => $"docs/playtest/bonus-{id}-report.json"`), `tools/unity/playtest-bot.sh` (`SMASH_BOT_SETS="birthday"` runs `PlaySet`; default runs rooms only), `Assets/Tests/EditMode/PlaytestReportTests.cs` (set reports fresh + in band: `ClearRateBand.For(difficulty, 6)` so set levels never use the teaching band), `Assets/_Game/Scripts/Editor/Snapshot.cs` + `tools/unity/snapshot.sh` (`--set <id>`: level arg is the in-set number), `Assets/_Game/Scripts/Runtime/UI/DebugMetaButtons.cs` + its scene part (buttons "Unlock sets", "Play set")
- Modify as needed: `BirthdayBashLayouts.cs`, shots in `BirthdayBashLevelBuilder.cs`

- [ ] **Step 1: Write failing test**: `PlaytestReportTests.SetReports_FreshAndInBand` — Expected FAIL (no report).
- [ ] **Step 2: Implement** bot/report/snapshot/debug; run `SMASH_BOT_SETS=birthday tools/unity/playtest-bot.sh` — read the report.
- [ ] **Step 3:** Retune layouts/shots until every level is in band; rebuild + re-run the bot each time.
- [ ] **Step 4: Run** `tools/unity/test-filter.sh EditMode "PlaytestReport|BonusSetLevel|LevelFingerprint"` — Expected: PASS.
- [ ] **Step 5: Commit** `chore: balance Birthday Bash; bot, snapshots and debug panel know sets`.

### Task 11: Docs, gates, snapshots

**Files:**
- Modify: `CLAUDE.md` (bonus sets in Goal/Layout/Tool routing), `docs/superpowers/specs/2026-12-13-bonus-sets-design.md` (As built), `docs/asset-licenses.md` (complete)

- [ ] **Step 1:** `tools/unity/batch-tests.sh editmode` and `tools/unity/batch-tests.sh playmode` — Expected: 0 failures.
- [ ] **Step 2:** `tools/blender/build.sh --tests` — Expected: OK.
- [ ] **Step 3:** Snapshots (editor closed): `--set birthday 1`, `5`, `10`, `--break` on 10, `--screen rooms` at level 51 and at level 10, `--screen win` on BB 10 (Set complete). Send to the owner.
- [ ] **Step 4: Commit** `docs: bonus sets as built`.
