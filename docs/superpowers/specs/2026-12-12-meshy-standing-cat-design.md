# Meshy standing cat: rigged and animated by Meshy

Date: 2026-12-12 · Owner decisions in this doc are marked **(owner)**; everything else is the designer's call.

## Why

The current cat is a sitting Meshy model with a skeleton we made ourselves (17 bones, no hind legs). Its hand-made
takes stretch and tear, and it can't stand, walk or box. The owner wants a cat "rigged properly so it can do any
animation" **(owner, 2026-12-11)**. Meshy rigs only two-legged characters, and every move in its animation library is
for a two-legged skeleton. So the new cat is a **standing, two-legged cartoon cat** that Meshy rigs and animates
**(owner picked this over a four-legged cat we'd animate by hand)**, and it still **sits** when nothing is going on
**(owner)**.

## Goals

- A new cat made in Meshy, rigged by Meshy, with every take from Meshy's animation library: no hand-keyed takes.
- The behaviour below, agreed with the owner 2026-12-12.
- ~~Same art rules as every model: ≤ 8,000 triangles, one atlas material, flat atlas colours (`ArtCheck`).~~
  Superseded 2026-12-13 (`2026-12-13-cat-looks-design.md`): Meshy's own texture on a material per cat, ≤ 12,000
  triangles, standing at rest (no Sit / StandUp / SitDown).
- About as big on screen as today (shown ~0.66 m), and never covering the slingshot, the pouch or the aim dots.

## Non-goals

- Paw licking (no such move in the library) **(owner accepted)**.
- Walking around the slingshot while the player aims **(owner accepted)**. A one-off walk-in at level start is a
  possible later extra, not in this work.
- Changing anything about shot feel, camera, slingshot or levels.

## Anti-goals (a failure even if it runs)

- Mesh stretching, tearing or limbs passing through the body in any take.
- The cat blocking the slingshot or the aim line in any pose.
- A cat that looks unlike the game's flat toy style, or a licence we can't record.

## Behaviour (owner, 2026-12-12)

| Moment | The cat |
|---|---|
| Nothing happening | sits cross-legged on the floor beside the slingshot |
| Left alone ~25 s (`JuiceConfig.catDozeSeconds`) | dozes off, sitting; any pull wakes it |
| Player pulls the slingshot | stands up, then a boxing guard that bounces while aiming ("fighting cat") |
| Ball in the air | waves both paws over its head on a loop ("Happy Cat") |
| Props fall / level won | victory cheer or happy jump; a short dance on a level win |
| Miss / level lost | angry stomp |
| A few seconds after the shot settles (`JuiceConfig.catSitDelaySeconds`, new, default 3 s) | waves and sits back down |

Pulling again while it's already standing goes straight to the guard, with no stand-up.

## Approaches considered

1. **Standing two-legged cat, rigged and animated by Meshy.** Picked by the owner. The rig and takes come from Meshy,
   so nothing is hand-keyed; most wanted moves already exist in the library.
2. Four-legged cat from Meshy, skeleton and every take made by us in Blender. Rejected: slow, and hand-keyed takes are
   what looked broken.
3. Keep the sitting cat and repair its weights. Rejected: still can't stand, walk or box.

## Pipeline

### 1. Concept image (owner picks)
`text-to-image` (GPT Image, 9 credits each), 2–4 images: a chunky cartoon orange cat with a cream muzzle, chest and
paws, standing on two legs, full body, front view, **A-pose** (arms slightly away from the body, legs apart), plain
white background, flat colours, toy-like, big head and eyes like the current cat. The owner picks one. The prompt is
recorded in `tools/blender/cat/PROMPT.md`.

### 2. Model
`image-to-3d` from the picked image with `--pose-mode a-pose` and texture on. Meshy rigging takes **at most 300,000
faces and needs a textured model**, and the last textured Meshy cat was 1.55 M triangles. So:
- preferred: `--model-type smart-topology --target-polycount ~10000 --should-texture true` (a textured low-poly in one
  task; price not on the price list, so check `consumed_credits` after);
- fallback: a standard model (30 credits), then `remesh` to ~10,000 triangles (5 credits), checking that the texture
  survives the remesh before rigging.

### 3. Rig
`rigging` on the textured low-poly (5 credits). Keep the rigged GLB.

### 4. Takes
`animate` with up to 10 actions per request (3 credits per action). Candidates from the catalog (ids from
`meshy animation-catalog list`, 2026-12-12):

| Our take | Catalog candidates |
|---|---|
| Sit (loop) | Sit Cross-legged on Floor (363) |
| StandUp | one of Stand Up 1–10 (344–353) that starts from sitting on the floor |
| Guard (loop) | Boxing Practice, Left/Right Jab from Guard |
| Cheer (loop) | Cheer with Both Hands Up, Big Wave Hello (28) |
| Celebrate | Victory Cheer, Happy Jump |
| Dance (level win) | one short dance from the 20 |
| Annoyed | Angry Stomp |
| SitDown | Stand Wave and Sit Down (302) |
| Doze (loop) | Sit and Doze Off |
| Idle (standing loop, between result and sitting down) | Idle |

Before buying, the designer shortlists one per row and shows the owner the catalog's preview GIFs; the owner OKs the
list **(owner checkpoint)**. Sit, Doze and the end of SitDown must match each other (all cross-legged on the floor);
if no sit-down ends cross-legged, Sit and Doze use whichever floor pose SitDown ends in.

### Cost
Estimate from the price list (docs.meshy.ai/en/api/pricing, read 2026-12-12) and the CLI planner: concept images
~18–36, model ~30–40, remesh 5 if needed, rig 5, ten takes 30, so **about 90–120 credits**. Balance 1,056. Any rerun
or extra stage beyond this plan is asked of the owner first.

### 5. Blender build (`tools/blender/build.sh cat-rig`, new)
A new script `tools/blender/cat/build_rigged.py` (the old `cleanup.py` sitting-cat path is retired):
- import the rigged GLB and each take's GLB; keep one armature and copy each take's action onto it, named as above;
- make every take play in place: drop the root's sideways and forward travel, keep its height;
- reduce to ≤ 7,500 triangles if needed, keeping the skin weights;
- reuse `cleanup.py`'s colour transfer (nearest atlas cell per face, plain orange, smoothing) and repaint to atlas UVs;
- face the camera (Blender +Y = Unity +Z as for other models) and scale to the agreed height;
- export `Assets/_Game/Art/Generated/Cat.fbx` with every take.
Tests in `tools/blender/tests/`: every take is present, the triangle budget is met, the UVs sit in atlas cells, and
no take moves the root sideways or forwards.

### 6. Unity
- `CatAnimatorBuilder`: the states and transitions for the behaviour table (Sit default; Sit → StandUp → Guard on
  Aiming; Guard → Cheer on fire; any → Celebrate/Dance/Annoyed on results; → Idle; Idle → SitDown → Sit after the
  sit delay; Sit ↔ Doze). Loop Sit, Guard, Cheer, Idle, Doze. Still writes the Cat prefab with `CatScale`.
- `CatReactions`: drives the new parameters from `GameEvents` as today; adds the sit-down timer.
- `CatIdleClock`: only dozing remains (Lick/Box fidgets go), counting only while sitting.
- `ArtPostprocessor` keeps importing the cat as Generic.
- `PlaceCat` / `CatScale` may move the cat sideways or shrink it if the standing cat covers the slingshot.

### 7. Tests
- EditMode: `CatIdleClock` and the new sit-delay rule (plain C# in `Core/`).
- PlayMode, `CatPlayTests`: Pull → Guard (via StandUp from sitting), Fired → Cheer, RoundWon → Celebrate or Dance,
  Missed → Annoyed, settled → back to Sit.
- Snapshots of every take (`snapshot.sh --cat Take:s`) for the owner to judge **(owner checkpoint)**.

### 8. Records
`docs/asset-licenses.md` row for `Cat.fbx` (Meshy image-to-3D + rigging + animation, owner's Meshy Pro plan, date);
`PROMPT.md` with the prompts, task ids and catalog action ids; project notes and memory.

## Left to the builder

- Exact catalog moves per row (after the owner sees the GIFs), the dance, and the stand-up variant.
- Smart-topology vs standard + remesh, depending on what the first model gives.
- Exact on-screen size and position, by snapshot.
- Blend times between takes.

## Designer's calls the owner should check

- The old sitting-cat path (`cleanup.py`, `landmarks_*.json`, `actions.py`) and the blockout fallback (`build.sh cat`)
  are retired: their takes don't fit the new animator. Git history keeps them.
- "About 0.66 m" means the cat's **standing** height; sitting it will be lower.
- Celebrate plays when a shot knocks props off; Dance only on a level win.
- The sit-down delay is a new `JuiceConfig` number (3 s), next to the doze time.

## Constraints

- Meshy CLI 0.4.0, Pro plan (the API needs Pro); the owner's credits.
- Project rules: no new packages; scenes and prefabs only from editor builders; frozen shot feel; every art file has a
  licence row; models through Git LFS.
