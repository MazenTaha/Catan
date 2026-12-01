# Catnight visual guide — first target

2026-11-29. The owner approved this coastal-village visual direction. The image is a concept target; production models and gameplay still require review.

![Original target concept, not gameplay](art/catnight-quality/target-v1.png)

## One promise, two scales

A living medieval island shaped by decisions at a candlelit war table. The table makes
ownership and strategy legible; the walking view makes the same place inhabitable.

**Three words: crafted, welcoming, adventurous.** The next scene is a small coastal village
with an entered cottage, one distinctive oak, a shore landing and a visible hillside route.
The path and open clearings take priority over planting density. Keep the whole strategy
board; finish this representative walking area first.

## What the concept establishes

- **Composition:** an oak and cottage frame home; a clear path leads to the village, landing
  and distant lookout. Foreground, middle distance and skyline have different detail density.
- **Shapes:** sturdy tapering timber, warm plaster masses and rounded foliage contrast with
  broken slate planes. Give the mountains shoulders and ledges. Keep route gradients playable.
- **Palette:** cream plaster, terracotta, woodland greens, slate, blue-green sea; warm late
  afternoon and hearth light with cool shade. Player heraldry gets restrained color accents.
- **Materials:** steel has controlled highlights; cloth/leather/plaster/wood are visibly
  different surfaces. Preserve broad color groups. Add wear after the primary forms work.
- **Character:** upright confident stance, natural proportions and weight; an articulated
  cape and believable horse. Animation and silhouette must communicate the same personality.
- **Water:** readable blue-green body, clear shallows, quiet open water, restrained glints and
  selective shoreline foam. Diagnose reflections/exposure across angles before tuning color.
- **Interface:** keep Hall & Chart and original resource art; stationary ownership crests and
  clear plain actions. The concept's cards are decorative placeholders, not a HUD redesign.

## What still needs translation into production

The image is an original generated concept, not an Unreal screenshot, a finished model or a
promise that the current app matches it. The inset simplifies the board for composition;
production must retain the real 19-hex topology, number tokens, costs, ownership and rules.
It does not authorize extra currencies, churches/NPC systems, new resource rewards or a new
terrain layout. The default knight's established helm/crest options and original concept
sheets remain references; this image establishes broad craft and staging rather than a final
costume turnaround. Dense leaves, fine surface detail and high cliffs must be adapted to the
measured real-time budget and supported routes.

**Review at actual gameplay size.** Approve the main masses, hero proportions, path width,
material separation and mood before producing more props. Preserve editable original sources.
Use the same neutral material rig and intended game light to check every hero asset.

## First scene brief and evidence

1. Block out cottage doorway/room, landing, oak clearing, short forest path and climb.
2. Use current original models as scale placeholders. Test on-foot comfort and line of sight.
3. Author one coherent hero family and motion set; save sources separately from rebuild output.
4. Integrate ground/shore transitions, lighting, wind and original music-free ambience.
5. Compare actual table and human-height captures and a short playable route with this target.
6. Record owner/fresh-player feedback and revise the concrete scene before expanding.

The owner accepted this direction on 2026-11-29 ("Use this visual direction"). Current gameplay comfort, final model quality and production cost remain unverified. The new
[quality plan](CATNIGHT_QUALITY_PLAN.md) tracks these gates.

## First route layout to block out

Use a representative existing settlement and retain the strategy board beneath it. The
following is the first local route brief, not a new terrain layout or a completed level.
Dimensions are provisional until the controller/camera lab confirms them.

| Stop                | Purpose                                     | Initial scale / sightline                                                                 |
| ------------------- | ------------------------------------------- | ----------------------------------------------------------------------------------------- |
| Cottage and porch   | Home, entered room, return landmark         | Door opening at least 1.2 m wide and 2.2 m high; keep camera clearance at the threshold   |
| Oak clearing        | Orientation and turning space               | Roughly 12 m across; distinguish the oak silhouette from background canopy                |
| Timber landing      | Readable coast, supported shore connection  | Roughly 3 m wide; grounded supports and visible arrival from the clearing                 |
| Woodland path       | Comfortable movement with varied vegetation | Main route about 3 m wide with clear shoulders; vegetation clusters outside its clearance |
| Hillside switchback | A short climb and rewarded view             | About 2.5 m wide; begin below 25 degrees, avoid blind drops and test camera sweeps        |
| Lookout and return  | Understand the island and retrace home      | Frame the cottage/oak/landing together; no economic reward or collectible system          |

Cottage -> oak clearing -> landing is the short accessible loop. Clearing -> woodland ->
switchback -> lookout adds the climb, then returns through the same recognizable clearing.
Use about 120–180 m of connected route for the first test; tune its duration from actual
walking, exploring and interacting. This measures the experience without making a larger
empty island. A doorway is a candidate for a finished interaction; entering rooms is still
an implementation task. Test slopes and obstructions physically before dressing the route.

## Editable blockout

The first scale study is authored in [quality_slice.py](../assets/blender/quality_slice.py).
It produces an editable Blender scene and layout manifest in
`apps/catnight/SourceArt/QualitySlice`. Run it with Blender in background mode. Existing editable output is protected; `-- --refresh-generated` is only for disposable generator output, after preserving any manual edits. The companion
[Unreal MCP authoring script](../assets/blender/quality_slice_unreal.py) places the same
metre-based geometry in `/Game/Generated/Island/Review/QualitySliceV1` through the isolated
editor connection on port 8001. Existing review versions are preserved rather than overwritten.

This is a 44-part composition blockout with a 173.82 m route network, 1.4 m doorway, 3 m
main path, 2.5 m climb and 8 m rise. Grey primitives establish dimensions in Unreal; the
colored Blender view separates masses. The project keeps its playable island intact.
The saved map was reopened successfully: all 47 actors (44 parts and three lights) remain.
All 93 vertical support samples pass after extending the landing ends. The [scoped receipt](art/catnight-quality/blockout-validation.json) records the limits and source hashes. This editor map is excluded from the game package. It is not an integrated playable level,
a physical controller clearance test or accepted final models. The next comfort pass must
transfer the route into a playable test scene, sweep the actual hero/camera and revise it.

### Scale study — not finished game art

![Colored Blender blockout of the route](art/catnight-quality/blockout-blender.png)

The colored masses separate ground, path, water, building and vegetation. They are placeholders.

![Grey Unreal blockout authored through MCP](art/catnight-quality/blockout-unreal.png)

The same route in Unreal, using simple geometry and dynamic lighting for scale review.

![Human-height doorway scale review](art/catnight-quality/blockout-doorway.png)

A 1.8 m proxy beside the doorway establishes human scale; it is not the final knight.

## First integrated native prototype

The coastal kit now runs on the live strategy island. These are actual packaged game pixels,
separate from the target concept. Original cottage/room, oak/blossom, gardens, paving, landing
and a connected climb establish the first place; the final hero and scene finish remain open.

![Actual native player view](../apps/catnight/validation/coastal-slice/player.png)

[Actual lookout](../apps/catnight/validation/coastal-slice/lookout.png) ·
[actual shore](../apps/catnight/validation/coastal-slice/shore.png) ·
[actual room](../apps/catnight/validation/coastal-slice/room.png).

[Build, physical tests and rendering receipt](CATNIGHT_COASTAL_SLICE.md). Complete the hero,
visual and human-play gates before treating this prototype as a standard to repeat.

## Target concept provenance

Generated with the built-in image generation tool for this project on 2026-11-29. Original
concept reference only; no third-party game models or environment packs are included.
Image: `docs/art/catnight-quality/target-v1.png`.
Prompt: [prompt-v1.txt](art/catnight-quality/prompt-v1.txt).
