# Status

Read this first when picking the work up. Keep it true: change it in the same pull request as the work.

**Milestone:** 0.1 First field. **Playable:** one meadow with the Warden, the Emberjack and six snapper packs.

## Works
- Rules (`src/Saddlewild.Sim`): terrain, collision, walking, riding, Charge, Leap Off, whistle, four Warden skills, three enemies, experience, defeat and rescue. `SimWorld.Step` is the loop; everything drives that one class.
- Network (`src/Saddlewild.Sim/Net`, `src/Saddlewild.Net`) and console server (`src/Saddlewild.Server`): scripted players share the field at 150 ms with jitter and loss. The game itself cannot join yet.
- Drawing (`game/`): `TerrainView` streams chunks from any `IWorldGenerator`; `FieldGame` steps the rules and turns events into sound, cubes and numbers.
- Saves (`src/Saddlewild.Sim/Save`): characters and worlds, with older copies and checks for damage. The game does not call them yet.
- Every pull request is tested, exported for Windows and started on a Windows machine without graphics.

## Where to join in
- **Terrain:** replace `FieldGenerator` behind `IWorldGenerator`. `FirstField` still needs a calm clearing at the origin.
- **Network:** draw from an `ISession` (`Sim/Net/Net.cs`). `NetHost` is solo and hosting, `NetClient` is a joined game; both expose a `SimWorld` to read from. Call the session's `Step`, and multiply delta by its `Rate`. See [docs/network.md](docs/network.md).
- A new field on `Hero`, `Mount` or `Actor` must be sent to its owner in `ActorCodec`. A test fails until it is.
- **Saving:** a new field on `Hero` must be carried by `HeroSave` or listed there as not needing it. Changing the shape of a save after a release needs a new version, a migration and a new example file in `tests/Saddlewild.Sim.Tests/saves`.

## Look at it without a screen
```
xvfb-run -a -s "-screen 0 1280x720x24" godot --path game --resolution 1280x720 -- --record /tmp/pictures 60 420 90
godot --headless --path game -- --bench
```
The first saves pictures of the scripted player from tick 60 to 420, every 90. The second times 20 seconds of play.

`dotnet run -c Release --project tools/Trials` measures handling, kill times and how scripted players fare against each pack.

A drawn recording can take a minute or two without a graphics card. Search its output for `SHADER ERROR`: a broken shader still draws, in grey.

## Making a release
Set `config/version` in `game/project.godot`, write `docs/releases/vX.Y.Z.md`, merge, then push the tag `vX.Y.Z`. The release workflow tests, exports, starts the game on Windows and publishes the download with checksums.

## Next
1. A person plays 0.1 on a real graphics card: feel, frame rate, loudness.
2. The rest of milestone 0.1 in [docs/design/04-milestones.md](docs/design/04-milestones.md): full terrain and the network base.
3. Known small faults are in the issues.

## Who owns what
| Folder | Thread |
|---|---|
| `tools/models`, `game/models` | Models and animations |
| `tools/audio`, `game/audio` | Music and sound |
| `src/Saddlewild.Sim/Net`, `src/Saddlewild.Net`, `src/Saddlewild.Server` | Online co-op |
| `src/Saddlewild.Sim/Quests`, `src/Saddlewild.Sim/Save`, `data/quests` | Quests and saves |
| Everything else | First playable field, until this table says otherwise |

## Not proven
- Online play between two houses. It has run between separate programs on one machine, over a relay that delays and drops messages.
- Frame rate on a real graphics card.
- Play on a real Windows desktop.
