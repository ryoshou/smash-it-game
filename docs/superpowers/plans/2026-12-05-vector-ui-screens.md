# Vector UI screens (step B) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every popup becomes the pack's spiral notebook, the win gets a turning sunburst, and the in-play HUD sits on the pack's dark top bar.

**Architecture:** New pack sprites load through `UiSprites.Dobo` like step A. `UiStyle.Notebook` replaces `UiStyle.RibbonPanel` (one builder, six popups). A tiny runtime `Spin` turns the sunburst; `ResultPanel` toggles it. The HUD is rebuilt in `UiSceneParts.BuildHud` on a mirrored top-bar image.

**Tech Stack:** Unity 6000.6 uGUI (Image Sliced/Tiled, legacy Text), editor-generated scene, NUnit EditMode + PlayMode.

**Spec:** `docs/superpowers/specs/2026-12-05-vector-ui-screens-design.md` (step A: `docs/superpowers/specs/2026-12-04-vector-ui-reskin-design.md`)

## Global Constraints

- Branch `feat/vector-ui-b` (cut from `feat/vector-ui`); never merge or push without the owner.
- No power meter. No change to frozen feel (ShotTuning, camera, slingshot, pouch, ball, Room 1 layouts).
- No per-room UI colour; fixed pack colours only.
- Pack PNGs never in git: copy via `tools/assets/pack-manifest.txt` + `tools/assets/import-packs.sh` into git-ignored `Assets/_Game/Art/Packs/DoboVectorUi/`; each new file's `.meta` copied to `tools/assets/dobo-meta/` and committed; a row per file in `docs/asset-licenses.md` (same wording as step A rows).
- Scene via `tools/unity/run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild`; after a rebuild keep only `Game.unity` and revert churn in `Cat.controller` and backdrop prefabs (`git checkout` them), as in step A.
- No allocations in `Update`. One MonoBehaviour per file, `[SerializeField] private`.
- Grid paper keeps square cells (tiled, never stretched).
- Test commands (editor closed): `tools/unity/batch-tests.sh editmode`, `tools/unity/batch-tests.sh playmode`.

## Review Focus

1. Grid paper seams: tiled centre whose size is not a whole number of cells shows a cut line or doubled line at the tile join — pinned by `NotebookPaper_TilesAWholeNumberOfCells` (Task 1).
2. Sunburst left visible after a win → lose, or after Next into play — pinned by `Lose_HidesTheSunburst` (Task 3).
3. Sunburst stops turning while the game is paused (`timeScale` 0) or turns with game time — pinned by `Spin_TurnsOnUnscaledTime` (Task 3).
4. Top bar on a notched phone: dark must reach the screen's top edge, text stay under the notch — pinned by `Hud_TopBarReachesAboveTheSafeArea` (Task 4).
5. Long level name ("Level 137 · Feast!") on the bar's pill gets cut — pinned by the rewritten `Hud_LongLevelNameFits` (Task 4).

---

### Task 1: New pack pieces

**Files:**
- Modify: `tools/assets/pack-manifest.txt` (4 rows under the dobo_ui block), `docs/asset-licenses.md` (4 rows)
- Create: `tools/assets/dobo-meta/{notebookModal_v2,notebook_yellow,effect_yellow,topBarEmpty}.png.meta` (copied from `Assets/_Game/Art/Packs/DoboVectorUi/` after first import)
- Modify: `Assets/_Game/Scripts/Editor/UiSprites.cs`
- Test: `Assets/Tests/EditMode/UiSpritesTests.cs`

**Interfaces:**
- Produces: `UiSprites.NotebookPaper` (notebookModal_v2), `UiSprites.NotebookStrip` (notebook_yellow), `UiSprites.Sunburst` (effect_yellow), `UiSprites.TopBar` (topBarEmpty); `public const float NotebookCell = 119f` (grid pitch in source px).

Manifest rows (source → dest, tab separated):
`Vector_UI_Pack_dobo_ui/Modals/notebookModal_v2.png`, `Vector_UI_Pack_dobo_ui/Headers/notebook_yellow.png`, `Vector_UI_Pack_dobo_ui/Effects/effect_yellow.png`, `Vector_UI_Pack_dobo_ui/Modals/topBarEmpty.png` → `DoboVectorUi/<same file name>`.

Starting borders (L, B, R, T; source px; tune by snapshot, keep the tests true):
- `notebookModal_` (136, 140, 67, 110): centre 716×833 ≈ 6×7 cells; the torn corners sit in the bottom border.
- `notebook_` (200, 0, 200, 0): rings in the side slices, plain yellow middle stretches.
- `topBarEmpty` (560, 190, 0, 0): the tall block + curve in the left slice; only the top ~13 rows stretch vertically, so the bar can grow upward without bending the curve.
- `effect_`: none.

- [ ] **Step 1: Add the manifest rows, run `tools/assets/import-packs.sh`**, confirm the 4 PNGs exist in `DoboVectorUi/`.
- [ ] **Step 2: Write failing tests** in `UiSpritesTests`: add the four sprites to `PackPieces`; add `NotebookStrip`, `TopBar` to `SlicedPieces_HaveBorders`; and

```csharp
[Test]
public void NotebookPaper_TilesAWholeNumberOfCells()
{
    var paper = UiSprites.NotebookPaper;
    var b = paper.border;
    float centreW = paper.rect.width - b.x - b.z, centreH = paper.rect.height - b.y - b.w;
    Assert.AreEqual(0f, Mathf.Repeat(centreW / UiSprites.NotebookCell + 0.5f, 1f) - 0.5f, 0.05f, "width");
    Assert.AreEqual(0f, Mathf.Repeat(centreH / UiSprites.NotebookCell + 0.5f, 1f) - 0.5f, 0.05f, "height");
}
```
- [ ] **Step 3: Run** `tools/unity/batch-tests.sh editmode` → Expected: compile FAIL (members missing).
- [ ] **Step 4: Implement** the four properties, `NotebookCell` and the border rows (`topBarEmpty` before any shorter prefix). Measure the real grid pitch on the PNG and adjust `NotebookCell` + borders if 119 is off.
- [ ] **Step 5: Copy the four `.meta` files** to `tools/assets/dobo-meta/`; add the licence rows.
- [ ] **Step 6: Run** editmode → Expected: PASS (incl. `DoboMetas_AreTrackedWithTheSameGuids`).
- [ ] **Step 7: Commit** `feat: notebook, sunburst and top bar pack pieces` (no PNGs staged: check `git status` shows none under `DoboVectorUi`).

### Task 2: Notebook popups

**Files:**
- Modify: `Assets/_Game/Scripts/Editor/UiStyle.cs` (`RibbonPanel` → `Notebook`), `UiSceneParts.cs:105`, `MetaSceneParts.cs:176,240`, `CoachSceneParts.cs:93`, `MonetizationSceneParts.cs:79`; content-top constants in those files as snapshots require
- Modify (if then unused): `UiSprites.PanelCream`, `UiSprites.HeaderBow`, their manifest/meta/licence rows
- Test: `Assets/Tests/EditMode/UiStyleTests.cs`, `Assets/Tests/PlayMode/UiLayoutPlayTests.cs` (`Panels_RibbonsFitATallIPhone`)

**Interfaces:**
- Consumes: `UiSprites.NotebookPaper`, `UiSprites.NotebookStrip`.
- Produces: `public static Text UiStyle.Notebook(RectTransform panel, string title)` — panel gets a raycast-target Tiled `NotebookPaper` image; a child named **"Strip"** across the top edge (full width, no overhang) with a Sliced `NotebookStrip` image (not a raycast target) holds the returned title (white, dark outline, best fit).

- [ ] **Step 1: Failing tests.** Replace `RibbonPanel_IsTheCreamPanelUnderTheBow` with:

```csharp
[Test]
public void Notebook_IsTiledPaperUnderTheSpiralStrip()
{
    var title = UiStyle.Notebook(root, "Paused");

    var paper = root.GetComponent<Image>();
    Assert.AreSame(UiSprites.NotebookPaper, paper.sprite);
    Assert.AreEqual(Image.Type.Tiled, paper.type, "cells stay square");
    Assert.AreEqual("Paused", title.text);
    Assert.AreEqual("Strip", title.transform.parent.name);
    Assert.AreSame(UiSprites.NotebookStrip, title.transform.parent.GetComponent<Image>().sprite);
}
```
In `Panels_RibbonsFitATallIPhone` rename to `Panels_StripsFitATallIPhone`, look for `"Strip"`.
- [ ] **Step 2: Run** editmode → Expected: compile FAIL (`Notebook` missing).
- [ ] **Step 3: Implement `Notebook`**, delete `RibbonPanel` and its bow constants, switch the five callers. Paper's `pixelsPerUnitMultiplier` chosen so a cell reads ~60 canvas px (builder's call by snapshot).
- [ ] **Step 4: Rebuild the scene, snapshot** win, lose, pause, pause-gdpr, rooms, coach (`tools/unity/snapshot.sh <out>.png --screen <s>` into the scratchpad). Move content rows down wherever the strip covers them; keep `Pause_IsShortAsSettings_TallInGame`, tap-height and room-map tests green.
- [ ] **Step 5: Remove `PanelCream`/`HeaderBow`** if `grep` shows no use (and their manifest, meta, licence rows, test refs).
- [ ] **Step 6: Run** editmode + playmode → Expected: PASS (same skipped count as before: 8).
- [ ] **Step 7: Commit** `feat: popups are the pack's spiral notebook`.

### Task 3: Sunburst behind the win

**Files:**
- Create: `Assets/_Game/Scripts/Runtime/UI/Spin.cs`
- Modify: `Runtime/UI/ResultPanel.cs` (`[SerializeField] private GameObject sunburst;` on in `ShowWin`, off in `ShowLose`), `Editor/UiSceneParts.cs` (`BuildResult`)
- Test: `Assets/Tests/EditMode/SpinTests.cs` (new), `Assets/Tests/PlayMode/ResultFlowPlayTests.cs`

**Interfaces:**
- Produces: `Game.UI.Spin : MonoBehaviour` with `[SerializeField] private float degreesPerSecond = 20f;` and `public void Step(float seconds)` (turns `transform` by `-degreesPerSecond * seconds` around z, clockwise); `Update` calls `Step(Time.unscaledDeltaTime)`.
- Scene: a "Sunburst" child of the result root, placed **before** "Card" (drawn behind), centred on the card, square, side ≈ 1.6 × `ResultWidth`, `raycastTarget = false`, sprite `UiSprites.Sunburst`, with `Spin`.

- [ ] **Step 1: Failing tests.**

```csharp
// SpinTests (EditMode)
[Test]
public void Spin_TurnsOnUnscaledTime()
{
    var go = new GameObject("Rays", typeof(RectTransform));
    var spin = go.AddComponent<Spin>();
    spin.Step(0.5f);
    Assert.AreEqual(350f, go.transform.localEulerAngles.z, 0.1f);  // −10° at 20°/s
    Object.DestroyImmediate(go);
}
```
```csharp
// ResultFlowPlayTests
[UnityTest]
public IEnumerator Win_ShowsTheSunburst_Turning()
{
    yield return LaunchAndPlay();
    yield return Win();
    var rays = Object.FindAnyObjectByType<ResultPanel>().transform.Find("Sunburst");
    Assert.IsTrue(rays.gameObject.activeInHierarchy);
    Assert.IsNotNull(rays.GetComponent<Spin>());
    Assert.Less(rays.GetSiblingIndex(), rays.parent.Find("Card").GetSiblingIndex(), "behind the card");
}

[UnityTest]
public IEnumerator Lose_HidesTheSunburst()
{
    yield return LaunchAndPlay();
    yield return Win();
    Tap("Primary");  // Next
    yield return null;
    yield return Lose();
    Assert.IsFalse(Object.FindAnyObjectByType<ResultPanel>().transform.Find("Sunburst").gameObject.activeSelf);
}
```
(Use the file's existing `Win()`/`Lose()`/`Tap` helpers; if Next shows an interstitial in this flow, wait for the level as `Next_WithInterstitialNotReady_LoadsNextLevelImmediately` does.)
- [ ] **Step 2: Run** editmode → Expected: compile FAIL (`Spin` missing).
- [ ] **Step 3: Implement** `Spin`, the `sunburst` field + toggles, the scene object and its reference.
- [ ] **Step 4: Rebuild, snapshot** `--screen win` and `--screen lose`; size the rays so they read around the card without reaching the screen edges.
- [ ] **Step 5: Run** editmode + playmode → Expected: PASS.
- [ ] **Step 6: Commit** `feat: sunburst turns behind the win`.

### Task 4: HUD on the top bar

**Files:**
- Modify: `Assets/_Game/Scripts/Editor/UiSceneParts.cs` (`BuildHud`, HUD constants)
- Test: `Assets/Tests/PlayMode/UiLayoutPlayTests.cs`

**Interfaces:**
- Consumes: `UiSprites.TopBar`, `UiStyle.IconButton`, `UiStyle.Outline`.
- Produces (names tests and `Hud` rely on): under the "HUD" object: **"Top Bar"** (holds a child **"Art"**: Sliced `TopBar` image, `localScale.x = -1`, not a raycast target); **"Level"** with a child **"Label"** Text (on the pill, beside the gear); **"Shots"** with a child **"Label"** Text (left strip); **"Pause"** — `UiStyle.IconButton` yellow gear on the cream square (unchanged structure: `Pause/Face/Icon`). `Hud`'s `levelText` / `shotsText` point at the two Labels; `Parts.LevelLabel` is the Level label (debug toggle keeps working).
- Layout: "Top Bar" anchored to the HUD's top, full width; its top extends far above the safe area (e.g. +400 canvas units, off-screen when there's no notch) so the dark reaches the screen's top edge; its bottom sits so the block's height under the safe-area top matches the sprite's proportions (≈ 200 canvas units at 1080 wide). Labels white Lilita One, dark outline, best fit (min 28).

- [ ] **Step 1: Failing tests.** In `UiLayoutPlayTests`:
  - Rewrite `Hud_LongLevelNameFits` to find `"Level/Label"` and set `SetLevel(137, Difficulty.Feast)`.
  - Replace `Hud_LevelBadgeIsUntinted` with:

```csharp
[UnityTest]
public IEnumerator Hud_SitsOnTheMirroredTopBar_GearOnTheRight()
{
    yield return AppTestKit.LaunchAndPlay(30);
    var hud = Object.FindAnyObjectByType<Hud>().transform;
    var art = hud.Find("Top Bar/Art").GetComponent<Image>();
    Assert.AreEqual("topBarEmpty", art.sprite.name);
    Assert.AreEqual(-1f, art.rectTransform.localScale.x, "tall block on the right");
    var pause = (RectTransform)hud.Find("Pause");
    var level = (RectTransform)hud.Find("Level");
    var shots = (RectTransform)hud.Find("Shots");
    Assert.Greater(pause.position.x, level.position.x, "gear right of Level");
    Assert.Greater(level.position.x, shots.position.x, "Shots on the left");
    Assert.IsNull(hud.Find("Level/Face"), "no badge face on the bar");
}

[UnityTest]
public IEnumerator Hud_TopBarReachesAboveTheSafeArea()
{
    yield return AppTestKit.LaunchAndPlay(3);
    var bar = (RectTransform)Object.FindAnyObjectByType<Hud>().transform.Find("Top Bar");
    var safe = (RectTransform)bar.GetComponentInParent<SafeArea>().transform;
    var corners = new Vector3[4];
    bar.GetWorldCorners(corners);
    var safeCorners = new Vector3[4];
    safe.GetWorldCorners(safeCorners);
    Assert.Greater(corners[1].y, safeCorners[1].y + 100f, "dark behind the notch");
}
```
  - Keep `HudPause_ShowsTheGear`, `Hud_PauseIsAnIcon`, `LoseScreen_PauseStillTappable`, `HudAndHome_InsideASafeAreaThatInsetsEveryEdge` unchanged.
- [ ] **Step 2: Run** playmode → Expected: the new/rewritten HUD tests FAIL.
- [ ] **Step 3: Implement** the new `BuildHud`.
- [ ] **Step 4: Rebuild, snapshot** `--screen hud`-equivalent (a level, e.g. `snapshot.sh out.png 3`) for one level in each of the 8 rooms (`--sheet` with one level per room: 3,30,55,80,105,130,155,180). If the bar hides props in any room, shorten it (Spec: if that can't be done, stop and report).
- [ ] **Step 5: Run** editmode + playmode → Expected: PASS.
- [ ] **Step 6: Commit** `feat: in-play HUD sits on the pack's top bar`.

### Task 5: Docs and hand-over check

**Files:**
- Modify: `CLAUDE.md` (UI line: notebook popups, sunburst, top bar), the step B spec (add "Flagged for owner review" if any stand-in appears; snapshot paths)

- [ ] **Step 1: Snapshot every screen** (home, pause, pause-gdpr, rooms, win, lose, coach, a level) at the default size; try `--size 750x1334` and `--size 1536x2048` and record whether the UI renders.
- [ ] **Step 2: Update docs.**
- [ ] **Step 3: Run** editmode + playmode → Expected: PASS.
- [ ] **Step 4: Commit** `docs: step B UI notes`.
