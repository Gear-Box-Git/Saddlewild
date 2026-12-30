# Models and animation

Every character, creature and weapon is written as Python here and saved as JSON in `game/models`. No outside art is used.

```
python3 tools/models/build.py            # write the files and check them
python3 tools/models/build.py --check    # what CI runs: fails if a file is stale or a check fails
```

It needs only Python 3.10 or later. Never edit the JSON by hand.

| File | Holds |
|---|---|
| `boxkit.py` | boxes, bones, sockets, poses, leg placement, gaits |
| `hero.py` | one skeleton, four class outfits, all hero clips |
| `emberjack.py`, `snapper.py`, `bruiser.py` | the first mount and the first enemies |
| `pondback.py` | the swimming turtle, with sockets `saddle` and `saddle2` |
| `cragram.py` | the climbing mount. Its `climb`, `cling` and `slide` are drawn on level ground, and the game stands the whole animal against the wall |
| `hushwing.py` | the owl, with folding wings and its flight clips |
| `fraught.py`, `bandit.py` | the fraught hare and boar, which share their marks and many poses; the reed bandit, on the hero's skeleton |
| `quarryfolk.py` | the stone people of the Rustlands, Tuff, and Old Quarry, whose arms and back load are bone groups that can be hidden |
| `canyon.py`, `rustlands_things.py` | the dust skitter and the fraught lizard; the note, rope and ledger that can be read |
| `mother.py` | Mother Snapper; a boss may use a larger unit |
| `tack.py` | saddles, barding and bells, fitted to each mount by its measurements (`Fit`) |
| `whitehorn.py`, `antler.py` | the wolf, ice shard, frost archer and snow ogre, a note on a post and a brass plate; The Pale Antler |
| `crab.py`, `drowned.py`, `seal.py`, `finback.py`, `caller.py`, `tidemaw.py` | the creatures of the Belltide Sea, and its boss |
| `wildwood.py` | Fernreach's fraught stag and badger |
| `bramble.py`, `drummer.py` | the thornlings, the hedge knight and the Head Gardener; the drummer |
| `bully.py` | Bramble Bully |
| `fernreach_props.py` | props for Fernreach's people and quests |
| `weapons.py` | weapons on a whole-cube grid, so hand-placed cubes fit; the bow's own clips |
| `props.py` | the pepper bush, the mossy rock, the snare, food held in the hand |
| `plants.py` | plants gathered for cooking |
| `build.py` | writes the files, and the checks |

A new script is picked up by itself. End it with `MODELS = [(model, clips)]`, with `None` for a model that uses another one's clips, or `ALL = [prop, prop]` for things that stand still.

## Conventions
- One unit is 5 cm. X is right, Y is up, and a model faces -Z with its feet at y = 0.
- Rotations are degrees in Godot's order. +X swings an arm or leg forward; -X leans the spine forward; tails are written with + as up.
- A weapon's origin is the grip, +Y runs up the blade, and -Z is the striking edge.
- No clip moves the root. `stride` is the distance one loop covers, and the game sets the pace from it so planted feet hold still.
- `active` and `recover` mark the end of the wind-up and of the strike. The game stretches each phase to the simulation's times.
- `mask`: `full` is the whole body, `upper` is above the hips, `auto` is the whole body standing and the upper body when moving or riding.

## Breeds and tack
- `breeds(m)` in each mount's file adds what a breed has of its own, in the group `breed.N`; its colours are in `data/mounts/breeds.json` and replace the palette by name.
- `dress(m, Fit(...))` adds every piece of tack: `saddle.war`, `barding.copper`, `bell.first` and so on. `saddle.plain+trail` shows with either, `breed.0+3` for either breed, and `saddle`, `barding` or `bell` alone is shared by every piece of that kind. The game hides the groups that do not apply (`TackLooks`).
- `settle` moves such parts a hair apart where two faces would lie in one plane.

## What the checks catch
Stale files, faces that would flicker, loops that jump, planted feet that slip or float, strokes and steps that run backwards, beaten bodies that hang in the air, feet under the ground, overhead blows that miss the ground, enemy wind-ups too short to read, and weapon boxes off the grid.

## In the game
```csharp
var hero = BoxModel.Create("hero.warden");
hero.Attach(BoxModel.Create("weapon.mace"), "hand_r");
hero.Attach(BoxModel.Create("weapon.shield"), "shield");
hero.Animator.SetLocomotion("run", speed);
hero.Animator.PlayAction("mace_1", windup, active, recovery);

var mount = TackLooks.Build("mount.emberjack", TackLook.Plain); // null for a wild one without a saddle
mount.Socket("saddle").AddChild(hero);
hero.Animator.Mounted = true;
hero.Animator.SetLocomotion("ride_run");
```
A breed or a skin tone is a set of replaced palette colours: `Create("mount.emberjack", new Dictionary<string, Color> { ["coat"] = ... })`.

## Looking at the work
```
godot --path game res://models/viewer/viewer.tscn -- /tmp/sheet.png emberjack:run:8:110 warden@emberjack:run+ride_run+mace_1:6
```
Each entry is one row: subject, clip, number of frames, and an optional turn in degrees. The picture is of the real game models, drawn by the game's own code.

`godot --headless --path game res://models/viewer/viewer.tscn -- test` draws nothing: it loads every model, plays every clip, and checks strike timing, footfalls and memory use. CI runs it too.
