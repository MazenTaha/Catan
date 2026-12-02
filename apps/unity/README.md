# Catnight in Unity

The owner selected Unity on 2026-12-01. This is a native desktop migration of the
same game, retaining the approved coastal-village direction and original Blender
art. The browser and Unreal versions remain recoverable references.

The Windows preview includes the local war table with bots, dice feedback, original
Blender miniatures and compatible match records, plus a coastal walking preview.
The full match island, riding, interface and online play are in
[the migration plan](../../docs/UNITY_MIGRATION.md).

The first native integration reuses the portable C++ rules through a small C ABI,
instead of writing a third rules engine. Build and check it from the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File native/build.ps1 -UnityPlugin
python native/unity/test_bridge.py
```

The DLL is generated into ignored `native/build/`. `Game/Runtime/RulesSession.cs`
is the managed adapter in the local `com.catnight.game` package. Stage the library
with `powershell -File apps/unity/stage-rules.ps1 -Build` before opening the project.
Its snapshots contain private hands: this API is for local matches, not a network
serialization protocol. A future multiplayer host must redact per viewer before sending.

The bridge preserves `hexfall-record` v1 saves and engine identifiers. Failed
actions do not change the match. Restoring a record validates its complete history
before creating a session. Dispose each managed session when its match closes.

## Windows preview

1. Stage the rules and original art from the repository root. Run
   `powershell -File apps/unity/stage-art.ps1 -Rebuild` for the table and coast and
   `powershell -File apps/unity/stage-heroes.ps1 -Rebuild` for the walk. Pass the local Blender
   executable with `-Blender` if needed.
2. Open `Project` in Unity 6.3.29f1, open `Assets/Catnight/Table.unity`, and press Play.
   Click marked points on the table to place settlements and roads. Use Space to roll
   or end a turn, right-drag to rotate and scroll to zoom.
   Harbor Ledger places standings above the board, your hand and awards below it,
   and turn controls and live bank stock on the right. **Bank** previews the exchange
   rate for each resource. **Player trade** handles offers and counteroffers.
   Choose **Explore the coast** during a match. Use WASD or arrows to walk, Shift to
   sprint, Ctrl or C to crouch, and the mouse to look. Press E beside either horse
   to mount. Hold Shift to gallop and slow down before dismounting with E.
   The trails connect the village, sheep pasture, woodland, ridge and pier.
   Escape returns to the same match.
3. Use **Catnight → Build Windows player** in the Editor, or close the Editor and run
   `apps/unity/Tools/build-windows.ps1` with the Unity CLI on PATH. The development
   build is written to `Builds/Windows/Catnight.exe`. The preview uses Vulkan.
4. Run `apps/unity/Tools/run-smoke.ps1 -Visible` to check a complete bot match,
   the bank at all three rates, a player trade and counteroffer, save recovery,
   and the coastal routes when the knight is staged. Use
   `-Width 1280 -Height 720` for a smaller window. Each run writes its own save,
   screenshots and report under `Saved/`.

Unity-MCP 10.3.0 and Yarn Spinner 3.3.2 are pinned in the Unity package manifest.
Mirror 96.11.6 is an optional local import of the verified official archive. Run
`Tools/filter_mirror_package.py` with the official `.unitypackage`, an output path
under `Saved/`, and `--project apps/unity/Project`. It installs the networking code
and omits sample games and their art. Downloaded tools and generated files are local.
