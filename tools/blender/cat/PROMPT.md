# Generating the AI cat (owner, with Meshy)

The shipped cat (2026-12-10) was made this way on the owner's Meshy Pro plan (commercial use allowed). Re-run it
only to replace the cat; `build.sh cat` still builds the blockout fallback.

## In Meshy (web)
1. Concept image (Meshy offered GPT Image, 1:1):
   > cute chunky cartoon cat toy sitting upright, full body, front three-quarter view, centered, big round head, big
   > dark oval eyes, small pink nose, small rounded ears with pink insides, orange tabby body with soft stripes, cream
   > muzzle chest and paws, short thick tail curled up beside the body, smooth simple shapes, flat colours, plain
   > white background, no shadow, no text, no props
2. Image to 3D from that image: texture **on**, **add low-poly** on with a middle face count (~19k triangles).
3. Download both as GLB into `download-assets/ai/cat/<yyyy-mm-dd>/`:
   - `cat.glb`: the untextured low-poly (the shape)
   - `cat_textured.glb`: the textured high-poly (the colours)

## Then Claude
`tools/blender/build.sh cat-ai` (cleanup.py): welds glTF seams, decimates to < 8,000 triangles, colours each face
from the nearest point on `cat_textured.glb` → nearest atlas cell (stripes become plain orange), smooths stray
faces, scales to 0.8 m, rigs from `landmarks_ai.json` (joints + `head_region`: the column above the chin line, measured from orthographic renders of
the fitted mesh; the head moves rigidly), adds the takes (`actions.py`: Idle, Aim, Release, Celebrate, Annoyed, plus the sitting extras Cheer, Box, Lick, Doze). Then rebuild the scene and check
`tools/unity/snapshot.sh … --cat Aim:1` etc.

## The cat in the game
`CatAnimatorBuilder` shows the model at ×0.825 (0.66 m). `CatReactions` drives it: Aim while pulling, Release then
Cheer (looping paw wave) while the ball flies, Celebrate/Annoyed at the result; left alone, `CatIdleClock` plays Lick
and Box in turns every `JuiceConfig.catFidgetSeconds` and Doze at `catDozeSeconds`; any pull wakes it. No walking:
the model has no hind-leg bones (owner 2026-12-11: don't change the model for it).
