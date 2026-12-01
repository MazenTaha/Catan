# Production ordering, playtesting, and scope for Catnight

## What should be built next, and in what order?

### Takeaway
Treat the current native game as implemented systems that still need an experience proved with people. First prove the table loop with a readable rough presentation; then finish one small, representative quality slice across table, exploration, art, sound, UI, and performance before extending that quality across the island.

### Cited Findings
- Rami Ismail, Vlambeer co-founder, distinguishes prototypes that resolve whether a game should be made from a vertical slice that tests whether its production can be achieved. He recommends making representative content at near-shipping fidelity, identifying pipeline problems, and then making a second comparable item to measure repeatable production speed. This is practitioner advice, not a universal methodology or time estimate. — [Prototypes & Vertical Slice, 26 September 2022](https://ltpf.ramiismail.com/prototypes-and-vertical-slice/)
- Epic describes greyboxing as a playable rough draft for testing scale and layout, using primitive shapes. It recommends iterating on how the level plays before adding props and art. This page is written for UEFN, so its principle transfers to native Unreal; its editor-specific workflow is not evidence about Catnight's implementation. — [Epic: Greyboxing](https://dev.epicgames.com/documentation/en-us/fortnite/greyboxing-in-unreal-editor-for-fortnite)
- Volition's Greg Donovan describes the vertical slice as a gate between preproduction and production, demonstrating that a team understands both what it is making and how to make it. Only the official session abstract was accessible; do not present detailed claims from the unwatched talk. — [GDC: The Vertical Slice Challenge, 2015](https://www.gdcvault.com/play/1022329/contactUs)

### Inferences
- Gate 0, establish the build being judged: identify the exact checkout, commit and packaged build, then capture a small fixed set of table and ground-level views and run the same short interaction route. The coordinator reports multiple local checkouts/packages and an interrupted 27 November review that observed dark water at low camera angles in MCP preview and an overflowing long "Next up" name in the HUD. Carry those as two dated regression checks; they are not evidence of a fresh 29 November whole-game audit or proof that every package has the same faults.
- Recommendation specific to Catnight: freeze expansion of new island systems and new building families while improving the existing playable foundation. This does not mean discarding the native rules, assets, tests, or exploration work already done.
- Gate 1, table experience: a new player can start a match, understand whose turn it is and the next legal action, read costs and resources, place a settlement and road, roll, understand production, build or trade, end a turn, and finish a match. Record every moment requiring verbal rescue. Correct rules remain necessary but are a separate requirement from usable presentation.
- Gate 2, rough exploration: test one short route from a settlement to a landmark and back. Use original primitives to settle movement speed, camera behavior, path width, building scale, interaction distance, collision, and return-to-table controls. A visually spare blockout is acceptable here; inaccessible doors and unclear controls are not.
- Gate 3, complete quality slice: pick one settlement, one entered room, one nearby terrain transition, one strong landmark, and one short purposeful interaction already within the intended game. Finish their original art, lighting, animation, contextual UI, action feedback, synthesized/original sound consistent with the project's constraints, collision, and packaged performance. The complete experience is: make a table decision, see the change, visit the place, do or discover something, return and resume the correct turn.
- Keep visual and gameplay validation separate but connected. A still image can establish a visual target early; it cannot prove the playable slice. Conversely, accepting a greybox for layout testing is not permission to call its final appearance complete.
- Gate 4, repeatability: build a second small comparable location using the established asset family and process. Count actual creation, integration, review, and repair effort. Expand scope only if that second location meets the bar without another reinvention of the pipeline.
- Use gates before committing dates. An honest schedule requires the observed cost of repeatable content plus allowances for integration, testing, and revisions. Do not inherit a timeline or headcount from AAA examples.

### Gaps
- The research sources cannot establish how long this particular slice will take, how many contributors it needs, or whether Catnight's current packaged controls and visuals pass these gates. Those need direct observation and measured production work.
- This assignment supplied the current implementation status; no independent code or game inspection was performed by this researcher.

## How should human playtesting drive the work and define completion?

### Takeaway
Use short, observed tests with people who did not build the game, then let the largest observed failures determine the next changes. Separate technical correctness, usability, enjoyment, visual identity, and performance so success in one cannot conceal failure in another.

### Cited Findings
- Valve's own Half-Life 2 design-process slides present game designs as ideas and playtests as experiments. They recommend external testers, observing without hints, non-leading questions, roughly fifteen minutes of rough gameplay, and letting results prioritize the next week's work. The slides advise finishing successful elements before moving on and measuring player experience rather than treating late testing as a final cleanup. — [David Speyrer and Brian Jacobson: Valve's Design Process for Creating Half-Life 2, slides 5–18](https://cdn.akamai.steamstatic.com/apps/valve/2006/GDC2006_HL2DesignProcess.pdf)

### Inferences
- Proposed Catnight cadence: every playable iteration should answer one named uncertainty. Example: "Can a newcomer complete a normal turn without us pointing to controls?" A separate test asks: "Does visiting the island add an experience the player values?" Testing one question prevents feature suggestions from replacing diagnosis.
- Start with a handful of fresh individual players for onboarding and controls, including both board-game-familiar and unfamiliar people. Then test small complete matches with the intended player mixture. This is a practical starting sample, not statistical proof; keep recruiting fresh players after fixes because returning players have learned the interface.
- During a first attempt, watch quietly and record timestamps, mistaken clicks, long hesitations, missed cues, requests for help, and where the player looks. Allow a short task to fail long enough to reveal the cause, then help if needed and mark that outcome as assisted rather than successful. Do not leave someone stuck for the entire session.
- Ask afterward: "What did you think you could do?", "What changed after your action?", "What were you trying to achieve?", and "What do you remember most?" Ask whether they want another round, and observe voluntary continuation when feasible. Do not replace this with "Did you like it?" or expect stated replay interest to guarantee retention.
- Keep a small quality ledger with five separate columns: rules/state correctness; action and information clarity; input/camera responsiveness; emotional/visual/audio identity; and packaged stability/performance. Automated parity and gameplay checks cover important parts of the first and fifth columns; they do not establish the others.
- Suggested local acceptance gate, explicitly a project decision rather than a research standard: several consecutive fresh players complete the key first-turn and return-to-table tasks without intervention, no recurring severe blocker remains across the latest small cohort, the same signature moments are remembered for the intended reasons, and a full match survives save/resume and the relevant local/online paths. Retest the specific failures after a change; do not endlessly rerun everything without a reason.
- Treat full-match tests as a separate requirement from the short slice. First-turn clarity cannot establish late-game pacing, readability with many pieces, downtime, or social friction. Expand testing to those after the foundational slice works.

### Gaps
- There is no credible universal passing percentage, fun score, session count, or retention benchmark in these sources that would certify a small game as good. Proposed gates are operational starting points to be adjusted to observed failures.
- Human testing cannot be substituted by bot simulations, screenshots, developer familiarity, or a successful packaging run. Conversely, human enthusiasm does not replace deterministic rules and technical checks.

## How can a small original-art game gain personality without uncontrolled scope?

### Takeaway
Concentrate creative intent into a few repeatable, memorable experiences. A compact island with authored discoveries, a coherent visual language, and responsive actions can communicate more personality than an island full of partially integrated systems.

### Cited Findings
- Writing about A Short Hike himself, Adam Robinson-Yu identifies specific feelings he wanted to capture: reaching a summit, seeing a landscape anew, and peaceful exploration. His tiny open world rewards detours while preserving pacing. He also explains how one deliberate aesthetic decision, low-resolution readable 3D, shaped shading and outlines, and how writing like he texts friends helped him find the game's voice. This is evidence of one creator's coherent choices, not an instruction to imitate his art style. — [Crafting a tiny open world, PlayStation Blog, 5 August 2021](https://blog.playstation.com/2021/08/05/crafting-a-tiny-open-world-a-look-behind-the-scenes-at-the-creation-of-a-short-hike/)

### Inferences
- Proposed Catnight experience promise: a readable, tactile medieval strategy table whose settlements feel like places you can visit. Treat this as a hypothesis for the owner and testers to validate, not an already approved design direction.
- Choose three signature moments for the slice: a satisfying build at the table; the same settlement recognizable at human scale; and one small discovery or interaction that makes the place feel inhabited. Every art, sound, animation, and UI decision should strengthen these moments.
- Exploration needs a purpose and feedback while preserving authoritative base-game rules. Use non-economic discoveries and already intended interactions: a working door, spatial ambience, a distinctive view, or an inhabited-feeling room can be a coherent small experience. Do not introduce resource pickups or rules/economy changes as rewards. A list of possible combat, riding, customization, NPC, and interior systems is not yet an experience; defer additional systems until their contribution is observable.
- Preserve the original-assets-only constraint. Use native primitives for blockouts, the project's own procedural models and art for production, and a small shared family of proportions, palettes, materials, trim, and animation timing. Research references can guide analysis without importing their assets. Rami's article permits borrowed prototype assets; that suggestion does not apply to this project.
- Do not equate personality with more words or more props. Deliberately author a few details that express place and player ownership, then repeat the visual grammar consistently. Preserve plain action wording and readable rules information; put flavor where it enhances the player's understanding or memory.
- Before building every biome and interior, prove one representative asset family can support both the table camera and the exploration camera. That dual scale is a specific production risk in Catnight, and it should be tested in the quality slice rather than discovered after broad asset generation.

### Gaps
- These sources do not prove that any particular style, interaction, or exploration reward will resonate with Catnight's intended players. The owner must choose a concrete direction, and tests of the slice must check whether that direction is actually communicated.
- A brief research assignment cannot verify that all proposed interactions already exist natively. Select the slice against the current implementation inventory to avoid turning it into another large feature project.
