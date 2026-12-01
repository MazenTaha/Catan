# Actual native coastal prototype

Build `20261129-113903-297c9c0-f8ecc924`, 2026-11-29. These are packaged game images, separate
from the approved target concept. The first coastal location is integrated and physically
tested; final art, normal-speed motion and hands-on comfort are still open.

![Actual native player view](player.png)

[Lookout](lookout.png) · [shore landing](shore.png) · [entered room](room.png) · [clearing](clearing.png)

[Preserved native victory screen](victory.png).

[Receipt and original asset provenance](report.json), [build identity](build.json),
[coastal checks](coast-checks.json), [cooked/gameplay audit](package-checks.json) and
[final Unreal MCP scene inspection](mcp-scene.json).

Seven native groups, 248 golden games, 133 web-reference unit tests, all five coastal movement
modes and 95 whole-island scenarios at each fixed 10/60/144 Hz passed. Three return cycles
preserved the match; all 230 generated assets cooked. The packaged victory screen was also
visually reviewed. Fixed simulation rates are not rendering FPS.

The explicit 100% resolution stationary 1080p sample averaged 86.5 FPS, frame p95 12.14 ms,
maximum 16.61 ms (RTX 4050 Laptop/i7-13650HX). It ran for 20 seconds after 20-second warmup,
uncapped and offscreen. Raw CSV/logs include the earlier automatic-resolution sample separately.
This does not establish full moving-route, first-load, monitor-present or input-latency performance.

Use the [coastal slice guide](../../../../docs/CATNIGHT_COASTAL_SLICE.md) to reproduce the original
Blender exports, imports and checks. Continue the hero and first-place quality gates before
repeating this kit across the island.
