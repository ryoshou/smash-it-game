# Meshy Standing Cat Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the sitting cat with a standing two-legged Meshy cat, rigged and animated by Meshy, that sits on the floor at rest and boxes, cheers, dances and stomps with play.

**Architecture:** Meshy makes the model, the rig and every take (CLI 0.4.0). A new Blender script joins the takes onto one armature, recolours to the shared atlas and exports `Cat.fbx`. In Unity, a plain-C# posture clock decides sit-down and doze, `CatReactions` maps `GameEvents` onto Animator bools/triggers, and `CatAnimatorBuilder` builds the state machine.

**Tech Stack:** Meshy CLI 0.4.0 (`npm exec --yes --package=meshy-cli@0.4.0 -- meshy`), Blender 4 headless Python, Unity 6000.6 (NUnit EditMode/PlayMode).

**Spec:** `docs/superpowers/specs/2026-12-12-meshy-standing-cat-design.md`

## Global Constraints

- Art rules (`ArtCheck`): ≤ 8,000 triangles (build to 7,500), one atlas material (TinyTreats), UVs inside atlas cells.
- Meshy rigging: textured model, at most 300,000 faces, A-pose. Animate: ≤ 10 actions per request, 3 credits each.
- Budget: about 90–120 credits; any rerun or stage beyond this plan needs the owner's OK first. Exit 9 stops all paid work.
- Owner checkpoints: picks the concept image (Task 1), OKs the move list from the catalog GIFs (Task 1), judges snapshots (Task 5).
- No new packages; scene/prefabs only via `PrototypeSceneBuilder.Rebuild`; shot feel, camera, slingshot frozen.
- Meshy source files go in `download-assets/ai/cat/2026-12-12/` (git-ignored); `Cat.fbx` via Git LFS; licence row required.
- Every Meshy business command takes `--output-schema v1 --format json --no-update-check`; submit with `create --async`, then `wait`.

## Review Focus

- A pull while the cat is dozing or mid sit-down must still reach Guard, never freeze in Sit. → Task 3 test `Tick_AfterStandWhileDozing_RestartsFromStanding`, Task 4 PlayMode `PullWhileSitting_ReachesGuard`.
- A shot fired without a pull (`FireForTest`, and fast flicks) must stand the cat up and cheer. → Task 4 `Fired_FromSitting_CatCheers`.
- Releasing the pull without firing must let the cat sit down again later, not leave it standing forever. → Task 3 `Tick_PullReleasedWithoutShot_SitsAfterDelay`.
- A take whose root drifts (stand-up, dance, stomp) would walk the cat over the slingshot. → Task 2 `test_takes_play_in_place`.
- Round end arriving while the ball still flies must stop the cheer loop. → Task 4 `RoundWon_WhileCheering_CatDances`.

---

### Task 1: Meshy assets (model, rig, takes)

**Files:**
- Create: `download-assets/ai/cat/2026-12-12/` (concepts, `rigged.glb`, `take_<Name>.glb`; not in git)
- Modify: `tools/blender/cat/PROMPT.md` (rewrite for the standing cat: prompts, task ids, action ids, credits used)

**Interfaces:**
- Produces: `download-assets/ai/cat/2026-12-12/rigged.glb` and one `take_<Name>.glb` per take, `<Name>` ∈ {Sit, StandUp, Guard, Cheer, Celebrate, Dance, Annoyed, SitDown, Doze, Idle}. Takes from the rig's own bundle (walking) are not needed.

- [ ] **Step 1:** `meshy balance` ≥ 150. Generate 3 concept images (`text-to-image`, GPT Image) with the spec §1 prompt: chunky cartoon orange cat, cream muzzle/chest/paws, big head and dark eyes, standing on two legs, full body, front view, A-pose, plain white background, flat colours, toy-like. Save them in the folder and show them to the owner. **Stop until the owner picks one.**
- [ ] **Step 2:** `image-to-3d create --image-url <picked> --model-type smart-topology --target-polycount 10000 --should-texture true --pose-mode a-pose --target-formats glb`. Wait, download, render a preview (front + side) in Blender, check: textured, two legs apart, arms clear of the body, ≤ 300,000 faces (`meshy inspect faces`). If smart-topology fails or is untextured, fall back to `--model-type standard` (texture on, a-pose), then `remesh --target-polycount 10000`, and re-check the texture survived.
- [ ] **Step 3:** `rigging create --input-task-id <textured id> --height-meters 1.0`. Wait; download `result.rigged_character_glb_url` → `rigged.glb`.
- [ ] **Step 4:** Shortlist one catalog action per take (spec §4 table; `animation-catalog list --search …`). Sit, Doze and the end of SitDown must be the same floor pose; StandUp must start from it. Show the owner the names and `preview_url` GIFs. **Stop until the owner OKs the list.**
- [ ] **Step 5:** `animate create --rig-task-id <rig id> --action-id <id>` per take (or batched ≤ 10), wait, download each `result.animation_glb_url` → `take_<Name>.glb`.
- [ ] **Step 6:** Rewrite `PROMPT.md`: prompts, chosen image, every task id, action id per take, `consumed_credits` per task and total.
- [ ] **Step 7: Commit** `tools/blender/cat/PROMPT.md` — `docs: Meshy standing cat sources`.

### Task 2: Blender build of the rigged cat

**Files:**
- Create: `tools/blender/cat/build_rigged.py`
- Create: `tools/blender/tests/test_build_rigged.py`
- Modify: `tools/blender/build.sh` (target `cat-rig` → `run tools/blender/cat/build_rigged.py --out "$out"`; drop `cat` and `cat-ai`)
- Delete: `tools/blender/cat/{cleanup.py,actions.py,rig.py,build_cat.py,blockout.py,landmarks_ai.json,landmarks_blockout.json}` and `tools/blender/tests/test_cleanup.py`, after moving what's reused

**Interfaces:**
- Consumes: Task 1 files; from `cleanup.py` (moved into `build_rigged.py`): `_import`, `_weld`, `_decimate`, `_texture`, `_sample_cells`, `recolour`, `smooth_cells`, `_triangulate`, `_repaint`, `TRIANGLE_BUDGET = 7500`, `RECOLOUR`.
- Produces: `Assets/_Game/Art/Generated/Cat.fbx` with one armature, one mesh and actions named exactly `Sit, StandUp, Guard, Cheer, Celebrate, Dance, Annoyed, SitDown, Doze, Idle`; `TAKES` tuple of those names; `TARGET_HEIGHT = 0.8` (A-pose standing height; Unity scales via `CatScale`).

- [ ] **Step 1: Write failing tests** in `test_build_rigged.py`, using a fake source folder the test writes itself (a 2-bone armature skinned to a textured box exported as `rigged.glb`, plus one `take_<Name>.glb` per take whose root bone moves +0.3 in X and Y and +0.1 in Z):
  - `test_all_takes_on_one_armature`: after `build(src, out)`, the FBX re-imported has exactly 1 armature and `sorted(actions) == sorted(TAKES)`.
  - `test_triangle_budget`: mesh triangles ≤ 7,500 (fake mesh subdivided to ~20,000 tris).
  - `test_uvs_in_atlas_cells`: every face's UVs sit inside a single atlas cell.
  - `test_takes_play_in_place`: in every action the root bone's X and Y location keys are constant at their first value; Z keeps its +0.1.
  - `test_height_is_target`: mesh bounding height at rest == 0.8 ± 0.01.
  - `test_missing_take_fails_clearly`: deleting `take_Dance.glb` → `build` raises `FileNotFoundError` naming `Dance`.
- [ ] **Step 2:** `tools/blender/build.sh --tests` → the new tests FAIL (no module).
- [ ] **Step 3:** Implement `build(src_dir: str, out_fbx: str) -> None` in `build_rigged.py`, plus `main()` with `--src` (default newest `download-assets/ai/cat/*/`) and `--out`. Copy each take's action onto the rig's armature (match bones by name; the take GLBs share the rig's skeleton), rename to the take name, delete the take's objects. In-place: on the root bone (the armature's parent-less bone), set X/Y location keys to their first value. Colour: `_sample_cells` from the rig's own texture → `recolour` → `smooth_cells` → `_repaint`. Decimate keeps vertex groups (Decimate modifier, applied). Scale the armature object so the rest height is `TARGET_HEIGHT`, apply scale. Export FBX with all actions (`bake_anim_use_all_actions=True`, `add_leaf_bones=False`).
- [ ] **Step 4:** `tools/blender/build.sh --tests` → all pass. Then `tools/blender/build.sh cat-rig` on the real Task 1 files; render front views of Sit, Guard, Cheer at mid-take and look for tearing or stretching.
- [ ] **Step 5: Commit** — `feat: build the Meshy-rigged cat with all takes`.

### Task 3: Posture clock and dance rule (plain C#)

**Files:**
- Modify: `Assets/_Game/Scripts/Runtime/Core/CatIdleClock.cs`, `CatIdleAction.cs`, `CatReactionRule.cs`, `CatReaction` enum (where it's declared)
- Modify: `Assets/Tests/EditMode/CatIdleClockTests.cs`, `CatReactionRuleTests.cs`

**Interfaces:**
- Produces:
  - `enum CatIdleAction { None, SitDown, Doze }`
  - `CatIdleClock(float sitDelaySeconds, float dozeSeconds)` — throws `ArgumentException` unless `0 < sitDelaySeconds < dozeSeconds`; starts sitting.
  - `bool IsSitting`, `bool IsDozing`; `void Stand()` (sitting/dozing → standing, timer 0); `void SetBusy(bool)` (busy suppresses; on false, timer 0); `CatIdleAction Tick(float dt)`.
  - `enum CatReaction { None, Celebrate, Annoyed, Dance }`; `CatReactionRule.For` returns `Dance` for `RoundState.Won`.

- [ ] **Step 1: Write failing tests** (SitDelay = 3, Doze = 25):
  - `NewClock_IsSitting`
  - `Tick_WhileStandingAndIdle_SitsDownAfterDelay`: Stand(); Tick(2.9) → None; Tick(0.2) → SitDown; IsSitting.
  - `Tick_WhileBusy_NeverSits`: Stand(); SetBusy(true); Tick(100) → None; !IsSitting.
  - `Tick_PullReleasedWithoutShot_SitsAfterDelay`: Stand(); SetBusy(true); SetBusy(false); Tick(3.1) → SitDown.
  - `Tick_SittingLongEnough_DozesOnce`: new clock; Tick(25.1) → Doze; Tick(100) → None; IsDozing.
  - `Tick_AfterStandWhileDozing_RestartsFromStanding`: doze, Stand(); !IsSitting, !IsDozing; Tick(3.1) → SitDown.
  - `Constructor_RejectsSitDelayNotBelowDoze` and `Constructor_RejectsNonPositiveSitDelay`.
  - Rule: `Won_IsDance` (replaces the Celebrate-on-win case); `Cleared_DuringPlay_IsCelebrate`: `For(2, Playing)` → Celebrate (replaces the clear → None case; spec: cheer when props fall); miss → Annoyed and lost → Annoyed stay.
- [ ] **Step 2:** `tools/unity/batch-tests.sh editmode` → the new tests FAIL.
- [ ] **Step 3:** Implement. Doze timer counts from when the cat sat down (or from clock start), so the doze comes `dozeSeconds` after sitting. `For`: Won → Dance, Lost → Annoyed, cleared > 0 → Celebrate, else Annoyed.
- [ ] **Step 4:** EditMode → all pass.
- [ ] **Step 5: Commit** — `feat: cat posture clock sits down and dozes`.

### Task 4: Animator, reactions, config, PlayMode tests

**Files:**
- Modify: `Assets/_Game/Scripts/Editor/CatAnimatorBuilder.cs`, `Assets/_Game/Scripts/Runtime/Juice/CatReactions.cs`, `Assets/_Game/Scripts/Runtime/Juice/JuiceConfig.cs`
- Modify: `Assets/Tests/PlayMode/CatPlayTests.cs`
- Regenerated: `Cat.controller`, `Cat.prefab`, `Game.unity` (via `PrototypeSceneBuilder.Rebuild`); `JuiceConfig.asset` gets the new field's default on reimport (set through the builder or `eval_file`, never YAML)

**Interfaces:**
- Consumes: Task 2 `Cat.fbx` takes; Task 3 clock and rule.
- Produces: Animator parameters `Sitting` (bool, default true), `Dozing` (bool), `Aiming` (bool), `Cheering` (bool), triggers `Celebrate`, `Dance`, `Annoyed`. JuiceConfig: remove `catFidgetSeconds`; add `[Min(0.5f)] public float catSitDelaySeconds = 3f;` keep `catDozeSeconds = 25f`.

States and transitions (BlendSeconds 0.12 unless noted; looping takes: Sit, Doze, Guard, Cheer, Idle):

| From | To | Condition |
|---|---|---|
| Sit (default) | Doze | Dozing (0.5 s) |
| Doze | Sit | !Dozing |
| Sit, Doze | StandUp | !Sitting |
| StandUp | Idle | exit time 1 |
| Idle | Guard | Aiming |
| Idle, Guard | Cheer | Cheering |
| Guard | Idle | !Aiming |
| Cheer | Idle | !Cheering |
| Any state | Celebrate / Dance / Annoyed | trigger, no self-transition |
| Celebrate, Dance, Annoyed | Idle | exit time 1 |
| Idle | SitDown | Sitting |
| SitDown | Sit | exit time 1 |

`CatReactions` mapping: pull > 0 → `clock.Stand()`, `SetBusy(true)`, Sitting false, Aiming true; pull = 0 → Aiming false, `SetBusy(false)`. Fired → `Stand()`, `SetBusy(true)`, Sitting false, Aiming false, Cheering true. ShotResolved / RoundEnded → Cheering false, `SetBusy(false)`, trigger per `CatReactionRule.For`. `Update`: SitDown → Sitting true; Doze → Dozing true; `Stand()` also sets Dozing false.

- [ ] **Step 1: Rewrite failing PlayMode tests** in `CatPlayTests` (`WaitForState(name, seconds)` helper polls `IsName`):
  - `NewRound_CatSits` → Sit within 0.5 s.
  - `PullWhileSitting_ReachesGuard`: `RaisePullChanged(0.6f)` → Guard within StandUp length + 1 s.
  - `Fired_FromSitting_CatCheers`: `FireForTest((0,-0.2))` → Cheer within StandUp length + 1 s.
  - `RoundWon_WhileCheering_CatDances`: fire, wait for Cheer, `RaiseRoundEnded(Won)` → Dance within 0.5 s.
  - `MissedShot_CatEntersAnnoyed`: keep the existing miss setup → Annoyed.
  - `AfterTheShot_CatSitsBackDown`: fire, wait for resolve, then → Sit within `catSitDelaySeconds` + SitDown length + 1 s.
- [ ] **Step 2:** Build the animator against the new FBX (`run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild` after the C# changes compile) and run `tools/unity/batch-tests.sh playmode` → the new tests FAIL before the reactions change, PASS after.
- [ ] **Step 3:** Implement `CatAnimatorBuilder` (table above; `LoopingTakes = { "Sit", "Doze", "Guard", "Cheer", "Idle" }`, `Sitting` default true via `controller.parameters` default), `CatReactions` mapping and `JuiceConfig` fields. `tools/unity/compile.sh`, then `unity command console --level error` clean.
- [ ] **Step 4:** Rebuild the scene; `batch-tests.sh editmode` and `playmode` → all pass.
- [ ] **Step 5: Commit** — `feat: standing cat animator and reactions`.

### Task 5: Size, placement, snapshots, records

**Files:**
- Modify (if snapshots require): `CatAnimatorBuilder.CatScale`, `PrototypeSceneBuilder.PlaceCat`
- Modify: `docs/asset-licenses.md` (Cat.fbx row), `CLAUDE.md` (cat line), memory `meshy-cat.md`

- [ ] **Step 1:** Snapshot `tools/unity/snapshot.sh out.png 0 --cat <Take>:<mid>` for all ten takes, plus `--size 750x1334` and `1536x2048` for Guard and Dance. Check: standing height reads like today's cat, no pose covers the slingshot, pouch or aim dots, no tearing. Adjust `CatScale` / `PlaceCat` and rebuild until true.
- [ ] **Step 2:** Show the owner the snapshots. **Stop for the owner's verdict**; fixes that need new takes go back to the owner as a new cost.
- [ ] **Step 3:** Licence row: Meshy text-to-image + image-to-3D + rigging + animation, owner's Meshy Pro plan, 2026-12-12, project-owned; sources in `download-assets/ai/cat/2026-12-12/`. Update `CLAUDE.md` and memory.
- [ ] **Step 4:** Full check: `tools/blender/build.sh --tests`, EditMode, PlayMode all pass.
- [ ] **Step 5: Commit** — `feat: Meshy standing cat ships`.
