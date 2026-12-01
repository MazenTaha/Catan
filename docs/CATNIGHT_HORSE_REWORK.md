# Native horse rework and cape removal

> 2026-12-01 checkpoint: the owner rejected the first delivered appearance. Its package,
> screenshots and performance figures below are historical. The current source instead uses
> measured loft sections joined by voxel remeshing, rebuilt rounded tack, fuller hair,
> flatter hoof soles and a quieter coat material (68,662 source triangles, 25 bones). The
> revised art is still unfinished and has no accepted standalone build. The owner has also
> selected a move to Unity; see the current checkpoint in `CATNIGHT_HANDOFF.md`.

2026-11-29. Owner request: remove the knight's back cape and take the horse toward the visual
and movement quality of Red Dead Redemption 2. Native `apps/catnight` is the delivery target.

## What makes the reference possible

Rockstar's [GDC horse presentation](https://media.gdcvault.com/GDC%2B2021/making_horses_gdc2021.pdf)
describes a substantial locomotion/behaviour system: varied motion assets, terrain analysis,
surface-dependent motion and control, and coordinated horse/rider animation. Its terrain
discussion explicitly says IK alone did not achieve their goal. This is evidence about
animation/control, not a published recipe for Rockstar's horse meshes or coat materials.

For Catnight, the production approach is an original anatomical model, deformation-friendly
skinning, detailed coat shading, a convincing mane/tail, fitted tack, authored gait/transition
reference, and terrain contact reviewed together. That is our implementation direction;
matching the reference is an artistic and gameplay acceptance gate, not an asset-count claim.

Epic documents [card/mesh/strand representations](https://dev.epicgames.com/documentation/en-us/unreal-engine/setting-up-cards-and-meshes-for-grooms-in-unreal-engine)
and a [hair material with directional tangent input](https://dev.epicgames.com/documentation/en-us/unreal-engine/photorealistic-character?application_version=4.27).
This pass uses original skinned, alpha-masked strand cards and Unreal's Hair shading model.
It does not require a strand groom or download a horse model. Whole-game performance must
still be measured; the rendering technology itself does not establish likeness or motion quality.

## Implemented source

- The native knight export omits the cape mesh and all cape bones/poses. Imported-asset tests
  require their absence. Helmet, armour, scabbard, hand grips and riding anchors remain.
- `assets/blender/native_horse_art.py` authors a new continuous bay-horse sculpt: rib cage,
  chest, sloping shoulder, withers, croup, throatlatch, jaw, muzzle and lean lower legs.
- Forearm and gaskin bones add an intermediate joint to each leg. Baked three-link solves
  articulate the limbs; the existing pastern/hoof supplies the fourth segment. Skinning
  separates body, upper limb, intermediate limb, cannon and fetlock influence.
- Original coat normal/roughness textures provide short-coat grain. Separate coat, hair,
  leather/tack, blanket, glossy eye, hoof and metal material regions avoid one uniform finish.
- Fine mane, forelock and tail cards replace solid hair locks. Their U direction follows the
  strand. Dense strand clusters and alpha-preserving mipmaps retain coverage with distance;
  the first sparse mask disappeared under minification and was rejected during game review.
- Fitted saddle/bridle/stirrups and the native runtime saddle/hand-to-bit constraints remain.
  Source Blender foot-path and loop checks supplement imported animation/physical tests.
- Standing/crouched knight idle no longer calls a swing-foot path with zero stride. Both feet
  stay planted. Imported clip tests guard this and the horse's strand UVs on channel zero;
  Blender layer names must agree when joining the body, tack and hair.

These are original generated sources and textures; no RDR2 model, texture or animation is used.
The shared browser horse stays separate. Source backups from before this change are under
`apps/catnight/Saved/HorseRework/before`; generated `.blend`/FBX/texture output remains ignored.

## Reproduce and review

`pnpm catnight:heroes` regenerates/imports both native rigs. Rebuild the editor module after
C++ changes. `pnpm catnight:test`, `pnpm catnight:test-heroes -Editor`, packaged hero/island
checks and `pnpm verify` cover the relevant regressions. Repackage before launching the app;
the identified-build launcher rejects stale source/art.

With `-CatnightNoSave -CatnightHero=idle`, `-CatnightHorseView=side|portrait` selects a close-up
camera after the horse's parked transform and sockets settle. These are inspection views.
Review actual walking/galloping and mounted contact separately; a pretty still frame cannot
establish believable locomotion.

## Current delivered build and checks

The standalone native package is `20261129-161008-297c9c0-25241b90` (dirty checkout retained).
Its source/art identity was verified again after a read-only Unreal MCP inspection on the
worktree's port 8001. MCP confirmed seven horse material slots, the coat's two texture
dependencies, and a two-sided masked Hair material linked to the coverage texture.

Seven native automation groups passed, including 248 matching golden games, imported
animation/scale/UV tests, cape absence and standing/crouched idle footplant. `pnpm verify`
passed typechecking, zero-warning lint, 133 unit tests and the browser reference build.
The real hero route passed all 13 scenarios at fixed 10/60/144 Hz in both editor and package;
the packaged coastal route also passed walking/sprinting/crouching/riding/galloping at all
three rates. These rates describe simulation checks, not rendering FPS.

Selected actual packaged-game captures and the build/source/test receipt are under
`apps/catnight/validation/horse-rework`. The horse close-ups use the live coastal island;
the rear player view demonstrates cape removal. Test-yard movement images remain useful
for anatomy/contact inspection but are not a finished environment presentation.

The cooked audit included all 237 generated assets and three basic shapes. Packaged match,
hero and island-route groups passed; all three picking views matched 50/50 targets and the
rendered match reached victory. A stationary horse close-up on the live coast averaged
90.0 FPS at 1920×1080, 100% render resolution, with frame p95 11.783 ms over 20 seconds after
20 seconds of warmup. Wallpaper Engine's process was present and its pause state was not
controlled. This is a rendering sanity sample, not a controlled before/after or full-route
performance test. The [receipt](../apps/catnight/validation/horse-rework/report.json) preserves
the scope, source hashes and remaining acceptance gates.

## Acceptance still required

Compare the side silhouette, frontal head/ears/eyes and rear quarters in neutral and island
light. Review full gait cycles, turns, acceleration/braking, rider grip, saddle contact and
mount/dismount at normal speed. Check all four hoof contacts on slopes and uneven ground.
Independent per-hoof terrain IK, a larger authored transition library, autonomous horse
behaviour, interaction/audio and final likeness approval remain separate production work.
The current pass must not be described as RDR2 parity.

## Production route to the requested finish

This is the project's proposed work order, rather than a claim about Rockstar's private art pipeline.

1. Lock one bay riding-horse reference and proportions in front/side/rear studies. Review the
   current barrel, shoulder, head, ears and saddle silhouette against those studies before
   adding more surface detail. The present generated sculpt still reads as stylized.
2. Make a deliberate Blender sculpt/retopology pass: joint loops, shoulder/chest transitions,
   jaw/nostril/eyelid forms and hoof shape. Author UV shells and bake original high-resolution
   coat/detail maps into the game mesh. Subtle short hair should not resemble broad stripes.
3. Refine deformation around the scapula, elbow, carpus, stifle, hock and fetlock. Review
   extreme flexion with bone overlays; add appropriate shoulder/neck/tail controls and LODs.
   More triangles alone do not improve anatomy or prevent joint collapse.
4. Author complete motion cycles and transitions from reference: walk, trot, canter/gallop,
   acceleration, braking, turns, backing, mounting and dismounting. Preserve beat order,
   stride distance and rider balance. Current three horse loops are a foundation, not that library.
5. Add predictive per-hoof ground sampling, contact locking and orientation, bounded body
   adjustment, surface/obstacle response and synchronized rider transitions in Unreal.
   Review ordinary play at normal speed, including slopes, stopping and tight turns.
6. Finish layered coat/eye/tack/hair shading, audio and independent horse behavior; profile
   moving routes with the intended camera and final LODs. Accept side/front/rear appearance,
   full gait videos, mounted contact and player comfort together. Retain honest build evidence.
