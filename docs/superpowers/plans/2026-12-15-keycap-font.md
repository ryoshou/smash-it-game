# Keycap letters in the UI font — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build every keycap legend in Lilita One, single letters a little bigger.

**Architecture:** `tools/blender/props/keycap.py` loads the font once into `bpy.data.fonts` and sets it on the legend
text curve; the fbx files are regenerated, then the props, levels and scene are rebuilt in Unity.

**Tech Stack:** Blender (headless, `tools/blender/build.sh`), Unity 6000.6.

**Spec:** `docs/superpowers/specs/2026-12-15-keycap-font-design.md`

## Global Constraints

- Font file: `Assets/_Game/Art/Fonts/LilitaOne-Regular.ttf` (path relative to the repo root; the builder runs from it).
- Don't change key shape, size, colours, physics, or which legend each key carries.
- Never hand-edit fbx; regenerate with `tools/blender/build.sh keycap`.

## Review Focus

1. Font file missing → the build must fail loudly, not fall back to Blender's font.
2. "Shift" and "Enter" must stay inside the dished face (rim inset = `min(width, TALL) * 0.12`).
3. Legend still stands `LEGEND_PROUD` in front of the rim (raised, not sunk).
4. Single letter fits the 1u face after the size increase.
5. Regenerated keycap fbx keep their names, so prefabs and levels pick them up unchanged.

---

### Task 1: Legends in Lilita One

**Files:**
- Modify: `tools/blender/props/keycap.py`
- Test: `tools/blender/tests/test_keycap.py` (new)

**Interfaces:**
- Produces: `keycap.FONT_PATH: str`, `keycap.font() -> bpy.types.VectorFont` (loads once, raises `FileNotFoundError`
  when the file is missing), `keycap.legend(text)` unchanged signature.

- [ ] **Step 1: Write the failing tests** — `test_legends_use_lilita_one` (the text curve's font filepath ends with
  `LilitaOne-Regular.ttf`, checked through a `font()` call and on the legend built for "A");
  `test_missing_font_fails_loudly` (patch `FONT_PATH` to a missing file → `FileNotFoundError`);
  `test_word_legends_fit_the_face` ("Shift" on 2u and "Enter" on Enter: legend x-extent < key face width minus
  2 × rim inset); `test_single_letter_fits_and_is_bigger` ("A" height between 0.42 × TALL × 0.7 and the face height);
  `test_legend_stands_proud` (min y of the legend = −DEEP/2 − LEGEND_PROUD within 1 mm).
- [ ] **Step 2: Run** `tools/blender/build.sh --tests` — Expected: the font tests FAIL.
- [ ] **Step 3: Implement** `FONT_PATH`, `font()`, set `curve.font = font()` in `legend`, raise the 1u size factor
  (builder's call by snapshot, start at 0.5).
- [ ] **Step 4: Run** `tools/blender/build.sh --tests` — Expected: all PASS.
- [ ] **Step 5: Regenerate** `tools/blender/build.sh keycap` — Expected: 12 `Keycap*_*.fbx` written.
- [ ] **Step 6: Commit** keycap.py, test, the 12 fbx.

### Task 2: Rebuild in Unity, check, document

**Files:** `Assets/_Game/Scenes/Game.unity` and prefabs (generated), `docs/asset-licenses.md` (Lilita One row:
"all UI text and the keycap legends"), CLAUDE.md only if it names the keycap font (it doesn't today).

- [ ] **Step 1:** `tools/unity/run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild`; revert unrelated churn
  (`Animation/*.controller`, `Art/Vfx/*.prefab`, `*Backdrop.prefab`, `StreamingAssets`).
- [ ] **Step 2:** Snapshots: a Home Office level with 1u keys and one with Shift/Enter (`--sheet`); compare with
  `keys-now.png`. Tune the size factor if a legend crowds the rim (back to Task 1 Step 3–5).
- [ ] **Step 3:** `tools/unity/batch-tests.sh editmode` and `playmode` — Expected: 0 failed.
- [ ] **Step 4: Commit.**
