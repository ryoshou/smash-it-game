# Vector UI Reskin (step A) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every UI piece (buttons, badges, panels, ribbons, cards, bars, icons) becomes a dobo_ui Vector UI Pack sprite in fixed pack colours, with no layout changes and no per-room UI colour.

**Architecture:** The pack is copied by `import-packs.sh` into a git-ignored `Art/Packs/DoboVectorUi/`. `UiSprites` loads pack sprites (9-slice borders, no mips) instead of drawing candy shapes; `UiStyle` builds the same pieces from them, so screen builders change only where icons or room tinting change. Runtime room tinting (`CandyColors`, `CandyShade`, accents in `Hud`/`HomeScreen`/`RoomMapPanel`) is removed.

**Tech Stack:** Unity 6000.6, uGUI (`Image` sliced sprites, legacy `Text`), NUnit EditMode/PlayMode tests, bash tools.

**Spec:** `docs/superpowers/specs/2026-12-04-vector-ui-reskin-design.md`

## Global Constraints

- No pack PNG (or its `.meta`) may be committed: `Assets/_Game/Art/Packs/DoboVectorUi/` is git-ignored. Licence: "Resell / distribute the assets to others in any way" is forbidden; repo is public.
- A missing pack file fails with a message naming `tools/assets/import-packs.sh`.
- No layout changes (rect positions/sizes in `UiSceneParts`/`MetaSceneParts`/`MonetizationSceneParts`/`CoachSceneParts` stay), no font change (Lilita One), no frozen-feel changes (ShotTuning, camera, slingshot, pouch, ball, Room 1 layouts).
- Fixed colours: level badge purple, room tag cream, shots badge yellow (pack has no orange), progress bars yellow; status badge green (Play) / blue (Replay) / black (locked); current room card `card_yellow`, others `card_cream`.
- Icons: settings & in-play button = pack `settings_icon`; next = pack `arrow_white` turned −90°; home = pack `shop_icon` (FLAG); lock = pack `key_icon` (FLAG); watch-ad = pack `energy_icon` (FLAG); replay = Kenney `return` (FLAG); guide finger = Kenney `pointer` (FLAG); no-ads = drawn (FLAG); Rooms button has no icon.
- Scene/UI built by editor scripts only; no hand-edited `.unity/.prefab/.asset/.meta`. No per-frame allocations.
- After C# edits: `tools/unity/compile.sh` and `unity command console --level error --caller plugin --skill executing-plans`.
- Work on branch `feat/vector-ui`; commit per task.

## Review Focus

1. Fresh clone / pack not imported → editor and tests fail with a clear "run tools/assets/import-packs.sh" message, not a NullReferenceException (Task 1 test `PackSprite_Missing_NamesImportScript`).
2. After import, `git status` shows nothing under `DoboVectorUi/` (Task 1 verification step).
3. Small pieces (iPhone SE, 750×1334; badges ~100 px tall) with large 9-slice borders squash or overlap → borders scaled so they never exceed half the piece's height (Task 2 test `Candy_BordersFitASmallButton`).
4. Press, then drag off or the panel closes mid-press → face returns to rest (Task 2 test `Press_ReleasesWhenDisabled`).
5. Result panel switches the trailing icon between Next (turned arrow) and watch-ad (bolt) → the bolt must not stay turned (Task 4 test `TrailingIcon_OnlyTheArrowIsTurned`).

---

### Task 1: Import the pack, keep it out of git, load its sprites

**Files:**
- Modify: `tools/assets/pack-manifest.txt`, `.gitignore`, `docs/asset-licenses.md`
- Modify: `Assets/_Game/Scripts/Editor/UiSprites.cs`, `Assets/_Game/Scripts/Editor/AtlasMaterialBuilder.cs:21`
- Test: `Assets/Tests/EditMode/UiSpritesTests.cs`

**Interfaces:**
- Produces (in `UiSprites`): `public const string DoboFolder = "Assets/_Game/Art/Packs/DoboVectorUi";` and
  `public static Sprite Dobo(string relativePath)` — loads `{DoboFolder}/{relativePath}`, setting on first load: Sprite, Single, no mips, alphaIsTransparency, `maxTextureSize` 1024, `spriteBorder` from a private border table keyed by file-name prefix (button/buttonCircle/panel/headerBow/card/progressBar/segment; icons and arrows border 0). Throws `FileNotFoundException` whose message contains `tools/assets/import-packs.sh` when absent.
- Produces named sprites: `ButtonFace(PackColour)`, `CircleFace(PackColour)`, `PanelCream`, `HeaderBow`, `CardCream`, `CardCurrent`, `BarBase`, `BarFill`, `SwitchTrackOn`, `SwitchTrackOff`, `SwitchKnob`, and icons `IconGear` (pack settings), `IconNext` (pack arrow_white), `IconHome` (pack shop), `IconLock` (pack key), `IconAd` (pack energy); `IconReplay`, `IconPointer` stay Kenney; `IconNoAds` stays drawn. `IconPause`, `IconMap` are deleted.
- Produces `public enum PackColour { Green, Blue, Red, Yellow, Purple, Cream, Black, White }` (Editor, file `Editor/PackColour.cs`), file-name suffix = lower-case name.

Manifest rows to add (source under `Vector_UI_Pack_dobo_ui/` → `DoboVectorUi/<same file name>`):
`Buttons/button_{green,blue,red,yellow,purple,cream,black}.png`, `Buttons/buttonCircle_{yellow,blue,white}.png`,
`Buttons/segment_{green,white}.png`, `Panels/panel_cream.png`, `Headers/headerBow_yellow.png`,
`Cards/card_{cream,yellow}.png`, `ProgressBars/progressBarBase_black.png`, `ProgressBars/progressBar_yellow.png`,
`Arrows/arrow_white.png`, `Icons/256px/{settings,shop,key,energy}_icon_256px.png`.
Remove the Kenney `pause.png` and `exit.png` rows (and their licence rows; delete the two files and metas).

- [ ] **Step 1: Write the failing tests** in `UiSpritesTests`: replace `PackIcons_ComeFromKenney` and `RoomsIcon_IsADoor_LockIsALock`; drop `IconPause`/`IconMap`/`CandyFace`/`CandyRim`/`RibbonFace` from `All`/`Icons`; `EverySprite_IsGeneratedAndSmall` keeps only drawn sprites.

```csharp
[Test] public void PackPieces_ComeFromTheDoboPack()
{
    foreach (var s in new[] { UiSprites.ButtonFace(PackColour.Green), UiSprites.CircleFace(PackColour.Yellow), UiSprites.PanelCream,
                              UiSprites.HeaderBow, UiSprites.CardCream, UiSprites.CardCurrent, UiSprites.BarBase, UiSprites.BarFill,
                              UiSprites.IconGear, UiSprites.IconNext, UiSprites.IconHome, UiSprites.IconLock, UiSprites.IconAd })
    {
        StringAssert.StartsWith(UiSprites.DoboFolder + "/", AssetDatabase.GetAssetPath(s), s.name);
        Assert.AreEqual(1, s.texture.mipmapCount, s.name);
    }
}
[Test] public void SlicedPieces_HaveBorders()
{
    foreach (var s in new[] { UiSprites.ButtonFace(PackColour.Blue), UiSprites.PanelCream, UiSprites.CardCream, UiSprites.BarFill })
        Assert.Greater(s.border.x, 0f, s.name);
}
[Test] public void FlaggedIcons_KeepTheirStandIns()
{
    StringAssert.EndsWith("/shop_icon_256px.png", AssetDatabase.GetAssetPath(UiSprites.IconHome));
    StringAssert.EndsWith("/key_icon_256px.png", AssetDatabase.GetAssetPath(UiSprites.IconLock));
    StringAssert.EndsWith("/energy_icon_256px.png", AssetDatabase.GetAssetPath(UiSprites.IconAd));
    StringAssert.EndsWith("KenneyIcons/return.png", AssetDatabase.GetAssetPath(UiSprites.IconReplay));
}
[Test] public void PackSprite_Missing_NamesImportScript()
{
    var e = Assert.Throws<System.IO.FileNotFoundException>(() => UiSprites.Dobo("nope.png"));
    StringAssert.Contains("tools/assets/import-packs.sh", e.Message);
}
```
Extend `AtlasMaterials_SkipTheIconPack` with `Assert.IsNull(AtlasMaterialBuilder.Load("DoboVectorUi"));`.

- [ ] **Step 2: Run** `tools/unity/edit-tests.sh UiSpritesTests` — expect compile failure (no `Dobo`, `PackColour`).
- [ ] **Step 3: Add manifest rows, run** `tools/assets/import-packs.sh` — expect "copied N files" with no error.
- [ ] **Step 4: Git-ignore** — add `/Assets/_Game/Art/Packs/DoboVectorUi/` and `/Assets/_Game/Art/Packs/DoboVectorUi.meta` to `.gitignore` with a comment citing the licence.
- [ ] **Step 5: Implement** `PackColour`, `UiSprites.Dobo` + the named sprites; delete `CandyFace`, `CandyRim`, `RibbonFace`, `IconPause`, `IconMap`, `Face()`, `Rim()`, and their constants if unused; `AtlasMaterialBuilder` also skips `UiSprites.DoboFolder + "/"`. Pick border values by opening each PNG (outline + lip must stay in the border).
- [ ] **Step 6: Licence rows** — one row per imported file in `docs/asset-licenses.md`: source "Vector UI Pack (https://dobo-ui.itch.io/vector-ui-pack)", author "dobo_ui", licence "dobo_ui pack terms: commercial use OK, no redistribution", note "not in git (public repo)".
- [ ] **Step 7: Run** `tools/unity/edit-tests.sh UiSpritesTests` and `tools/unity/edit-tests.sh LicenseLogTests` — PASS. Run `git status --porcelain Assets/_Game/Art/Packs/DoboVectorUi` — empty output.
- [ ] **Step 8: Commit** (`feat: import Vector UI Pack sprites, git-ignored`) — check `git diff --cached --name-only` lists no `DoboVectorUi` path.

### Task 2: UiStyle pieces from pack sprites; press without a lip

**Files:**
- Modify: `Assets/_Game/Scripts/Editor/UiStyle.cs`, `Assets/_Game/Scripts/Editor/CandyLook.cs`, `Assets/_Game/Scripts/Runtime/UI/ButtonPress.cs`
- Test: `Assets/Tests/EditMode/UiStyleTests.cs` (rewrite to new structure)

**Interfaces:**
- Consumes: Task 1 `UiSprites.ButtonFace/CircleFace/PanelCream/HeaderBow/CardCream/BarBase/BarFill/Switch*`, `PackColour`.
- Produces: `CandyLook` keeps `Green, Blue, Red, Yellow, Purple, Orange, Cream` and `Top`, `Rim`, adds `public readonly PackColour Pack` (Orange → `PackColour.Yellow`). New `CandyLook.Black` (locked badge). `Rim` becomes the label stroke colour, dark to match the pack outline.
- Every `UiStyle` signature is unchanged except: `Card(RectTransform)` returns `Image` (the face); `Badge` no longer adds `CandyColors`; `ColorsOf` is deleted. New `public static Image Bar(RectTransform bar, RectTransform fill)` returns the fill image (base + yellow fill, sliced).
- Structure every candy piece shares: root → child `"Face"` (`Image`, pack sprite, `Image.Type.Sliced`, color white, `pixelsPerUnitMultiplier` chosen so scaled borders ≤ half the face height) → child `"Label"` (best-fit white Text with dark `Outline`). No `"Rim"` child, no `Shadow` lip.
- `ButtonPress` fields: `[SerializeField] RectTransform face`; constants `PressDrop = 6f` (px down) and `PressScale = 0.95f`; same pointer interfaces; `OnDisable` releases.
- `RibbonPanel`: panel image `PanelCream` sliced; child `"Ribbon"` with `HeaderBow` and the title label. `Title()` keeps yellow text, stroke becomes the dark outline colour.

- [ ] **Step 1: Write the failing tests** (replace the candy-specific ones; keep `TextLink_HasNoFace`, `IconButton_ShowsIconNotText`, `Badge_HasWhiteBestFitLabel`, `RibbonPanel_ReturnsTheRibbonsTitle` (assert root sprite is `UiSprites.PanelCream` instead of the colour), `LeadingIcon_/TrailingIcon_SitsInsideTheButton` (use the face sprite's scaled border instead of `CornerRadius`)):

```csharp
[Test] public void Candy_IsThePacksButtonInItsColour()
{
    var (_, label) = UiStyle.Candy(root, CandyLook.Green, 64);
    var face = root.Find("Face").GetComponent<Image>();
    Assert.AreSame(UiSprites.ButtonFace(PackColour.Green), face.sprite);
    Assert.AreEqual(Image.Type.Sliced, face.type);
    Assert.IsNull(face.transform.Find("Rim"));
    Assert.IsNull(face.GetComponent<Shadow>());
    Assert.IsTrue(label.resizeTextForBestFit);
    Assert.AreEqual(Color.white, label.color);
}
[Test] public void Orange_UsesTheYellowButton() =>
    Assert.AreEqual(PackColour.Yellow, CandyLook.Orange.Pack);
[Test] public void Candy_BordersFitASmallButton()
{
    root.sizeDelta = new Vector2(300f, 96f);
    UiStyle.Candy(root, CandyLook.Blue, 40);
    var face = root.Find("Face").GetComponent<Image>();
    float scaled = (face.sprite.border.y + face.sprite.border.w) / face.pixelsPerUnitMultiplier;
    Assert.LessOrEqual(scaled, 96f);
}
[Test] public void Press_SinksAndShrinks_ThenReleasesWhenDisabled()
{
    UiStyle.Candy(root, CandyLook.Blue, 64);
    var press = root.GetComponent<ButtonPress>();
    var face = (RectTransform)root.Find("Face");
    var rest = face.anchoredPosition;
    press.OnPointerDown(null);
    Assert.Less(face.anchoredPosition.y, rest.y);
    Assert.Less(face.localScale.x, 1f);
    press.enabled = false;
    Assert.AreEqual(rest, face.anchoredPosition);
    Assert.AreEqual(Vector3.one, face.localScale);
}
[Test] public void Card_IsTheCreamCard() =>
    Assert.AreSame(UiSprites.CardCream, UiStyle.Card(root).sprite);
```

- [ ] **Step 2: Run** `tools/unity/edit-tests.sh UiStyleTests` — expect compile failures/FAIL.
- [ ] **Step 3: Implement** `CandyLook.Pack`/`Black`, the `UiStyle` pieces, `Bar`, `Switch` (track `SwitchTrackOn/Off` segment sprites, knob `SwitchKnob`; `SwitchView` keeps its fields — if it tints the track, give it the two sprites instead), and `ButtonPress`. Keep `Rounded`/`Circle` only if still referenced (debug panel `Panel`).
- [ ] **Step 4: Run** `tools/unity/edit-tests.sh UiStyleTests` — PASS. Compile + console clean.
- [ ] **Step 5: Commit** (`feat: UI pieces use Vector UI Pack sprites`).

### Task 3: Remove per-room UI colour; room map uses fixed pack states

**Files:**
- Delete: `Assets/_Game/Scripts/Runtime/UI/CandyColors.cs`, `CandyShade.cs`, `Assets/Tests/EditMode/CandyShadeTests.cs` (+ metas)
- Modify: `Runtime/UI/Hud.cs`, `Runtime/UI/HomeScreen.cs`, `Runtime/UI/RoomMapPanel.cs`, `Runtime/GameBootstrap.cs:88`, `Runtime/AppController.cs:226`, `Editor/UiSceneParts.cs` (HUD), `Editor/MetaSceneParts.cs` (home, room map)
- Test: `Assets/Tests/PlayMode/RoomMapPlayTests.cs` (replace `CurrentRoom_RimAndStripeTakeTheAccent`), any PlayMode test referencing `levelColors`/`SetAccent`

**Interfaces:**
- `Hud`: remove `levelColors` and `SetAccent`. `HomeScreen`: remove `levelColors`, `roomColors`; `Show(int levelNumber, string roomName, bool showRemoveAds, Action onPlay, Action onRemoveAds, Action onSettings, Action onRooms)` (the `accent` parameter is gone).
- `RoomMapPanel` serialized fields: drop `stripes`, `rims`, `statusColors`, `playColor`, `replayColor`, `lockedColor`, `cardRim`; add `Image[] cardFaces`, `Image[] statusFaces`, `Sprite cardSprite`, `Sprite currentCardSprite`, `Sprite playSprite`, `Sprite replaySprite`, `Sprite lockedSprite`. `ShowCard` sets `cardFaces[i].sprite = State == Current ? currentCardSprite : cardSprite` and `statusFaces[i].sprite = locked ? lockedSprite : done ? replaySprite : playSprite`. Fills keep their pack yellow (no colour set).
- Builders: HUD level `CandyLook.Purple`, shots `CandyLook.Orange` (→ yellow); home room tag `CandyLook.Cream`; room-map card via `UiStyle.Card`, the flat stripe removed, bar via `UiStyle.Bar`; sprites wired from `UiSprites.CardCream/CardCurrent/ButtonFace(Green/Blue/Black)`.

- [ ] **Step 1: Write the failing PlayMode test** in `RoomMapPlayTests` (same setup as the test it replaces: Room 2 current, Room 1 done):

```csharp
[UnityTest] public IEnumerator CurrentRoom_UsesTheYellowCard_StatusShowsState()
{
    // arrange as in the old CurrentRoom_ test
    Assert.AreSame(UiSprites.CardCurrent, Face("Room 2").sprite);
    Assert.AreSame(UiSprites.CardCream, Face("Room 1").sprite);
    Assert.AreSame(UiSprites.ButtonFace(PackColour.Blue), StatusFace("Room 1").sprite, "done → Replay blue");
    Assert.AreSame(UiSprites.ButtonFace(PackColour.Green), StatusFace("Room 2").sprite, "current → Play green");
    Assert.IsNull(ButtonNamed<RoomMapPanel>("Room 1").transform.Find("Stripe"));
}
```
(`Face(card)` = the card's `Image`; `StatusFace(card)` = `Find("Status/Face")`'s `Image`. PlayMode tests may reference `Game.Editor` only if the asmdef already does; otherwise compare `sprite.name` to `"card_yellow"` / `"button_blue"` etc.)

- [ ] **Step 2: Run** `tools/unity/playmode.sh` (filter RoomMapPlayTests if supported) — FAIL.
- [ ] **Step 3: Implement** the runtime and builder changes above; delete `CandyColors`/`CandyShade`/`CandyShadeTests`; fix every compile error (`grep -rn "CandyColors\|CandyShade\|SetAccent\|levelColors" Assets` returns nothing).
- [ ] **Step 4: Rebuild** `tools/unity/run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild`; run `tools/unity/playmode.sh` — all PASS; `tools/unity/edit-tests.sh` — all PASS.
- [ ] **Step 5: Commit** (`refactor: UI keeps fixed pack colours, no per-room tint`).

### Task 4: Icons — gear in play, no Rooms icon, turned Next arrow

**Files:**
- Modify: `Editor/UiSceneParts.cs:86-87` (HUD button uses `UiSprites.IconGear`), `Editor/MetaSceneParts.cs:156` (remove `LeadingIcon(roomsLabel, …)`), `Runtime/UI/ResultPanel.cs` (`ShowTrailingIcon`)
- Test: `Assets/Tests/PlayMode/ResultFlowPlayTests.cs`, `Assets/Tests/PlayMode/UiLayoutPlayTests.cs` / `HomeLayoutPlayTests.cs` where they reference the old icons

**Interfaces:**
- `ResultPanel`: `private const float NextIconTurn = -90f;` `ShowTrailingIcon(Sprite icon)` sets `trailingIcon.rectTransform.localEulerAngles = new Vector3(0f, 0f, icon == nextSprite ? NextIconTurn : 0f)`. The HUD button keeps its name `"Pause"` (tests and `Hud.pauseButton` find it by that).

- [ ] **Step 1: Write failing tests**: in `ResultFlowPlayTests`, `TrailingIcon_OnlyTheArrowIsTurned` — after a win the trailing icon's `localEulerAngles.z` is 270 (±0.1); after a lose with continue offered it is 0. In `UiLayoutPlayTests`, `HudPause_ShowsTheGear` — the `"Pause"` button's icon image sprite name is `settings_icon_256px`. In `HomeLayoutPlayTests`, `RoomsButton_HasNoIcon` — `Rooms/Face/Icon` is absent.
- [ ] **Step 2: Run** `tools/unity/playmode.sh` — those FAIL.
- [ ] **Step 3: Implement**; rebuild the scene (`run-method.sh …Rebuild`).
- [ ] **Step 4: Run** `tools/unity/playmode.sh` and `tools/unity/edit-tests.sh` — PASS.
- [ ] **Step 5: Commit** (`feat: pack icons; gear in play, no Rooms icon`).

### Task 5: Visual check, docs, flag list

**Files:**
- Modify: `CLAUDE.md` (Layout `UI/` line: drop CandyColors/CandyShade and "accent colour the UI takes"; mention `Art/Packs/DoboVectorUi/` is git-ignored and filled by `import-packs.sh`), `docs/superpowers/specs/2026-12-04-vector-ui-reskin-design.md` (add a "Flagged for owner review" section)

- [ ] **Step 1: Snapshots** (editor closed): for each of `home pause pause-gdpr rooms win lose coach coach-flight` and the in-play HUD (no `--screen`), at `--size 750x1334` and `--size 1536x2048`: `tools/unity/snapshot.sh /private/tmp/…/ui-<screen>-<size>.png 1 --screen <screen>`. Look at every image: labels inside outlines, no squashed corners, nothing overlapping. Fix borders/insets in `UiSprites`/`UiStyle` only (no layout changes) and re-snap until clean.
- [ ] **Step 2: Flag list** in the spec: one line per item — home (shop stand-in), lock (key stand-in), watch-ad (bolt stand-in), replay (Kenney), guide finger (Kenney), no-ads (drawn), shots badge yellow (no orange) — each with the snapshot file that shows it.
- [ ] **Step 3: Full test run**: `tools/unity/edit-tests.sh` and `tools/unity/playmode.sh` — all PASS; `unity command console --level error` clean.
- [ ] **Step 4: Commit** (`docs: Vector UI reskin flags and layout notes`) and hand over to the owner with the snapshot paths and the flag list.
