# Meshy yarn ball and slingshot

Date: 2026-12-13 · Owner decisions are marked **(owner)**; everything else is the designer's call.

## Why

The ball is a plain pink sphere, a stand-in since 2026-11-12, and the slingshot is a Blender-carved frame with flat
red line bands. Both sit mid-screen every shot. The owner wants a real **ball of yarn** and a slingshot that **matches
the game better and looks better**, made in **Meshy** **(owner)**. The wooden frame idea stays **(owner: "wood frame is
good already")**.

## Goals

- A Meshy yarn ball: chunky wound coral-pink yarn with visible strands, loose end tucked in, the same size (0.18 m).
- A Meshy carved wooden Y slingshot in the game's soft toy style, with a wrapped handle. Its fork tips land exactly on
  today's band anchors (x = ±0.13, up 0.192), so the bands and the pouch stay where they are.
- Rounder, softer bands (thicker, warm red) and a small leather pouch cup behind the loaded ball.
- Each model keeps Meshy's own texture on its own material, as the cat does.

## Non-goals / anti-goals

- No change to shot feel: ball collider, mass, pouch position, band anchors, camera, ShotTuning are frozen.
- Nothing flaps or dangles (a loose yarn tail would read as a bug in flight).
- A model that looks photo-real or out of place next to the cat and props is a failure even if it runs.

## Approaches

1. **Meshy text-to-image concepts → image-to-3d (low poly, textured) → Blender fit script.** Picked. Same path as the
   cat; the owner picks each look from 3 concepts.
2. Meshy text-to-3d directly. Rejected: no chance to pick the look before paying for the model.
3. Improve the Blender models by hand. Rejected: the owner asked for Meshy.

## Pipeline

1. 3 concept images each (GPT Image, 9 credits each); the owner picks.
2. `image-to-3d` smart-topology, textured, 1k texture: ball ≈ 3,000 triangles, slingshot ≈ 5,000.
3. `tools/blender/props/meshy_fit.py` (new): imports the GLB, centres the ball at its origin and scales it to 0.18 m;
   stands the slingshot on its origin, scales it so the fork tips sit at the anchors, adds `BandAnchorL/R`; writes
   `Generated/YarnBall.fbx`, `Slingshot.fbx` + their textures. The old Blender scripts are kept as fallback sources.
4. Scene builders use a per-model texture material instead of the atlas for these two. The ball's visual rolls with
   its flight (the body already rotates; nothing added to physics).
5. Prompts, task ids and credits in `tools/blender/meshy/PROMPT.md`; licence rows in `docs/asset-licenses.md`.

Budget ≈ 54 (concepts) + 2 models ≈ 85 credits.
