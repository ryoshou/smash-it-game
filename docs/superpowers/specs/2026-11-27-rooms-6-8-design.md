# Rooms 6–8 (levels 126–200): design

Date: 2026-11-27 · Owner: Ryoshou · Status: the owner asked for "new levels, up to 200", skipped the questions and said
"design on your own with our current downloaded assets as much as possible". Every decision below is **[Claude's call]**
unless marked **[Owner]**; the owner checks them on device.

Builds on the game spec (`2026-10-26-cat-desk-smash-design.md`) and the Kitchen spec (`2026-11-06-kitchen-room-design.md`).
Everything there still holds unless this document says otherwise.

## 1. Intent

The game ends at level 125 today. The owner wants 200 levels **[Owner]**: 75 more, from assets already in
`download-assets/` **[Owner]**. More levels means more play before a player runs out, so it serves retention like the
Kitchen did. Each new room has to feel new: a new place, new things to knock over and one new kind of fun, not 25
more mugs.

## 2. Goals, non-goals, anti-goals

**Goals**
- Three new rooms of 25 levels each, appended after the Gaming Den: **6 Garden (126–150), 7 Game Night (151–175),
  8 Haunted Hall (176–200)**. After 200, play wraps to level 1 as it does after 125 today.
- Each room has its own backdrop, desk look, accent colour and a set of new things to knock over, introduced a few at
  a time.
- Each room has a signature: Garden **party feasts** (cakes, pies, baguettes heaped up), Game Night **domino chains**
  (standing tiles that topple each other) and **dice heaps**, Haunted Hall **pumpkin pyramids and candle rows**, ending in
  the game's grand finale at 200.
- The rooms map shows all eight rooms.

**Non-goals**
- No change to rooms 1–5: layouts, shots, sizes, order and level numbers stay the same, so saves carry over unchanged.
- No new mechanics in code: rooms use the existing break modes (pop, shatter), two desks, Hard and Feast labels.
- No new downloads, packages or SDKs. Music reuses the five tracks already in the game (§6).
- No change to shot feel, ball, camera, pouch or the back desk (CLAUDE.md "approved feel is frozen").

**Anti-goals**
- A new room that is a reskin: the same layouts with a different model swapped in.
- Oversized or toy-like props next to real-sized ones (the Kitchen's true-size rule, §4).
- A frame-rate drop: the 40-prop and triangle budgets still hold (`LevelDef.MaxProps`, `ArtCheck`).
- A locked or unreachable room, or a rooms map that runs off an iPad screen.

## 3. Where it sits

- The order becomes: 1 Home Office (1–25), 2 Kitchen (26–50), 3 Café (51–75), 4 Library (76–100), 5 Gaming Den
  (101–125), **6 Garden (126–150), 7 Game Night (151–175), 8 Haunted Hall (176–200)**.
- Each room follows the existing pattern: every 5th level is Hard (130, 135, …), about 6 levels per room use the
  back desk, shots run 5–10, and the room's last level is its finale (Hard, back desk), except where §5 says Feast.
- Bands are unchanged (`ClearRateBand`): normal 0.35–0.95, hard 0.15–0.65, feast 0.60–1.00. Every level passes its
  band in the playtest bot (`tools/unity/playtest-bot.sh`), which writes `docs/playtest/room6-8-report.*`.
- Every prop is a target (owner, checkpoint 2). The two-desk rule still holds: tall or heavy things stay outside the
  back desk's span (x ±0.6), and only light things go on the back desk.

## 4. New things to knock over

Sizes are true to the mug (0.35 tall = a real 10 cm mug, so 1 real cm ≈ 0.035 units), as in the Kitchen. Game pieces
are the one exception: real dice and meeples (1–3 cm) would be specks, so Game Night uses **party-size** pieces, all
at one shared scale, like the jumbo foam dice sold for game nights. Masses follow the material. Glass shatters; food,
wood, plastic and pumpkins pop with a puff of crumbs in their colour, as the Kitchen food does.

| Room | Kind | Source (pack) | In game (about) | Breaks |
|---|---|---|---|---|
| Garden | Pie (apple, cherry) | Baked Goods `pie_apple`, `pie_cherry` | 0.70 across (20 cm) | pop |
| Garden | Cake (birthday, chocolate, strawberry) | Baked Goods `cake_*` | 0.70 across, 0.40 tall | pop |
| Garden | Baguette | Baked Goods `baguette` | 1.0 long (30 cm, half a real one) | pop |
| Garden | Waffle stack | Baked Goods `waffle_stacked` | 0.40 across | pop |
| Garden | Wine bottle | Picnic `wine_bottle` | 1.0 tall (30 cm) | shatter |
| Garden | Thermos | Picnic `thermos` | 0.85 tall (24 cm) | pop |
| Garden | Picnic basket | Picnic `picnic_basket_round` | 0.9 across | pop |
| Game Night | Die (D6, four colours) | Board Game `D6_*` | 0.18 (party-size) | pop |
| Game Night | D20 (four colours) | Board Game `D20_*` | 0.22 | pop |
| Game Night | Meeple (four colours) | Board Game `meeple_*` | 0.25 tall | pop |
| Game Night | Pawn (four colours) | Board Game `pawn_B_*` | 0.35 tall | pop |
| Game Night | Domino | Board Game `domino_tile_*` | 0.36 × 0.18 × 0.06, stood on end | pop |
| Game Night | Coin stack | Board Game `coin_10_gold/silver` | 0.20 across | pop |
| Game Night | Dice cup | Board Game `container_A_tall` | 0.35 tall | pop |
| Haunted Hall | Pumpkin (orange, yellow) | Halloween `pumpkin_*_small` | 0.40 across (11 cm) | pop |
| Haunted Hall | Jack-o'-lantern (orange, yellow) | Halloween `pumpkin_*_jackolantern` | 0.70 across (20 cm) | pop |
| Haunted Hall | Skull | Halloween `skull` | 0.45 (13 cm, a prop skull) | pop |
| Haunted Hall | Skull candle | Halloween `skull_candle` | 0.55 tall | pop |
| Haunted Hall | Candelabra | Halloween `candle_triple` | 0.70 tall | pop |
| Haunted Hall | Lantern | Halloween `lantern_standing` | 0.70 tall | shatter |

- About 20 new kinds. Each needs a `PropKind` (appended, never reordered), a source and scale beside
  `KitchenPropSources`, a hit and a break sound reused from the existing sets by material, a crumb colour, a player name
  in `UiStrings`, a row in `docs/asset-licenses.md`, and must pass `ArtCheck` (≤ 1,500 triangles per prop).
- The builder may drop a kind that won't settle or stack stably, or swap it for a sibling model in the same pack, and
  lists every swap.
- Older kinds return where they fit: the Garden reuses the Kitchen's teapot, wine glass, cupcake, croissant, apple,
  sandwich, jam jar, cheese and dinner plate; Game Night reuses the hourglass, soda can, books and paper cups; the
  Haunted Hall reuses candles, books and the hourglass.

## 5. The levels

- **Garden (126–150):** a garden party. New kinds arrive a few at a time. Five **Feast** levels (127, 133, 138, 143,
  148) heap 25–40 treats and get extra shots, as in the Kitchen; they never sit on a Hard slot. Level 150 is the
  room finale (Hard, back desk).
- **Game Night (151–175):** domino chains are the signature: rows of standing tiles where one hit topples a line, then
  curves, splits and chains that knock over pawns and dice towers. Dice heaps and coin towers fill the rest. Level
  175 is the room finale (Hard, back desk).
- **Haunted Hall (176–200):** pumpkin pyramids, skulls on book plinths, candle rows behind lanterns, jack-o'-lanterns as
  heavy anchors. Level 200 is **the game's grand finale**: the biggest two-desk level, using things from every room,
  Hard, 10 shots (like 125).
- Layout code lives in `Room6Layouts`/`Room7Layouts`/`Room8Layouts` (split into `…Later` files like the others) built
  from `LayoutKit`; `Room<N>LevelBuilder` writes the assets; `GameLevelListBuilder` joins them in room order.

## 6. The rooms themselves

Each room uses the same room shell geometry (`tools/blender/props/room_shell.py`, a new STYLE) and desk
(`office_desk.py`, a new style), plus pack furniture placed by a `Rooms/` builder, like the other five.

| Room | Look | Pack furniture | Accent | Music (reused) |
|---|---|---|---|---|
| Garden | A sunlit garden room (conservatory): grass-green floor, sky walls, white trim; a white garden table. | Pretty Park hedges, bushes, flowers, a tree, bench and street lantern (the fountain is over the triangle budget) | sky `3FA2E0` | `cozy_puzzle_stage_select_bpm100` (the Library's) |
| Game Night | A warm living room at night: tan floor, deep red walls; a green-felt game table. | KayKit Furniture couch, bookcase, lamp, rug; Board Game flags and buildings on shelves | cherry `D93F4B` | `cozy_puzzle_in-game_1_bpm118` (the Café's) |
| Haunted Hall | A dusky stone hall: slate floor, plum walls, a dark wood table; orange and violet candle glow. | Halloween pillars, arch, coffin, standing lanterns, a dead tree, gravestones and candles | plum `C2459E` | `cozy_puzzle_in-game_2_bpm90` (the Home Office's) |

- Music: the five tracks in the game are all in use and there is no sixth downloaded. Rather than download, the new
  rooms reuse tracks (each from a room far away in the order, never the Kitchen's). This breaks the Kitchen spec's
  "no room reuses another's track" for rooms 6–8 only; a new track per room is a later swap once the owner OKs a download.
- Nothing in a backdrop may block the shot or the view of the table (RoomKit's wall-flush helpers, as in the others).

## 7. Rooms map with eight rooms

- The map shows eight cards. To fit an iPad (canvas about 1247 × 1662), cards get shorter (180 → 132 px, gap 20 →
  12) and the panel is sized to its content; text sizes shrink to fit. No scrolling.
- New UI strings: the three room names. Accents per §6.

## 8. Done when

- 200 levels play in order, wrapping from 200 to 1; the room map shows 8 rooms with the right states.
- Every new level passes its bot band; every level is stable at spawn and within budget (existing EditMode and
  PlayMode checks run over all 200).
- Each room's look checked by snapshot on iPhone and iPad sizes.
- The owner's device check: the three rooms' look, sizes, the domino chains and the finale.

## 9. Build order

1. Rooms map for 8 rooms (§7) and the room-count plumbing, with tests.
2. Garden: shell, desk, backdrop, props, 25 layouts, bot-tuned, snapshots. Commit.
3. Game Night: the same. Commit.
4. Haunted Hall: the same, plus the grand finale and the 200 → 1 wrap. Commit.
5. Full EditMode and PlayMode suites, docs (CLAUDE.md, licences), iOS build.
