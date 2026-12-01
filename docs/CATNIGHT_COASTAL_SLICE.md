# Coastal village: integrated prototype

2026-11-29. This is the first location carried from the approved coastal concept into the
**live native island**. It is a playable art/physics prototype, not final visual acceptance.
The [quality plan](CATNIGHT_QUALITY_PLAN.md) remains the production order.

## Verified build

`20261129-113903-297c9c0-f8ecc924` is the tested Development package from this checkout.
[Selected actual game views and receipt](../apps/catnight/validation/coastal-slice/report.json)
retain its source/art/executable/container identity and original Blender provenance.

- `pnpm verify`: typecheck, lint, 133 unit tests and web-reference build passed.
- Seven native automation groups passed, including 248/248 golden games and the new lookout-height regression.
- Packaged coastal walk/sprint/crouch/riding/gallop routes passed at fixed 10/60/144 Hz;
  all 95 original movement scenarios across the 19 tiles passed at each rate.
- Three island/table return cycles preserved the match. Cook audit included all 230 generated
  assets; packaged match, melee, island, three picking views and UI/victory checks passed.
- A 20-second stationary player-view sample after 20-second warmup averaged 86.5 FPS at
  actual 1920×1080 output and explicit 100% primary resolution, dynamic resolution off.
  Frame p95 was 12.14 ms, maximum 16.61 ms; no sampled frame exceeded 16.7 ms. RTX 4050 Laptop,
  i7-13650HX, 16 GB RAM, normal desktop, D3D12, uncapped and offscreen. This is a single-view
  rendering sample, separate from moving-route performance, loading and monitor/input latency.

The earlier automatic-resolution sample is retained separately; its 114.4 FPS must not be
reported as the explicit full-resolution result. Shell checks agree under PowerShell 5.1/7,
reject deliberately altered inputs and accept the restored package. The final packaging pass
also verified that source/art remained unchanged during building/cooking.

## What changed

The island now finds a coastal pasture/forest site from the actual match layout. A clearing,
three open cottages on the review seed, a branching woodland route, a low viewpoint and a
two-approach timber landing sit on the same continuous collision terrain as the other biomes.
The main clearing-to-viewpoint spine is about 88 m on the review seed; the shore and island-network branches add
destinations. This integrated route is separate from the earlier 173.82 m editor scale study.

The new original kit comprises a timber/plaster cottage with terracotta roof and furnished
room, mature oak, blossom tree, stone garden wall, slate outcrop and paving stone. The owner's
tree, cottage, rock and harbour sheets guided their shapes. Grass/flower groups frame open
paths; tree trunks and buildings avoid legal board building sites and reserved route corridors.
Painted owner shutters tint on player-built settlements. Cities and old public buildings
elsewhere still use the previous kit.

Cottage doors are physically open. Their actual mesh supplies the floor and walls, replacing
the sealed proxy box for this cottage family. Low furniture, a rug, shelf contents and exposed
interior beams are geometry. Door hinges/interactions are not implemented. Tree trunks use
simple physical capsules; leaves have restrained material wind and no gameplay collision.
The landing has continuous physical decks beneath visible planks, supported posts and a moored
static boat. This does not implement buoyancy or equine per-leg terrain IK.

## Reproduce

```powershell
pnpm catnight:coast
pnpm catnight:test
pnpm catnight:package
pnpm catnight:test-coast
pnpm catnight:test-package
```

`assets/blender/coastal_village.py` generates editable `SourceArt/Coast/coast-generated.blend`
and six FBXs. It never overwrites `coast-authored.blend`. Generated source/import output is
ignored by Git, so run the importer on a fresh checkout. `catnight:import` includes this family;
packaging refuses missing coast meshes. Rebuild the editor target after C++ changes before
importing or using the editor route test (`pnpm catnight:test-coast -Editor`).

The importer asserts centimetre dimensions and creates vertex-painted materials with instancing
support. It forces the legacy FBX route to avoid stale Interchange import-unit metadata. Existing
badly scaled generated Interchange meshes are replaced only within `/Game/Generated/Coast`.
Exact cottage collision is double sided; static mesh compilation must finish before creating
the component physics state. No other generated artwork or authored review map is replaced.

## Evidence and limits

`Catnight.Island` checks the existing 19-tile routes and summit samples plus coastal path
support, pawn-sized doorway sweeps, real cottage floors and side-wall blocking. The separate
`test-coast.ps1` drives the actual knight capsule along the spine in walk, sprint, crouch,
mounted walk and gallop at fixed 10/60/144 Hz. It checks progress, support, gross hover and
camera collision. These are simulation tests, not rendering FPS or artistic foot-contact gates.

The crest is selected away from reserved strategy roads, which otherwise flatten its center
into a valley. The walking route ends at that crest, beside a waystone; the shoreline review
camera uses water level rather than the submerged sea bed.

The script retains actual game images at 1600×900 from the player camera, clearing, room,
shore and lookout, using the player's exposure. `-CatnightNoSave -CatnightIsland=coast` starts
the review seed. Optional `-CatnightCoastView=clearing|room|shore|lookout` selects a fixed review
camera; normal exploration uses the actual shoulder camera. The game record and rules are
unchanged. Selected package evidence is under `apps/catnight/validation/coastal-slice`.

Still open: owner art review, normal-speed movement footage and hands-on comfort, deliberate
knight/horse rig-and-clip authorship, final canopy/ground/water finish, broad island interiors,
audio/gameplay interactions and performance over a full moving route. A dense scene or a
passing collision test does not establish the concept's quality. Continue the hero and first
location gates before copying this kit across the whole island.
