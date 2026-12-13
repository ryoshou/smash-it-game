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

Then `tools/blender/build.sh cat-rig` builds every cat (`Cat.fbx`, `Cat_Calico.fbx`, `Cat_Happy.fbx`).
