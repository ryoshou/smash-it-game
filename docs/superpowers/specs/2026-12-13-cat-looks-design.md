# Cat looks fix — design (short)

Date: 2026-12-13 · Owner approved 2026-12-13 ("yes" to the proposed fix)

## Why
The owner found all three Meshy cats ugly in the game: deformed faces, collapsed poses. Meshy's own files look
good. Our build broke them in two steps (checked in Blender after each step):
1. **Flat atlas colours** (main cause): each triangle took one atlas colour, which threw away Meshy's painted eyes,
   eye shine, mouth and patch edges. Jagged eyes, no shine, a blotchy muzzle, pale orange; the calico's eye in the
   black patch disappeared.
2. **Welding seams** dropped Meshy's normals: lumpy, dented shading on the head.

Also, in play:
- the cross-legged Sit curls a big-headed cat into a ball, even in Meshy's own file
- the coat variants borrow the orange cat's moves; with shorter arms their paws push into their faces.
The triangle cut (10.4k → 7.5k) was a minor factor, and the number of concept views was not one.

## Decisions
- **Texture:** each cat keeps Meshy's base-colour texture, scaled to 1024 px (`Generated/<cat>.png`), on a
  material of its own (`Art/Materials/<cat>.mat`, URP Lit, smoothness 0.3). This is the one exception to the
  shared-atlas rule: about one extra draw call and under 1 MB per cat.
- **Mesh:** no weld and no decimation; Meshy's mesh and normals reach Unity as they are. The cat budget goes from
  8,000 to 12,000 triangles (`AssetBudget.CatTriangles`); the build fails clearly above it.
- **At rest:** the cat stands in Idle. Sit, StandUp and SitDown are gone. Left alone (`catSitDelaySeconds` +
  `catDozeSeconds`) it lies down in Doze; any pull or shot wakes it.
- **Own moves:** a coat variant plays a take from its own Meshy folder when one is there; otherwise it still
  borrows the orange cat's. Tested on the calico's Cheer (3 credits): its own take keeps its paws off its face.
  Buying the rest for both variants is a separate, owner-approved spend.

## Approaches considered
- Keep the atlas but sample more carefully (smaller faces at the eyes): still flat colours, still no eye shine;
  rejected.
- A texture per cat (picked): looks like Meshy's preview and costs one material per cat.
- Re-generate the cats with more concept views: the Meshy models were already good; rejected.
