# Status

Read this first when picking the work up. Keep it true: change it in the same pull request as the work.

**Milestone:** 0.1 First field. **Playable:** not yet; the game opens to an empty scene.

## Works
- Shared contracts compile and are tested (`src/Saddlewild.Sim`).
- Models and animations load in Godot (`game/models`, guide in `tools/models/README.md`). Nothing in the game uses them yet.
- Every pull request is tested, exported for Windows and started on a Windows machine without graphics.

## Next
1. Sim loop and terrain drawing.
2. Riding, camera and combat for the Warden and the Emberjack.

## Who owns what
| Folder | Thread |
|---|---|
| `tools/models`, `game/models` | Models and animations |
| `tools/audio`, `game/audio` | Music and sound |
| Everything else | First playable field, until this table says otherwise |

## Not proven
- Frame rate on a real graphics card.
- Play on a real Windows desktop.
