# Honest Stacks, Impact Breaking and Chain Combos Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** No prop rests on a round top in any of the 300 levels; breakable props break on any hard enough hit with a
reaction per material; close breaks form a celebrated chain.

**Architecture:** Pure rules in `Core/` (`StackRule`, `BreakRule` extension, `ChainCounter`) driven by EditMode
tests; props learn a `PropMaterial` and `hasFlatTop` through `PropSpec` (written by the prop builders);
`DeskObject` applies the impact rule; Juice listens to `GameEvents` for material reactions and the combo
(`ComboFeedback`, `SlowMo`). Flagged levels are re-laid out in their `Room<N>Layouts` builders and re-balanced with
the playtest bot.

**Tech Stack:** Unity 6000.6 URP, C#, NUnit EditMode/PlayMode, Blender (fracture sets), project shell tools in `tools/unity/`.

**Spec:** `docs/superpowers/specs/2026-12-12-honest-stacks-and-breaking-design.md`

## Global Constraints

- Work in `/Users/ryoshou/smash-it-rooms` on branch `feat/honest-stacks`. Never touch `/Users/ryoshou/smash-it-game`
  (another session owns it).
- Frozen feel: don't change existing ShotTuning defaults, ball physics, camera, pouch, keycap colliders/masses,
  Room 1 layouts, back desk position. New fields only.
- Every gameplay number in `ShotTuning` (break speeds); feel numbers in `JuiceConfig` (chain, slow-mo, effects).
- Gameplay never references `Juice/`. No allocations in `Update`/`FixedUpdate`. No `Find`/`FindObjectOfType`.
- Never hand-edit `.unity/.prefab/.asset/.meta`; regenerate with `tools/unity/run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild`
  (editor closed), then `git checkout -- Assets/_Game/Animation/Cat.controller Assets/_Game/Prefabs/` only if those
  show churn unrelated to the task.
- Tests: `tools/unity/test-filter.sh EditMode "<regex>"` while iterating; full `tools/unity/batch-tests.sh editmode`
  and `playmode` at task ends that say so. Compile errors land in `Logs/filter-batch.log`.
- Commits: `git commit -q -F -` with a conventional message ending in
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. No `--no-verify`.
- Anti-goals: no break on a light touch (below `propImpactMinSpeed`); a full-power ball hit must not break plates,
  ceramic or firm food in place; effects fade (pieces ~2 s, stains ~4 s) and are pooled and capped.

## Review Focus

1. Pause during slow-motion: `AppController` sets `Time.timeScale = 0`; `SlowMo` ending must not resume a paused
   game (and resuming from pause must not leave the game slow). Test in Task 7.
2. Round end pops leftovers (`LevelSpawner.PopRemaining`) which raise `Broke`: they must not count as a chain or
   trigger slow-mo/cheer. Test in Task 7.
3. A prop breaking on the desk in the same step it is cleared must be counted once (existing latch) — keep
   `DeskObject.Break`'s guard; PlayMode test in Task 4 asserts `TargetsRemaining` drops by exactly 1.
4. Props resting against each other at spawn (settling contacts, sub-`propImpactMinSpeed`) must never break —
   PlayMode test in Task 4 spawns a stacked level and waits 2 s with no shot: zero breaks.
5. Level restart / next level mid-slow-mo leaves `Time.timeScale` at 1 — Task 7 test.

---

### Task 1: Prop material and flat-top data

**Files:**
- Create: `Assets/_Game/Scripts/Runtime/Core/PropMaterial.cs`
- Modify: `Assets/_Game/Scripts/Runtime/Levels/PropSpec.cs`, `Assets/_Game/Scripts/Editor/PropPrefabBuilder.cs`,
  `KitchenPropSources.cs`, `RoomPropSources.cs`, `MorePropSources.cs` (every place a `PropSpec` is built)
- Test: `Assets/Tests/EditMode/PropMaterialCatalogTests.cs`

**Interfaces:**
- Produces: `enum Game.Core.PropMaterial { Ceramic, Glass, SoftFood, FirmFood, Paper, Toy, Wood, Metal }`;
  `PropSpec.propMaterial` (PropMaterial), `PropSpec.hasFlatTop` (bool). (`PropSpec.material` is already the
  PhysicsMaterial — don't rename it.)

- [ ] **Step 1: Write the failing test** — loads the generated `PropCatalog` like `CatalogTests` does and asserts:

```csharp
[TestCase(PropKind.Tomato, false)] [TestCase(PropKind.Apple, false)] [TestCase(PropKind.Onion, false)]
[TestCase(PropKind.Potato, false)] [TestCase(PropKind.Lettuce, false)] [TestCase(PropKind.Grapes, false)]
[TestCase(PropKind.Pumpkin, false)] [TestCase(PropKind.JackOLantern, false)] [TestCase(PropKind.Skull, false)]
[TestCase(PropKind.CreamPuff, false)] [TestCase(PropKind.Egg, false)] [TestCase(PropKind.Muffin, false)]
[TestCase(PropKind.Cupcake, false)] [TestCase(PropKind.Bread, false)] [TestCase(PropKind.Baguette, false)]
[TestCase(PropKind.Croissant, false)] [TestCase(PropKind.GameController, false)] [TestCase(PropKind.Burger, false)]
[TestCase(PropKind.Keycap1u, true)] [TestCase(PropKind.Book, true)] [TestCase(PropKind.Die, true)]
[TestCase(PropKind.ToyBlock, true)] [TestCase(PropKind.Crate, true)] [TestCase(PropKind.Plate, true)]
[TestCase(PropKind.Bowl, true)] [TestCase(PropKind.CookieTin, true)] [TestCase(PropKind.WaffleStack, true)]
[TestCase(PropKind.Cheese, true)] [TestCase(PropKind.Donut, true)] [TestCase(PropKind.Macaron, true)]
[TestCase(PropKind.SodaCan, true)] [TestCase(PropKind.Mug, true)] [TestCase(PropKind.Pillow, true)]
public void Kind_HasFlatTop_AsTheSpecLists(PropKind kind, bool flat) => Assert.AreEqual(flat, Catalog().Get(kind).hasFlatTop);

[TestCase(PropKind.Mug, PropMaterial.Ceramic)] [TestCase(PropKind.WineGlass, PropMaterial.Glass)]
[TestCase(PropKind.Tomato, PropMaterial.SoftFood)] [TestCase(PropKind.Cupcake, PropMaterial.SoftFood)]
[TestCase(PropKind.CreamPuff, PropMaterial.SoftFood)] [TestCase(PropKind.Bread, PropMaterial.FirmFood)]
[TestCase(PropKind.Pumpkin, PropMaterial.FirmFood)] [TestCase(PropKind.Book, PropMaterial.Paper)]
[TestCase(PropKind.MenuCard, PropMaterial.Paper)] [TestCase(PropKind.Keycap1u, PropMaterial.Toy)]
[TestCase(PropKind.ToyBlock, PropMaterial.Wood)] [TestCase(PropKind.Crate, PropMaterial.Wood)]
[TestCase(PropKind.SodaCan, PropMaterial.Metal)] [TestCase(PropKind.StockPot, PropMaterial.Metal)]
public void Kind_HasMaterial(PropKind kind, PropMaterial material) => Assert.AreEqual(material, Catalog().Get(kind).propMaterial);

[Test] public void EveryKind_IsInTheCatalog() // every PropKind value has a spec (guards new kinds missing data)
```

- [ ] **Step 2: Run** `tools/unity/test-filter.sh EditMode "PropMaterialCatalog"` — Expected: compile FAIL (no `PropMaterial`).
- [ ] **Step 3: Implement** the enum, the two `PropSpec` fields, and set both on every kind in the builders.
  Flat-top and material for kinds not in the test follow the spec's §1 lists; for unlisted kinds use the obvious
  material (tins/cans/pots/lantern/thermos Metal; jars/bottles/hourglass/milk bottle Glass; dishes/teapot/pots/
  skull candle Ceramic; candles Wood; meeples/pawns/dominoes/board houses/pillows/parcels/gem dice Toy). Rebuild with `run-method.sh ...PrototypeSceneBuilder.Rebuild`.
- [ ] **Step 4: Run** the filter again — Expected: PASS. Then `batch-tests.sh editmode` — Expected: all pass.
- [ ] **Step 5: Commit** `feat: props know their material and whether they have a flat top`

### Task 2: StackRule

**Files:**
- Create: `Assets/_Game/Scripts/Runtime/Levels/StackRule.cs`
- Test: `Assets/Tests/EditMode/StackRuleTests.cs`

**Interfaces:**
- Consumes: `PropSpec.size`, `PropSpec.hasFlatTop` (Task 1); `PropPlacement` (basePosition is bottom-face centre, desk-relative).
- Produces: `readonly struct StackViolation(int topIndex, int baseIndex)`;
  `static IReadOnlyList<StackViolation> StackRule.FindRoundSupports(IReadOnlyList<PropPlacement> props, Func<PropKind, PropSpec> spec)`;
  `const float StackRule.RestTolerance = 0.02f`.

Rule: placement A rests on B when same `desk`, A.base.y > 0.005, B.base.y + B.size.y is within `RestTolerance` of
A.base.y, and their x/z footprints (size.x × size.z, ignore yaw) overlap. If A rests on any B that isn't flat, that
pair is a violation. A resting on several flat props (a bridge) is fine.

- [ ] **Step 1: Write failing tests** with a fake spec function:
  `TomatoOnTomato_IsAViolation`, `TomatoOnPlate_IsFine`, `PlateOnTwoBooks_IsFine`,
  `PropOnRoundOnTheOtherDesk_IsFine` (same x/z, desk 1 vs 0), `PropBesideARoundProp_IsFine` (touching footprints
  don't count: no overlap when edges only meet), `FloatingPropWithNothingUnder_IsFine`.
- [ ] **Step 2: Run** `test-filter.sh EditMode "StackRule"` — Expected: compile FAIL.
- [ ] **Step 3: Implement.** Plain loops, no LINQ needed.
- [ ] **Step 4: Run** — Expected: 6/6 PASS.
- [ ] **Step 5: Commit** `feat: StackRule finds props resting on round tops`

### Task 3: Impact break rule and break speeds

**Files:**
- Modify: `Assets/_Game/Scripts/Runtime/Core/BreakRule.cs`, `Core/ShotTuning.cs`
- Test: `Assets/Tests/EditMode/BreakRulesTests.cs` (extend)

**Interfaces:**
- Produces: `float ShotTuning.BreakSpeed(PropMaterial m)` (returns `float.PositiveInfinity` for Paper, Toy, Wood,
  Metal: they only break on the floor, as today, Paper into scraps);
  new public fields `glassBreakSpeed = 3.0f`, `ceramicBreakSpeed = 4.5f`, `softFoodBreakSpeed = 2.5f`,
  `firmFoodBreakSpeed = 4.5f`;
  `static bool BreakRule.ImpactBreaks(BreakMode mode, bool isBroken, float relativeSpeed, float breakSpeed, float minSpeed)`
  → true when mode is Pop/Shatter/Splash, not broken, `relativeSpeed >= minSpeed` and `relativeSpeed >= breakSpeed`.

The starting speeds are the builder's first guess, tuned in Task 9 so a full-power direct ball hit (read the ball's
max launch speed from ShotTuning) breaks Glass and SoftFood but not Ceramic or FirmFood; record the final values.

- [ ] **Step 1: Failing tests:** `ImpactBreaks_AtTheBreakSpeed`, `ImpactBreaks_NotBelowIt`,
  `ImpactBreaks_NeverBelowMinSpeed_EvenIfBreakSpeedIsLower`, `ImpactBreaks_NeverForNoneOrBurst`,
  `ImpactBreaks_NotWhenAlreadyBroken`, `BreakSpeed_IsInfinite_ForPaperToyWoodMetal`,
  `FullPowerBall_BreaksGlassAndSoftFood_NotCeramicOrFirmFood` (uses the ShotTuning asset's max launch speed).
- [ ] **Step 2: Run** `test-filter.sh EditMode "BreakRules"` — Expected: compile FAIL.
- [ ] **Step 3: Implement.** Add the fields with tooltips under a "Breaking" header; `ShotTuningAssetTests`/`DefaultsTests`
  may need the new defaults — set the asset values through a temporary editor method run with `run-method.sh`, then delete it.
- [ ] **Step 4: Run** — Expected: PASS; `batch-tests.sh editmode` all pass.
- [ ] **Step 5: Commit** `feat: props break on hard enough hits, per material`

### Task 4: Props break on impact in play

**Files:**
- Modify: `Runtime/World/DeskObject.cs`, `Runtime/World/LevelSpawner.cs`, `Runtime/Core/GameEvents.cs`
- Test: `Assets/Tests/PlayMode/ImpactBreakPlayTests.cs`

**Interfaces:**
- Consumes: Task 1 `PropSpec.propMaterial`, Task 3 `BreakRule.ImpactBreaks`, `ShotTuning.BreakSpeed`.
- Produces: `DeskObject.Init(..., BreakMode mode, PropMaterial material, bool splashOnTouch, GameEvents events)`;
  `DeskObject.Material`; `GameEvents.PropImpact` becomes `Action<PropKind, PropMaterial, Vector3, float>` and
  `RaisePropImpact(PropKind, PropMaterial, Vector3, float)` (update `PropFeedback` and every subscriber).

Behaviour in `OnCollisionEnter`: after raising the impact, if `ImpactBreaks(BreakMode, IsBroken, speed,
tuning.BreakSpeed(Material), tuning.propImpactMinSpeed)` break at `contact.point` for Splash, else `Body.position`.
Food that breaks via impact: SoftFood props get `BreakMode.Splash` (spawn the `Squash` component as the Kitchen
props had it — check `KitchenPropSources` for how Splash props were set up before 2026-11-12 and restore that set-up
for SoftFood kinds only); FirmFood keeps Pop (chunks come in Task 5). The floor rule stays as it is.

- [ ] **Step 1: Failing PlayMode tests** (spawn props with `LevelSpawner` on a one-desk test level as existing
  PlayMode tests do): `Tomato_DroppedOntoAPlate_FromHalfAMetre_Breaks`, `ToyBlock_DroppedTheSameWay_StaysWhole`,
  `Plate_HitByAFullPowerBall_StaysWhole`, `WineGlass_HitByAFullPowerBall_Breaks`,
  `StackedLevel_LeftAlone_TwoSeconds_NothingBreaks` (Review Focus 4),
  `TargetBreakingOnTheDesk_CountsOnce` (Review Focus 3).
- [ ] **Step 2: Run** `tools/unity/batch-tests.sh playmode` (filter if the script supports it) — Expected: new tests FAIL.
- [ ] **Step 3: Implement.** Rebuild the scene.
- [ ] **Step 4: Run** — Expected: new tests PASS, whole PlayMode suite passes.
- [ ] **Step 5: Commit** `feat: props break where they are hit hard enough`

### Task 5: Reactions per material

**Files:**
- Create: `Runtime/Juice/MaterialFx.cs` (ScriptableObject: per `PropMaterial` a hit `ParticleSystem`, a hit
  `SoundSet`, min speed), `Editor/MaterialFxBuilder.cs`
- Modify: `Runtime/Juice/PropFeedback.cs`, `Editor/VfxBuilder.cs`, `tools/blender/fracture_sets.py`,
  the Pumpkin/JackOLantern specs (BreakMode.Shatter with their broken prefabs), `JuiceConfig.cs`
- Test: `Assets/Tests/EditMode/MaterialFxTests.cs`

**Interfaces:**
- Consumes: Task 4 `PropImpact(kind, material, point, speed)`.
- Produces: `bool MaterialFx.TryGet(PropMaterial m, out MaterialReaction r)`; `JuiceConfig.materialFxPerKind = 4`.

Reactions (spec §3): Ceramic/Glass keep their shatter (pieces + shard puff); SoftFood splat burst + stain (existing
splash VFX and `Squash`); FirmFood crumbs + 3–6 chunk particles (mesh particles, colour from the kind's break VFX
colour); Paper scraps; Toy/Wood chips + knock sound on hits ≥ min speed; Metal dent clank + dust. Hit reactions go
through the existing `RateGate`/voice limits. Pumpkin and jack-o'-lantern get 6–8 chunk fracture sets in
`fracture_sets.py` (run `tools/blender/build.sh --tests` then the build), so they Shatter.

- [ ] **Step 1: Failing tests:** `EveryMaterial_HasAReaction`, `Pumpkin_And_JackOLantern_HaveBrokenSets`
  (catalog variants have `brokenPrefab`), `MaterialReactions_UsePooledVfx` (each reaction's ParticleSystem is
  registered with the VfxPool prewarm list — follow `PropFeelLibraryTests`).
- [ ] **Step 2: Run** `test-filter.sh EditMode "MaterialFx"` — Expected: FAIL.
- [ ] **Step 3: Implement**, rebuild, and look: `tools/unity/snapshot.sh /tmp/x.png 28 --break` and levels 186, 231, 101.
- [ ] **Step 4: Run** filter + `batch-tests.sh editmode` — Expected: PASS. Add rows to `docs/asset-licenses.md` for new generated files.
- [ ] **Step 5: Commit** `feat: every material reacts to hits and breaks its own way`

### Task 6: ChainCounter

**Files:**
- Create: `Runtime/Core/ChainCounter.cs`
- Modify: `Runtime/Juice/JuiceConfig.cs`
- Test: `Assets/Tests/EditMode/ChainCounterTests.cs`

**Interfaces:**
- Produces: `sealed class ChainCounter(float windowSeconds, int slowMoAt)` with `void BeginShot()`,
  `void EndShot()`, `int OnBreak(float time)` (returns the chain length after this break, 0 when no shot is
  running), `bool TakeSlowMo()` (true once per shot, the first time length reaches `slowMoAt`), `int Length`.
  `JuiceConfig`: `chainWindowSeconds = 0.6f`, `chainSlowMoAt = 4`, `slowMoSeconds = 0.4f`, `slowMoScale = 0.5f`,
  `chainPitchStep = 0.06f`, `chainPitchMax = 1.4f`.

- [ ] **Step 1: Failing tests:** `FirstBreak_IsChainOfOne`, `BreakWithinWindow_Extends`, `BreakAfterWindow_StartsAgainAtOne`,
  `NoShotRunning_ReturnsZero` (Review Focus 2), `SlowMo_FiresOncePerShot_AtTheThreshold`, `EndShot_ResetsLength`.
- [ ] **Step 2: Run** `test-filter.sh EditMode "ChainCounter"` — Expected: compile FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** — Expected: 6/6 PASS.
- [ ] **Step 5: Commit** `feat: ChainCounter groups breaks that follow each other`

### Task 7: Combo feedback and slow-motion

**Files:**
- Create: `Runtime/Juice/ComboFeedback.cs`, `Runtime/Juice/SlowMo.cs`
- Modify: `Runtime/Juice/CatReactions.cs` (public `Cheer()` firing the existing cheer take once),
  `Runtime/Juice/PropFeedback.cs` (break pitch × `1 + (length-1) * chainPitchStep`, capped), `AppController.cs`
  (pause/resume and level load call `SlowMo.Cancel()`), scene wiring in `PrototypeSceneBuilder`
- Test: `Assets/Tests/PlayMode/ComboPlayTests.cs`

**Interfaces:**
- Consumes: Task 6 `ChainCounter`; `GameEvents.Fired` (BeginShot), `ShotResolved` and `RoundEnded` (EndShot), `Broke`.
- Produces: `SlowMo.Play(float seconds, float scale)`, `SlowMo.Cancel()`, `bool SlowMo.IsActive`.
  `SlowMo` runs on unscaled time, sets `Time.timeScale` and `Time.fixedDeltaTime` scaled with it, and on end only
  restores 1 if `Time.timeScale` still equals the scale it set (pause owns 0).
  `ComboFeedback` shows a pooled world-space "×N" label (TextMeshPro, UiStyle font) at the break point from N = 2.

- [ ] **Step 1: Failing PlayMode tests:** `ToppledStackOfThree_ShowsAChainOfThree`,
  `PauseDuringSlowMo_StaysPaused_AndResumesAtFullSpeed` (Review Focus 1),
  `RoundEndPops_DoNotChain` (Review Focus 2), `RestartDuringSlowMo_LeavesTimeAtOne` (Review Focus 5).
- [ ] **Step 2: Run** `batch-tests.sh playmode` — Expected: new tests FAIL.
- [ ] **Step 3: Implement**, rebuild.
- [ ] **Step 4: Run** — Expected: PASS, full PlayMode suite passes.
- [ ] **Step 5: Commit** `feat: chains pop a multiplier, rise in pitch and slow down at four`

### Task 8: Re-lay out the levels that stack on round tops

**Files:**
- Modify: the `Room<N>Layouts*.cs` that the new test flags (expected Rooms 2, 5, 6, 8, 10, 12)
- Test: `Assets/Tests/EditMode/StackRuleTests.cs` (add the all-levels test)

- [ ] **Step 1: Write the failing test** `EveryLevel_HasNoPropOnARoundTop`: for every level in the game list, run
  `StackRule.FindRoundSupports` with the catalog and collect `"<level name>: <top kind> on <base kind>"`;
  `Assert.IsEmpty(list, string.Join("\n", list))`.
- [ ] **Step 2: Run** `test-filter.sh EditMode "EveryLevel_HasNoPropOnARoundTop"` — Expected: FAIL listing ~40+ levels.
- [ ] **Step 3: Re-lay out** each flagged level in its builder: put round props on the desk or on a flat base
  (plate, book, block, tin), keep the level's target count, idea and Hard/Feast slot. Room 1 must not change
  (`LevelFingerprintTests` guard it). Rebuild levels.
- [ ] **Step 4: Run** the test — Expected: PASS; `batch-tests.sh editmode` all pass except `PlaytestReportTests`
  if reports are now stale (fixed in Task 9).
- [ ] **Step 5: Commit** `fix: nothing rests on a round top in any level`

### Task 9: Re-balance with the playtest bot

**Files:** `docs/playtest/room<N>-report.*`, any layout builder whose level leaves its band, `ShotTuning` break speeds (Task 3 fields only)

- [ ] **Step 1:** Run `tools/unity/playtest-bot.sh` for all 12 rooms (editor closed). Expected: reports rewritten.
- [ ] **Step 2:** For each level outside its band, adjust its layout (or, if most levels of a material drift the same
  way, the break speed) and re-run that room with `SMASH_BOT_LEVELS`. Repeat until `PlaytestReportTests` passes.
- [ ] **Step 3:** `batch-tests.sh editmode` and `playmode` — Expected: all pass.
- [ ] **Step 4:** Update `CLAUDE.md` (Core list gains StackRule, ChainCounter; breaking now on impact per material)
  and the final break speeds in the spec's "Left to the builder" section.
- [ ] **Step 5: Commit** `chore: re-balance all rooms for impact breaking`
