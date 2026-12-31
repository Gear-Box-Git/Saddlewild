# Status

Read this first when picking the work up. Keep it true: change it in the same pull request as the work.

**Milestone:** 0.9 Release candidate. All content is in and two of the three play-and-fix rounds are done; the third waits for a person to play. **Playable:** the whole story from a fresh save to the ending, with any class and any order of the three middle regions, alone or with up to three friends, and the Far Reach, races and tolls after it. By level: Marrow Ford 1 to 8, Fernreach 8 to 12, the Rustlands 10 to 15, the Belltide Sea 12 to 18, Whitehorn 14 to 20, Copperhold Keep 18 to 20. The published version is on the [releases page](https://github.com/Gear-Box-Git/Saddlewild/releases); see "Before 1.0" below for what is missing.

**How good it is, row by row, and what still needs a person:** [docs/design/07-scorecard.md](docs/design/07-scorecard.md). Score a row again when you change it.

## Works
- Rules (`src/Saddlewild.Sim`): terrain, collision, walking, riding, Charge, Leap Off, whistle, four classes with four skills each on foot and riding, experience, defeat and rescue. `SimWorld.Step` is the loop; everything drives that one class.
- Taming (`Sim/Mounts`): wild and snared mounts, bushes, trust, and what a mount does when hurt or stuck. `SimWorld.AddWild`, `AddRescue` and `AddForage` place them; `RescueField` sets up a whole rescue. A new kind of mount needs a row in `data/mounts` in each of `mounts`, `taming` and `forage`, a `tuning.ride` row, models for the animal, its bush and its food, and the text `forage.<food>.pick`.
- The Pondback (`PondbackKit.cs`, `SecondSeat.cs`): swims, dives on one breath, raises the Shell Wall and carries a friend. `ShoreField` places wild ones and lantern lilies on Belltide's beaches and builds the practice beach. `SeaView` draws the sea from below, rings, splashes and bubbles.
- Breeds (`data/mounts/breeds.json`): colours that replace the model's own, and shapes in the model's box group `breed.N`. `region` is where a wild one lives and is what the map tells; a test holds the two together. A row of kind `wild` names the breed at each home in `breeds`. Tack shapes are groups too, such as `saddle.war` (`tools/models/tack.py`).
- The map (`Sim/World/Miniature.cs`, `game/ui/MiniatureView.cs`, `MapScreen.cs`): a model of the land of the seed being played. New places appear on it by themselves. A new region needs its texts `region.<name>` in `data/text/en/map.json` and a mount in `Miniature.Bring`.
- Signs over places (`Sim/World/PlaceSigns.cs`, `game/ui/PlaceSignView.cs`): which places earn one, how far off, and what it says. A new place gets one by itself.
- The Cragram (`Sim/Mounts/Cliffs.cs`, `CragramKit.cs`, `game/play/FieldGame.Climb.cs`): climbing, grip and Headbutt, also for guests at 150 ms. `data/mounts/cragram/wild.json` places wild ones and their moss; any mount can have such a file, and its animals exist only while someone is near. `MeterCard` shows the grip, and can show another mount's meter with one line in `About`.
- Flying (`Sim/Mounts/HushwingKit.cs`, `data/tuning/flight.json`): wingbeats, glide, Talon Drop, and an owl that flies to its hero. Wild owls come to Hushwing Roost only at night (`nocturnal` in `taming.json`). `FlightField` sets up a flight, and `FlightBot` flies it. Drawn by `FlightView` and `WingCard`. `-- --fly` starts on an owl over Fernreach.
- Land (`Sim/World`): `ReachPlan` holds what no seed changes (70 places from `data/world`, roads, rivers), `ReachLayout` what one seed makes of it, `ReachGenerator` the cubes, `Structure` simple buildings. A test checks 1,000 seeds: every road can be walked, no place is flooded, places lie in their regions, the keep shows from the town.
- Marrow Ford (`data/world/marrow`, `Sim/World/MarrowBuildings.cs`): `packs.json` says which creatures stand where, asleep until a hero is near; `spots.json` marks doors, people, campfires and chests for other systems to use. Reaching a campfire makes it the place you wake. `SimWorld.AddPacksFromData` places every pack, `PackCleared` says when one is beaten. A pack with `from` stays away until somebody of that level is near.
- Whitehorn (`data/*/whitehorn*`, `Sim/World/WhitehornBuildings.cs`): all twelve places, 65 packs, both dungeons, the boss, quests 14 to 16 and six side quests. Quest 14 waits for `quest.main.07`. `WhitehornTests` walks every place from its roads and fights every attack.
- Fernreach (`data/world/fernreach`, `Sim/World/FernreachBuildings.cs`, `data/enemies/fernreach.json`, `data/quests/fernreach`): 57 packs, seven creatures, the Thornworks with five halls and the Head Gardener, Bramble Bully in Bramble Court, three main quests and six side quests, eight people, and its own music. `quest.main.07` ends its story and opens the three shard regions, so the first quest of each asks for it.
- The Rustlands (`data/world/rustlands`, `Sim/World/RustlandsBuildings.cs`, `data/enemies/rustlands.json`, `data/quests/rustlands`): two dungeons, fifty packs, nine quests and Old Quarry, who loses his arms and the load on his back. All four classes finish it with scripted players, who follow roads by `RoadMap` and climb walls.
- Copperhold Keep (`data/world/copperhold`, `data/quests/copperhold`, `Sim/World/CopperholdBuildings.cs`): three ways in, two bosses, the last four main quests and the ending (`game/ui/EndCard.cs`). A place can have floors at different heights: `CopperholdBuildings.KeepFloor`. Spots of kind `Passage` lead to each other (`Actors/PassageSystem.cs`). `quest.main.17` must wait for `quest.main.10`, `.13` and `.16`; a test fails until a region that adds one of them adds it to `needsQuests` as well. The visitors use plain looks, `look.guest_tuff` and so on; when their own regions have proper ones, point `people.json` at those.
- After the story (`Sim/After`, `data/after`): `RaceSystem`, `ReplaySystem` and `FarReach`, run on the host by `SimWorld.After`. `AfterView` is what one player's machine knows, fed by events alone, and `game/play/AfterShow.cs` and `AfterCard` draw it. A race is a row in `races.json`: places to pass by road, or gates, and three paces. A dungeon that can be rung again is a row in `replays.json`: its bell, its packs, its last one and a par time. A boss that may return in the Far Reach is a row in `echoes.json`.
- The Far Reach (`Sim/World/FarLand.cs`, `FarBuildings.cs`, `data/*/far`): the land east of x = 1,550 m, in squares of 400 m, each with a bell, a hoard or an echo. Creatures come from the packs of whichever region a square resembles, so new regions fill it by themselves.
- Bosses (`EnemySystem.Boss.cs`): phases, ground waves, marked shots, rushes that walls stop, calls for help, and toppling. Each attack is a row in `data/enemies` with a `style`, so a new boss is mostly data plus a model and a voice. Drawn by `FieldGame.Boss.cs` and `BossBar`.
- The Belltide Sea (`data/*/belltide*`, `Sim/World/BelltideBuildings.cs`): harbour, isles, sandbars (`sandbars.json`: a course and a width, always above the water), the Long Vesper, Tidemaw in a pool (`basin` of a location), nine kinds of creature, three main and six side quests. `BelltideTests` plays the main quests, checks that everyone and every chest can be reached, and fights the boss.
- Creature toolkit (`EnemySystem.Moves.cs`, `EnemySystem.Tactics.cs`): four ways to move, nine kinds of attack, follow-ups, ground that goes on hurting, shields, parts that break off, and what each boss phase changes, all from data.
- Calming (`CalmSystem.cs`): tire a fraught beast or daze it, stand close, hum and keep still. It counts as beaten, for more experience. Works for guests at 150 ms.
- Network (`src/Saddlewild.Sim/Net`, `src/Saddlewild.Net`) and console server (`src/Saddlewild.Server`): scripted players share the field at 150 ms with jitter and loss. From the Friends page of the menu a player can let friends join, or join one by invite or address. Characters travel to the host and back; they come from the save files and return to them. Friends can help each other up, creatures gain health with the number of heroes, friends of different levels are matched, invites carry the address and a key, and a host can remove a player (`NetHost.Dismiss`).
- Saves (`src/Saddlewild.Sim/Save`): characters and worlds, with older copies and checks for damage. `SaveStore.Claim` lets only one running game save a character. Used by the story start: `Autosave` writes after anything that matters and at least every 20 seconds.
- Played together: a host and three guests at 150 ms with 3% loss, one of them cut off every four minutes, finish every quest of every region, side quests and the Far Reach included, in scripted play. `dotnet run -c Release --project tools/Coop -- Rustlands` plays one region in about five minutes; without a region it plays them all.
- Robustness, checked on 2026-12-29 (exported Linux build, headless): 1,000 seeds leave nobody in a wall; eight laps of the whole map level off at 1.9 GB of memory with 44 MB of it managed; a long jump costs one frame of about 0.14 s without drawing. The scripted player can pause for 4 s while it plans a far route; players never do.
- Quests (`src/Saddlewild.Sim/Quests`, `data/quests`): a quest is worked out from facts about the character, never stored as a position. `QuestSystem` turns events into facts, `TalkSystem` runs conversations. The four main quests and six side quests of Marrow Ford are written. A person's words can hand over items (`gives`).
- The story start: `Story.Create`, which is how the game starts, through all of Marrow Ford. `-- --field` opens the practice field, and the scripted checks use it too unless given `--story`. Guests have their own quests and talks in a friend's world.
- Drawing (`game/`): `TerrainView` draws full cubes nearby and rings of 1, 2 and 4 m cubes to the horizon; `FieldGame` steps the rules and turns events into sound, cubes and numbers.
- Every pull request is tested, exported for Windows and started on a Windows machine without graphics.

- Cooking and crafting (`Items/Recipes.cs`, `data/recipes`, `data/forage`): see [docs/items.md](docs/items.md). Marrow Ford, Fernreach, the Belltide Sea and Whitehorn have plants and a smith; a new region needs patches in `data/forage` and a `Smith` spot.
- Menus (`game/ui`): `ClassStart` first, then `ScreenHost` over the running game. A screen reads and asks only through `IBook`, so it never changes the rules itself. Skill points live in `Sim/Progression/SkillBook.cs`, controls in `game/play/ControlMap.cs`.

- Sky (`Sim/World/WorldSky.cs`, `data/world/climate.json`): time of day and weather, the same on every machine. `SimContext.Now` is the time in days and `WorldSky.IsNight(ctx.Now)` says whether it is night. Drawn by `SkyView`, `WeatherView` and `FieldGame.Sky.cs`. Weather changes no rules yet.
- Difficulty (`Sim/Combat/Difficulty.cs`, `data/tuning/difficulty.json`): per player, damage taken and dealt only. Balance everything at Normal, which multiplies by 1.
- Access options: text size, captions, bolder signs, night light, haze, shake, flashes. Each is a key in `Options.Usual`, a row in `SettingsScreen` and a line in `FieldGame.Option`.

## Where to join in
- **Warnings:** anything a player must react to needs a shape or a mark as well as a colour. `Hud.Marks` is on for bolder signs. A new sound that warns needs a caption in `tools/audio`.
- **Menus:** build with `UiKit`, so text size and pad focus work by themselves. An icon is a picture in letters in `PixelIcons`.
- **Places:** each has buildings of its own in `Sim/World/<Region>Buildings.cs`. A new place gets a simple stand-in from `Structure` until someone builds it, and `CountTests` fails while any is left. `CountTests` also counts places, dungeons, creatures, bosses, quests and breeds against the brief. `data/world/<region>` holds the places, `data/text/en` their names. Folders ending in a language, such as `x.en.json`, are not built in: .NET takes them for translations.
- **Buildings:** each region has a file, such as `Sim/World/FernreachBuildings.cs`. Build a place there and return true, or leave it to get what its kind always has.
- **Creatures and bosses:** a row in `data/enemies`, a model and a voice. See [docs/creatures.md](docs/creatures.md).
- **Classes:** numbers are in `data/actions/<class>.json`, what a skill does in `Sim/Combat/Classes/HeroSkills.cs`, how it looks in `game/play/ClassEffects.cs`. `Hero.HitPower` is where weapons come in. Each class has two kinds of weapon with their own attacks, and from level 10 the one in hand decides the path (`Hero.Path`, `data/items/weapon_frames.json`). What a rank or a path adds is the `gain` of its node in `data/progression/skills.json`, read through `SkillBook.Gain`; its card is written from the same numbers.
- **Regions:** `ReachGenerator.RegionAt` says which region a point is in, for music, creatures and signs.
- **Network:** draw from an `ISession` (`Sim/Net/Net.cs`). `NetHost` is solo and hosting, `NetClient` is a joined game; both expose a `SimWorld` to read from. Call the session's `Step`, and multiply delta by its `Rate`. See [docs/network.md](docs/network.md).
- A new field on `Hero`, `Mount` or `Actor` must be sent to its owner in `ActorCodec`. A test fails until it is.
- **Quests and people:** add to `data/quests` and `data/text/en`; no code is needed. How a person looks is a row of kind `look`: a model, a size and colours to change. Give each quest its `region`: the scripted player (`StoryBot.Region`), `Journey.Play` and the tests take one region at a time. Facts written for you: `killed.<enemy>` (calming counts too), `calmed.<enemy>`, `cleared.<pack>`, `visited.<location>`, `tamed.<kind>`, `talked.<person>`, `did.<action>`, `level`, `quest.done.<quest>`. Conversations set their own, such as `told.juniper.clear`. A step that needs talking must wait for such a fact, not for `talked`. `QuestTests` finds missing words, dead ends and quests that cannot be finished in some order. A thing to read, such as a ledger, is a person whose look is `still`.
- **Saving:** a new field on `Hero` must be carried by `HeroSave` or listed there as not needing it. Changing the shape of a save after a release needs a new version, a migration and a new example file in `tests/Saddlewild.Sim.Tests/saves`.
- **Items:** see [docs/items.md](docs/items.md). Anything that gives a hero something calls `LootSystem.Give` or `GiveTable`. Anything that hits uses `Hero.HitPower`, so gear counts.

## Look at it without a screen
```
xvfb-run -a -s "-screen 0 1280x720x24" godot --path game --resolution 1280x720 -- --record /tmp/pictures 60 460 50 cliff
xvfb-run -a -s "-screen 0 1280x720x24" godot --path game --resolution 1280x720 -- --record /tmp/pictures 60 420 90
godot --headless --path game -- --bench
xvfb-run -a -s "-screen 0 1280x720x24" godot --path game --resolution 1280x720 -- --view /tmp/pictures town:-60,12,2,75,2
xvfb-run -a -s "-screen 0 1280x720x24" godot --path game --resolution 1280x720 -- --record /tmp/pictures 60 2900 230 rescue
godot --headless --path game -- --ride
godot --headless --path game -- --screens test
xvfb-run -a -s "-screen 0 1600x900x24" godot --path game --resolution 1600x900 -- --screens /tmp/pictures 1.4 Skills Bag
xvfb-run -a -s "-screen 0 1280x720x24" godot --path game --resolution 1280x720 -- --story --record /tmp/pictures 100 2100 400
```
Add `--class Fletcher` to a recording to see another class, and `--second` to give the hero, at level 10, the other weapon of the class.

Add `--sky 0.9 storm` to a recording, a view or play to hold one time of day (0 to 1, noon is 0.5) and one weather (`clear`, `cloudy`, `rain`, `storm`, `mist`, `snow`, `dust`). Add `--set text=1.4 marks=1 captions=1` to try options without touching your own. `Settings3` in a list of screens opens that page of the settings.

With `--story`, add `--chapter 20` to begin at the twentieth main quest, by the campfire nearest to it.

`dotnet build Saddlewild.sln` does not build the game. Run `dotnet build game/Saddlewild.Game.csproj` before looking at a change, or the old code runs.

The first saves pictures of a Cragram going up a cliff; `cliff.side`, `cliff.slide`, `cliff.moss` and `cliff.butt` show it from the side, out of grip, being tamed and using Headbutt. A pack's name without `pack.`, such as `bramble_court.boss` or `thornworks.head`, shows that fight, and `meet.maud --story` a talk with one person (`--chapter 6` for a later part of the story). The next saves pictures of the scripted player from tick 60 to 420, every 90. The third times 20 seconds of play. The fourth saves pictures of the land from any spot (name:x,z,height,yaw,pitch). The fifth crosses 2 km and times the land's share of each frame. The sixth records a scripted player winning their first Emberjack; start the game with `-- --rescue` to play that yourself. The seventh presses every button in every menu and then plays from the start screen into the game with a pad. The eighth saves pictures of the menus at a text size, all of them if none are named. Ending a recording with `boss` instead of `rescue` films the scripted player against Mother Snapper. End with `shore` (try 170 1950 200) for a trip out to sea with a friend behind, or start with `-- --shore` to ride the Pondback yourself. End with `calm` for a hare being calmed, or `foes` for the newer attacks. Add `skills` or `saddle` after the last number, and `--class fletcher`, for a picture of each of a class's moves.

`ride.330,50,-85` at the end of a recording sits in the saddle at a spot (x, z) looking a way in degrees (0 north, 90 west), for comparing a view with the concept. `charge` films a Charge through a pack from the side; pictures from about tick 130 to 180 show the hit.

`race.canyon_run` (or any race), `toll.thornworks` (or any dungeon with a bell), and `far.bell.3`, `far.answer.3`, `far.hoard.5` or `far.echo.4`, with the league, show what comes after the story.

`dotnet run -c Release --project tools/Balance` measures kill times for every class and mount and the pace of levelling; see [docs/design/05-balance.md](docs/design/05-balance.md).

Add `region Fernreach` (or any other) to play one whole region with every class: a hero of the level it begins at, from its first campfire, until its quests are done. It says how much there is to do, in ordinary creatures; Marrow Ford holds about 360, Fernreach 350 to 375.

`dotnet run -c Release --project tools/Trials` measures handling, kill times and how scripted players fare against each pack and against Mother Snapper.

**Which graphics you are looking at:** without Vulkan, Godot changes to OpenGL and says so in one line. The game is made for Vulkan (Forward+). Where Mesa's software Vulkan is installed, put `VK_DRIVER_FILES=<path to lvp_icd.json>` before the command and the output says `Forward+`. A shader of ours must turn its colours with `LINEAR`, as in `terrain.gdshader`, or OpenGL shows them wrong.

`Map`, or `MapFernreach` and so on, in a list of screens opens the map or one region of it. The model viewer draws a mount as `emberjack/2/war/copper/first` (breed, saddle, barding, bell), or `emberjack/2/wild`; several with commas between stand side by side.

Add `--chapter 8 --from -560,-506` to a `--story --record` to begin at a later main quest, somewhere else than Clover Rest.

A drawn recording can take a minute or two without a graphics card. Search its output for `SHADER ERROR`: a broken shader still draws, in grey.

## Making a release
Set `config/version` in `game/project.godot`, write `docs/releases/vX.Y.Z.md`, give the changelog a heading for it, and merge. `tools/licences/write.sh` puts the licence texts in each build. When main carries a version with no release yet, the release workflow tests, exports, starts the game on Windows, then tags that commit and publishes the downloads with checksums. The owner agreed to this for all later versions.

## Before 1.0
Checked against the brief on 2026-12-29.

| The brief asks for | State |
|---|---|
| Story finished from a fresh save with every class | Done by scripted players, 12 of 12 runs |
| Four players together, proven | Done by scripted players over a poor line, every quest of every region. Not yet by people in different homes |
| All content, docs and tests | Done. `CountTests` counts the content |
| No placeholders, no serious bugs | No placeholders. #68, one crash at a start on Linux, has not come back in about 60 starts, and its cause is unknown |
| Licences clean | Done. The full texts travel in the `licences` folder of each download. What the source and game themselves may be used for is the owner's choice: all rights are reserved until then |
| 60 frames a second at 1080p on a mid-range PC | **Unmeasured** (#6). Needs a real graphics card |
| Feel, sound, a real pad | **Unjudged** (#7). Needs a person |
| A public 1.0, downloaded and checked | **Not published.** Early versions are, from 0.4.0. 1.0 needs a person's verdict and a try on a clean Windows PC |
| Then the ten weakest things, again and again | Third round, after a person has played |

## Who owns what
| Folder | Thread |
|---|---|
| `tools/models`, `game/models` | Models and animations |
| `tools/audio`, `game/audio` | Music and sound |
| `Sim/World`, `game/world`, `data/world`, `data/text` | Full game landscape |
| `data/world/marrow`, `MarrowBuildings.cs`, `data/enemies/marrow_ford.json`, `FieldGame.Boss.cs`, `BossBar.cs` | Marrow Ford and its boss |
| `data/world/rustlands`, `data/quests/rustlands`, `data/enemies/rustlands.json`, `RustlandsBuildings.cs`, `RoadMap.cs` | The Rustlands |
| `data/world/fernreach`, `FernreachBuildings.cs`, `data/enemies/fernreach.json`, `data/quests/fernreach`, `data/forage/fernreach.json` | Fernreach and Bramble Bully |
| `EnemySystem*.cs`, `CalmSystem.cs`, `EnemyDef`, `AttackDef`, `FieldGame.Foes.cs`, `docs/creatures.md` | Enemy and boss behaviour |
| `Sim/Mounts`, `MountSystem`, `data/mounts`, `game/play/TamingView.cs`, `game/ui/TrustCard.cs` | Mount taming |
| `PondbackKit.cs`, `SecondSeat.cs`, `ShoreField.cs`, `ShoreBot.cs`, `game/play/SeaView.cs`, `game/world/water.gdshader`, `pondback.*` | Pondback and the sea |
| `src/Saddlewild.Sim/Net`, `src/Saddlewild.Net`, `src/Saddlewild.Server` | Online co-op |
| `game/ui`, `Sim/Progression/SkillBook.cs`, `game/play/ControlMap.cs`, `game/play/PlayerInput.cs` | Menus and screens |
| `Sim/After`, `Sim/World/Far*.cs`, `data/after`, `data/*/far`, `AfterShow.cs`, `AfterCard.cs`, `TollScreen.cs`, `tools/audio/after.py` | Far Reach, replays and races |
| `src/Saddlewild.Sim/Quests`, `src/Saddlewild.Sim/Save`, `data/quests` | Quests and saves |
| `src/Saddlewild.Sim/Items`, `data/items`, `data/loot` | Loot and weapon cubes |
| `WorldSky.cs`, `climate.json`, `SkyView`, `WeatherView`, `FieldGame.Sky.cs`, `Difficulty.cs`, `difficulty.json`, access options | Weather and accessibility |
| `Sim/Balance`, `tools/Balance`, `Formulas` | Balance |
| Everything else | First playable field, until this table says otherwise |

## Not proven
- What the access options are like for the people they are for. They were judged from pictures and scripted players only, and nobody has listened to the rain, wind, night and thunder.
- What rain and night cost on a real graphics card.
- How long real people take. The hour to level 5 and the 14 to 16 hours to the ending are scripted players' times with guesses added for reading, looking round and menus.
- Whether the Rustlands are fun, and how long they take a person. Scripted players of every class finish them and beat Old Quarry in 3 to 5 minutes; nobody has walked them by hand or listened to their music in play.
- Whether Mother Snapper is fun. Scripted Wardens of her level win in 2 to 6 minutes when careful and lose when careless. All four classes can win with scripted players; Fletcher and Stormhand find her hardest on foot.
- Whether Fernreach and Bramble Bully are fun, and what the region's music sounds like: levels and loops were measured, but no person has heard it or played there. Scripted players of every class finish it.
- Whether races, tolls and the Far Reach are fun, and whether the medals are fair. Scripted riders win a medal in every race in 12 worlds of 12, and scripted heroes go from level 20 to 30; no person has tried.
- Whether calming feels good, or is too easy or too fiddly. Only scripted players have done it.
- Shields, breakable parts, lines, leaps, digging and rousing in a real fight. They pass tests and have been looked at in recordings, but only scripted players have met the Rustlands' creatures that use them.
- How the Cragram feels in the hand. Scripted riders have climbed 49 of 50 cliffs picked at random in the Whitehorn; nobody has steered it yet.
- Whether the longer second half of Marrow Ford is fun: 26 more packs, a reed captain and two more rooms in Snapper Hollow. Scripted players of every class finish it.
- Whether the hares, boars and bandits are fun. Scripted Wardens of the right level have beaten their packs, on foot and mounted; nobody has fought them by hand.
- How taming feels in the hand. Scripted players finish it in 10 to 28 seconds; nobody has judged whether that is tense or slow.
- How flying feels in the hand. Scripted riders take off, glide, dive and land, also at 150 ms; nobody has flown by hand.
- How the land feels to ride, and whether the change between rings catches the eye in motion. Only still pictures have been looked at.
- Online play between two houses. It has run between separate programs on one machine, over a relay that delays and drops messages.
- Frame rate on a real graphics card.
- Play on a real Windows desktop.
