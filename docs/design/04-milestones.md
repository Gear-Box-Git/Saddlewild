# Milestones and parallel pieces

Order follows section 6 of the brief. Each piece below fits one thread and one stream of pull requests. **Owns** lists the folders only that thread edits, so threads do not collide. A piece starts when its **Needs** are merged. Main always plays.

Rules for every thread: read `01` to `03` here and the repository status file first; the contracts in the repository are the true ones; add to contracts, do not reshape them, and record it in the decision log; content goes in `data/`; tick features only after seeing them in the exported build.

## M1: One joyful field (tag v0.1)
**In progress** in the thread "Build the first playable field", which owns the repository, CI, riding, camera and combat.

| Piece | Work | Owns | Needs |
|---|---|---|---|
| 1A | Repository, CI with Windows export run on a Windows runner, sim loop, riding, camera, Warden, snappers | all until 1A says otherwise | contracts |
| 1B | Models and animation: box-model format and script, hero, Emberjack, snapper, mace, shield, bow, staff, blades | `tools/models`, `game/models` | contracts |
| 1C | Sound: synthesiser script, Marrow Ford theme, hits, hooves, Emberjack voice | `tools/audio`, `game/audio` | contracts |
| 1D | Real terrain: landmarks, regions, rivers, trees, far rings, sky and clouds; 1,000-seed test | `Sim/World`, `game/world` | 1A terrain draws |
| 1E | Network base: LiteNetLib, prediction, bad-network simulator, console server | `Net`, `Server` | 1A sim loop |

Riding, combat and camera each get rival versions, and the better one is kept.
**Done when:** charge into a pack, leap off, whistle and remount feels 8/10 or better in the exported Windows build; no frame over 25 ms while riding 2 km; two players share the field at 150 ms; **60 fps at 1080p measured on a real mid-range PC**. No machine here has a graphics card, so that last check needs a real computer.

## M2: The perfect first hour (v0.2)
| Piece | Work | Owns | Needs |
|---|---|---|---|
| 2A | Fletcher, Stormhand, Slipknife, each on foot and mounted | `Sim/Combat/Classes` | M1 |
| 2B | Taming, Emberjack rescue, mount states | `Sim/Mounts` | M1 |
| 2C | Items, loot, chest, weapon cubes | `Sim/Items` | M1 |
| 2D | Screens: classes, skills, smithy, inventory, journal, settings, remapping | `game/ui` | 1B, contracts |
| 2E | Quests, dialogue, saves with backups, first 30 minutes | `Sim/Quests`, `Sim/Save`, `data/quests` | 2B |
| 2F | Marrow Ford town, valley, Snapper Hollow, Mother Snapper | `data/world/marrow` | 1D |

**Done when:** a fresh save reaches level 5 in about an hour with each class, with no outside help, and survives being closed at any point.

## M3: All systems (v0.3-0.5)
| Piece | Work | Needs |
|---|---|---|
| 3A | Cragram climbing and grip; Whitehorn cliffs to test on | M2 |
| 3B | Pondback swimming, diving, two seats; water | M2, 1E |
| 3C | Hushwing flight; Fernreach to test over; swap rules | M2 |
| 3D | Stable, bond, tack, mount levels, companion fighting | 2B |
| 3E | Co-op: invite code, scaling, level sync, trade, revive, kick, host exit | 1E, 2C |
| 3F | Skill trees complete, 8 specialisations, Adventure column, crafting, cooking | 2A, 2C |
| 3G | Balance simulator: all 16 class and mount pairs, pace to 5 and 20 | 2A; grows with the rest |
| 3H | Enemy AI toolkit, boss phase toolkit, calming | M2 |
| 3I | Access options, weather, day and night | 2D |

**Done when:** every row in the feature list that is a system works in co-op at 150 ms, and the simulator meets the brief's kill times and pace.

## M4: All content (v0.6-0.8)
One thread per region, all parallel once 3H and that region's mount are in: **4A** Fernreach, **4B** Rustlands, **4C** Belltide Sea, **4D** Whitehorn, **4E** Copperhold Keep and the ending. Each delivers its locations, enemies, dungeons, boss, quests and music under `data/world/<region>`.
Also: **4F** remaining Marrow Ford quests and characters, **4G** Far Reach, replays and races, **4H** the map screen, breeds and tack art, **4I** one writer's pass over all text.
**Done when:** counts match `03`: 70 locations, 8 dungeons, 30 enemy types, 7 bosses, 20 and 30 quests, 16 breeds. A test counts them.

## M5: Three full play-and-fix rounds (v0.9)
Each round: finish the story from a fresh save with every class, one co-op run of four, compare each screen with the concept, score everything, fix all under 8/10. Between rounds: long sessions, 1,000 seeds, bad networks, save damage tests.
Scripted players can finish quests and catch breakage. They cannot judge feel, so scores must say who or what gave them.

## M6: Release candidate, then 1.0
Licence audit, docs, server package, checksums, download test on a clean Windows machine, 1.0. Then the ten weakest things, repeated.

## Biggest risks
1. **Feel cannot be judged from still pictures.** Record inputs and frame timings, and ask the owner to play each tagged build.
2. **Graphics speed is unmeasured** until a real PC runs it. Do this in M1, not M5.
3. **Sixteen class and mount pairs.** Mounts add one skill and never change class skills.
4. **Content volume.** Toolkits (3H, 2E) come first so regions are mostly data.
5. **Invite codes** may fail behind some routers without a paid relay. Direct address and the self-hosted server always remain.

## Threads to start now
1B, 1C at once. 1D and 1E when the first-field thread says its sim loop and terrain drawing are merged.
