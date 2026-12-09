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
