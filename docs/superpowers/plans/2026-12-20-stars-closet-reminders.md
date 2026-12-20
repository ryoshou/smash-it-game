# Stars, Closet and Reminders Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Players earn 1–3 stars per level, spend them in a Closet on cats and hats, replay chosen levels from a picker, double a win's stars with an optional rewarded ad, and get gentle local reminders to come back.

**Architecture:** Pure rules (star rule, threshold math, star ledger, closet, reminder schedule) are plain C# with EditMode tests, in `Core/`, `Levels/` and `Meta/`. Per-level star thresholds live in a generated `StarTable` asset built from the playtest bot's reports, guarded by a fingerprint test. MonoBehaviours only show (result panel stars row, room map counts, level picker, Closet panel), dress the cat (`CatWardrobe` on per-cat `HatSpot`s), and talk to the notifications package behind `INotificationService`. `AppController` wires it together; new flow code goes in small helpers so it doesn't grow past ~600 lines.

**Tech Stack:** Unity 6000.6 URP, C#, NUnit (EditMode/PlayMode), Unity Mobile Notifications (`com.unity.mobile.notifications`, new), Meshy + Blender pipeline (`tools/blender/meshy/`), existing AdMob + Firebase services.

**Spec:** `docs/superpowers/specs/2026-12-18-stars-closet-reminders-design.md` (approved 2026-12-20). Read it before any task.

## Global Constraints

- Approved feel is frozen: no change to ShotTuning defaults, shot counts per level, layouts, camera, pouch, ball. Stars read `Budget.Remaining`; they never change it.
- Stars at a win = shots left at that moment, continue shots included; 1★ = any win.
- Thresholds: `threeStarShotsLeft ≥ twoStarShotsLeft + 1`; for `shots ≥ 3`: `three = clamp(shots − round(median), 2, shots − 1)`, `two = three / 2`; `shots == 2`: (1, 0); `shots == 1`: (0, 0).
- A win adds `max(0, stars − best)` to the balance; best kept per level id (main and bonus ids are distinct).
- Double stars doubles only what this win added; once per win; counts as that win's ad (no interstitial after it).
- One cat and at most one hat worn; orange `Cat` is free and default; hats are one standard size, never per-cat scaled or offset.
- Reminders: local only; ~24 h, 3 d, 7 d after leaving; at most one per calendar day; 22:00–09:00 moves to 10:00; permission asked once after the first win; iOS schedules and asks nothing.
- Every number in a config asset (`AppConfig`, `CosmeticCatalog`), every player-visible word in `UiStrings`. No allocations in `Update`; rewarded-ready checked only when a panel opens.
- UI built by editor scripts in UiStyle (dobo_ui pack); never hand-edit `.unity`/`.prefab`/`.asset`/`.meta`.
- Only package/ProjectSettings change: the notifications package and its settings (applied from `ReleaseSettings`). iOS builds keep working.
- Meshy credits: six hats approved (Party hat reuses the Birthday Bash model, so five new); log credits in `tools/blender/meshy/HATS.md`; stop and ask the owner before passing ~290 credits.
- After C# edits: `tools/unity/compile.sh` and `unity command console --level error --caller plugin --skill unity:using-unity`. Commit messages `feat:`/`test:`/`chore:` ending with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **Wrapped players (saved level ≥ 300):** a player past level 300 replays level 1 again. Stars must count by level id (no double earning), the picker must show every level of every room open, and room cards must count correctly. Pinned in Task 1 (`RecordWin_ReplayAfterWrap_AddsOnlyDifference`) and Task 5 (`Cells_AfterWrap_AllOpen`).
2. **Double tap on Buy, or Buy on an owned item:** balance must drop once. Pinned in Task 6 (`TryBuy_OwnedItem_ReturnsFalseAndKeepsBalance`).
3. **Old or tampered saves:** a v2 save, out-of-step star arrays, a negative balance, or a worn id no longer in the catalog must load as sane defaults (orange cat, no hat), never throw. Pinned in Task 1 (`Read_V2Save_…`, `Read_TamperedStars_…`) and Task 6 (`WornCat_UnknownId_FallsBackToDefault`).
4. **Rewarded ad not watched to the end** (double stars or continue): no stars, offer stays if an ad is still ready, no interstitial skipped. Pinned in Task 4 (`Offer_AfterUnfinishedAd_StillOffered`, `AdPacing_UnfinishedDouble_KeepsInterstitialDue`).
5. **App sent to the background while a full-screen ad is showing:** that pause belongs to the ad; reminders must not be scheduled then, nor cancelled on its resume. Pinned in Task 10 (`Build_WhileAdShowing_IsEmpty`).

---

## File map

| File | Responsibility |
|---|---|
| `Runtime/Core/StarRule.cs` | shots left + thresholds → 1–3 stars |
| `Runtime/Levels/StarThresholds.cs` | (three, two) struct + `StarThresholdMath.From` |
| `Runtime/Levels/StarTable.cs` | ScriptableObject: level id → thresholds + fingerprint |
| `Runtime/Meta/StarLedger.cs` | best per level, balance, spend, totals |
| `Runtime/Meta/DoubleStars.cs` | when the double offer shows |
| `Runtime/Meta/LevelPicker.cs` | picker cells for a room or a set |
| `Runtime/Meta/CosmeticCatalog.cs` | ScriptableObject: items (id, kind, price, skin, hat prefab) |
| `Runtime/Meta/Closet.cs` | item state, buy, wear, take off, nearest item in reach |
| `Runtime/Meta/ReminderPlan.cs` | which reminders, when, with what text |
| `Runtime/Notifications/INotificationService.cs`, `AndroidNotificationService.cs`, `NullNotificationService.cs` | the package behind an interface |
| `Runtime/Juice/CatWardrobe.cs` | shows the worn cat and puts the hat on its `HatSpot` |
| `Runtime/UI/StarsRow.cs`, `LevelPickerPanel.cs`, `ClosetPanel.cs` | views |
| `Runtime/WinStars.cs`, `ReminderScheduler.cs` | small flow helpers owned by `AppController` |
| `Editor/StarTableBuilder.cs`, `Editor/ClosetSceneParts.cs` | generators |
| `Assets/Tests/EditMode/…Tests.cs` | one fixture per pure rule + `StarTableTests` gate + `HatSpotTests` |

Paths under `Runtime/` mean `Assets/_Game/Scripts/Runtime/`; `Editor/` means `Assets/_Game/Scripts/Editor/`.

---

### Task 1: Save v3 and the star ledger

**Files:**
- Modify: `Runtime/Meta/SaveData.cs`, `Runtime/Meta/SaveCodec.cs`, `Runtime/Meta/Profile.cs`
- Create: `Runtime/Meta/StarLedger.cs`
- Test: `Assets/Tests/EditMode/StarLedgerTests.cs`, extend `Assets/Tests/EditMode/SaveCodecTests.cs`

**Interfaces:**
- Produces: `SaveData` fields `int stars; string[] starIds; int[] starBest; string[] owned; string wornCat = "Cat"; string wornHat = ""; bool reminders = true; bool reminderAsked;`
- Produces: `SaveCodec.Version = 3`, `SaveCodec.MaxStars = 999999`.
- Produces: `static class StarLedger { int Best(SaveData s, string levelId); int RecordWin(SaveData s, string levelId, int stars); void Add(SaveData s, int amount); bool TrySpend(SaveData s, int price); int Total(SaveData s, IEnumerable<string> levelIds); }`
- Produces: `Profile.RecordStars(string levelId, int stars) → int added`, `Profile.AddStars(int amount)`, `Profile.ResetStars()`.

- [ ] **Step 1: Write failing tests** in `StarLedgerTests`:
  - `RecordWin_FirstWin_AddsAllStars`: `RecordWin(s, "R1_L01", 2)` returns 2, `s.stars == 2`, `Best == 2`.
  - `RecordWin_Improve_AddsOnlyDifference`: 1 then 3 → second returns 2, balance 3.
  - `RecordWin_Worse_AddsNothingKeepsBest`: 3 then 1 → returns 0, Best 3.
  - `RecordWin_ReplayAfterWrap_AddsOnlyDifference`: same id recorded at 2 twice (as after the 300→1 wrap) → second returns 0.
  - `RecordWin_ClampsStarsTo1To3`: 0 → recorded as 1; 7 → 3.
  - `TrySpend_Enough_Deducts` / `TrySpend_NotEnough_ReturnsFalseUnchanged`.
  - `Total_SumsBestOfGivenIds` (unknown ids count 0).
  And in `SaveCodecTests`: `Read_V2Save_GetsDefaults` (v2 JSON → stars 0, empty arrays, wornCat "Cat", wornHat "", reminders true, version 3); `Read_TamperedStars_TrimsAndClamps` (3 ids/2 bests → 2 entries; best 9 → 3; best −1 → dropped; stars −5 → 0; null owned → empty; duplicate/empty owned ids dropped).
- [ ] **Step 2: Run** `tools/unity/edit-tests.sh StarLedgerTests` and `tools/unity/edit-tests.sh SaveCodecTests` — expect FAIL (types/fields missing).
- [ ] **Step 3: Implement** the fields, `ReadStars`/`ReadCloset` in `SaveCodec.Read` (same trim-to-shorter pattern as `ReadBonus`), `StarLedger` (arrays grow like `BonusProgress.RecordWin`), and the `Profile` wrappers (each ends in `Flush()`).
- [ ] **Step 4: Run** both fixtures — expect PASS; run `tools/unity/edit-tests.sh` (all) — expect PASS.
- [ ] **Step 5: Commit** `feat: save v3 keeps stars per level and a star balance`.

### Task 2: Star rule, thresholds and the star table

**Files:**
- Create: `Runtime/Core/StarRule.cs`, `Runtime/Levels/StarThresholds.cs`, `Runtime/Levels/StarTable.cs`, `Editor/StarTableBuilder.cs`, asset `Assets/_Game/Levels/StarTable.asset` (generated)
- Modify: `Runtime/Meta/AppConfig.cs` (Stars header), `Editor/MetaAssetBuilder.cs` if it owns AppConfig defaults
- Test: `Assets/Tests/EditMode/StarRuleTests.cs`, `StarThresholdMathTests.cs`, `StarTableTests.cs`

**Interfaces:**
- Produces: `static class StarRule { int StarsFor(int shotsLeft, int threeStarShotsLeft, int twoStarShotsLeft); }` → 3 if `shotsLeft ≥ three`, 2 if `≥ two`, else 1.
- Produces: `[Serializable] struct StarThresholds { public int threeStarShotsLeft; public int twoStarShotsLeft; }` and `static class StarThresholdMath { StarThresholds From(int shots, float medianShotsOnWin, int threeStarFloor); bool IsValid(StarThresholds t, int shots); }`
- Produces: `StarTable : ScriptableObject { [Serializable] class Entry { string id; string fingerprint; StarThresholds thresholds; } Entry[] entries; bool TryGet(string levelId, out StarThresholds t); }`
- Produces: `AppConfig.threeStarFloor = 2`.
- Produces: `StarTableBuilder.Rebuild()` (menu `Smash/Build Star Table`; `tools/unity/run-method.sh Game.Editor.StarTableBuilder.Rebuild`).

- [ ] **Step 1: Write failing tests:**
  - `StarRuleTests`: `(5,2,1)→3`, `(2,2,1)→3`, `(1,2,1)→2`, `(0,2,1)→1`, `(0,0,0)→3`.
  - `StarThresholdMathTests`: `From(6,4,2)→(2,1)`; `From(10,3,2)→(7,3)`; `From(6,6,2)→(2,1)`; `From(3,1,2)→(2,1)`; `From(2,1,2)→(1,0)`; `From(1,1,2)→(0,0)`; `From(6,4.5f,2)` rounds with `Mathf.RoundToInt`; `OneStarReachable_ForEveryShotCount_3To30` (for shots 3..30 and medians 1..shots: `two ≥ 1` and `IsValid`).
  - `StarTableTests` (gate, like `PlaytestReportTests`): load `GameLevelList` and every bonus set; each level has an entry, entry fingerprint == `LevelFingerprint.Of(level)` (message: "re-run tools/unity/playtest-bot.sh, then Smash/Build Star Table"), and `IsValid(entry, level.shots)`.
- [ ] **Step 2: Run** the three fixtures — expect FAIL.
- [ ] **Step 3: Implement** `StarRule`, `StarThresholdMath`, `StarTable`, the `AppConfig` field, and `StarTableBuilder.Rebuild`: read each room's `PlaytestReport.PathFor(room)` and each set's `PathForSet(id)`, compute via `From(level.shots, row.medianShotsOnWin, config.threeStarFloor)`, write the asset with the row's fingerprint. A level with no report row: log an error naming it and write nothing (abort).
- [ ] **Step 4: Run** `tools/unity/run-method.sh Game.Editor.StarTableBuilder.Rebuild`, then the three fixtures — expect PASS; full `tools/unity/edit-tests.sh` — PASS.
- [ ] **Step 5: Commit** `feat: per-level star thresholds from the playtest bot`.

### Task 3: Stars on a win

**Files:**
- Create: `Runtime/WinStars.cs`, `Runtime/UI/StarsRow.cs`
- Modify: `Runtime/AppController.cs`, `Runtime/UI/ResultPanel.cs`, `Runtime/Meta/AnalyticsEvents.cs`, `Runtime/Meta/UiStrings.cs`, `Runtime/Meta/AppConfig.cs`, `Editor/MetaSceneParts.cs` (result panel), `Editor/UiSprites.cs` (star sprites from the pack), `Editor/Snapshot.cs`
- Test: extend `Assets/Tests/EditMode/AnalyticsEventsTests.cs`; extend the game-loop PlayMode test

**Interfaces:**
- Consumes: `StarRule.StarsFor`, `StarTable.TryGet`, `Profile.RecordStars`.
- Produces: `readonly struct WinResult { int Stars; int Added; int Balance; }`; `sealed class WinStars { WinStars(StarTable table, Profile profile); WinResult Record(LevelDef level, int shotsLeft); WinResult Last { get; } }` — a missing table entry logs an error once and counts as 1★.
- Produces: `ResultPanel.ShowWin(..., WinResult stars, ...)` (new parameter after `reveal`); `StarsRow.Show(int stars, int added, int balance)` fills stars one by one every `AppConfig.starFillSeconds = 0.25f` (unscaled time; a coroutine, no per-frame allocation).
- Produces: `AnalyticsEvents.LevelWin(level, room, shotsUsed, shotsAllowed, int stars, string set = Main)` with int param `stars`.
- Produces: `UiStrings.starsAddedFormat = "+{0}★"`, `starBalanceFormat = "★ {0}"`.

- [ ] **Step 1: Write failing tests:** `AnalyticsEventsTests.LevelWin_CarriesStars` (`stars` int param == 2); PlayMode game-loop test `Win_SavesStarsBeforePanel`: win level 1 with the test fire helper, then assert `profile.Data.stars ≥ 1` before the win panel delay elapses.
- [ ] **Step 2: Run** `tools/unity/edit-tests.sh AnalyticsEventsTests` and `tools/unity/playmode.sh` — expect FAIL.
- [ ] **Step 3: Implement:** in `AppController.OnRoundFinished` on Won, call `winStars.Record(bootstrap.Level, bootstrap.Budget.Remaining)` before `RecordWin()`, pass `Stars` to `LevelWin`; `ShowWin`/`ShowSetWin` pass `winStars.Last`. Add the stars row (three star images, "+N★", balance) above the buttons in the result panel builder; rebuild the scene with `tools/unity/run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild`.
- [ ] **Step 4: Run** the tests — PASS. `tools/unity/snapshot.sh Builds/snap/win.png 12 --screen win` (editor closed) and look: stars row visible, not overlapping the sunburst title or buttons; also `--size 750x1334`.
- [ ] **Step 5: Commit** `feat: wins earn 1-3 stars, shown on the win panel`.

### Task 4: Double your stars

**Files:**
- Create: `Runtime/Meta/DoubleStars.cs`, `Runtime/Meta/AdPlacement.cs`
- Modify: `Runtime/Meta/AdPacing.cs`, `Runtime/Meta/AnalyticsEvents.cs`, `Runtime/UI/ResultPanel.cs`, `Runtime/AppController.cs`, `Runtime/Meta/UiStrings.cs`, `Editor/MetaSceneParts.cs`
- Test: `Assets/Tests/EditMode/DoubleStarsTests.cs`, extend `AdPacingTests.cs`, `AnalyticsEventsTests.cs`

**Interfaces:**
- Produces: `static class DoubleStars { bool IsOffered(int added, bool rewardedReady, bool used); }`
- Produces: `enum AdPlacement { Interstitial, Continue, Double }`; `AnalyticsEvents.AdShown(AdFormat format, int levelNumber, AdPlacement placement)` adds string param `placement` (`interstitial`/`continue`/`double`); `AnalyticsEvents.DoubleStars(int levelNumber, int starsAdded)` → event `double_stars`.
- Produces: `AdPacing.RewardedWatchedOnWin(float now)` — same effect as `InterstitialShown`.
- Produces: `ResultPanel.ShowDoubleOffer(int added, Action onWatch)` / `HideDoubleOffer()`; `UiStrings.doubleStarsFormat = "Watch: ★+{0} → ★+{1}"`.

- [ ] **Step 1: Write failing tests:** `Offer_WhenAddedAndReady_True`; `Offer_ZeroAdded_False`; `Offer_NotReady_False`; `Offer_AlreadyUsed_False`; `Offer_AfterUnfinishedAd_StillOffered` (used stays false when `finished(false)`, modelled as calling `IsOffered(2, true, false)`); `AdPacing_AfterDoubleWatched_NoInterstitial` (`LevelWon`, `RewardedWatchedOnWin(t)` → `ShouldShowInterstitial(10, t+200, false)` false); `AdPacing_UnfinishedDouble_KeepsInterstitialDue` (no call → true when otherwise due); `AdShown_CarriesPlacement`.
- [ ] **Step 2: Run** the fixtures — FAIL.
- [ ] **Step 3: Implement:** after `ShowWin`, if `DoubleStars.IsOffered(last.Added, ads.RewardedReady, usedThisWin)` show the offer. On tap: report `AdShown(Rewarded, level, Double)`, `ShowRewarded`; on `true`: `profile.AddStars(last.Added)`, `pacing.RewardedWatchedOnWin(clock())`, report `DoubleStars`, mark used, hide offer, refresh the stars row balance; on `false`: leave the offer (re-check `RewardedReady`). Continue tap reports placement `Continue`; Next's interstitial reports `Interstitial`. Reset `usedThisWin` on each new win.
- [ ] **Step 4: Run** fixtures and full EditMode — PASS. Snapshot `--screen win` shows the offer button without crowding.
- [ ] **Step 5: Commit** `feat: double a win's stars with an optional rewarded ad`.

### Task 5: Room map star counts and the level picker

**Files:**
- Create: `Runtime/Meta/LevelPicker.cs`, `Runtime/UI/LevelPickerPanel.cs`
- Modify: `Runtime/Levels/BonusMap.cs` (MapEntry star counts), `Runtime/UI/RoomMapPanel.cs`, `Runtime/AppController.cs`, `Runtime/SetPlay.cs` if needed, `Runtime/Meta/UiStrings.cs`, `Editor/MetaSceneParts.cs`, `Editor/Snapshot.cs`
- Test: `Assets/Tests/EditMode/LevelPickerTests.cs`, extend `BonusMapTests.cs`

**Interfaces:**
- Produces: `readonly struct PickerCell { int Index; int Number; int Stars; bool Locked; bool IsCurrent; }`; `static class LevelPicker { List<PickerCell> RoomCells(LevelList list, RoomEntry room, SaveData save); List<PickerCell> SetCells(BonusSet set, SaveData save); }` — room: locked when `index > save.levelIndex` and `save.levelIndex < list.Count`; set: locked when `i > Cleared`; `Number` is the global level number (room) or 1–10 (set).
- Produces: `MapEntry.StarsEarned`, `MapEntry.StarsMax` (3 × level count); `UiStrings.roomStarsFormat = "★ {0}/{1}"`, `backToLevels = "Levels"`, `levelsTitleFormat = "{0}"` (room name).
- Produces: `LevelPickerPanel.Show(string title, IReadOnlyList<PickerCell> cells, UiStrings s, Action<PickerCell> onPick, Action onClose)`.

- [ ] **Step 1: Write failing tests:** `RoomCells_Current_IsUnlockedAndMarked`; `RoomCells_PastSaved_Locked`; `RoomCells_ShowBestStars`; `Cells_AfterWrap_AllOpen` (`levelIndex = 305` → no cell locked); `SetCells_LockedPastCleared`; `BonusMap_Entries_CountStars` (room 1 with two levels at 3★ and 2★ → earned 5, max 75).
- [ ] **Step 2: Run** — FAIL.
- [ ] **Step 3: Implement.** Room map: tapping any playable room card opens the picker for it; tapping an open bonus card plays its first unbeaten level as today, a finished set opens its picker. Picking the saved level (or later, after wrap) plays normally. Picking an earlier level sets `AppController`'s `replayRoom` (room or set to return to): on that win, the main button reads `backToLevels` and reopens the picker; Home, a new pick or reaching the saved level clears it. `Profile.RecordWin` keeps the highest, so a replay never moves progress back. Grid: 5 columns, pack cards with number and three small stars; locked cells show the padlock. Rebuild the scene.
- [ ] **Step 4: Run** tests — PASS. Snapshot `--screen rooms` (counts visible) and new `--screen levels 30` (Kitchen grid) and check at 750×1334 and 1536×2048.
- [ ] **Step 5: Commit** `feat: room map star counts and a level picker for replays`.

### Task 6: Closet rules and the catalog

**Files:**
- Create: `Runtime/Meta/CosmeticCatalog.cs`, `Runtime/Meta/Closet.cs`, asset `Assets/_Game/Config/CosmeticCatalog.asset` (built by `Editor/MetaAssetBuilder.cs`)
- Modify: `Runtime/Meta/Profile.cs`, `Runtime/Meta/AnalyticsEvents.cs`, `Runtime/Meta/UiStrings.cs`
- Test: `Assets/Tests/EditMode/ClosetTests.cs`

**Interfaces:**
- Produces: `enum CosmeticKind { Cat, Hat }`; `[Serializable] class CosmeticItem { string id; CosmeticKind kind; int price; string catSkin; GameObject hatPrefab; }`; `CosmeticCatalog : ScriptableObject { CosmeticItem[] items; CosmeticItem Find(string id); const string DefaultCat = "Cat"; }`
- Produces: `enum ItemState { CantAfford, Buyable, Owned, Worn }`; `static class Closet { ItemState StateOf(SaveData s, CosmeticItem item); bool TryBuy(SaveData s, CosmeticItem item); bool Wear(SaveData s, CosmeticItem item); void TakeOffHat(SaveData s); CosmeticItem WornCat(SaveData s, CosmeticCatalog c); CosmeticItem WornHat(SaveData s, CosmeticCatalog c); CosmeticItem NearestUnowned(SaveData s, CosmeticCatalog c); }` — price 0 counts as owned; `TryBuy` spends, adds to `owned`, wears.
- Produces: `Profile.BuyItem(CosmeticItem) → bool`, `Profile.WearItem(CosmeticItem) → bool`, `Profile.TakeOffHat()`.
- Produces: `AnalyticsEvents.ClosetBuy(string item, int price, int balanceAfter)` (`closet_buy`), `ClosetWear(string item)` (`closet_wear`); `UiStrings.CosmeticName(string id)`.
- Catalog contents (ids, prices): `Cat` 0, `Cat_Calico` 80, `Cat_Happy` 140; hats `PartyHat` 30, `ChefHat` 35, `Beret` 40, `StrawHat` 45, `WizardHat` 50, `Crown` 60. Hat prefabs are filled in Task 8; until then `hatPrefab` is null and the Closet hides hats with no prefab.

- [ ] **Step 1: Write failing tests:** `StateOf_DefaultCat_WornAtStart`; `StateOf_PriceAboveBalance_CantAfford`; `TryBuy_Enough_SpendsOwnsWears`; `TryBuy_OwnedItem_ReturnsFalseAndKeepsBalance`; `TryBuy_NotEnough_False`; `Wear_Unowned_False`; `TakeOffHat_ClearsHat`; `WornCat_UnknownId_FallsBackToDefault`; `WornHat_UnknownId_IsNull`; `NearestUnowned_PicksCheapestNotOwned`.
- [ ] **Step 2: Run** — FAIL.
- [ ] **Step 3: Implement** the rules, profile wrappers, analytics, strings, and the catalog asset builder.
- [ ] **Step 4: Run** — PASS.
- [ ] **Step 5: Commit** `feat: Closet rules and the cosmetic catalog`.

### Task 7: Hat spots and the wardrobe

**Files:**
- Create: `Runtime/Juice/CatWardrobe.cs`
- Modify: `Runtime/Juice/CatRoster.cs` (`IndexOf(string name)`), `Editor/CatAnimatorBuilder.cs` or `Editor/PrototypeSceneBuilder.cs` (`PlaceCats` adds `HatSpot`), `Runtime/GameBootstrap.cs` (debug cat switch goes through the wardrobe), `Runtime/AppController.cs`, `tools/blender/meshy/props.py` (`HAT_WIDTH`)
- Test: `Assets/Tests/EditMode/HatSpotTests.cs`, PlayMode `WardrobeTests`

**Interfaces:**
- Produces: a child `HatSpot` under each cat's `Head` bone: x/z at the Head bone, y at the highest bind-pose vertex weighted ≥ 0.5 to `Head`; rotation identity relative to the head.
- Produces: `CatWardrobe : MonoBehaviour { void Apply(string catSkin, GameObject hatPrefab); }` — shows that cat via `CatRoster`, parents one cached hat instance per prefab under the shown cat's `HatSpot` at local zero, scale 1, no colliders; `null` hat hides it.
- Produces: `HAT_WIDTH` in `props.py` = the smallest cat's head width (x extent of the same Head vertices), measured once and logged by the builder.

- [ ] **Step 1: Write failing tests:** `HatSpotTests.EveryCat_HasHatSpotUnderHead` (load each cat prefab from `CatAnimatorBuilder` output, find `Head`, assert a `HatSpot` child); PlayMode `Apply_WearsHatOnShownCat` (apply `Cat_Calico` + a test cube prefab → cube's parent is Calico's `HatSpot`, other cats inactive); `Apply_SamePrefabTwice_NoNewInstance`.
- [ ] **Step 2: Run** — FAIL.
- [ ] **Step 3: Implement**; rebuild the scene; `AppController` applies `Closet.WornCat/WornHat` at start and after any Closet change; the debug cat button now calls `Profile.WearItem` on the next cat (owned or not, debug only) and re-applies.
- [ ] **Step 4: Run** — PASS. Snapshot each cat with a placeholder cube `--skin Cat_Calico` etc. and check the spot sits on the crown of the head on all three.
- [ ] **Step 5: Commit** `feat: cats get a hat spot; the worn cat and hat show in game`.

### Task 8: Six hats (Meshy)

**Files:**
- Create: `tools/blender/meshy/HATS.md` (prompts, task ids, credits), hat GLBs under `download-assets/ai/hats/<Name>/model.glb` (not in git), `Assets/_Game/Art/Generated/Hats/<Name>.fbx` + textures (LFS)
- Modify: `tools/blender/meshy/props.py` (`HATS` dict), `tools/blender/build.sh` (`meshy-hats`), Blender tests, `docs/asset-licenses.md`, `Editor/MetaAssetBuilder.cs` (hat prefabs into the catalog)

**Interfaces:**
- Consumes: `HAT_WIDTH` (Task 7), catalog ids (Task 6).
- Produces: `HatRow(glb, budget)` rows for `ChefHat`, `Beret`, `StrawHat`, `WizardHat`, `Crown`; `PartyHat` reuses `download-assets/ai/bonus/birthday/PartyHat/model.glb`. Export: base centred on the origin at z = 0, widest x/y extent == `HAT_WIDTH`, own Meshy texture (like the cats), ≤ 800 triangles.

- [ ] **Step 1: Write the failing Blender test** `test_hats`: every `HATS` export's width is `HAT_WIDTH ± 1%`, its lowest point at z = 0 ± 1 mm, centred within 2 mm, triangles ≤ budget.
- [ ] **Step 2: Run** `tools/blender/build.sh --tests` — FAIL.
- [ ] **Step 3: Generate** the five hats with the `meshy-3d-agent:meshy-3d-generation` skill (low-poly, cartoon, one hat alone, no head, flat underside), saving GLBs under `download-assets/ai/hats/`; log each task id and credits in `HATS.md`. Stop and ask the owner if the running total nears 290 credits.
- [ ] **Step 4: Implement** the `meshy-hats` build target and run `tools/blender/build.sh meshy-hats`; add licence rows; rebuild the catalog so each hat item has its prefab.
- [ ] **Step 5: Run** Blender tests and `ArtCheck` (import) — PASS. Snapshot each hat on each cat (`--hat <id> --skin …`) and look: no hat floats or sinks into the head.
- [ ] **Step 6: Commit** `feat: six Meshy hats for the Closet` (GLBs stay out of git).

### Task 9: The Closet screen

**Files:**
- Create: `Runtime/UI/ClosetPanel.cs`, `Editor/ClosetSceneParts.cs`
- Modify: `Runtime/UI/HomeScreen.cs`, `Runtime/AppController.cs`, `Runtime/Meta/UiStrings.cs`, `Editor/MetaSceneParts.cs`, `Editor/PrototypeSceneBuilder.cs`, `Editor/Snapshot.cs`

**Interfaces:**
- Consumes: `Closet`, `CosmeticCatalog`, `CatWardrobe.Apply`, `Profile.BuyItem/WearItem/TakeOffHat`.
- Produces: `HomeScreen.Show(..., int starBalance, Action onCloset)`; `ClosetPanel.Show(CosmeticCatalog c, SaveData s, UiStrings str, Action<CosmeticItem> onTryOn, Action<CosmeticItem> onBuy, Action<CosmeticItem> onWear, Action onTakeOffHat, Action onClose)` and `Refresh(SaveData s)`.
- Produces: `UiStrings.closet = "Closet"`, `catsTab = "Cats"`, `hatsTab = "Hats"`, `buy = "Buy"`, `wear = "Wear"`, `worn = "Worn"`, `takeOff = "Take off"`, `buyConfirmFormat = "Buy {0} for {1}★?"`.

- [ ] **Step 1: Write the failing PlayMode test** `Closet_BuyThenClose_KeepsPurchaseAndWear`: give 100★, open Closet, buy `Cat_Calico` through the panel's handler, close → `owned` contains it, `wornCat == "Cat_Calico"`, balance 20; `Closet_TryOnThenClose_RestoresWorn`: try on `Crown` unowned, close → wardrobe shows no hat.
- [ ] **Step 2: Run** — FAIL.
- [ ] **Step 3: Implement**: notebook panel over the lower ~55% of the screen (cat stays visible above), balance at the top, two tabs, a card grid with each item's state; tapping a card tries it on; its button buys (with the confirm popup), wears, or reads Worn; hats tab has Take off. Home gets the Closet button with the balance. Buttons lock against double taps like `ResultPanel`. Report `ClosetBuy`/`ClosetWear`.
- [ ] **Step 4: Run** — PASS. Snapshot `--screen closet` at the three sizes; cat visible above the panel.
- [ ] **Step 5: Commit** `feat: the Closet screen sells cats and hats for stars`.

### Task 10: Reminder plan

**Files:**
- Create: `Runtime/Meta/ReminderPlan.cs`
- Modify: `Runtime/Meta/AppConfig.cs`, `Runtime/Meta/UiStrings.cs`
- Test: `Assets/Tests/EditMode/ReminderPlanTests.cs`

**Interfaces:**
- Produces: `readonly struct Reminder { DateTime FireAt; string Text; }`; `readonly struct ReminderContext { bool IsOn; bool IsAllowed; bool IsAdShowing; string NearItemName; int StarsShort; }`; `static class ReminderPlan { IReadOnlyList<Reminder> Build(DateTime nowLocal, ReminderContext ctx, AppConfig cfg, UiStrings s); }`
- Produces: `AppConfig.reminderDelayHours = {24, 72, 168}`, `quietStartHour = 22`, `quietEndHour = 9`, `quietMoveToHour = 10`, `reminderReachStars = 30`; `UiStrings.reminderNearItemFormat = "You're {0}★ from the {1}!"`, `reminderCatLines = { "Your cat has its eye on that mug…", "The desk looks far too tidy.", "Something on the desk needs knocking over." }`, `reminderTitle = "Kitty Knockout"`.

- [ ] **Step 1: Write failing tests:** `Build_Daytime_ThreeAtDelays` (now 14:00 → 14:00 +1 d, +3 d, +7 d); `Build_LandsAt2330_MovesToNext10`; `Build_LandsAt0300_MovesTo10SameDay`; `Build_TwoOnSameDay_KeepsFirst`; `Build_Off_IsEmpty`; `Build_NotAllowed_IsEmpty`; `Build_WhileAdShowing_IsEmpty`; `Text_NearItemWithinReach_UsesFormat` (StarsShort 12, "Chef hat"); `Text_NoItemOrTooFar_UsesCatLine` (StarsShort 40 > 30).
- [ ] **Step 2: Run** — FAIL.
- [ ] **Step 3: Implement** (cat line picked by `FireAt.DayOfYear % lines.Length`).
- [ ] **Step 4: Run** — PASS.
- [ ] **Step 5: Commit** `feat: reminder schedule with quiet hours`.

### Task 11: Notifications on the phone

**Files:**
- Create: `Runtime/Notifications/INotificationService.cs`, `AndroidNotificationService.cs` (`#if UNITY_ANDROID && !UNITY_EDITOR`), `NullNotificationService.cs`, `Runtime/ReminderScheduler.cs`
- Modify: `Runtime/Game.Runtime.asmdef` (reference `Unity.Notifications.Android`), `Editor/ReleaseSettings.cs` (package settings), `Runtime/AppController.cs`, `Runtime/UI/PausePanel.cs`, `Runtime/Meta/Profile.cs` (`SetReminders(bool)`, `MarkReminderAsked()`), `Runtime/Meta/AnalyticsEvents.cs`, `Runtime/Meta/UiStrings.cs`, `Editor/MetaSceneParts.cs`
- Test: `Assets/Tests/EditMode/ReminderSchedulerTests.cs` (with a fake service)

**Interfaces:**
- Produces: `interface INotificationService { bool IsAllowed { get; } void RequestPermission(Action<bool> done); void CancelAll(); void Schedule(Reminder r); bool LaunchedFromReminder { get; } }`.
- Produces: `sealed class ReminderScheduler { ReminderScheduler(INotificationService svc, Profile profile, CosmeticCatalog c, AppConfig cfg, UiStrings s, Func<DateTime> now); void OnLeave(bool isAdShowing); void OnReturn(bool isAdShowing); void OnWin(); void SetOn(bool on); }` — `OnLeave`: `CancelAll` then schedule `ReminderPlan.Build`; `OnReturn`: `CancelAll` unless the ad owns the pause; `OnWin`: first time and not yet asked → `RequestPermission`, `MarkReminderAsked`; `SetOn(false)` cancels.
- Produces: `AnalyticsEvents.ReminderOpened()` (`reminder_opened`); `UiStrings.reminders = "Reminders"`, `remindersDenied = "Turn on notifications for Kitty Knockout in your phone's settings."`; `PausePanel` gains a Reminders switch through `Bind(…, Action<bool> onReminders)`.

- [ ] **Step 1: Write failing tests** with a fake service: `OnLeave_SchedulesPlan`; `OnLeave_WhileAdShowing_SchedulesNothing`; `OnReturn_CancelsAll`; `OnReturn_WhileAdShowing_KeepsPending`; `OnWin_FirstTime_AsksOnce` (second win doesn't ask); `SetOn_False_Cancels`.
- [ ] **Step 2: Run** — FAIL.
- [ ] **Step 3: Add the package** (`unity command package_add com.unity.mobile.notifications --caller plugin --skill unity:using-unity`, wait for `editor_status`), then implement: Android channel `reminders` (default importance), small icon `icon_reminder` (white silhouette from the app icon, added via the package's drawable settings in `ReleaseSettings`), reschedule-on-restart on; iOS and editor use `NullNotificationService` (logs in editor). `AppController` calls `OnLeave` from `OnApplicationPause(true)`/`OnApplicationQuit`, `OnReturn` from start and `OnApplicationPause(false)`, `OnWin` after a win; reports `ReminderOpened` at start when `LaunchedFromReminder`. Pause switch: on → if not allowed, show `remindersDenied`.
- [ ] **Step 4: Run** tests — PASS; `tools/unity/build.sh android` (dev APK) and `tools/unity/build.sh ios` both succeed.
- [ ] **Step 5: Commit** (including `Packages/manifest.json`, `packages-lock.json` and changed ProjectSettings) `feat: local reminder notifications on Android`.

### Task 12: Debug tools, docs and the full check

**Files:**
- Modify: `Runtime/UI/DebugTuningPanel.cs` / `DebugMetaButtons.cs`, `Editor/Snapshot.cs` (finish `--hat`), `CLAUDE.md`, `docs/superpowers/specs/2026-12-18-stars-closet-reminders-design.md` (status: built)

- [ ] **Step 1: Add debug buttons:** +100★ (`Profile.AddStars(100)`), Reset stars (`Profile.ResetStars()`), Unlock Closet (new `Profile.OwnAll(IEnumerable<string> ids)` adds every catalog id to `owned`), Test reminder in 10 s (schedules one `Reminder` at now + 10 s through the service).
- [ ] **Step 2: Update `CLAUDE.md`:** Layout (`StarTable`, `Closet`, `ReminderPlan`, `Notifications/`, `CatWardrobe`), Tool routing (after the playtest bot, run `Smash/Build Star Table`; `build.sh meshy-hats`; snapshot `--screen closet|levels`, `--hat <id>`), and the goal line (stars, Closet, reminders ship in v1.0.0).
- [ ] **Step 3: Run everything:** `tools/unity/batch-tests.sh editmode --coverage` (≥ 80% for `Game.Core`, `Game.Levels`), `tools/unity/batch-tests.sh playmode`, `tools/blender/build.sh --tests` — all PASS.
- [ ] **Step 4: Emulator walk-through** with `tools/unity/build.sh android`: fresh install → win level 1 (stars fill, permission asked) → double offer with a test ad → Closet buy Calico + Party hat → level picker replay of level 1 → background the app and check `adb shell dumpsys notification` lists the scheduled reminders → test reminder fires and opens the app.
- [ ] **Step 5: Commit** `chore: debug tools and docs for stars, Closet and reminders`.

### Task 13: Owner checkpoint (stars feel and prices)

- [ ] **Step 1:** Ask the owner to play about five levels per room on the phone (dev build) and say whether 3★ feels earned and whether prices feel right.
- [ ] **Step 2:** Tune only `AppConfig.threeStarFloor` / the formula numbers and `CosmeticCatalog` prices from their answer; re-run `Smash/Build Star Table` and the EditMode suite.
- [ ] **Step 3: Commit** `chore: tune star thresholds and Closet prices after owner check`.
