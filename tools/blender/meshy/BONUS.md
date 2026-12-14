# Meshy props for bonus sets

How each bonus-set prop and decor piece was made (bonus sets spec, prop pipeline). Sources are the owner's Meshy files
(Pro plan, commercial use), kept git-ignored in `download-assets/ai/bonus/<set>/`. Re-run only to replace a prop.

CLI: `npm exec --yes --package=meshy-cli@0.4.0 -- meshy …` (API key from the owner's environment).

Pipeline: `tools/blender/build.sh meshy-props` → `meshy/build_props.py` reads each row of `meshy/props.py` (GLB, height,
triangle budget, break pieces) and writes `Assets/_Game/Art/Generated/Bonus/<Name>.fbx` (+ `<Name>_broken.fbx`),
recoloured onto the Tiny Treats atlas so the props match the game's flat low-poly look.

Prompt style: one object, low-poly, flat solid colours, no text or logos, simple chunky shapes, real proportions,
standing upright on a flat base, plain background.

## Birthday Bash (`download-assets/ai/bonus/birthday/`)

| Prop | Prompt | Task id | Credits |
|---|---|---|---|
| GiftBoxSmall | A small square cube gift box, low-poly, bright blue wrapping paper with a yellow ribbon cross on every side and a small yellow bow on the flat top, simple chunky shapes, flat solid colours, sitting on a flat base | preview `01a27020-8a13-764e-b873-e7791955b5c9`, refine `01a27023-9784-71d6-b450-7d985e0a9d89` | 20 + 10 |
| GiftBoxTall | A tall rectangular gift box standing upright, twice as tall as wide, low-poly, pink wrapping paper with a white ribbon cross and a small white bow on the flat top, simple chunky shapes, flat solid colours | preview `01a27020-955e-7398-9e01-30ac63f79f28`, refine `01a27024-edce-7176-bead-764a28037fb2` | 20 + 10 |
| CakeBig | A wide round single-layer birthday cake, low-poly, flat top with white frosting and colourful sprinkles, pink frosting sides, short and wide like a drum, simple chunky shapes, flat solid colours, no candles | preview `01a27020-a12d-7495-8a98-f5533ee6807a`, refine `01a27025-eee5-7542-a00e-78b842a045be` | 20 + 10 |
| CakeSmall | A small round single-layer cake, low-poly, flat top with white frosting, chocolate brown frosting sides, short and wide like a drum, simple chunky shapes, flat solid colours, no candles | preview `01a27020-aea8-7307-b465-031d6bcfcf48`, refine `01a27026-eff9-7354-8950-af977cccedd5` | 20 + 10 |
| PartyCup | A plastic party cup standing upright, open top, slightly tapered, low-poly, bright red outside and white inside rim, simple chunky shapes, flat solid colours | preview `01a27020-bcf5-7413-8154-7fdf396c8c86`, refine `01a27027-f095-760a-a764-6c96142d9eb2` | 20 + 10 |
| PartyHat | A cone-shaped birthday party hat standing on its round base, low-poly, yellow with blue polka dots and a small pink pompom on the tip, simple chunky shapes, flat solid colours | preview `01a27020-d13c-76b3-a665-74206082530b`, refine `01a27028-f298-765d-af6f-92b9e295fd73` | 20 + 10 |
| Pinata | A five-pointed star pinata standing upright on one edge, thick and chunky, low-poly, bright paper-fringe colours with each point a different colour (pink, yellow, blue, green, orange), simple shapes, flat solid colours | preview `01a27020-e0fd-7051-bfb3-a2b9008d9887`, refine `01a27029-a4d4-7405-9df7-22af30aa0d3e` | 20 + 10 |
| Bunting | A short string of five triangular party flags hanging in a gentle curve, low-poly, flags in pink, yellow, blue, green and orange, simple chunky shapes, flat solid colours | preview `01a27020-f825-75f4-b509-af898e1c2cd4`, refine `01a2702a-5a5b-7335-a366-61b84b5ac3a4` | 20 + 10 |
| BalloonCluster | A bunch of five round party balloons tied together with strings meeting at a small weight on the ground, low-poly, balloons in red, yellow, blue, pink and green, simple chunky shapes, flat solid colours | preview `01a27021-0bab-728a-8319-4e33cd4ce41d`, refine `01a2702a-cf80-7527-b3d9-c98a8c9e643b` | 20 + 10 |
| SodaBottle (dropped) | A glass soda bottle standing upright with a red cap, low-poly, green tinted glass body with a white label band, simple chunky shapes, flat solid colours, no text | preview `01a27020-ec79-7026-b5a5-e613a6f6287f` | 20 |

Total 290 credits (10 previews with remesh to 1500 triangles, 9 refines at 2k, no PBR). Refine prompt: "flat solid colours, bright cartoon colours, no gradients, no text, no logos". The bottle was dropped: its shape came back close to a well-known soft-drink bottle.
