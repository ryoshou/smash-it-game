# Cat variants: a calico and a "happy cat" coat — design

Date: 2026-12-12 · Owner approved the proposal in chat (2026-12-12)

## Intent
Make more Meshy cats beside the orange standing cat, so the owner can compare which is cutest and most
suitable, and so the game can switch cats later. Today the owner picks; players don't.

## Goals
- Two new cats, the same character as the orange cat (same face, pose, proportions, toy look), only the coat
  changes:
  - **Tam thể (calico):** white with orange and black patches. Picked over mèo mướp (tabby) because the game
    paints each triangle one flat atlas colour: big patches survive that, thin stripes went ragged last time.
  - **"Happy cat" coat:** mostly white with grey tabby patches on head, back and tail (the meme cat's colour
    mix only, not the meme itself).
- Every cat does all 10 takes the orange cat does, with the same reactions.
- A **debug-panel switch** cycles the cats in play; a **comparison sheet** shows all cats side by side.
- The orange cat stays the default until the owner picks.

## Non-goals
- No player-facing cat picker, no unlocks, no saved choice (later, if wanted).
- No new moves, no change to the cat's behaviour, size (0.66 m) or place.

## Anti-goals
- A variant that looks like a different character (other face or body) — that breaks the comparison.
- Ragged, noisy coats: patches must read cleanly at one flat colour per triangle.
- Spending credits without the owner's OK.

## Approaches
1. **Recolour the existing concept picture, then the normal Meshy pipeline (chosen).** Meshy image-to-image
   with `concept_1.png` as reference and a coat prompt → owner picks → image-to-3D → Meshy rig. Moves: first
   try the orange cat's bought takes on the new rig (same 24-bone Meshy skeleton, same bone names); buy moves
   only if they look wrong. Cost ≈ 3 pictures × 2 cats + model + rig ≈ 95 credits, + ≈ 27 per cat if moves
   must be bought.
2. Text-to-image from scratch per coat. Cheaper to describe, but the face and body drift, so the comparison
   is between different characters.
3. Repaint the orange cat's mesh in Blender. No credits, but the coat comes from hand-placed patches on a
   mesh that was coloured for orange, and the owner asked for Meshy cats.

## How
- **Sources:** `download-assets/ai/cat/<date>-<cat>/` per new cat (rigged.glb, its own take_*.glb if bought).
  `build_rigged.py` takes a source folder and an output name; it may read takes from another folder (the
  orange cat's) when the cat has none of its own. Each cat keeps its own coat colours: the orange-only
  recolour (red/terracotta → orange) applies to the orange cat only.
- **Output:** `Cat.fbx` (orange, unchanged), `Cat_Calico.fbx`, `Cat_Happy.fbx` in `Art/Generated/`.
- **Unity:** the cat builder makes one controller + prefab per cat, same state machine. The scene holds all
  cats under one parent, only one active. A small runtime roster shows one cat and hands its Animator to
  `CatReactions`, which rebinds. Debug panel: a "Cat: <name>" button cycles them. Default: orange.
- **Snapshot:** `snapshot.sh` gets `--skin <name>`; a comparison sheet of all cats × key takes is sent to
  the owner.

## Builder's calls (mine, open to change)
- Release builds carry all three cats (small: three ~7,500-triangle meshes on the shared atlas) until the
  owner picks; the losers can be dropped then.
- The switch isn't saved between runs.
- Licence rows per cat in `docs/asset-licenses.md` (Meshy Pro, 2026-12-12).

## Checkpoints with the owner
1. Pick one picture per coat (paid: pictures).
2. OK to buy moves for a cat, only if the reused takes look wrong.
3. Verdict on the comparison sheet.
