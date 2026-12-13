# Meshy props for bonus sets

How each bonus-set prop and decor piece was made (bonus sets spec, prop pipeline). Sources are the owner's Meshy files
(Pro plan, commercial use), kept git-ignored in `download-assets/ai/bonus/<set>/`. Re-run only to replace a prop.

CLI: `npm exec --yes --package=meshy-cli@0.4.0 -- meshy …` (API key from the owner's environment).

Pipeline: `tools/blender/build.sh meshy` → `meshy/build_props.py` reads each row of `meshy/props.py` (GLB, height,
triangle budget, break pieces) and writes `Assets/_Game/Art/Generated/Bonus/<Name>.fbx` (+ `<Name>_broken.fbx`),
recoloured onto the Tiny Treats atlas so the props match the game's flat low-poly look.

Prompt style: one object, low-poly, flat solid colours, no text or logos, simple chunky shapes, real proportions,
standing upright on a flat base, plain background.

## Birthday Bash (`download-assets/ai/bonus/birthday/`)

| Prop | Prompt | Task id | Credits |
|---|---|---|---|
