# UI feedback: floating HUD, centred Next, level on Play — design

Date: 2026-12-10 · Follows step B (`2026-12-05-vector-ui-screens-design.md`, on main). Approved by the owner 2026-12-10.

## Intent

Owner feedback after step B: the in-play top bar's grey zones look bad, the gear sits on a stray square, "Shots: 12"
text is weak, Next is hard to reach, and the home screen's level badge in the corner is easy to miss. References the
owner supplied (`IMG_3672.png` shots counter, `IMG_3671.PNG` level wrapper, both from another game): layout ideas
only, built from our dobo_ui pieces; nothing copied.

## Goals

1. **Gear:** the in-play gear is the plain round yellow gear button, nothing behind it.
2. **Shots:** a square tile with the remaining shots as a big number, a small yellow "Shots" tab on its top edge,
   top-left.
3. **Next:** the result card moves down so its main button (Next / Enter the room / Retry) is centred on the screen,
   in easy thumb reach. The sunburst stays centred on the card.
4. **Top of the screen:** the dark top bar is removed. Shots tile (left), Level as a small yellow label (centre) and
   the gear (right) float over the room.
5. **Home:** the level badge and room tag leave the top-left. The Play button reads "Level 32"; a yellow ribbon tab
   overlapping the button's top edge reads the room's name ("Home Office").

## Non-goals / anti-goals

- No change to what any button does, the flow, the feel, or the other popups. No per-room UI colour.
- No pack PNG in git (same rule: new pieces get manifest rows, tracked metas, licence rows).
- Failure: HUD text unreadable over a bright room; the ribbon or tile overlapping room props a player must aim at;
  long level names ("Level 137 · Feast!") overflowing the label; the room name overflowing the ribbon.

## Approaches

- **Floating pieces (chosen, owner approved).** Drop `topBarEmpty`; each HUD element gets its own pack piece. Matches
  the owner's reference, leaves the room visible, fixes goals 1, 2 and 4 in one move.
- Keep the bar and restyle its zones: rejected, the grey strips are the sprite itself.

## Design

- Pieces: Shots tile on `cardContainer_cream` (already imported) with a dark number; the tab and the HUD level label on
  `Headers/header_yellow.png` (new); the home ribbon on `Headers/headerAsim_yellow.png` (new). `topBarEmpty` leaves
  the manifest. White text with the dark outline on yellow, as elsewhere.
- Strings: `shotsFormat` becomes `"{0}"` and a new `shotsTitle = "Shots"` fills the tab; the existing asset is migrated
  by `MetaAssetBuilder`. Home's Play label shows `levelFormat` (the "Play" string stays for the room map).
- HUD names stay (`Shots`, `Level`, `Pause`, the `Hud` references) so tests keep finding them.

## Left to the builder

Exact sizes, gaps, text sizes, and the precise height of the Next button (centre or a little above) — by snapshot on
iPhone, iPhone SE and iPad, in at least one bright and one dark room.

## As built (2026-12-10)

- HUD (reference px): Shots tile 170 on `cardContainer_cream` at 2.4 units (thin band, hidden under the tab), number 96
  in dark ink; tab 150×58 rising 16 above the tile. Level label 380×76 on `header_yellow`, text 44 (min 20). Gear: the
  yellow round button, 36 in from the right, nothing behind it.
- Result card and sunburst sit 112 below the screen centre, so the main button's centre is mid-screen.
- Home: Play reads "Level N"; ribbon 560×110 on `headerAsim_yellow`, dipping 28 into Play's top edge, text 52.
- `shotsFormat` is `"{0}"` and `shotsTitle` is "Shots"; `MetaAssetBuilder` migrates the shipped "Shots: {0}".
- Snapshots in `/private/tmp/claude-501/s/167875295008/scratchpad/c/`: HUD (`hud3t.png`, `hudset.png` SE), win
  (`win.png`, `win-se.png`), lose SE (`lose-se.png`), home (`home.png`, `home-se.png` with "Haunted Hall",
  `home-ipad.png`).

## Owner change (2026-12-14)

Play says "Play" again (`UiStrings.play`); the ribbon over it (now "Level Ribbon") shows "Level N"; home shows no
room name (`HomeScreen.Show` no longer takes one). Same sizes as above.
