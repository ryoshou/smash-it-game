# Cat Variants Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Two more Meshy cats (calico "tam thể", white-and-grey "happy" coat) beside the orange cat, with a
debug-panel switch and a side-by-side comparison sheet.

**Architecture:** Same Meshy pipeline per cat (picture → model → rig), reusing the orange cat's bought takes on
each new rig. `build_rigged.py` builds every cat in a roster table into its own FBX; the Unity cat builder makes
one controller + prefab per cat; the scene holds all cats, a `CatRoster` shows one, and `CatReactions` drives the
shown cat's Animator.

**Tech Stack:** Meshy CLI 0.4.0, Blender 5.2 (Python), Unity 6000.6 (C#, NUnit EditMode/PlayMode).

**Spec:** `docs/superpowers/specs/2026-12-12-cat-variants-design.md`

## Global Constraints
- Same character as the orange cat: same face, pose, proportions; only the coat changes.
- Cat size 0.66 m standing, position and behaviour unchanged; orange stays the default cat.
- One flat atlas colour per triangle, ≤ 7,500 triangles per cat (cat budget 8,000).
- No paid Meshy step beyond the approved design (pictures, 2 models, 2 rigs) without the owner's OK; moves are
  bought only with the owner's OK.
- Never hand-edit `.unity/.prefab/.asset/.meta`; scene via `PrototypeSceneBuilder.Rebuild`.
- No allocations in `Update`; no `GameObject.Find` at runtime.
- Every new art file gets a row in `docs/asset-licenses.md`.

## Review Focus
1. Switching cats mid-shot (ball in the air, cat cheering): the new cat must not be stuck standing or cheering
   forever — it starts sitting, and the next pull/shot drives it normally.
2. A clone without the new Meshy folders: `build.sh cat-rig` must say which folder is missing, not crash
   obscurely; the committed FBXs still build the scene.
3. Reused takes on a rig whose rest pose differs: grounding must still hold every take on the floor (±1 mm).
4. `newest_source` picking a variant folder for the orange cat (folder names sort after `2026-12-12`).
5. Snapshot `--skin` with an unknown name must fail with the list of known skins.

---

### Task 1: Meshy sources for the two coats

**Files:** `download-assets/ai/cat/2026-12-12-calico/`, `download-assets/ai/cat/2026-12-12-happy/` (git-ignored);
modify `tools/blender/cat/PROMPT.md`.

- [ ] Step 1: For each coat, 3 × `meshy image-to-image create --reference-image-urls concept_1.png` with the
  coat prompt (concept prompt with the coat swapped); save `concept_<n>.png`. Expected: 6 pictures.
- [ ] Step 2: Owner picks one per coat (checkpoint).
- [ ] Step 3: image-to-3d (same flags as the orange cat: smart topology, texture, A-pose, glb) → `model.glb`;
  rig → `rigged.glb`. Expected: one armature with the same 24 bone names as the orange rig.
- [ ] Step 4: Record prompts, task ids and credits in PROMPT.md; commit.

### Task 2: Build every cat in Blender

**Files:** modify `tools/blender/cat/build_rigged.py`, `tools/blender/build.sh`; test
`tools/blender/tests/test_build_rigged.py`.

**Interfaces — Produces:** `CATS: dict[str, dict]` (`"Cat"` → source `2026-12-12`; `"Cat_Calico"` →
`2026-12-12-calico`; `"Cat_Happy"` → `2026-12-12-happy`; each may name `takes` folder, default the orange one);
`sources(name) -> tuple[str, str]` (rig folder, takes folder; raises `FileNotFoundError` naming the folder);
`build(rig_dir, takes_dir, out_fbx)`; output `Assets/_Game/Art/Generated/<name>.fbx`.

- [ ] Step 1: Tests: `test_sources_orange_uses_its_own_folder`, `test_sources_variant_reads_takes_from_orange`,
  `test_sources_missing_folder_names_it`, `test_newest_source_gone` (no date-sorted pick). Run → FAIL.
- [ ] Step 2: Implement; `build.sh cat-rig` builds all cats (or `--cat <name>`). Run tests → PASS.
- [ ] Step 3: Build; check every take grounded ±1 mm and triangles ≤ 7,500 per cat; render the new cats in
  Sit/Guard/Cheer to judge the reused takes. If they look wrong: ask the owner to buy moves (checkpoint).
- [ ] Step 4: Commit FBXs + scripts.

### Task 3: Cat choice rule

**Files:** create `Assets/_Game/Scripts/Runtime/Core/CatChoice.cs`; test `Assets/Tests/EditMode/CatChoiceTests.cs`.

**Produces:** `static int CatChoice.Next(int current, int count)` — wraps; throws `ArgumentOutOfRangeException`
when `count < 1` or `current` outside `[0, count)`.

- [ ] Tests: `Next_MovesToFollowingCat` (0,3→1), `Next_WrapsToFirst` (2,3→0), `Next_SingleCat_Stays` (0,1→0),
  `Next_RejectsBadInput` (count 0; current 3 of 3). RED → GREEN → commit.

### Task 4: Roster, switch and snapshots in Unity

**Files:** modify `CatAnimatorBuilder.cs`, `PrototypeSceneBuilder.cs`, `UiSceneParts.cs`, `Snapshot.cs`,
`tools/unity/snapshot.sh`, `CatReactions.cs`, `GameBootstrap.cs`, `DebugTuningPanel.cs`; create
`Assets/_Game/Scripts/Runtime/Juice/CatRoster.cs`; test `Assets/Tests/PlayMode/CatPlayTests.cs`.

**Produces:**
- `CatAnimatorBuilder.Skins` = `{ "Cat", "Cat_Calico", "Cat_Happy" }`; `ModelPath(skin)`, controller
  `Animation/<skin>.controller`, prefab `Prefabs/<skin>.prefab`; `BuildAll()` returns all prefabs, orange first.
  `ModelPath` constant kept for the orange cat.
- `CatRoster : MonoBehaviour` — `[SerializeField] Animator[] cats`; `int Count`; `int Current`;
  `string CurrentName`; `Animator Show(int index)` (activates that cat's root, deactivates the rest).
- `CatReactions.UseAnimator(Animator)` — switch to another cat: fresh posture clock (sitting), params reset.
- `GameBootstrap.NextCat() -> string` (shown cat's name); `catAnimator` field replaced by `catRoster`.
- Debug panel button "Cat: <name>" calling `NextCat`.
- `snapshot.sh --skin <name>` → `-snapshotSkin`; unknown → error listing skins.

- [ ] Step 1: PlayMode tests: `Scene_HoldsEveryCat_ShowsOrange` (3 cats, only "Cat" active),
  `NextCat_ShowsOnlyTheNextCat`, `NextCat_NewCatReachesGuardOnPull`, `NextCat_WhileCheering_NewCatSits`.
  Run → FAIL (compile).
- [ ] Step 2: Implement; rebuild the scene; run cat PlayMode tests → PASS; full EditMode + PlayMode green.
- [ ] Step 3: Commit (code, controllers, prefabs, scene).

### Task 5: Comparison sheet and records

- [ ] Snapshots: each skin × Sit, Guard, Cheer, Dance (+ full screen of each); tile into one sheet; send.
- [ ] Licence rows for both FBXs; CLAUDE.md (cat line, `build.sh cat-rig` builds all cats, `--skin`);
  memory note. Commit.
