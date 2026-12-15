# Generating the cat (Meshy: model, rig and takes)

The shipped cat (2026-12-12) is a standing two-legged cartoon cat, made, rigged and animated by Meshy on the owner's
Meshy Pro plan (commercial use allowed). Design: `docs/superpowers/specs/2026-12-12-meshy-standing-cat-design.md`.
Sources (git-ignored) are in `download-assets/ai/cat/2026-12-12/`. Re-run only to replace the cat.

All steps use Meshy CLI 0.4.0 (`npm exec --yes --package=meshy-cli@0.4.0 -- meshy …`), each with
`--output-schema v1 --format json --no-update-check`.

## 1. Concept image (owner picked 1 of 3)
`text-to-image create --ai-model gpt-image-2-5-flare --pose-mode a-pose --aspect-ratio 3:4`, 9 credits each:
> cute chunky cartoon orange cat character standing upright on two legs, full body, front view, A-pose with arms
> slightly away from the body and legs apart, big round head, big dark glossy oval eyes, small pink nose, small rounded
> ears with pink insides, cream muzzle chest belly and paws, plain orange body without stripes, short thick tail
> behind, smooth simple toy-like shapes, flat colours, plain white background, no shadow, no props, no clothing, no text

Picked: `concept_1.png` (task `01a2684d-de62-745b-bbec-97c30bc72df6`).

## 2. Model
`image-to-3d create --image-url concept_1.png --model-type smart-topology --target-polycount 10000
--should-texture true --enable-pbr false --texture-resolution 2k --pose-mode a-pose`: task
`01a26852-487f-715d-a29c-806de4ac3cc1`, 10,436 triangles, textured, 15 credits. (`--remove-lighting` is refused for
smart-topology.)

## 3. Rig
`rigging create --input-task-id 01a26852-487f-715d-a29c-806de4ac3cc1 --height-meters 1.0`: task
`01a26853-77d4-73fe-96b3-91bdb802efe8`, 24 bones (root `Hips`), 5 credits → `rigged.glb` (+ free `take_Walk.glb`).

## 4. Takes (`animate create --rig-task-id 01a26853-… --action-id N`, 3 credits each)
Meshy's sit, doze and sit-down moves sit on an invisible chair, so: Sit is the floor one, SitDown is StandUp played
backwards (made in Blender), Doze lies on the floor.

| Take | Action id | Catalog name | Task |
|---|---|---|---|
| Sit | 363 | Sit Cross-legged on Floor | 01a26872-2731-74af-b6f7-275851aa0224 |
| StandUp | 352 | Stand Up 9 | 01a26872-2bbf-7591-a8c1-02f88b3aa6be |
| Guard | 87 | Boxing Practice | 01a26872-2f89-7577-92fe-77431c8e1a9d |
| Cheer | 303 | Cheer with Both Hands | 01a26872-343a-75e8-91dd-72f98df12b4a |
| Celebrate | 59 | Victory Cheer | 01a26872-37bc-7784-b557-ba2e119f7578 |
| Dance | 82 | Shake It Off Dance | 01a26872-3b22-7749-8dba-c2523ca6dae7 |
| Annoyed | 26 | Angry Stomp | 01a26872-3f29-745c-ae45-59b7312e28c5 |
| Idle | 11 | Idle 1 | 01a26872-42bf-748e-b85f-07cba2cf7833 |
| Doze | 267 | Sleep Normally | 01a26872-4632-76ee-95bf-34135d55b06c |

Credits used: 27 (concepts) + 15 (model) + 5 (rig) + 27 (takes) = **74**.

Since 2026-12-13 the build no longer uses Sit and StandUp (the cat rests standing; SitDown is gone), and it keeps
Meshy's mesh and texture as they are (`docs/superpowers/specs/2026-12-13-cat-looks-design.md`). A coat variant
plays a `take_<Name>.glb` in its own folder when there is one: the calico's own Cheer (action 303) is task
`01a26d7a-fb34-7778-bebb-52f2f389c3b7`, 3 credits, saved as `2026-12-12-calico/take_Cheer.glb`.

## 5. Then
`tools/blender/build.sh cat-rig` joins the takes onto the rig, keeps them in place, recolours to the atlas and writes
`Assets/_Game/Art/Generated/Cat.fbx`; then `tools/unity/run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild`.

# Coat variants (2026-12-12): calico "tam thể" and white-and-grey "happy" coat

Same pipeline, the same 9 takes reused from the orange cat (same 24-bone Meshy skeleton). Design:
`docs/superpowers/specs/2026-12-12-cat-variants-design.md`. Sources: `download-assets/ai/cat/2026-12-12-calico/` and
`…-happy/`.

1. **Pictures** — `image-to-image create --ai-model gpt-image-2 --aspect-ratio 1:1`, 12 credits each, three rounds:
   coat only (refs `concept_1.png`; 3 per coat), then chubbier (refs orange + pick 2; 2 per coat), then chibi
   proportions (refs orange + pick 5; 2 per coat; prompt in `concept_prompt_v3.txt`: head almost half the height,
   barrel body, stubby legs as long as the feet are wide, stubby arms to mid-belly). Owner picked `concept_7.png`
   of each.
2. **Model** — as the orange cat (`image-to-3d … smart-topology, 10000, textured, a-pose`), 15 credits each.
3. **Rig** — `rigging create --height-meters 1.0`, 5 credits each.

| Cat | Picture task | Model task | Rig task |
|---|---|---|---|
| Calico | 01a26a74-641b-70a3-ae8f-6c481fc43859 | 01a26aa6-4443-76f4-bfcd-83f2c1231f77 | 01a26aaa-a252-725d-bbe6-656478c39dd7 |
| Happy | 01a26a74-789c-71fe-b1f0-887086157d34 | 01a26aa6-5210-74c3-89e4-7e94a610b7f9 | 01a26aaa-b4e8-74d5-920e-a2eb5bb9d8b3 |

Credits used: 168 (14 pictures) + 30 (models) + 10 (rigs) = **208**.


4. **Own takes** (2026-12-13) — the orange cat's moves, bought again on each new rig (`animate create --rig-task-id <rig> --action-id <id>`, 3 credits each, 21 credits a cat), because moves made for the orange cat's longer limbs push the chibi cats' paws into their faces. Saved as `take_<Name>.glb` in each cat's folder; the build plays a cat's own take whenever its folder has one.

| Take (action) | Calico task | Happy task |
|---|---|---|
| Guard (87) | 01a26e65-8eec-7207-94f7-79cd5a74e32d | 01a26e65-a355-77db-8835-44cceebcf7bc |
| Cheer (303) | 01a26d7a-fb34-7778-bebb-52f2f389c3b7 | 01a26e65-a7d0-7774-9f01-12979b22ae7b |
| Celebrate (59) | 01a26e65-929a-71eb-bd16-18cb0d501b32 | 01a26e65-ab4a-73e7-8d0e-5a6ac349d788 |
| Dance (82) | 01a26e65-95e8-70c0-811e-9527ffc34c20 | 01a26e65-ae93-73b9-b904-4bafb1e65784 |
| Annoyed (26) | 01a26e65-9926-724b-b948-204e03eb56f8 | 01a26e65-b1fb-7033-baca-64867bdb8fa3 |
| Idle (11) | 01a26e65-9c85-7590-af7d-26b1f907ddb0 | 01a26e65-b76e-7776-975d-119b2d7bf912 |
| Doze (267) | 01a26e65-9ff2-7357-987b-142d97dd1bb8 | 01a26e65-bb2f-77fe-8747-caca1e029708 |

Credits for own takes: 42 (14 takes, the calico's Cheer included).

**Low-arm swap (2026-12-15).** Victory Cheer and Shake It Off throw the arms straight up; on these big-headed cats the arms then go inside the head and the shoulder skin folds into flaps, which no skinning change can fix. Both were replaced on every cat (old files kept in each folder's `old_takes/`):

| Take | Now | Orange task | Calico task | Happy task |
|---|---|---|---|---|
| Celebrate | Happy Sway Standing (415) | 01a27a66-f3d1-7330-afc4-bf08c5d5da0d | 01a27a66-3e19-7338-9899-2bc64e932a7a | 01a27a67-08d7-7486-8cbb-8123c476996c |
| Dance | Joyful Dance with Hand Sway (405) | 01a27a63-fcae-7274-82e8-bef4af65de44 | 01a27a64-045b-77a1-8bb5-134685a5558e | 01a27a64-0cb1-76a6-b78e-1fb414930043 |

Tried and dropped: Victory Fist Pump (403; bows the head 76° and hides the face; bought for all three, 9 credits), Hip Hop Dance 2 (593, calico trial), Boxing Practice 609 (the same motion as 87), Angry Ground Stomp (255; bends over 66°). Credits for the swap: 36.

Then `tools/blender/build.sh cat-rig` builds every cat (`Cat.fbx`, `Cat_Calico.fbx`, `Cat_Happy.fbx`), each with `<name>.png` and `<name>_Blink.png` (eyes painted shut by `blink.py`). The build also gives the arms' share of every head point to the Head bone (`keep_head_rigid`): Meshy's skinning let raised arms squash the face. Every take's upper arms and forearms keep their direction but lose their roll about their own length (`roll.py`): Meshy rolls them up to ~180°, which wrung the armpits into crumples. In Cheer each arm swings outward, key by key, just enough that the paw stays beside the eyes, the shoulder turning three quarters of it so the arm rises out of it rather than from a pinched joint (`paws.py`, `PAWS_CLEAR_TAKES`, `SHOULDER_SHARE`): Meshy's Cheer holds the paws on the cheeks, over our big-headed cats' eyes.
