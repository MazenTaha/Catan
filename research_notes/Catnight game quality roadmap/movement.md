# Character and horse movement quality

## What makes movement believable, and what is missing from the current foundation?

### Takeaway

Treat this as an animation-content and playability project with visible acceptance gates. A mathematically closed loop, normalized weights, and a floor-contact number establish useful correctness, but they do not establish convincing anatomy, weight, transitions, or pleasant control.

### Cited Findings

- Epic describes the Game Animation Sample as a way to study responsive character animation; its gameplay systems are intentionally simple examples. Its first release uses Motion Matching with capsule-driven movement. The sample includes diagnostic controls for frame rate, slow motion, collision, skeletons, trajectories, fixed cameras, and toggling IK/warping. Its Offset Root Bone node is explicitly described as experimental in the documented sample. This makes the sample a strong engineering and review reference, rather than a ready-made complete game. — [Epic: Game Animation Sample](https://dev.epicgames.com/documentation/en-us/unreal-engine/game-animation-sample-project-in-unreal-engine?application_version=5.6)
- Blender documents that automatically calculated skin weights can produce unwanted deformation, especially with overlapping influences, and may require manual weight correction. Therefore “automatic weights completed” is not a deformation-quality acceptance criterion. — [Blender manual: Armature Deform Parent](https://docs.blender.org/manual/id/4.0/animation/armatures/skinning/parenting.html)
- Naughty Dog co-lead animator Almudena Soria describes its customized Motion Matching system and the challenge of keeping humans, horses, and dogs responsive, grounded, and weighted. She says the horse/dog motion capture still required substantial adjustment by the animation team, including compensating for capture-space limitations. This is direct evidence that even excellent capture and sophisticated selection systems still require animator judgment. — [Naughty Dog: official podcast, Episode 5](https://www.naughtydog.com/podcasts/thelastofus/en/ep-05)
- Current project sources already contain a useful movement base: CharacterMovement, SpringArm sweep/lag, separate crouch speeds and clearance, distance-driven gait phase, worker-thread pose sampling, 0.18-second state blending, and knight foot traces/two-bone IK. The clip list is eight knight clips and three horse clips. It contains no dedicated starts/stops, planted pivots, stand-to-crouch transitions, horse turning, or gait-change clips. — [HeroPawn.cpp](C:/Users/LOQ/.codex/worktrees/native-table-feedback/Catan/apps/catnight/Source/Catnight/Private/Hero/HeroPawn.cpp), [HeroAnim.cpp](C:/Users/LOQ/.codex/worktrees/native-table-feedback/Catan/apps/catnight/Source/Catnight/Private/Hero/HeroAnim.cpp)
- The Blender builder currently derives repeating foot trajectories and pole-guided limbs, with sinusoidal swing/lift, reach-derived body height, and fixed horse phase offsets. Export checks sample ankle/pastern height and loop transform continuity. These are source observations, not a visual diagnosis of the owner's reported defects. — [build_heroes.py](C:/Users/LOQ/.codex/worktrees/native-table-feedback/Catan/apps/catnight/Tools/build_heroes.py:253)

### Inferences

- The likely next investment is stronger poses, anatomical articulation, stance/swing timing, and transitions—not another round of isolated speed and sine-amplitude changes. Confirm this by watching imported clips with the environment and IK switched off before modifying the runtime solver.
- Review mesh/rig/clip/runtime separately. A low forward foot path might be the authored animation; an inward knee might be its pole vector or skin; a foot snap might come from IK or transition blending; skating could be cadence versus actual velocity. Calling all of these “movement” hides the cause.
- Knight rig review should include shoulder/clavicle motion, hip rotation, knee and ankle bend direction, foot roll, and rigid plate overlap versus flexible cloth. Horse review should distinguish shoulder/scapular motion, forelimb joints, hind stifle and hock, fetlock/pastern/hoof orientation, spine/neck rhythm, and saddle placement. This is a proposed anatomy-review agenda; the research does not prove that every listed joint is absent or defective.
- Keep the existing collision/input foundation while improving content. For the horse, inspect whether the present simplified limb chain can create convincing compression, extension, and hoof rollover; add articulation where the visible result requires it. Do not add bones solely to reach a count.
- A planted ankle's vertical height can be perfect while its foot slides horizontally, the knee bends implausibly, its sole tilts wrong, or its pelvis squats. Add world-space stance drift, sole orientation, limb extension, acceleration, and transition review.

### Gaps

- No current packaged gameplay footage was reviewed in this research task. The owner's observed poor movement is the motivation; the precise visual causes remain to be established through captures and human play.
- The project is associated with UE 5.8; fetched Epic pages pinned to 5.6 provided stable conceptual guidance. Unpinned documentation currently resolves to 5.9. Verify node names, maturity, costs, and integration against the installed 5.8 editor before adopting them.
- Blender's relevant full page could not be fetched through the research browser; its detailed indexed manual content was available. No third-party tutorial was substituted as authority.

## Which animation pipeline and Unreal tools fit original art and responsive control?

### Takeaway

First make a small, excellent original locomotion set with clear authorship and editable source. Use established capsule-driven movement with in-place locomotion as the default candidate; evaluate more sophisticated selection or root-motion actions only against a visible improvement and measured cost.

### Cited Findings

- Epic's root-motion documentation distinguishes a stationary-root, in-place clip from animation-driven movement. Enabling root motion allows root displacement to drive movement rather than letting the visible mesh leave its collision capsule and snap back. The documented “everything” and montage root-motion modes move Animation Graph update work onto the game thread, creating a performance tradeoff. — [Epic: Root Motion](https://dev.epicgames.com/documentation/en-us/unreal-engine/root-motion-in-unreal-engine?application_version=5.6)
- Epic's IK Retargeter can transfer animation between skeletons with different bone counts, naming, and orientations, with optional hand/foot contact constraints. It requires mapped chains; differing reference poses can require an edited retarget pose. Reuse therefore includes characterization and validation, rather than merely choosing an animation file. — [Epic: IK Rig Retargeting](https://dev.epicgames.com/documentation/en-us/unreal-engine/ik-rig-animation-retargeting-in-unreal-engine?application_version=5.6)
- The project's current art requirement is original generated local assets, and generated hero Blender files are overwritten by the reproducible builder. Durable manual animation/weight edits therefore need a protected authored-source path that the build does not overwrite. — [Native hero pipeline](C:/Users/LOQ/.codex/worktrees/native-table-feedback/Catan/docs/CATNIGHT_HEROES.md), [project instructions](C:/Users/LOQ/.codex/worktrees/native-table-feedback/Catan/AGENTS.md)

### Inferences

Proposed order of work:

1. **Prove one knight first.** Save turnarounds and a deformation pose sheet. Finish one walk, one run, crouch idle/walk, and their enter/exit motions in an untextured flat test yard. Review at player-camera distance and close up. Preserve the medieval character and original authored geometry. Freeze additional horse features until this on-foot loop passes owner/human review; retain the current ACharacter/CharacterMovement base unless evidence shows a specific limitation.
2. **Author motion deliberately.** Use Blender controls, key poses, IK/FK, motion arcs, and editable curves. Inspect contact, compression, passing, and push-off poses. Add torso/pelvis counter-motion and controlled equipment motion only after legs work. Add velocity-dependent blending and left/right foot phase synchronization. Avoid crossfading unrelated contact phases simply because both clips have the same normalized time.
3. **Cover changing intentions.** Add starts, stops, 90/180-degree changes, turn-in-place, stand/crouch entry and exit, and direction coverage consistent with the chosen movement style. Prioritize the transitions encountered in a ten-minute play session. Do not add traversal animations for gameplay the project does not yet support.
4. **Finish horse and rider together.** Validate authored footfall order against original reference footage. Add believable acceleration, deceleration, turns, and gait transitions; introduce an intermediate gait only if needed for the intended speed range. Keep the rider coupled to saddle motion while allowing torso/hand compensation and matching stirrup/rein contacts. Terrain body tilt alone is not per-hoof support.
5. **Adapt to terrain after flat motion works.** Use bounded stance locking and pelvis support; fade foot IK during swing, airborne motion, teleports, and mounts. Prevent knee/hock inversion, clamp reach, and recover smoothly when a trace misses an edge. Solve four horse contacts with body support rather than forcing all hooves to arbitrary heights.
6. **Tune playability on the real island.** Tune acceleration, braking, turn rate, camera-relative control, camera collision, mouse sensitivity, controller response, and mounted turning at actual speed. Restrict camera bob/roll and provide reduced camera motion. Test visibility in woods, at doors, on slopes, and when backing against a wall.

Tool decisions:

- **State machine/Blend Space versus Motion Matching:** Either can work. Retain a simple, inspectable blend/state solution while the original set is small. Motion Matching selects from available motion; it cannot supply missing anatomical quality or missing turns. Prototype it only after the project can provide adequate original motion coverage and can measure the benefit. There is no defensible universal clip-count threshold from the sources reviewed.
- **Control Rig:** Useful for editable controls, authoring, retarget corrections, and bounded procedural contact. It does not decide whether a run has believable weight. Bake authoring-only corrections where useful; reserve runtime solving for genuine environment dependence.
- **MCP:** Useful for opening assets, inspecting graphs, adjusting settings, capturing identical views, and repeatable editor work. Treat it as access to tools, not an animation director or quality certification. A screenshot obtained through MCP still needs evaluation.
- **Root motion:** Keep responsive continuous locomotion capsule-driven unless a measured prototype justifies replacing it. Consider root-motion/motion-warped authored actions for exact interactions such as mounting, where contact alignment matters, while preserving collision, cancellation rules, and future replication requirements. Root motion is an ownership decision, not a cure for skating.
- **Reuse:** Retarget original knight clips between the project's own compatible characters. Use Epic samples to study architecture, test-course design, diagnostics, and controller feel in a separate reference project. Do not import Fortnite meshes or sample animation packs into the production art pipeline under the current original-art constraint. The source's licensing permission does not override this project's provenance rule.

### Gaps

- No current capture studio, animator budget, or manual Blender authoring preferences were supplied. Original hand-keyed animation using original recorded reference footage is compatible with the constraints for both humans and horses; motion capture is an optional production choice, not a prerequisite asserted by this report. No downloaded art or animation pack is required for the proposed path.
- No reviewed primary source establishes that Motion Matching, a particular bone count, or any Marketplace system would make this exact project professional automatically.

## How should movement quality be accepted and budgeted?

### Takeaway

Use automated checks to prevent mechanical regressions and recorded human play to judge motion and control. Make one representative route enjoyable and readable before expanding the feature list.

### Cited Findings

- Epic's sample provides slow motion, fixed/follow cameras, input visualization, skeleton/collision overlays, and frame-rate controls, supporting side-by-side diagnosis across animation and movement rather than judging only one still frame. — [Epic: Game Animation Sample](https://dev.epicgames.com/documentation/en-us/unreal-engine/game-animation-sample-project-in-unreal-engine?application_version=5.6)
- Existing hero tests exercise imported assets and physical routes at fixed 10/60/144 Hz, with deterministic captures. Project documentation already states that these checks do not certify actual rendering at those frame rates or every island/controller condition. — [Native hero verification](C:/Users/LOQ/.codex/worktrees/native-table-feedback/Catan/docs/CATNIGHT_HEROES.md)

### Inferences

The following numbers are **proposed Catnight acceptance targets**, not industry facts or promises about the current build. Calibrate them with the owner on one representative machine and route; retain measured baselines.

| Gate | Proposed project target and evidence |
| --- | --- |
| Anatomy and deformation | Review side/front/rear at normal speed and 0.25×. Zero visible knee/hock flips, collapsed joints, rigid-plate stretching, or limb intersections in approved locomotion and transition clips. Animator/owner approval required in addition to weight normalization. |
| Foot planting | Mark stance curves; measure each plant in world coordinates. Initial targets: no more than 2 cm vertical sole penetration/hover and 3 cm total horizontal drift per knight stance on a flat test pad; set horse hoof tolerances separately after baseline review. Report p95 and worst-case with clips, not only an average ankle height. |
| Terrain adaptation | Repeat walk/run/crouch and horse routes on 0°, 10°, 20°, 30° slopes, cross-slopes, supported steps, and edges, within declared movement limits. Zero unstable knee/hock solutions or limb overextension; gracefully disable unsupported contacts. Pass repeated direction changes uphill and downhill. |
| Transitions | Ten repetitions each of idle→walk→run→stop, 90°/180° turns, run→crouch→stand, blocked standing, mount→walk→gallop→stop→dismount. Zero pose pops, one-frame reference poses, visible loop seams, foot phase reversals, or unintentional movement locks. Review at 30/60/120 rendering caps, distinct from fixed simulation tests. |
| Input response | Record received input and first velocity/visual response. Initial target: movement intent changes reflected within two simulation ticks; no action waits for an entire loop. Measure end-to-end controller-to-screen latency separately when equipment permits; do not infer it from simulation timing. |
| Camera and input | Ten-minute mouse/keyboard and physical-gamepad sessions through woodland, buildings, switchbacks, and mounted turns. Zero camera wall penetrations, focus loss, stuck buttons, or unavoidable character occlusion in the approved route; owner judges sensitivity, visibility, and nausea. Dead zones and sensitivity must be adjustable or demonstrably acceptable on the tested controller. |
| Horse/rider contact | Review hand-to-rein, pelvis-to-saddle, and boots-to-stirrups through acceleration, braking, turning, slopes, and gait changes. Establish tolerances from actual scale; initial contact-gap target ≤3 cm at designated anchors, alongside zero visible snapping. Geometric anchor agreement does not alone certify an anatomically convincing seat. |
| Playability | Three people unfamiliar with the implementation complete a 10-minute exploration route without coaching. Each can enter exploration, move, crouch under clearance, mount/dismount, reach a destination, and return to the same match. Record confusion and comfort, then fix severe repeated findings. The owner's visual acceptance remains necessary. |
| Performance | Initial target: packaged 1080p 60 fps on the named baseline PC, frame-time p95 ≤16.7 ms and p99 ≤25 ms over a repeatable warm five-minute route; disclose GPU, quality settings, resolution, and upscaling. Separately allocate and profile roughly ≤1 ms CPU time for player+horse animation/IK/contact work at p95 as a starting budget, reporting thread placement rather than summing concurrent timings. These are provisional targets, not measured current results. |

Performance approach: compare identical packaged routes before/after, include standing plus rapid transitions, and record animation evaluation, main-thread contact traces, skeletal skinning, shadows, mesh LODs, and frame-time spikes. Keep full-rate detail near the player; reduce distant NPC animation/IK/mesh costs only after visual inspection. Increasing bones or adopting runtime retargeting must fit a measured budget. Preserve original-art rebuild reproducibility.

Definition of done for this workstream: an approved original knight and horse, readable transitions and contact, a recorded physical-controller session, reproducible package and source provenance, measured performance on a named machine, and an explicitly documented remaining list. Passing rules tests or matching golden games does not establish movement quality.

### Gaps

- Proposed thresholds need the owner's chosen hardware, refresh-rate preference, motion style, and judgment of acceptable stylization. A target of 60 fps is a useful first budget, not a guarantee or substitute for frame pacing and input response.
- No new runtime or performance result was produced; this is research and a proposed acceptance plan only.
