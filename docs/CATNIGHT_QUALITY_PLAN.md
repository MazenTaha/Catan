# Catnight quality plan

Updated: 2026-11-29. Execution authorized by the owner on this date.

## The promise

**A living medieval island shaped by your decisions at a candlelit war table.**

The full 19-hex strategy game remains authoritative. The table makes turns, ownership,
costs, dice and decisions easy to understand. Exploration makes the same settlements feel
like places. Responsive controls, expressive original characters and a coherent coastal
world support that promise. Early Fortnite is a reference for approachable shapes and
responsive movement; Catnight has its own medieval identity.

This is the production priority for native presentation and exploration. The older
[Unreal plan](UNREAL_NATIVE_PLAN.md) and [parity inventory](CATNIGHT_PARITY.md) remain the
architecture and feature references. The [research report](../reports/Catnight%20game%20quality%20roadmap.md)
explains the evidence. This plan supersedes a feature-first/full-island polish order.

## The new mentality

1. **Finish a player experience before multiplying content.** One convincing location and
   a useful table-to-island loop establish the standard for the other biomes.
2. **Choose before generating.** Approve primary shapes, proportions, poses and composition.
   Generated variants follow that standard. Object counts, polygon counts and shader features
   are production measurements, never artistic acceptance criteria.
3. **Keep kinds of evidence separate.** Rules tests establish rule correctness. Collision
   checks establish sampled support/clearance. Videos and hands-on play establish motion and
   comfort. Fresh players expose usability problems. The owner judges the visual identity.
4. **Diagnose causes.** Separate mesh, rig, skinning, clip, controller, camera and terrain
   faults. Inspect the actual water renderer, reflections and exposure across angles before
   accepting a brightness/emissive workaround.
5. **Review the packaged game.** Identify the executable, source fingerprint, settings and
   captures. A source fix becomes a verified fix only after it survives import/cooking and play.
6. **Use deliberate craft.** Original models still need proportion, silhouette, deformation,
   material and animation review. Unreal MCP assists inspection and reproducible editor work;
   Blender assists authoring. These tools do not approve their own artistic output.
7. **Preserve useful work and player trust.** Keep the rules, records, original asset family,
   working input/collision and Hall & Chart kit. State unfinished work plainly. Preserve
   editable artist sources; regeneration must not overwrite approved manual work.
8. **Use concrete review gates.** The owner has authorized execution. Continue independent
   implementation and prepare reviewable results; do not repeatedly ask permission to work.
   Owner visual acceptance and fresh-player observations must be recorded honestly.

## Scope and constraints

- Native `apps/catnight` is the delivery target; no browser embedded in the game.
- Keep all 19 strategy tiles and existing rule keys/record formats. Exploration introduces
  no resource pickups, economic rewards or rule changes.
- Original assets only. References and sample projects inform engineering and art decisions;
  their character/environment packs are not imported into production.
- Keep plain action wording, recognizable resource art and player color plus crest. Gameplay
  uses stationary player cards. No return of the unwanted instruction ribbon or table dice tray.
- Exploration remains music-free. Original procedural/synthesized wind, water, footsteps,
  hooves and occasional birds can provide place and feedback. Crouch stays silent.
- Work in this checkout. Preserve unrelated edits and the earlier foundation stash. Stage
  named files only. No push without a new explicit instruction from the owner.
- Freeze runtime inputs while packaging/capturing; concurrent changes require a new build.
- Do not promise dates before representative content can be produced repeatably.

## Milestones and acceptance

| Gate                         | Deliverable                                                                                                                            | Acceptance evidence                                                                                                                                          | Status                             |
| ---------------------------- | -------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------ | ---------------------------------- |
| M0: reliable baseline        | One named native package and launcher; reproducible blocker list; repaired critical HUD/camera/water defects                           | Build/source identity, actual package captures, startup/save/return checks, exact blocker retests                                                            | Verified, scoped                   |
| M1: approved direction       | Compact visual guide, original target concept, same village framed at table and walking scales, rough useful route                     | Owner can see the concrete proposed shapes/materials/light and route; concept is labeled as concept, not a game capture                                      | Direction approved; live prototype built |
| M2: comfortable embodiment   | On-foot controller/camera laboratory with original knight; scale, slopes, steps and tight spaces                                       | Ten-minute keyboard/mouse route and physical controller session; responsive start/stop/turn/crouch; no stuck input or camera penetration                     | Automated routes pass; hands-on open |
| M3: convincing hero          | Deliberately authored knight proportions, rig/weights, original clips and transitions; editable canonical source and repeatable export | Normal-speed and slow-motion front/side/rear clips; no joint flips, collapsed armor, persistent sliding or visible cape/scabbard intersections; owner review | Planned                            |
| M4: one finished place       | One village/room, shore, forest path and short mountain climb; a small coherent prop/material family; light, water and ambience        | Fixed views and playable footage; clear landmarks/interactions, shared visual grammar at both scales; measured frame pacing                                  | Prototype integrated; finish open |
| M5: connected experience     | Roll -> see faces/total and production -> build -> visit settlement -> meaningful non-economic interaction -> return to the same turn  | Fresh players complete core tasks without verbal rescue; full-match, save/resume and late-game readability checks remain separate                            | Planned                            |
| M6: repeatable production    | A second comparable location built with the approved kit                                                                               | Comparable quality; recorded creation/integration/review/repair effort; credible expansion estimate                                                          | Planned                            |
| M7: expand and release gates | Carry the standard to the island, finish required native parity, profile and test complete matches; later Steam/online/duels           | Playable complete game, performance on named hardware, recoverable saves, clear controls, required multiplayer acceptance; no unresolved release blockers    | Planned                            |

A technical pass never marks an artistic or human-play gate complete. These statuses track
accepted evidence, not effort spent. Horse expansion follows comfortable on-foot play and
approved motion; existing riding remains available for regression checks.

## Visual direction to make concrete

The owner approved the coastal-village direction in the [first visual guide](CATNIGHT_VISUAL_GUIDE.md) on 2026-11-29. Its original target concept is a target, not a game capture. Carry these choices into a measured route blockout:

- **Shape:** sturdy timber/plaster buildings, readable knight armor, believable horse anatomy,
  varied tree silhouettes, broken mountain planes and generous walkable paths.
- **Color/value:** warm cream/ochre/terracotta and hearth light, cool slate/woodland shade and
  blue-green coast. Player colors belong to ownership accents. Protect readable focal points.
- **Materials:** distinguish steel, cloth, leather, timber, plaster, rock, leaves and water in
  neutral light and the intended gameplay light. Control small texture noise and highlights.
- **Composition:** arrange big masses, sightlines and destination landmarks before clutter;
  group vegetation with clearings and authored transitions. Avoid uniform object scattering.
- **Life:** restrained continuous wind, character weight and pauses, purposeful interaction,
  original ambience. Decoration supports routes and the place's inhabitants.
- **Two scales:** table pieces/tokens/roads remain legible; exploration reveals the same place
  with human-scale details. The two cameras get different detail budgets and one identity.

The first location is a coastal settlement: cottage and small entered room, a timber landing,
one recognizably shaped oak, a short woodland route, and a visible climb/viewpoint. Build only
what this loop needs. Keep the full strategy board working around it.

## Motion acceptance agenda

Keep ACharacter/CharacterMovement while reviewing content and control separately. Author
starts/stops, 90/180-degree turns, stand/crouch transitions and weight transfer as well as
steady loops. Review foot roll, hips, shoulders, rigid plate overlaps and flexible cloth.
Use original recorded reference and editable Blender controls; compare imported clips with
and without runtime IK before changing solvers.

Provisional project targets: no visible joint flips or pose pops; flat-ground knight sole
hover/penetration within 2 cm and horizontal stance drift within 3 cm, measured per stance.
Calibrate these targets to the intended style. Repeat on supported slopes/cross-slopes and
steps; test transitions at different real rendering caps. Fixed 10/60/144 Hz physics tests
remain useful and do not establish those rendering frame rates.

After the on-foot gate, review horse anatomy, shoulders, stifle/hock, fetlock/hoof rollover,
gait changes, braking/turns and mount/dismount as one rider-and-horse performance. Contact
anchors need visual as well as numerical acceptance. Do not substitute more polygons or
an animation-selection system for authored motion quality.

## Review and measurement

- Capture the exact same table, village, forest, mountain and shore views before/after a
  specific change; include shoreline/grazing angles toward and away from the sun.
- Check actual window/client sizes, long player names, full logs and all action tabs at
  1280x720, 1600x900 and 1920x1080. Keep essential information readable and scrollable.
- Observe initially three fresh players completing a short route without coaching. Record
  confusion, assistance and comfort. Fix repeated serious failures and retest with newcomers.
  This small group is a practical starting point, not statistical certification of fun.
- Initial performance goal: stable packaged 1080p/60 fps on a named reference PC with stated
  settings. Measure frame-time distributions and stutters along a repeatable route; adjust
  the provisional budget using evidence. Keep simulation rates separate from rendering.
- Use the existing relevant verification commands after meaningful changes. Rule changes
  still require both engine copies and the three parity commands. No rule change is planned.

## Current execution record

- 2026-11-29: Owner approved the roadmap and its mentality. New plan created and linked from
  native entry documentation. Existing uncommitted work is preserved.
- M0 technical baseline verified on `20261129-042708-297c9c0-470416fa` (Development, Unreal 5.8.4).
  The launcher verifies runtime source/imported-art, executable and cooked-container hashes.
  Long Next up labels fit at 720p/1080p; result rows/ribbons are readable in a settled victory
  capture. The review timer now waits after victory, rather than from process startup.
- Actual native grazing/overhead/away ocean views stay blue with emissive disconnected. The
  one-frame temporary MCP-camera preview was misleading; settled editor captures reproduce
  the native result. Final water art and all lighting configurations remain open.
- Baseline checks passed: `pnpm verify` (133 unit tests), seven native automation groups,
  248/248 golden games, cooked audit (213 generated assets), 50/50 picks from each of three
  cameras, rendered victory after 694 actions, and yard/island return regressions. The six
  package review captures cover long names/full log/cards/trade and fixed ocean angles.
  [Baseline receipt and selected captures](../apps/catnight/validation/quality-baseline/report.json)
  define the exact scope; these results do not certify finished art, comfort or release readiness.
- 2026-11-29: Owner accepted the original coastal-village target ("Use this visual direction").
  The guide now sets the knight and first village direction; final production art is not yet accepted.
- M1 scale/composition blockout built in Blender and Unreal through MCP, separate from the
  playable island. It has a 173.82 m route, entered-room shell, landing, clearing, woodland
  masses and an 8 m climb. The saved editor map retains 47 actors after reopening; 93 vertical
  support samples pass. One landing endpoint initially hit the water placeholder; extending
  its deck corrected the geometry. The [visual guide](CATNIGHT_VISUAL_GUIDE.md) includes the
  study and its limited receipt. It is not yet an integrated playable location.
- Open human evidence: physical gamepad comfort, fresh-player task completion, final asset
  review and complete manual matches. Do not fabricate passes.
- The [coastal slice](CATNIGHT_COASTAL_SLICE.md) is now integrated into the live island rather
  than only an isolated editor blockout. Original cottages/rooms, trees, garden walls, paving,
  landing and a connected climb establish the first playable art prototype. Physical support,
  doorway/wall checks and actual five-mode movement routes are separate from owner art review
  and on-foot comfort. M1/M2/M4 acceptance remains open; do not mark the finished-place gate done.
- The identified coastal build `20261129-113903-297c9c0-f8ecc924` passed the packaged movement,
  cottage support/doorway/wall, whole-island and table regressions. A relocated real crest fixes
  the reserved-road valley; a height regression protects it. The explicit full-resolution
  stationary 1080p sample averaged 86.5 FPS (frame p95 12.14 ms). The [receipt and game views](../apps/catnight/validation/coastal-slice/report.json)
  retain the exact scope. Hero authorship, final visual finish, hands-on comfort and a complete
  moving-route performance test remain the next gates.
- 2026-11-29: The [native horse/cape revision](CATNIGHT_HORSE_REWORK.md) is packaged as
  `20261129-161008-297c9c0-25241b90`. It removes the cape, fixes idle foot lift and adds an
  original horse sculpt, coat detail, masked hair and intermediate limb joints. Seven native
  groups, 248 goldens, editor/packaged hero routes, packaged coast routes and the 237-asset
  audit passed. A stationary full-resolution 1080p horse close-up averaged 90 FPS; this is
  separate from full moving-route performance and artistic/motion acceptance. Actual package
  views and exact conditions are retained in `validation/horse-rework/report.json` under the
  native project. RDR2-level realism and the finished hero gate remain open.

## Next work order

The owner's subsequent cape removal/horse realism request is tracked in
[CATNIGHT_HORSE_REWORK.md](CATNIGHT_HORSE_REWORK.md). The original Blender horse now has
coat detail, masked mane/tail clusters and forearm/gaskin articulation; the native knight
has no cape. This is an authored asset revision, not closure of motion, terrain-contact,
performance or visual acceptance gates. Keep those gates in the order below.

1. Review the integrated coastal route by hand. Extend the existing physical checks with
   transitions, doorway/corner camera behavior, slopes, steps, turning and the return route
   using the real knight. Preserve the live strategy island and save record.
2. Review the original knight in neutral light from front/side/rear. Author proportions,
   deformation and start/stop/turn/crouch clips against the approved direction; keep the
   source editable and compare animation with runtime IK disabled/enabled.
3. Finish the cottage/room, distinctive oak, ground/shore transitions, landing and lookout
   as a coherent small asset family. Add restrained wind and original music-free ambience.
4. Join roll/build/visit/return into one understandable loop. Gather uncoached play and
   actual frame-time evidence, repair repeated failures, then prove a second location can
   be produced to the same standard before expanding.

The direction is approved. The integrated coastal prototype is ready for the next comfort
and art review; final hero models, finished-place quality and human acceptance remain open.
