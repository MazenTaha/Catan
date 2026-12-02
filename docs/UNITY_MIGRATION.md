# Catnight: Unity migration

Updated 2026-12-01. The owner explicitly selected Unity and approved Unity Personal
and the Editor software terms. Unity is the intended delivery engine. Existing
Unreal and browser work is retained for rules, behavior, art and regression comparisons.

## Keep the game and its personality

The game remains the same trading/building game, with the same deterministic rules,
old saves, bot levels, hidden-information boundaries and player colors/sigils. Do
not replace this with a generic third-person demo or put the browser inside Unity.

Carry forward the approved coastal target in `docs/art/catnight-quality/target-v1.png`:
warm stone and terracotta, clear turquoise water, cool readable shade, varied trees,
useful paths and lived-in village props. Hall & Chart remains the table interface.
The knight stays cape-free. The revised horse remains artistically unaccepted;
engine migration does not make it finished.

Use one finished coastal route as the visual and physical acceptance slice before
expanding the island. No blanket saturation filter, scattered prop noise, floating
decks, inaccessible hills or animation-only claims of correct movement.

## Tools from the owner's video

| Tool | Purpose and acceptance |
|---|---|
| Unity Agent Plugin / CLI | Versioned workflow guidance and direct Editor control. Verify a live Editor command succeeds. |
| Unity-MCP (Coplay) | Separate editor integration, pinned to a stable release. Verify connected project identity and a real scene read/edit. Keep existing Unreal MCP configuration. |
| Blockbench | Original small props and editable sources where appropriate; Blender remains the main character/horse tool. Verify the desktop tool, export and Unity import. |
| Yarn Spinner | Native contextual help/dialogue where useful. Install a pinned compatible package and verify an actual dialogue can run. |
| Mirror | Native networking foundation. Install a pinned compatible release; test separate host/client processes and private-state redaction before claiming online parity. |

Downloading source folders alone does not complete these integrations. Do not add
unrequested cloud accounts, analytics, ads or paid assets during local migration.

## Ordered gates

### 1. Editor and rules foundation

- Unity 6.3 LTS, Windows desktop, URP, local project in this repository.
- Keep compiled output, caches, licenses and personal configuration out of git.
- Reuse portable `CatnightRules` through `native/unity/bridge.cpp`; C# calls it through
  the UTF-8 adapter. No rule changes or new save format.
- Validate the actual DLL boundary against all 248 browser golden games, including
  rejected actions, emitted events, UTF-8 names, save/restore and disposed sessions.
- New native interop is **local only** until viewer redaction is implemented.

### 2. Native table playable

- New game, load, local bots, setup placement, dice, building and trading,
  development cards, robber/discard/steal, hot-seat privacy, end turn and victory.
- Responsive Hall & Chart controls, legible fonts and all original resource art.
- Persistent dice result and useful log, including while exploring. No physical
  dice box or redundant place-selection instructions.
- Mouse picking at several camera angles, controller/keyboard paths, save/reload,
  complete games and clean second match. No placeholder UI accepted as final art.

### 3. Original Blender art pipeline and first finished route

- Reproducible FBX import with verified metre scale, axes, normals, vertex colors,
  masks, materials, skin weights and named animation clips.
- Import the original coastal cottage, oak, blossom, walls, paving and slate. Place
  a connected village/shore/lookout route with clear walking and riding widths.
- Reliable walls, doorways, stairs, slopes and connected piers, independent of art.
- Water reads as water; warm directional light and cool ambient shade work at both
  table scale and player height. Visual approval uses real Unity screenshots.

### 4. Knight, horse and motion

- Review horse silhouette/materials before generating more animation variants.
- Natural upright walk/run/crouch; slow silent crouch; sprint faster than walk.
- Matched horse/rider saddle, hands/reins, feet/stirrups; stable stops, starts, turns,
  mount/dismount and terrain contact. No cape.
- Cinemachine follow/orbit and wall handling; release held input on focus loss.
- Test actual motion at low/high frame rates and on slopes, doors, trees and shores.
  A looping animation preview is not proof the controller is correct.

### 5. Full island and feature parity

- Rebuild the live match island with continuous walkable terrain, climb routes,
  rich but navigable biomes, connected bridges and player buildings built over 5 s.
- Preserve the same match when entering/leaving exploration. Finish buildings,
  customization, melee-only inventory/combat, audio, settings and accessibility.
- Yarn help and Mirror online play must serve the game, with authoritative actions,
  per-player privacy, reconnect, duels and save compatibility. Cross-check the older
  `docs/CATNIGHT_PARITY.md`; mark Unity evidence separately from Unreal evidence.

### 6. Build and acceptance

- Standalone Windows build with generated assets included and no editor tools shipped.
- Hands-on mouse/keyboard play and a complete match, then movement route and long soak.
- Profile CPU/GPU frame time, p95/p99 pacing, memory and loading on this PC. Compare
  old/new runs on the same route and settings, not screenshots or average FPS alone.
- Keep identified captures, package receipts, test reports and honest known gaps.
- Commit only named reviewed files. Push only when the owner asks/approves.

## Current evidence

- Unity sign-in and Unity Personal activation verified.
- Portable Unity rules DLL builds with MSVC. Its real C ABI passed **248 golden games /
  116,509 actions**, state/event hashes, rejection atomicity, save/restore and UTF-8.
- Unity 6.3.29f1 is installed. `apps/unity/Project` is the editable project. Its
  Windows preview uses Vulkan after the local Direct3D shader build emitted errors.
- The 1440×810 Windows smoke run `Smoke-20261201-164033` passed 446 actions and 477
  advancing frames, including the Yarn guide, colored Blender models, a dice result
  in the HUD and log, victory, restart and save/restore. Captures and report are in
  the local `apps/unity/Saved/` output and the app is under `apps/unity/Builds/Windows/`.
- Unity-MCP 10.3.0 connected to the main project. It opened the table scene and
  returned the live `CatnightApp` hierarchy. Yarn Spinner 3.3.2 runs the guide.
- Mirror 96.11.6 imported and compiled in the main Editor. Online match wiring is
  pending. Blockbench 5.2.3 was downloaded and verified. Blockbench-authored game
  art and the full live-match island still need their own acceptance.
- The table now uses the original board models: `stage-art.ps1` splits the web game's
  Blender GLB families with `apps/catnight/Tools/split_models.py`, glTFast 6.21.0
  imports them, and `BoardArt` places them as the Unreal table does (terrain dressing,
  harbours with boats, cottages and halls facing their best tile, owner-coloured trim,
  the robber). Tile colours are written to the mesh in linear space.
- The table HUD is drawn with the Hall & Chart kit (`Generated/Hall`): oak panels with
  iron corners, seat rows with arms, points, cards and awards, a vellum event log,
  resource cards with wax-seal counts, bone dice and parchment, crimson and iron buttons.
- Coast smoke fixes: the cottage FBX is imported readable for its runtime MeshCollider,
  and the third-person camera's `IgnoreTag` is set (a null tag threw once the camera's
  sphere cast hit a wall). Run `Tools/run-smoke.ps1 -Visible`: a hidden window can
  capture empty screenshots on this PC.

## Takeover checkpoint (2026-12-02)

Claude's work was in `E:/Catan-unity` on the `claude/unity` worktree. The table art,
Hall & Chart interface, pinned glTFast and Unity Pipeline packages, and both coast
crash fixes were integrated into the Codex worktree. Claude's separate checkout
remains available as a reference.

The village now leaves the uphill trail clear and the shore trail approaches the
pier from inland. The controller traverses the 117 m lookout route at 60 simulation
steps per second and the 60 m pier route at 30. The development-player check also
verifies speed ordering, grounded movement, camera framing after stopping, the
visible last roll and the unchanged match after returning to the table.

The `Builds/Coast/Catnight.exe` development player passed at 1440×810
(`Smoke-20261202-035336`, 419 actions) and 1280×720
(`Smoke-20261202-035352`, 512 actions), with no runtime errors. Both runs
completed a match, restored a save and captured both coastal landmarks. Both
also checked the full guide for clipping. The repository's `pnpm verify` passed
all 133 tests along with type checking, lint and the browser build.

The preview's coast is a fixed scene. Connecting it to the current match's
buildings and bridges, finishing the art and horse, and wiring online play are
still open. The smoke test covers repeatable simulation and screenshots. Human
movement feel, render performance and final visual acceptance have separate gates.

## Coastal countryside pass (2026-12-02)

The Unity preview now connects the village to a working sheep pasture, woodland,
ridge ruin and harbour by authored trails. Original Blender models and ground
textures are staged with `stage-art.ps1 -Rebuild`. The sea has a shore-distance
profile, moving waves and surf. The sky, haze, figure lighting and generated
footfalls, hoofbeats and surf apply while walking the coast.

The bay and chestnut reuse the authored horse and knight rigs. Use E to mount and
dismount and Shift to gallop. While riding, the knight's hips follow the saddle
and the reins follow the grips. Dismounting checks speed, ground and clearance.
The eight original sheep walk, graze and move their heads, legs and tails on
separate timers. The coast HUD shows the current area and interaction controls.

The `Builds/Countryside/Catnight.exe` preview passed at 1280×720
(`Smoke-20261202-042752`, 530 match actions) and 1440×810
(`Smoke-20261202-042813`, 378 match actions). The checks reached the pasture,
woodland, ridge and pier, exercised both mounts, checked the animated saddle
attachment, and preserved the match and last dice roll through exploration.
The ridge capture confirms that foliage clears the lens and the ruin sits on
the terrain. The smaller capture shows the complete riding guide.

The countryside uses a fixed layout. Carrying live match buildings and roads
into exploration, individual hoof placement on uneven ground, and final
player-led art and movement acceptance remain open.

### Scenery placement and daylight

Reserve authored buildings and fixed landmarks before scatter runs. Use
`SiteCottage` for a cottage plot and `ApproveScenery` for new trees, rocks and
garden props. The placement checks use rendered bounds for visible clearance
and a trunk or object footprint for passage. A tree crown and a building need
85 cm of horizontal clearance where their heights overlap. The main trail
keeps 1.18 m of clearance to either side of its centerline. Keep adjoining
pieces of one assembly, such as a pier deck and its planks, under its authored
layout. The Windows smoke report records the protected buildings, accepted
trees, rejected placements and any conflicts in the final layout.

The daytime palette draws on the clear blue skies, readable shadows, and
distinct terrain colors in [Epic's Season 1 reference](https://www.fortnite.com/news/fortnite-og-is-back-and-here-to-stay).
Grass, stone, paths, blossoms and water each have their own colors.

The `Builds/CoastDaylight/Catnight.exe` preview passed at 1440×810
(`Smoke-20261202-132212`) and 1280×720 (`Smoke-20261202-132232`).
Both runs audited eight buildings and 38 trees with zero conflicts after
473 candidate placements were rejected, then completed the existing
walk, ride, pasture, woodland, ridge and pier checks.
