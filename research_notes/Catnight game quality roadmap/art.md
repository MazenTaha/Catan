# Coherent stylized art direction for Catnight

## Why do more assets and a better engine still fail to give the game a personality?

### Takeaway

The likely gap is a shared visual target and repeated artistic selection, rather than another rendering feature. Treat the user's early-Fortnite preference as a request for approachable shapes, readable staging and expressive characters; create Catnight's own medieval interpretation before expanding the island.

### Cited Findings

- Epic's 2024 art-production AMA directs artists seeking the Fortnite look to Peter Ellis's original art-direction talk and official artists' prop work; it says there were no public Fortnite style templates or workflow guides at that time. Epic's practical workflow is graybox and initial lighting, reusable modules, then bespoke elements that break repetition. These are artistic decisions throughout production, rather than a final preset. — [Ask Epic: Art Production, posts 32 and 37](https://forums.unrealengine.com/t/ask-epic-art-production-january-25-2024-10-am-et/1626687/32)
- Peter Ellis's 2018 GDC session is explicitly about the evolution of Fortnite's art style and production practices for its small art team. The page establishes the subject and presenter; it does not expose a transcript sufficient to verify particular silhouette or proportion formulas. — [Developing the Art of Fortnite, official GDC recording](https://www.youtube.com/watch?v=498KToofNf8)
- Riot explains that distant character detail breaks down, so VALORANT deliberately adjusts character visibility with distance and bounds light/dark response. It also scales environment features more aggressively than gameplay-critical character features. This demonstrates that readability is an authored rendering objective, not an automatic consequence of realism. — [VALORANT Shaders and Gameplay Clarity](https://www.riotgames.com/en/news/valorant-shaders-and-gameplay-clarity)

### Inferences

- **Diagnosis hypothesis, not a screenshot finding:** hundreds of independently plausible parametric props can still disagree about proportions, edge softness, material response and detail density. Generating more variations scales those disagreements unless someone selects a consistent family. A script is a production method; its output still needs visual review.
- **Optional identity for owner review:** a living medieval island whose settlements grow from your decisions at a candlelit war table. Use sturdy, slightly exaggerated silhouettes, warm hearths, cool coast/sky and restrained surface noise. Borrow the appeal of early Fortnite, not its models, palette or exact proportions. Keep Catnight's hall, heraldry, knight, horse and miniature island as its own identity. This is a concrete proposal, not an approved redesign.
- **Make a compact art bible, approximately 6–8 pages, before another full-map art pass.** This is an original proposal, not an Epic specification. Include:

  | Page | Concrete decision to record |
  | --- | --- |
  | Experience and references | Three adjectives; one sentence about the inhabitants; a small annotated reference board showing what quality is being studied. Use references only, with no downloaded game assets. |
  | Shape language | Knight, horse, tree, cottage and mountain in black silhouette; common chunky-to-slender balance; asymmetry rules; edge treatment; examples rejected for looking toy-like, generic or too realistic. |
  | Color and value | A limited original palette: sunlit cream, ochre/terracotta, slate, woodland green, blue-green sea; shared warm key/cool shade relationship; player colors reserved for heraldry and recognition. Specify local value relationships, not just hexadecimal swatches. |
  | Material response | The same neutral-light swatch scene for plaster, timber, stone, cloth, metal, leaves and water. Establish which surfaces are matte, rough or reflective, and the allowed amount of small detail. Avoid giving every surface the same plastic highlight. |
  | Character personality | Knight and horse turnarounds, three strong expressive poses, stance, gaze and recognizable personal details. Show both at actual gameplay size. Appearance and motion need the same personality target. |
  | Environment grammar | One composed village-to-coast scene; path widths and clearings; vegetation groups; terrain transitions; landmark silhouettes; what must remain quiet for play. |
  | Two viewing scales | The full table view and a human-height exploration view of the same location, with different detail/readability priorities but the same materials, light and world identity. |
  | Approval examples | A finished hero prop, finished tree/rock, and a small list of visual pass/fail captures. |

- **Hero asset first:** polish one cottage-and-signpost grouping, plus the knight and horse, to the chosen standard. Improve primary silhouette, proportion, bevels, normals, color grouping, material separation and one meaningful story detail before adding scratches or more accessories. Review them inside the intended scene, not only in a Blender beauty render.
- **Readability transfer, not shooter shader copying:** reserve stronger local contrast, color accents and silhouette separation for the knight, interactable door, route destination and board pieces. Do not automatically port VALORANT's enemy outlines or lighting implementation to a social medieval game.
- **Existing presentation constraints from the assignment:** retain Hall & Chart for the medieval UI. Prefer static crests and player cards for gameplay identity; decorative motion should not reintroduce the disliked moving gameplay flags.

### Gaps

- I did not inspect the current native game's screenshots or run its packaged build. The present appearance and the reported stiffness, repetition and smooth mountains come from the assigned context. This research cannot certify which individual mesh, animation or shader is currently responsible.
- Neither cited Fortnite page provides a numerical recipe that guarantees Fortnite-quality art. A small-team talk is evidence of a process, not evidence that automated generation can reproduce the result at comparable quality or cost.

## How should terrain, foliage and landmarks become a composed place instead of a scatter field?

### Takeaway

Build an intentional route with a memorable destination, open space and evidence of inhabitants. Use procedural placement to fill an approved composition; do not let density or random variation decide the composition.

### Cited Findings

- Epic's AMA says that a lived-in space starts with decisions about its purpose and occupants. It calls set dressing a form of storytelling, and recommends arranging large shapes before small clutter. It also recommends layered vistas, with complexity assigned according to distance. — [Ask Epic: Art Production, posts 35–38](https://forums.unrealengine.com/t/ask-epic-art-production-january-25-2024-10-am-et/1626687/35)
- In her first-person stylized-shrine breakdown, Jenny Chou describes abandoning an overambitious direct-to-3D attempt, returning to concept art, and then blocking the scene. She identifies clearer shapes and simplification as improvements she would make. Her landscape/grass material shares ground color through RVT; foliage uses controlled normals and wind, and rocks are sculpted with flattened faces. This is one artist's example, not a universal tool prescription. — [Jenny Chou: Stylized Environment Shrine](https://jennychouart.artstation.com/blog/XKzy/process-breakdown-of-the-3d-stylized-environment-shrine-from-concept-to-final-render)

### Inferences

- **Recommended reference scene:** one original settlement beside a bent oak, a small wheat field and windmill, a readable fork in a dirt path, a short mountain path with a visible destination, and a short coast ending at a timber landing. This combines the knight/horse, building, foliage, terrain, water and a board-game connection in a manageable location. Keep the art test small enough to revise together. Preserve the full 19-hex strategy board and its rules; the slice is a visual-development focus, with no new rule rewards for exploration.
- Hand-compose the walking and riding route, foreground frame, middle-distance destination and background landmark first. Preserve deliberate empty spaces and open sightlines. Add a few story clues tied to use—wood stacked beside a working door, cart tracks toward a field, a repaired fence near a gate—rather than distributing unrelated props at equal intervals.
- Vegetation needs group design: a few canopy silhouettes, uneven grove edges, clusters around rocks or fences, short growth near paths and taller growth farther away. Ground tint, roots, leaf litter and restrained contact transitions should connect foliage to soil. Avoid a uniform carpet in which every species is equally frequent and equally saturated.
- **For the reported mound-like mountains:** author a hierarchy of ridgeline, major planes, broken ledges and small rock details. Vary summit silhouette and make the slope explain the route. Repeating the same smooth primitive at different sizes is unlikely to supply the desired geological character; adding small rubble alone will not change the dominant silhouette. Collision, rideability and terrain contact still need separate validation.
- Ground-to-object and shore transitions deserve explicit work: worn soil near a door, grass fading into a path, stone embedded at its base, wet/dry sand bands and a designed water edge. Color continuity may be implemented through vertex colors, generated masks or an RVT-like approach, but choose according to the existing native pipeline; the artistic result matters more than adopting a specific technique.
- The table and the explorable island should share recognizable landmarks. The overview needs clear terrain identities, number tokens, ownership and roads, while the walk can reveal smaller stories. A lush exploration scene that obscures the board at table distance fails one of the game's two principal views.

### Gaps

- No source determines the right island size, tree count or meters of path for Catnight. These should follow its camera, travel feel and playtest results. More acreage is not an evidence-based remedy for a scene that already feels empty or repetitive.
- The shrine example includes some bought content. Its process is a reference only; Catnight should retain original models, textures, animation and generated art under the project's no-downloaded-assets constraint.

## What should happen with lighting and water, and how should the visual target be accepted?

### Takeaway

Lighting and water should be judged with the actual character, terrain and camera angles. Finish one playable visual slice and a small repeatable capture set before propagating assets and settings to the full 19-tile island.

### Cited Findings

- Epic's official Fortnite lighting session describes world lighting, biome-specific adjustments and scaling across platforms as related parts of the work. Its abstract supports that scope; it does not establish one universally correct lighting preset. — [The Artistic and Technical Approach to Lighting in Fortnite: Battle Royale](https://dev.epicgames.com/community/learning/talks-and-demos/L026/unreal-engine-the-artistic-and-technical-approach-to-lighting-in-fortnite-battle-royale)
- Unreal's Single Layer Water documentation treats water as interacting surface and volume responses, with scattering, absorption, reflections, refraction and opacity. Its pipeline combines screen-space reflections, reflection captures and sky; PhaseG can change brightness with viewing/sun direction. It also documents a darker appearance at fully opaque settings. These are possible diagnostic variables, not proof of Catnight's particular cause. — [Single Layer Water Shading Model](https://dev.epicgames.com/documentation/en-us/unreal-engine/single-layer-water-shading-model-in-unreal-engine)
- Epic's AMA recommends controlling exposure, starting with few lights and building key/fill control gradually. — [Ask Epic: Art Production, post 41](https://forums.unrealengine.com/t/ask-epic-art-production-january-25-2024-10-am-et/1626687/41)

### Inferences

- **Do not treat the dark grazing-angle ocean as a palette problem alone.** Capture the symptom and identify the actual water material and renderer path first. Compare overhead, shore-level and grazing views toward and away from the sun; inspect sky/reflection contribution, normal strength, roughness, depth/absorption and exposure. Only test Single Layer Water-specific parameters if that is the material in use. A global brightness/emissive increase might improve one screenshot while flattening all others.
- Define the intended sea in the art bible: readable blue-green body, restrained highlights, clear shallows, quieter open water, controlled horizon and selective shoreline foam. Make the coast part of the terrain composition. Avoid evaluating the ocean as a detached plane surrounded by no reference objects.
- Establish one neutral authoring light rig and one appealing gameplay lighting condition. Check that shared materials survive both. Then validate any required day/night changes and gameplay visibility; one flattering sunset does not demonstrate a robust world.
- **Vertical-slice sequence:** approve concept/paintover; graybox route and landmark; polish the small hero asset family; integrate ground/foliage/shore; tune lighting and material response together; add restrained wind and inhabited motion; review the playable route and table view. Only then propagate approved families and placement rules across biomes.
- **Life without music:** the established exploration constraint is no music in 3D. The slice can use original synthesized/procedural footsteps, hooves, water, wind and occasional birds alongside purposeful visual motion. These are proposed ambience layers, not a claim that they compensate for weak staging or character performance.
- **Acceptance captures:** fixed table overview; human-height village entrance; knight and horse against foliage and stone; path fork with visible destination; near/far mountain silhouette; shore toward/away from sun; a short walking/riding video. Add grayscale/thumbnail checks for hierarchy and low/high rendering settings for readability. Keep before/after cameras and exposure fixed when comparing a specific change.
- Accept this slice when the owner recognizes a clear style and personality, the route/destination/interactables remain easy to read, the character belongs in the environment, transitions feel grounded and the scene performs within the separately agreed budget. These are proposed review criteria, not a claim that taste has an objective automated score.
- Unreal, Blender, procedural scripts and editor automation can support faster rebuilding and comparison. They cannot choose the most charming proportion, meaningful landmark or balanced composition without a concrete target and review. Treat outside samples as references only and preserve the original-art policy.

### Gaps

- The current engine version, material path and GPU captures were not investigated here. Check project-version documentation before adopting a current Unreal technique; live Epic documentation may describe a newer engine version than Catnight uses.
- I read the Fortnite talk abstracts and inspected the associated official listings; I did not watch or transcribe their full videos. Specific undocumented talk claims, budget estimates, promises of AAA quality and guaranteed visual outcomes are intentionally excluded.
