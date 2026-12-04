# Code quality and cleanup review (2026-12-04)

**Scope:** main at 2067e0b, plus the Unity worktree (`E:\Catan-unity`, branch claude/unity, dbcb33b).

**What was covered:**
- The TypeScript monorepo: engine, net, server, web, e2e and scripts.
- The three Unreal folders: `apps/unreal`, `apps/unreal 5.8` and `apps/catnight`.
- `native/`, the Unity project, docs, git state and disk usage.

**How:**
- An import-graph script (TypeScript AST, from every entry point) finds unreachable files and unused exports.
- Every candidate was then checked with `git grep` across the whole repository, including docs, scripts and the C++/Python trees.
- No database exists, so category 6 (redundant queries or API calls) is covered for the server and save path only.

Nothing has been changed yet. This is the review and a plan.

---

## Headline

The web game is in good shape: strict TypeScript and zero-warning lint keep local dead code out. The real weight is elsewhere:

1. **Two superseded Unreal projects.**
   - What: `apps/unreal` and its converted copy `apps/unreal 5.8`, plus their export scripts and tooling.
   - Size: about 125 MB in git and about 10.5 GB on disk.
   - Why superseded: DECISIONS #73 moved native work to Catnight, "rather than extending the browser or the old Unreal wrapper", and #81 moved delivery to Unity.
2. **About 18 GB of ignored build output** across the native projects.
3. **About 300 lines of dead CSS** from the pre-Hall & Chart UI.
4. **About 2,400 lines of hand-built procedural fallback models** for GLBs that always ship.
5. **One god-class:** `World` in `world.ts`, at 3,340 lines and 114 methods.
6. **A hidden dependency you must fix before retiring anything native.** The Unity build and `native/` both compile the C++ rules from *inside* the Unreal Catnight project (`apps/catnight/Plugins/CatnightRules`).

---

## 1. Dead code

### 1a. Unreachable file

| File | Lines | Why it is dead | Risk |
|---|---|---|---|
| `apps/web/src/components/fx/Embers.tsx` | 106 | Nothing imports it. The rising-ember canvas went with the Hall & Chart redesign. AGENTS.md §7 still says App.tsx has an "ember canvas"; it doesn't. | None. Delete it and fix the AGENTS.md line. |

`apps/web/e2e/perf/make-fixtures.ts` is also not imported, but it is a hand-run CLI tool (BROWSER_PERFORMANCE_REPORT.md documents it), so keep it. Option: add a `pnpm fixtures` script so it stops looking orphaned.

### 1b. Exported functions and components nobody uses

None of these is referenced anywhere outside its own definition.

| Symbol | File | Approx. lines |
|---|---|---|
| `ProbabilityPanel`, `PieceSupply`, `useDisplaySeat` | `components/hud/Hud.tsx:300-352` | 55 |
| `BonusPanel` | `components/panels/LeftRail.tsx:250` | ~20 |
| `ProgressRing` | `components/ui/primitives.tsx:219` | ~30 |
| `needsDiscard` | `components/modals/GameModals.tsx:422` | 3 |
| `NAME_COLOR` | `components/panels/LogLineView.tsx:48` | ~5 |
| `hexVerticesOf`, `vertexHexesOf` | `components/board/geometry.ts:104-110` | ~8 |
| `makeRoad` | `components/world/models.ts:1533` (roads are bridges now) | ~30 |
| `makeCloud` | `components/world/models.ts:1863` (shader sky replaced it) | ~130 |
| `makeSunSprite` | `components/world/models.ts:2177` | ~25 |
| `describeStress` | `components/world/stress.ts:44` | ~10 |
| `GAME_NAME` | `lexicon.ts:15` | 1 |
| `openVertices`, `affordable` | `packages/engine/src/ai/evaluate.ts:77, 226` | ~15 |
| `isBotSeat`, `supplyFor` | `packages/engine/src/state/selectors.ts:199, 208` | ~15 |
| `TOTAL_RESOURCES` | `packages/engine/src/lexicon-keys.ts:63` | 1 |
| `GameEventType` | `packages/engine/src/state/types.ts:316` | 1 |
| `vertexOf` | `packages/engine/src/__tests__/helpers.ts:121` | ~5 |

- **Impact:** about 350 lines gone, and less surface to read in the largest files.
- **Risk:**
  - Very low; `pnpm verify` proves it.
  - Keep `isLegal`: AGENTS.md documents it as public engine API.
  - Check the engine names against the C++ port (`CatnightRules`) before removing. The port is a line-by-line mirror, so leave its twin alone or drop both together.

About 60 more exports are used only inside their own file (types, constants, `cloneState`, `serverUrl` and so on). Removing the `export` keyword is optional tidying with no runtime effect.

### 1c. Unused dependencies

| Package | Why it is unused | Plan |
|---|---|---|
| `@fontsource/cinzel-decorative` (web) | Only reachable through the Tailwind `font-logo` family, which no component uses. | Remove the dependency, the import in `styles/fonts.ts` and `fontFamily.logo`. This also shrinks the font payload. |
| `howler`, `@types/howler` (web) | `audio/manifest.json` maps all 18 sounds to `null`, `public/audio/` doesn't exist, and project policy is "no audio files" (AGENTS §1). The Howler path in `audio/engine.ts` can never run. | Delete the Howler branch, the manifest and both packages. Synth stays the only path. |
| `esbuild` (server devDependency) | Used only by `apps/unreal/stage-web-game.mjs`, the legacy Unreal wrapper. | Remove it together with that wrapper (§5). |

---

## 2. Duplicate logic

| What | Where | Plan |
|---|---|---|
| **Byte-identical C++ source and plugin** | `apps/unreal/Source` and `Plugins` versus `apps/unreal 5.8/Source` and `Plugins` | Goes away when the legacy Unreal projects are retired (§5). Until then, `apps/unreal 5.8` is the one the scripts use. |
| **Diverged copies of the Unreal Python tools** | `apps/unreal/Content/Python` versus `apps/unreal 5.8/Content/Python`. The `build_animation_preview` and `validate_animation_preview` copies differ; two scripts exist in only one copy. | Same as above. If you keep them, keep one copy. |
| **Local hash and RNG helpers** | `world.ts:293 hashString` (FNV-1a) and `Minimap.tsx:35 seeded` (an LCG), next to the engine's `hashSeed` and `Rng`, which the board already uses. | Use the engine's `hashSeed`/`Rng`. The risk is a visual one: scatter positions change once, so check with `LOOK=1 pnpm e2e look3d`. |
| **Inline clamps** | 23 copies of `Math.max(a, Math.min(b, x))` in 16 files; 12 places already use `THREE.MathUtils.clamp` | Cosmetic. Do it only while touching those files. |
| **Rules in TypeScript and C++** | `packages/engine` and `CatnightRules` | **Intentional.** Golden tests prove they match, and Unity consumes the C++ build. Keep both. |

---

## 3. Unused UI components and styles

### Web: `apps/web/src/styles/index.css`, about 300 dead lines

These classes are used by no `.ts` or `.tsx` file:
- **Component classes:** `.panel`, `.panel-raised`, `.panel-title`, `.btn`, `.btn-primary`, `.btn-danger`, `.btn-ghost`, `.chip`, `.tile`, `.tile-interactive`, `.tile-selected`, `.meter`, `.vignette`, `.cream-fill`, `.divider-ornament`, `.scroll-thin`.
- **Animation classes:** `.anim-board-in`, `.anim-drift`, `.anim-flicker`, `.anim-rim`, `.anim-torchlight`, plus their `@keyframes` and `.fx-lite` overrides.
- **Variables and helpers:** `--noise`, `.num`.

AGENTS.md §7 and §8 say the 3D HUD still uses `.panel`, `.btn`, `.chip` and `.tile`. It doesn't; it uses `worldHUD.css` and `weaponHUD.css`.

- **Keep:**
  - `.kbd` (4 uses).
  - `.anim-firefly-0`, `-1` and `-2`, which are built dynamically in `Scenery.tsx:615`.
  - The keyframes those use.
- **Also dead:**
  - `hall.css`: `hc-focus`, `hc-sc`, `hc-sr`.
  - `weaponHUD.css`: `world-loadout__rounds`, the revolver's ammo counter.
- **Impact:** smaller CSS, and no wrong guidance for the next agent.
- **Risk:** low. Run `node design/hall-chart/capture.cjs` and `LOOK=1 pnpm e2e look3d` before and after, and compare.

### Web: swap-in hooks nobody uses

`art/manifest.ts` (`ART_MANIFEST`, every entry `null`) and the raster branch in `TerrainArt.tsx:630` exist to replace the painted terrain with images. AGENTS §8 now says never to swap the board art. Remove them, or keep them as a deliberate extension point. This is the owner's call, and the cost of either is small.

### Unity: template leftovers in `apps/unity/Project/Assets`

| Item | Status |
|---|---|
| `TutorialInfo/` (Readme, ReadmeEditor), `Readme.asset` | Unity's URP template welcome panel. Unused. |
| `Scenes/SampleScene.unity`, `Settings/SampleSceneProfile.asset` | Not in Build Settings; only `Catnight/Table.unity` is. Confirm the URP asset doesn't reference the profile before deleting it. |
| `ScriptTemplates/Editor/MoveToAssetsFolder.cs` | Template helper. Unused. |
| `Editor/ProjectBootstrap/PackageInstaller.cs` | A one-shot glTFast installer. Its job is done, and the package is in `manifest.json`. |
| `InputSystem_Actions.inputactions` | Registered as project-wide actions, but `CoastWalker` reads `Keyboard.current` and `Mouse.current` directly. Either delete it, or (better) move input onto it so rebinding and gamepad support become possible. |
| `Assets/Mirror` (ignored, 15 MB) and `Tools/filter_mirror_package.py` | Mirror is installed, but no game code uses it yet. Keep it if online play in Unity is planned soon. |

---

## 4. Overly complex implementations

| Hotspot | Size | Why it is a problem | Plan |
|---|---|---|---|
| `World` class, `apps/web/src/components/world/world.ts:310-3648` | 3,340 lines, 114 methods | Terrain, planting, buildings, animals, collision, harbours and updates are all in one class. It is the highest-conflict file for parallel sessions. | Split along its existing seams into `world/planting.ts`, `world/settlements.ts`, `world/harbours.ts` and `world/animals.ts`, each given the scene, the collider grid and the asset cache. `ColliderGrid` and `Instancer` move to their own files first, which is zero risk. Guard every step with `pnpm e2e world3d buildings movement` and `LOOK=1 pnpm e2e look3d`. |
| **Procedural fallbacks for every GLB**: `models.ts` (2,201 lines) and `wheat.ts` (216) | About 2,400 lines | The GLBs always ship in `public/models`, and no test exercises the fallbacks. But `preloadWorldAssets` draws a fallback for any slot still loading at its timeout, so they *can* show up on a slow connection, as a different-looking model. | Replace the hand-built models with one neutral placeholder per footprint (a box or cylinder, already sized from `footprint`). Or wait for the load to finish behind the existing loading screen. Keep the small helpers that are actually used (`Kit`, `bake`, `addSway`, `makeBridge`, `makeTokenSign`, `woodMats`). This is a medium change: decide first whether a slow-network fallback still matters. |
| `STableHud.cpp` (1,047 lines) and `STable.cpp` (925) in Catnight | | These are big Slate files, but Catnight is itself headed for retirement (§5). | Don't invest here. |
| `CoastScenery.cs` (828 lines) in Unity | | Growing fast. | Split by area (`Harbour`, `HallRuin`, `Bridges`, `Masonry`) before it doubles. |

---

## 5. Legacy code no longer needed

### 5a. The browser-in-Unreal wrapper and the first island prototype (retire)

This cluster is all legacy:
- `apps/unreal/`: 68 files. These are the CEF host `CatanTable`, the `CatanAnimation` plugin, Python tools and scripts.
- `apps/unreal 5.8/`: 462 files and about 121 MB in git. This is the editor-converted copy with two imported island maps.
- `apps/web/scripts/unreal/`: `export-world.ts`, `export-island.ts`, `glb.ts` and `glb.test.ts` (about 800 lines), plus `apps/web/tsconfig.tools.json`.
- The root scripts `unreal:export`, `unreal:web`, `unreal:open` and `unreal:test`.
- The server's `esbuild` devDependency.
- `docs/UNREAL_ANIMATION.md`, the `apps/unreal` rows in AGENTS.md §12, and README lines 83+.

**Why it is legacy:**
- DECISIONS #73 builds phase 4 "in Catnight rather than extending the browser or the old Unreal wrapper".
- #81 makes Unity the delivery engine.
- Nothing in Catnight or Unity references this cluster.

**Impact:**
- About 125 MB and about 530 files out of the working tree.
- About 10.5 GB of ignored output freed (Intermediate 6.3 GB, Saved 1.6 GB, Binaries 1.2 GB, WebGame 114 MB and `apps/unreal/Packaged` 1.1 GB).
- AGENTS and README become shorter and true.

**Risks:**
- #81 says to "preserve existing Unreal/browser work". So this is the owner's decision. Everything stays in git history; tag it first (`git tag archive/unreal-wrapper`).
- `apps/unreal 5.8/Saved` may hold editor autosaves of hand edits to the island maps. Look before deleting.
- The `.uasset` maps are the only copy of any hand edits made in the editor.

### 5b. Catnight on Unreal (`apps/catnight`): don't delete yet

Unity is replacing it, but Unity is not at parity yet. One structural fix belongs now: **move `apps/catnight/Plugins/CatnightRules/Source/CatnightRules` to a neutral home** such as `native/rules/`.
- Who depends on it: `native/build.ps1` (golden tests), `apps/unity/stage-rules.ps1` (Unity's DLL) and Catnight itself.
- How to fix: Catnight's `.uplugin` can point at it through a small Build.cs path change, or a junction.
- Why it matters: until it moves, retiring Catnight would break both the Unity build and the golden tests.
- Coordinate with Codex: its worktree, `codex/native-table-feedback`, is on Catnight.

### 5c. The revolver: keep

`Fire`, `bullets`, `ShotFired` and the `revolver` weapon key look dead after DECISIONS #70, but `rules/arms.ts:53` (`legacyReplay`) and `retired-weapon-replay.test.ts` keep old saves and records replaying. The save format is a hard constraint (AGENTS §9).

The only true leftovers are client-side cosmetics: `ATTACK_TIME.revolver`, `DAMAGE_PRACTICE.revolver`, `REACH.revolver` and the `world-loadout__rounds` CSS. They are harmless while `Weapon` includes `'revolver'`.

---

## 6. Redundant queries and API calls

- **No database exists.**
- **Server (`hub.ts`).** `broadcastGame` redacts the state once per connected client. That is required, because each seat sees a different hand. Clients are few (≤ 4 seats plus spectators), so caching by seat set isn't worth it.
- **Poses.** They are relayed at 10 Hz, which is already throttled.
- **Saves.** Autosave is coalesced (at most one write per 400 ms) and flushed on hide.
- **Engine.** It deep-clones once per action (`reducer.ts:156`), which is the documented purity contract.

Nothing to remove here.

---

## 7. Abandoned or disconnected files

| Item | Size | Status | Plan |
|---|---|---|---|
| `design/hall-chart/before/` and `after/` | 222 screenshots, 18 MB, tracked | Evidence from the finished Hall & Chart migration. AGENTS says `design/` is untracked, but this folder is tracked. | Untrack the screenshots and keep `capture.cjs`, the kit assets and `MIGRATION_CHECKLIST.md`. Or keep them all, if they serve as a visual baseline. |
| `apps/catnight/validation/` | 64 files, 55 MB of PNG and JSON, tracked | Validation screenshots, regenerated by the test scripts. | Untrack them and add them to `.gitignore`. If they are reference images, use Git LFS. |
| `assets/concepts/references/` | 24 images, 44 MB | The owner's art pack, mapped by `CONCEPT_ART_MAPPING.md`. | **Keep.** It is the source material. |
| `docs/PLAN.md` (M0–M9) and `docs/GAME_REPORT.md` | | Historical. | Mark them as historical at the top, or fold them into DECISIONS. |
| `docs/UNREAL_NATIVE_PLAN.md`, `CATNIGHT_*.md` (5 files, about 1,800 lines) | | Unreal-era plans that #81 supersedes. | Once Unity is at parity, move them to `docs/archive/`. Keep `CATNIGHT_PARITY.md` and retarget it to Unity, since it is the feature checklist. |

**Git housekeeping (safe):**
- Local branches `blender-visual-upgrade` and `hall-chart-ui` are fully merged into main.
- The worktree `D:/Catan-bench-base` is marked prunable, because its folder is gone. `git worktree prune` removes the entry.
- 710 MB of loose objects: `git gc` packs them, which shrinks `.git` and speeds up git.
- Keep the 3 stashes, as asked earlier.

---

## 8. Technical debt opportunities

1. **Make AGENTS.md true again.** It describes an ember canvas, HUD classes the HUD doesn't use, and Howler. Stale orientation docs cost every agent session time.
2. **Run a dead-code check in CI.** Add [knip](https://knip.dev) (or keep the import-graph script) to `pnpm verify`, so new unused exports, files and dependencies fail the build.
3. **Pin the 3D walk's look with screenshots** (`look3d`) before the `world.ts` split and the fallback removal. The split is only safe with that guard.
4. **Unity input** should move to the Input System actions asset now, while there are only two controllers (`CoastWalker`, `TableView`), rather than after gamepad support is wanted.
5. **Disk:** about 18 GB of ignored output across the native projects. The Intermediate folders are always rebuildable:

| Folder | Size |
|---|---|
| `apps/unreal 5.8` Intermediate, Saved, Binaries, WebGame | 9.2 GB |
| `apps/unreal/Packaged` | 1.1 GB |
| `apps/catnight` Intermediate, Saved, Binaries, Packaged | 9.0 GB |
| `apps/web/perf-results`, `dist-perf` | 157 MB |

---

## Recommended cleanup plan

**Phase 0: zero risk, one commit**
- Delete `Embers.tsx` and the unused exports in §1b.
- Delete the dead CSS in §3.
- Remove `@fontsource/cinzel-decorative`.
- Fix AGENTS.md (§7, §8, the ember line).
- Verify with `pnpm verify`, `node design/hall-chart/capture.cjs` and `LOOK=1 pnpm e2e look3d`.

**Phase 1: low risk**
- Remove Howler and the audio manifest.
- Remove the Unity template leftovers and `PackageInstaller.cs`.
- Delete the merged local branches, run `git worktree prune` and `git gc`.
- Untrack the regenerated validation screenshots.

**Phase 2: structural, needs coordination with Codex**
- Move `CatnightRules` to `native/rules/`, and point Catnight, `native/build.ps1` and `apps/unity/stage-rules.ps1` at it.
- Check with `pnpm golden`, `pnpm native:test`, a Catnight build and a Unity build.

**Phase 3: owner decision**
- Tag the repo with `archive/unreal-wrapper`.
- Remove `apps/unreal`, `apps/unreal 5.8`, `apps/web/scripts/unreal`, the `unreal:*` scripts and `esbuild`.
- Free about 10.5 GB of ignored output.

**Phase 4: refactor with screenshot guards**
- Split `World`.
- Replace the procedural fallbacks.
- Use the engine RNG and hash in the 3D walk and the minimap.

**Phase 5: when Unity reaches parity**
- Archive `apps/catnight` and the Unreal-era docs the same way as Phase 3.
