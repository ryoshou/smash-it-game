# Bonus sets, job 1: the bonus-set system and Birthday Bash

Status: design, awaiting owner approval (2026-12-13). Job 2 (Mad Science Lab, Pirate's Loot) follows on the same
system and gets its own short design.

## Intent and why

Players at level 60 have seen two rooms and are 240 levels from anything that isn't a room. The owner wants fresh
things to smash found **early**, built from props made for this game's physics (Meshy, owner 2026-12-12: "We can use
Meshy to freely design!!!"). Owner choices, 2026-12-13:

- **Themed sets of about 10 levels** (option C). Each set has one surface look, its own backdrop and a batch of new
  props built for knocking over and breaking.
- **Unlocked along the way** (option 2). A set opens when the player finishes a given room and appears on the room map
  as an optional side trip. It never blocks the main path.
- **Props: Meshy, then our Blender step** (approach A below): low-poly budget, recoloured to the shared atlas, cut into
  break pieces with the existing fracture tools.

Success: a player who finishes Kitchen sees a "★ Bonus" card on the room map, plays 10 party levels with gift boxes,
cakes and a piñata that break in new ways, and gets a "Set complete!" moment. All of that comes without touching a
single main-path level or the approved feel.

## Goals

1. A **bonus set** data type: id, title, the room it follows, a theme (backdrop + desk look + music) and its levels.
2. **Unlocking**: a set is open once the player's saved main level is past the last level of the room it follows.
   Players already past that room when they update find it open at once. The saved index keeps growing after the
   wrap at 300 (`Profile.RecordWin` keeps the highest), so a set never re-locks; a set with any progress also counts
   as open, so the debug panel's room jump can't lock it again.
3. **Room map**: a bonus card sits right below the room it follows. It shows the set's title, a "Bonus" ribbon, a star
   badge and progress ("3/10"). Locked, it shows a padlock and "Finish Kitchen" in place of progress. Tapping an open
   card plays the set's first unbeaten level; a finished set replays from its level 1.
4. **Per-set progress** in the save: how many of the set's levels are beaten, per set id. Main `levelIndex` never
   changes while playing a set.
5. **In a set**: the HUD's level label reads "Birthday Bash 3" (set title + number within the set). A win's Next goes to
   the set's next level. Losing, retry, continue-with-ad and pause behave as in the main path.
6. **Set complete**: winning a set's last level shows the win panel with the sunburst, the title "Set complete!" and a
   button that goes back to the room map. Replaying a finished set ends the same way.
7. **Birthday Bash** (follows Kitchen, so it opens once level 50 is beaten):
   - 10 levels, `BB_L01`…`BB_L10`, 5–10 shots each. Levels 1–3 easy, 4–7 medium, 8–9 hard, 10 a hard finale built around
     one tall chain-reaction stack.
   - About 8 new props (table below), each with a material, flat-top flag and break behaviour from the honest-stacks
     work, plus existing props where they fit (plates, cups, cupcakes, cans).
   - A tablecloth desk look and a party backdrop (bunting, balloons, a gift pile against the wall), all static.
   - Music: an existing track (see "Builder's calls").
8. **Meshy-to-game prop pipeline** in `tools/blender/meshy/`: one command per prop turns a Meshy GLB into a game FBX
   (and break pieces) that passes `ArtCheck`. It is documented in a `PROMPT.md` like the cat's, so job 2 is mostly
   running it again.
9. **Tools keep working on sets**: the playtest bot plays a set and writes `docs/playtest/bonus-<id>-report.*`. The
   snapshot tool takes `--set <id> [level]`. The debug panel gains "Unlock bonus sets" and "Play set…".

## Non-goals

- Mad Science Lab and Pirate's Loot (job 2).
- New music. Sets reuse existing tracks until the owner OKs music work.
- Rewards for finishing a set beyond the moment itself: no currency, stars, cosmetics or cats.
- New ad placements. Bonus levels count toward the existing interstitial pacing exactly like main levels.
- Animated decor (balloons that float or sway). The backdrop is static like every room.

## Anti-goals (a failure even if it works)

- Any change to a main-path level, its order, its shot count, the save's `levelIndex`, or the approved feel (ShotTuning
  defaults, camera, pouch, ball, desk position and size).
- A bonus set that blocks, nags or reorders the main path. Home's Play button still plays the main path.
- Meshy props that look out of place: painted textures, glossy realism or detail beyond the game's flat low-poly look.
- A save from v1.0.0 that fails to load, or loses its level, after the update.

## Constraints

- Everything in CLAUDE.md: frozen feel; editor-built scenes and assets (no hand-edited YAML); every art file gets a row
  in `docs/asset-licenses.md`; `ArtCheck` budgets (triangles, one material, atlas-cell UVs, sane size); no allocations
  per frame; nothing rests on a prop without a flat top (`StackRule`).
- Save stays `JsonUtility` plain fields. `SaveCodec.Version` goes 1 → 2, and a v1 save loads as v2 with no bonus
  progress.
- iOS builds keep working. Owner, 2026-12-13: v1.0.0 isn't released yet, so it ships with Birthday Bash; the `.aab`
  is rebuilt after this lands (version code moves on).
- Meshy costs credits. Prompts and task ids are recorded in `tools/blender/meshy/BONUS.md`. Source GLBs live
  git-ignored in `download-assets/ai/bonus/<set>/`, like the cat's.
- Meshy's Pro plan allows commercial use (licence row: "Meshy-generated, owner's Pro plan, commercial use").

## Approaches (how the props get made)

| | How | Trade-off |
|---|---|---|
| **A. Meshy, then Blender** *(picked)* | Meshy text-to-3D at a low-poly target. Our script remeshes to budget, paints each face the nearest atlas swatch, scales, and fractures breakables. | Same look and budgets as all 300 levels; a little more work per prop. |
| B. Meshy straight in | Keep Meshy's own texture and material per prop. | Fastest; clashes with the flat look, adds a material per prop, fails `ArtCheck`. |
| C. Packs first | Build sets from KayKit / Tiny Treats; Meshy for one or two signature props. | Cheapest; the packs are already familiar from the rooms, so sets feel less new. |

Picked A: the owner handed over the how, and A is the only one that keeps the sets looking like the same game.

## Design

### Data

- `BonusSet` (ScriptableObject, `Runtime/Levels/`): `id` (e.g. `"birthday"`), `title` (UiStrings key), `afterRoom`
  (room number, 2 for Kitchen), `theme` (`RoomTheme`) and `levels` (`LevelDef[]`, exactly 10).
- `BonusSetList` (ScriptableObject): the sets in room order. `GameBootstrap` holds it beside the `LevelList`.
- `BonusProgress` (pure, `Runtime/Meta/`): `IsUnlocked(set, mainList, savedIndex)`, `Cleared(save, id)`,
  `RecordWin(save, id, levelInSet)` (keeps the highest), `PlayIndex(set, cleared)` (first unbeaten, or 0 when done).
- `SaveData` gains `bonusIds` and `bonusCleared`, parallel arrays because `JsonUtility` has no dictionary.
  `SaveCodec` reads a v1 save, fills both empty and writes v2.

### Playing a level from a set

`GameBootstrap` today loads by main index. It gains a **level source**: the main path, or a set plus an index in it.
`AppController` keeps the current source. Win, lose, retry, continue and Next read the source instead of
`profile.Data.levelIndex`. On a set win `BonusProgress.RecordWin` saves, and Next moves within the set. After the last
level, the "Set complete!" panel goes back to the room map. Home's Play always plays the main path.

### Room map

`RoomMapPanel` builds rows from a merged list: the 12 rooms with each set inserted after its `afterRoom`. The bonus
card uses the pack's card with a ribbon and star; its states are Locked (padlock, "Finish Kitchen"), Open ("3/10") and
Done (tick, "10/10", Replay). It joins the existing scroll list; centring still targets the current room.

### Analytics

Level events gain a `set` parameter (`"main"` or the set id), and the level number is the number within the set for
set levels. A new `set_complete` event carries the set id. Firebase limits are respected (short names, one new event).

### Birthday Bash props

| Prop | Material | Flat top | Breaks into |
|---|---|---|---|
| Gift box, small cube | paper/card | yes | shreds + ribbon bits |
| Gift box, tall | paper/card | yes | shreds + ribbon bits |
| Cake, big tier | soft food | yes (stack a small tier or plates on it) | splat + stain |
| Cake, small tier | soft food | yes | splat + stain |
| Party cup (upright) | plastic | no (open top) | chips, stays whole |
| Party hat (cone) | paper/card | no | shreds |
| Piñata (star) | paper/card | no | pieces + a burst of candy debris |
| Soda bottle | glass | no | shatter |

Every new prop gets a source in a new `BonusPropSources` builder, like `MorePropSources`, with its mass and size from
the real object at the game's scale. Break pieces come from `fracture_sets.py` for shattering/splitting props; the
others use the existing per-material effects.

### Prop pipeline (`tools/blender/meshy/`)

1. `meshy text-to-3d` with a low-poly prompt (flat colours, simple shapes, the prop's real proportions), preview only
   unless the preview's shape is wrong. Record the prompt, task id and credits in `PROMPT.md`.
2. `build.sh meshy-props <name>`: import the GLB → decimate to the prop's triangle budget → centre on its base, scale to the
   size in its source → for each face, take the average texture colour and snap it to the nearest atlas swatch, then
   set UVs to that swatch's cell → drop the Meshy texture and material → export FBX to `Art/Generated/Bonus/`.
3. Breakables: `fracture_sets.py` cuts 6–8 pieces from the same FBX.
4. Blender tests (`build.sh --tests`) cover the swatch snap and the budget/size checks on a small fixture mesh.

### Look: tablecloth desk and party backdrop

`BirthdayBashBuilder` in `Editor/Rooms/`, using `RoomKit` like every room:
- **Desk look**: the standard desk with a red-and-white check tablecloth draped over its edges, a generated Blender
  model like the other desk looks.
- **Backdrop**: pack furniture where it fits (Tiny Treats Homely House / Pleasant Picnic) plus static Meshy decor run
  through the same pipeline: bunting across the back wall, a balloon cluster in a corner, a gift pile against a wall.
  Everything stays clear of the play desk, the back desk and the shot corridor (`RoomKit` checks).

## Testing

- EditMode: `BonusProgress` (unlock at the room boundary, already-past players, record keeps the highest, play index,
  done → replay from 0); `SaveCodec` v1 → v2 migration and round trip; the room-map merged list (order, states,
  locked text); every set level passes `LevelDef.Validate`, `StackRule`, 5–10 shots and the same catalog checks as room
  levels; the set's playtest report is fresh and in band (like `PlaytestReportTests`).
- PlayMode: open a set from the map, win a level → Next is the set's next level and `levelIndex` is unchanged; win the
  last level → "Set complete!" → room map; spawn stability for every new prop.
- Blender: swatch snap, budgets.
- Visual: snapshots of BB levels 1, 5 and 10, the room map with locked/open/done cards, and Set complete. These are
  sent to the owner before merge.

## Builder's calls (mine, for the owner to check)

- **Locked cards are shown** as a teaser with "Finish Kitchen", not hidden.
- **Unlock point**: beating the last level of the room it follows (Birthday Bash: level 50).
- **No reward** beyond the Set complete moment.
- **Music**: Birthday Bash reuses `cozy_puzzle_in-game_1_bpm118` (the most upbeat track).
- **Piñata is a star**, not an animal, so it reads at phone size and needs no face.
- **Analytics**: one new event (`set_complete`) and a `set` parameter on level events.
- **Credit budget**: about 12–16 Meshy generations for Birthday Bash (8 props, 3 decor pieces, retries), at the
  preview price where it's good enough. I'll report credits used.
- **Ship timing** (owner, 2026-12-13): in v1.0.0; the release `.aab` is rebuilt after merge.

## Left to the builder

Exact masses and sizes per prop, triangle budgets within `ArtCheck`, card art details within the existing UiStyle,
level layouts (bot-balanced into the Difficulty bands), and the debug-panel wording.

## As built (2026-12-13)

- Save v2 (`bonusIds` / `bonusCleared`), `BonusProgress`, `BonusSet` / `BonusSetList` / `BonusMap`, `SetPlay` in the app;
  the room map shows a "Bonus" card under the Kitchen (locked: "Finish Kitchen"; open: progress; done: replay).
- Birthday Bash: 7 Meshy-made prop kinds (two gift boxes, two cakes, party cup, party hat, star piñata) and two decor
  pieces (bunting, balloons). 290 Meshy credits (10 previews, 9 refines); the soda bottle was dropped (its shape came back
  too close to a famous soft-drink bottle), so the finale is crowned with cakes instead. Gift boxes have their bows cut
  off so their tops are honestly flat.
- Party look: a red-and-white check tablecloth desk (same top height), a pink room with bunting, balloons and a gift pile.
- Ten levels, balanced by the bot as normal/hard (never teaching): 6, 6, 5, 7, 7, 8, 6 shots normal; 5, 5, 7 hard.
- Tools: `SMASH_BOT_SETS=birthday tools/unity/playtest-bot.sh`, `snapshot.sh --set birthday`, debug "Unlock sets" / "Play set".
- Known: the atlas recolour turns most party colours into pinks and reds (the palette has few bright blues/greens near
  Meshy's colours); props use the default hit/break sounds.

