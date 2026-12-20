# Meshy hats for the Closet

How the six Closet hats were made (spec 2026-12-18-stars-closet-reminders, Task 8). Sources are the owner's Meshy files
(Pro plan, commercial use), kept git-ignored in `download-assets/ai/hats/<Name>/model.glb`. Re-run only to replace a hat.

CLI: `npm exec --yes --package=meshy-cli@0.4.0 -- meshy …` (the owner's logged-in session).

Pipeline: `tools/blender/build.sh meshy-hats` → `meshy/build_hats.py` reads each row of `HATS` in `meshy/props.py` and writes
`Assets/_Game/Art/Generated/Hats/<Name>.fbx` + `<Name>.png`: welded, decimated to 800 triangles, scaled so the widest
horizontal extent is `HAT_WIDTH` (0.289 m, the smallest cat's head), centred on the origin with its lowest point on z = 0
(`CatWardrobe` sets that base on the cat's `HatSpot`). Each hat keeps Meshy's own texture (512 px) on its own material,
like the cats. `Editor/HatPrefabBuilder.cs` makes the prefabs and `Smash/Build Cosmetic Catalog` links them.

Prompt style: one hat alone, no head or mannequin, low-poly cartoon, flat solid bright colours, no text or logos, flat round
underside, simple chunky shapes. Refine: texture 2k, no PBR, "flat solid colours, bright cartoon colours, no gradients,
no text, no logos".

| Hat | Prompt (before the shared style) | Preview | Refine | Credits |
|---|---|---|---|---|
| PartyHat | reuses the Birthday Bash model `bonus/birthday/PartyHat/model.glb` (BONUS.md) | (bonus set) | (bonus set) | 0 new |
| ChefHat | A tall puffy white chef's hat, round flat base band with a tall pleated mushroom-shaped top | `01a294b4-8a77-72ac-8025-ff6c28aed60a` | `01a294b5-b4df-7529-b30e-9dfb976c5bcc` | 20 + 10 |
| Beret | A soft round red beret with a small stalk on top, wide flat disc shape | `01a294b4-956d-7762-96e3-44686180e4d0` | `01a294b5-ecdc-756b-aa77-59841e2757ea` | 20 + 10 |
| StrawHat | A yellow straw sun hat with a wide flat round brim and a rounded crown with a red ribbon band | `01a294b4-a45b-77b1-9d2e-7474473228cf` | `01a294b5-f540-72b7-a4c5-379e95cb2a60` | 20 + 10 |
| WizardHat | A tall pointy purple wizard hat with a wide round brim and a yellow band with a gold star, slightly bent tip | `01a294b4-b0a5-722d-afb4-b30e29eea2c6` | `01a294b5-fcea-7553-b276-d7447e93a114` | 20 + 10 |
| Crown | A golden king's crown with five chunky points topped with round balls and red jewels on the band | `01a294b4-bd64-721d-9525-8d3714aa814e` | `01a294b6-0472-7322-bfde-3388baa2b424` | 20 + 10 |

Running total: 150 credits (5 previews at 20 = 100, 5 refines at 10 = 50; balance 322 before, 172 after). Meshy came back with a
pink beret (orange rim) and an orange straw hat and crown; kept as generated.
