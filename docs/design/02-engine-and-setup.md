# Engine and technical approach

**Decision (29 Dec 2026): Godot 4.8 .NET for presentation, a separate engine-free C# library for the whole game simulation.**

## Tried here, on Linux without a GPU

| Check | Result |
|---|---|
| Install Godot 4.8-stable .NET and .NET SDK 10.0.116 | Works; Godot checksums verified |
| Terrain test world: 14 x 16 chunks, 3 high (224 x 256 m) | Rendered at 1600x900 on a software renderer, see `spike/first-frame.png`; 352 draws, 185k triangles |
| Fill one 32-cube chunk / mesh it (Release build) | 0.16 ms / 0.34 ms average, 0.69 ms worst, about 95 quads, no garbage per chunk |
| Windows x64 export from Linux | Produces exe, pck and .NET folder, 183 MB. Every pull request starts it on Windows without graphics |
| Contract library and 12 tests | Pass |

**Not measured:** frame rate on a real graphics card. The 60 fps at 1080p target must be proven on real hardware in M1. The meshing numbers are from simple rolling terrain, without trees or buildings.

## Why
- **Godot 4.8**: MIT licence, no fees, exports Windows from Linux CI, has UI, animation, audio, gamepad and remapping. Bevy or a custom engine would mean building UI and tools first. Unity and Unreal bring licence terms and heavy CI.
- **C# over GDScript**: chunk meshing and simulation need the speed, and one language covers client, server, tests and tools. Risk: garbage-collector hitches while riding. Rule: no per-tick or per-chunk allocation in hot paths, pooled buffers, and a hitch test in M1. If C# still hitches, move only the mesher to a native extension.
- **Engine-free simulation**: rules, balance runs, 1,000-seed checks and network tests run in seconds without Godot, and the self-hosted server is a small console program.

## Shape
```
src/Saddlewild.Sim      rules, world generation, AI, quests, saves. No Godot reference, ever.
src/Saddlewild.Net      LiteNetLib transport (MIT, 2.1.6) and message encoding
src/Saddlewild.Server   console host
game/                   Godot project: rendering, UI, audio, input
data/                   JSON content and balance
tests/  tools/          unit, seed, balance and network tests; simulators
```
- **Solo is a co-op host with one player**, in-process. No separate offline path.
- **60 Hz fixed tick**, 20 snapshots a second. Client predicts its own movement; host decides hits, loot, quests. Hits rewind up to 200 ms.
- **Terrain is never edited in play**, so each machine generates it from the seed. Only + - * / and integer hashing in generation, checked by a terrain hash on join.
- **Movement and hit tests are our own box-versus-cube code**, not Godot physics: exact, testable, same on the server.
- **Terrain look**: greedy-merged faces, with per-cube colour variation computed in the shader from integer cube position, so merging still works. The spike uses a float hash, which shows a visible seam at x = 0; replace it.
- **Distance**: full cubes near the player, then rings of 1, 2 and 4 m cubes to the horizon. The keep must be visible from Marrow Ford.
- **Characters**: rigid box parts animated in code with keyed poses, so any hero fits any mount. Models are data files made by our own scripts; no outside art.
- **Font**: Fredoka (SIL OFL) is the closest match to the concept lettering. Confirm its licence file when adding it.
- **Audio**: synthesised by our own scripts and rendered to OGG.

## Setup that works on Ubuntu 24.04
```
apt-get update && apt-get install -y dotnet-sdk-10.0 mesa-vulkan-drivers xvfb libvulkan1 libxcursor1 libxinerama1 libxrandr2 libxi6
# from github.com/godotengine/godot-builds, release 4.8-stable:
#   Godot_v4.8-stable_mono_linux_x86_64.zip
#   Godot_v4.8-stable_mono_export_templates.tpz -> ~/.local/share/godot/export_templates/4.8.stable.mono/
godot --headless --path game --import
xvfb-run -a -s "-screen 0 1600x900x24" godot --path game        # software rendering, for screenshots
godot --headless --path game --export-release win
```
**Traps found**
1. Without a `.sln` beside `project.godot`, export "succeeds" but leaves out all C# code. CI must check that `data_*_windows_x86_64/` exists, and launch the exe on a Windows runner.
2. Godot 4.8 needs .NET 10.
3. Godot's front faces wind clockwise; the spike's mesher already does this.

## Online play without spending money
There is no free always-on relay we control, so an invite code cannot be guaranteed through every router. Plan: the code packs the host's address, port and a join key; the game tries automatic port opening; otherwise the player uses direct address or a self-hosted server. Hosting a small relay would fix the rest but costs money, so it is the owner's choice, later.
