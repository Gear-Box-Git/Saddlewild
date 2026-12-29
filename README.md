# Saddlewild

An original voxel action RPG about exploring, fighting, growing stronger and riding the animals you befriend.

The whole story can be played, alone or with up to three friends: six regions, eight dungeons, seven bosses and four kinds of mount to tame. It is not yet released as 1.0. [STATUS.md](STATUS.md) says what works and what is still to be proven, and [docs/design](docs/design) holds the feature list, world sheet and milestones.

## Play

Builds are on the [releases page](https://github.com/Gear-Box-Git/Saddlewild/releases) once a version is tagged. To run from source, see below.

## Build from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Godot 4.8 (.NET edition)](https://godotengine.org/download).

```
dotnet test                        # game rules, no Godot needed
dotnet build game/Saddlewild.Game.sln
godot --headless --path game --import
godot --path game
```

`tools/setup-linux.sh` installs both on Ubuntu 24.04.

## Layout

| Folder | What it holds |
|---|---|
| `src/Saddlewild.Sim` | All game rules, with no Godot reference |
| `game/` | The Godot project: drawing, interface, sound, input |
| `tests/` | Tests of the rules |
| `docs/` | Design, engine notes, decision log |

## Licence

The source is public to read. No open licence has been chosen yet, so all rights are reserved. Third-party parts and their licences are listed in [docs/third-party.md](docs/third-party.md).
