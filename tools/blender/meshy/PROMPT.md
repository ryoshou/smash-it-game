# Generating the yarn ball and slingshot (Meshy)

Bonus-set props (Birthday Bash and later sets) have their own record: `tools/blender/meshy/BONUS.md`.

Made 2026-12-13 on the owner's Meshy Pro plan (commercial use allowed). Design:
`docs/superpowers/specs/2026-12-13-meshy-yarn-ball-and-slingshot-design.md`. Sources (git-ignored) are in
`download-assets/ai/props/2026-12-13/{yarn,slingshot}/`. Re-run only to replace a model.

All steps use Meshy CLI 0.4.0 (`npm exec --yes --package=meshy-cli@0.4.0 -- meshy …`), each with
`--output-schema v1 --format json --no-update-check`.

## 1. Concept images (owner picked 1 of 3 each)
`text-to-image create --ai-model gpt-image-2-5-flare`, 9 credits each.

Yarn ball (`--aspect-ratio 1:1`):
> single chunky ball of yarn, cute cartoon mobile game prop, thick coral-pink wool strands clearly visible winding
> around it in crossing bands, loose end neatly tucked in, perfectly round, smooth simple toy-like shapes, soft flat
> colours, centered, three-quarter view, plain white background, no shadow, no knitting needles, no text

Slingshot (`--aspect-ratio 3:4`):
> cute cartoon wooden Y-shaped slingshot frame, mobile game prop, front view, upright and symmetrical, one carved piece
> of warm honey-brown wood, chunky rounded toy-like shapes, two forked arms curving up to rounded tips, handle wrapped
> in cream cord, small red cord ties near each fork tip, no rubber band, nothing between the arms, smooth simple
> shapes, soft flat colours, plain white background, no shadow, no hand, no text

| Concept | Yarn task | Slingshot task |
|---|---|---|
| 1 | 01a27025-c395-77ac-ac21-1b66c61ac547 | 01a27025-c7c4-757d-b57b-fe34823c4192 |
| 2 | 01a27025-cc03-75bc-bf45-4f449e4a1fb7 | 01a27025-cfc5-735d-8430-e526964dd68f |
| 3 (picked) | 01a27025-d3a0-747c-a227-33a8cef1a326 | 01a27025-d7cf-77b5-b645-f688b6a4e0a1 |

## 2. Models
`image-to-3d create --input-task-id <picked concept> --model-type smart-topology --should-texture true
--enable-pbr false --texture-resolution 2k`, 15 credits each:

| Model | Target polycount | Task | Meshy triangles |
|---|---|---|---|
| Yarn ball | 3000 | 01a27028-5d00-7667-9e53-d18c5165be69 | 3,150 |
| Slingshot | 4000 | 01a27028-62a5-759b-98a5-f29a0dec203a | 4,210 |

Saved as `model.glb` in each folder. Credits used: 54 (concepts) + 30 (models) = **84**.

## 3. Then
`tools/blender/build.sh meshy` (`tools/blender/meshy/fit.py`) centres and sizes the ball, puts the slingshot's red ties
just under the band anchors, welds the texture seams and trims both (no holes) to fit the Kitchen's scene budget, and writes `Generated/YarnBall.fbx/.png` and
`Generated/Slingshot.fbx/.png`; then `tools/unity/run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild`.
