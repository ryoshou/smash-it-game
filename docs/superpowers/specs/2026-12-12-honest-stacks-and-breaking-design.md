# Honest stacks, impact breaking and chain combos — design (part 1)

Date: 2026-12-12 · Owner decisions in this conversation are marked **(owner)**; my calls are marked **(call)**.

## Why

Players should stay because every shot looks physically right and pays off. Today two things work against that:

1. Props rest on round tops (tomato on tomato, pumpkin on pumpkin, onion on onion…). It looks wrong and the
   physics can't honestly hold it.
2. Props only react when they land on the floor; food just pops whole with a crumb puff. A stack collapsing on the
   desk shows nothing, so a great shot feels the same as a lucky one.

This is part 1 of option 2 **(owner)**: upgrade the existing 12 rooms / 300 levels for the soft launch. Part 2 — new
mixed-theme maps after level 300 with props made in Meshy for chain reactions — is designed separately afterwards.

## Goals

- **Honest stacks.** A prop may only rest on a prop with a flat top. A check over all 300 levels enforces it.
- **Impact breaking (option A, owner).** A breakable prop breaks when any hit is hard enough: the ball, another prop,
  the desk edge or the floor. Landing on the floor from the desk always counts as hard enough.
- **A reaction per material** — shatter, splat, crumbs, chips, dent — so a falling stack becomes a visible chain.
- **Combo feel (option b, owner).** Breaks and knock-offs close together form a chain: rising pitch, a "×2, ×3…"
  pop, a short slow-motion and a cat cheer on long chains. Stars and scoring do not change.

## Non-goals

- No new levels, rooms or Meshy maps (part 2). No scoring, star or shot-budget change.
- No change to frozen feel: existing ShotTuning defaults, ball physics, camera, pouch, keycap colliders/masses,
  Room 1 layouts, back desk position. New tuning fields are added, none changed.

## Anti-goals (failure even if it works)

- Things bursting on a light touch — the squash-on-touch you switched off on 2026-11-12.
- Every target breaking in place from one ball hit, making levels trivial.
- Effects that hide the next shot, linger, or drop frames on a mid-range Android phone.

## 1. Honest stacks

- `PropSpec` gains `hasFlatTop` (bool), set per kind in the prop builders.
- **Flat top (call):** keycaps, books, dice, toy blocks, gem dice, crates, cooler, parcels, pillows, plates, dinner
  plates, bowls (upright), cookie tins, waffle stacks, cheese wheels, donuts lying flat, macarons, cinnamon rolls,
  pies, sandwiches, spice jars, jam jars, stock pots, picnic basket, cans, paper cups, mugs, keycap space/enter.
- **Not flat (call):** tomato, apple, onion, potato, lettuce, grapes, pumpkin, jack-o'-lantern, skull, cream puff,
  egg, muffin, cupcake, bread loaf (domed), baguette, croissant, game controller, burger, and every tall/thin
  prop (bottles, candles, lamp, hourglass, meeples, pawns…).
- A pure rule `StackRule` finds, for each placement with base y > 0, the prop it rests on (same desk, footprint
  overlap, base height within a small tolerance of the lower prop's top) and reports it if the lower prop isn't flat.
- An EditMode test runs `StackRule` over every level in `GameLevelList` and names each bad level and pair.
- Levels the test flags are re-laid out in their `Room<N>Layouts` builders (Rooms 2, 5, 6, 8, 10, 12 per today's
  scan): round props go on the desk or on a flat base; the level keeps its target count, idea and difficulty band.
  Room 1 is untouched (it passes already). Re-run the playtest bot for every changed room.

## 2. Impact breaking

- `PropSpec` gains `material`, a new enum `PropMaterial`: Ceramic, Glass, SoftFood, FirmFood, Paper, Toy, Wood,
  Metal. (Fizzy soda keeps its own Burst rule.)
- Every gameplay number lives in `ShotTuning` as new fields, per material: **break speed** (relative impact speed
  that breaks it). Toy, Wood and Metal never break; their hit makes a reaction only.
- Rule (pure, `BreakRule`): break when `relativeSpeed >= breakSpeed(material)` against any collider, or on any floor
  landing (as today). Replaces the floor-only rule for breakable materials.
- **The ball counts as a hit (call).** Break speeds are tuned so a full-power direct hit breaks glass and soft food,
  but not plates, ceramic or firm food — those need a fall or a heavy prop landing on them. Light nudges (below
  today's `propImpactMinSpeed`) never break anything.
- Breaking on the desk counts as cleared, as breaking already does today. The playtest bot re-balances every room;
  any level that leaves its band is re-laid out.

## 3. Reactions per material

All pooled, capped per frame, visual-only (pieces/chunks don't push other props), fading within ~2 s; stains ~4 s.

| Material | Breaks into | Reused from today |
|---|---|---|
| Ceramic, Glass | pre-fractured pieces + shards puff + crack sound | Shatter + DebrisPool |
| SoftFood | splat burst in the prop's colour + stain on what it hit | the unused Splash/Squash code |
| FirmFood | crumbs and 3–6 chunks in the prop's colour | crumb puff, extended |
| Paper | confetti-like scraps | new |
| Toy, Wood | chips + knock sound, prop stays whole | new |
| Metal | dent clank + dust, prop stays whole | new |

Pumpkins and jack-o'-lanterns (FirmFood) get real broken chunks made with the existing pre-fracture pipeline,
because they are big enough to show it **(call)**. Effects listen to `GameEvents`; gameplay never references Juice.

## 4. Chain combo

- A pure `ChainCounter` in Core: every break or knock-off within `chainWindowSeconds` of the previous one extends
  the chain; the chain ends when the window passes or the shot resolves. Numbers in `JuiceConfig` (feel):
  window ≈ 0.6 s, slow-mo threshold 4, slow-mo 0.4 s at half speed, once per shot.
- At ×2 and up: a "×N" pop at the break point and the break sound pitched up a step (capped).
- At the threshold: the short slow-motion and the cat cheer. Slow-motion scales time only; it does not change what
  happens physically.

## Testing

- EditMode: `StackRule` (cases + all levels), `BreakRule` per material and the floor rule, `ChainCounter` timing.
- PlayMode: a tomato dropped onto a plate breaks; a toy block dropped the same way doesn't; a toppled three-prop
  stack produces a chain of 3.
- Playtest bot: every changed room back in its bands. Effects themselves are checked by eye (snapshots + device).

## Left to the builder

Exact break speeds, effect counts and colours, the stack-overlap tolerance, and how each flagged level is re-laid
out, within the goals above.

**As built (2026-12-12):** break speeds glass 3, ceramic 6.5, soft food 2.5, firm food 6.5 m/s; the ball's hits count
at 0.35 of their speed (a full-power ball, ~3.85, breaks glass and soft food only); a shard never breaks anything (a
20 g sliver was flying into neighbours at up to 26 m/s and clearing whole rows of glass in one shot). Re-balance:
out-of-band levels fixed by shot count within each room's 5–10 rule, and where that could not reach, by fewer book
plinths (Room 8) or extra mustard/jam-jar/pie targets (Rooms 2, 6, 9). Room 1 L16 read 1.00 against the 0.95
ceiling (0.93 on main); the owner cut it to 4 shots (layout untouched), now 0.63 — the one level under Room 1's 5-shot floor.
