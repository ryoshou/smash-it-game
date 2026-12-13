# Meshy Yarn Ball and Slingshot Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the Blender ball and slingshot frame with Meshy models (own texture each), with rounder bands and a pouch cup, without touching shot feel.

**Architecture:** Meshy GLBs (git-ignored, `download-assets/ai/props/2026-12-13/`) → `tools/blender/props/meshy_fit.py` normalises size/origin, adds band anchors, writes FBX + PNG into `Art/Generated/` → editor builders give each its own URP Lit material (like the cat) → scene rebuilt.

**Tech Stack:** Meshy CLI 0.4.0, Blender (headless), Unity 6000.6 URP, NUnit EditMode tests.

**Spec:** `docs/superpowers/specs/2026-12-13-meshy-yarn-ball-and-slingshot-design.md`

## Global Constraints

- Frozen: ball collider radius/mass, pouch position, `BandAnchorL/R` at x = ±0.13, y = 0.192, z = 0; camera; ShotTuning defaults.
- Ball model diameter 0.18 m, origin at centre. Slingshot origin = slingshot root (butt of the handle below).
- Meshy models: ≤ 4,000 triangles each (ball ~2,000, slingshot ~3,600: the Kitchen scene budget), one material, Meshy's texture scaled to 1024 px.
- Every new file gets a row in `docs/asset-licenses.md`; prompts and task ids in `tools/blender/meshy/PROMPT.md`.
- Meshy CLI calls: `npm exec --yes --package=meshy-cli@0.4.0 -- meshy … --output-schema v1 --format json --no-update-check`.

## Review Focus

- Slingshot tips that don't meet the bands (anchors off the model's actual fork tips) → the fit script places anchors from the fork tips it measures, then scales so they land at ±0.13 / 0.192; `GeneratedSlingshot_AnchorsAtM1ForkTips` stays green and a snapshot is checked by eye.
- The loaded ball clipping into the pouch cup or frame → snapshot `--screen` default level 1 and a pull pose check.
- A yarn ball that reads as a plain sphere at phone size → owner picks concept with strands visible at small size; snapshot check.
- Meshy texture too dark/shiny under room lighting → same smoothness as the cat; snapshot in two rooms (1 and 176).
- Other models accidentally exempted from the atlas rule → `AssetBudget` exempts only names `YarnBall` and `Slingshot` in `Generated/` (tests below).

---

### Task 1: Meshy assets (concepts → owner pick → models)

**Files:** Create `tools/blender/meshy/PROMPT.md`; sources in `download-assets/ai/props/2026-12-13/{yarn,slingshot}/`.

- [ ] 3 × `text-to-image create --ai-model gpt-image-2-5-flare --aspect-ratio 1:1` per item; save `concept_{1,2,3}.png`.
- [ ] Owner picks one of each.
- [ ] `image-to-3d create --model-type smart-topology --target-polycount 3000 (ball) / 4000 (slingshot) --should-texture true --enable-pbr false --texture-resolution 1k`; save `model.glb`.
- [ ] Record prompts, task ids, credits in PROMPT.md.

### Task 2: Art budget lets the two Meshy props keep their texture

**Files:** Modify `Assets/_Game/Scripts/Editor/AssetBudget.cs`; Test `Assets/Tests/EditMode/ArtCheckTests.cs`.

- [ ] Tests: `For_MeshyPropPath_KeepsItsOwnTexture` (`Generated/YarnBall.fbx`, `Generated/Slingshot.fbx` → `requireAtlasCells == false`, `maxTriangles == 4000`); `For_OtherGeneratedProp_StillNeedsAtlas` (`Generated/FizzySoda.fbx` → true, 1500).
- [ ] Run `tools/unity/edit-tests.sh ArtCheckTests` → FAIL.
- [ ] Add `public const int MeshyPropTriangles = 4000;` and `private static readonly string[] MeshyProps = { "YarnBall", "Slingshot" };` used for generated paths.
- [ ] Tests PASS; commit.

### Task 3: Blender fit script

**Files:** Create `tools/blender/meshy/fit.py` (built by `build.sh meshy`, reads `download-assets/ai/props/2026-12-13/`), test `tools/blender/tests/test_meshy_fit.py`; delete `tools/blender/props/yarn_ball.py` and `slingshot.py` (git keeps them) so a full `build.sh` never overwrites the Meshy output.

- `fit_ball(glb, out)`: centre bounds at origin, uniform scale to 0.18 m, write `YarnBall.fbx` + `YarnBall.png`.
- `fit_slingshot(glb, out)`: stand upright (+Z up, fork spread along X), find the two highest vertex clusters left/right of x = 0 = fork tips, uniform-scale and move so their midpoint height = 0.192 and spacing = 0.26, origin at x = 0, z = 0; add empties `BandAnchorL/R` at (∓0.13, 0, 0.192) Blender-space; write `Slingshot.fbx` + `Slingshot.png`.
- [ ] `tools/blender/build.sh meshy` writes 4 files; `ArtAssetsTests` (`GeneratedSlingshot_AnchorsAtM1ForkTips`, `AllModels_PassArtCheck`) PASS; commit with licence rows.

### Task 4: Scene uses the Meshy models, rounder bands, pouch cup

**Files:** Modify `SlingshotSceneParts.cs`, `PrototypeSceneBuilder.cs` (ball prefab); create `Editor/TexturedMaterials.cs` with `internal static Material Load(string name)` (URP Lit, `_BaseMap` = `Generated/<name>.png`, smoothness as the cat, saved to Materials folder) and `ArtVisual` overload taking a `Material`.

- Bands: `BandWidth` 0.02 → 0.032, round caps (`numCapVertices = 4`), colour warm red `(0.80, 0.30, 0.26)`.
- Pouch cup: a flattened brown-leather sphere child of `Pouch Visual`, behind the ball (z + 0.03), size 0.14 × 0.10 × 0.05, shadows off. Moves with the pouch visual (already driven by `SlingshotView`).
- [ ] `tools/unity/compile.sh`, `tools/unity/run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild`, `tools/unity/batch-tests.sh editmode` and `playmode` PASS; commit.

### Task 5: Visual check

- [ ] `tools/unity/snapshot.sh` levels 1 and 176, plus `--screen coach` (pull pose); owner looks.
