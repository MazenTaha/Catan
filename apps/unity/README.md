# Catnight in Unity

The owner selected Unity on 2026-12-01. This is a native desktop migration of the
same game, retaining the approved coastal-village direction and original Blender
art. The browser and Unreal versions remain recoverable references.

The first Windows milestone is the local war table with bots, dice feedback, original
coastal miniatures and compatible match records. The walkable island, riding, the
full match interface and online play are in [the migration plan](../../docs/UNITY_MIGRATION.md).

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

1. Stage the rules and original Blender scenery and UI art.
   `powershell -File apps/unity/stage-art.ps1 -Rebuild` generates missing FBX models.
2. Open `Project` in Unity 6.3.29f1, open `Assets/Catnight/Table.unity`, and press Play.
   Click marked points on the table to place settlements and roads. Use Space to roll
   or end a turn, right-drag to rotate and scroll to zoom.
3. Use **Catnight → Build Windows player** in the Editor, or close the Editor and run
   `apps/unity/Tools/build-windows.ps1` with the Unity CLI on PATH. The development
   build is written to `Builds/Windows/Catnight.exe`. The preview uses Vulkan.
4. Run `apps/unity/Tools/run-smoke.ps1 -Visible` to check a complete bot match and
   save recovery. It writes its own save, screenshots and report under `Saved/`.

Unity-MCP 10.3.0 and Yarn Spinner 3.3.2 are pinned in the Unity package manifest.
Mirror 96.11.6 is an optional local import of the verified official archive. Run
`Tools/filter_mirror_package.py` with the official `.unitypackage`, an output path
under `Saved/`, and `--project apps/unity/Project`. It installs the networking code
and omits sample games and their art. Downloaded tools and generated files are local.
