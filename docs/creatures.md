# Creatures and bosses

A new creature is a row in `data/enemies/<region>.json`, a model, a voice and a name in `data/text/en`. No code is needed for what is listed here. `EnemyDef` and `AttackDef` in `src/Saddlewild.Sim/Content/Content.cs` hold every field with its meaning, and `FoeToolkitTests` has a small example of each. A test fails if a row names an attack, a part or a creature that does not exist.

## How it moves: `tactic`
| Value | What it does |
|---|---|
| `Circle` | Waits its turn at `standoff`, going round. The default |
| `Skirmish` | Backs away between attacks. For archers and throwers |
| `Flank` | Looks for your back, and settles for your front after 3 seconds |
| `Support` | Stands behind whichever friend is nearest you |

`swims` lets it cross water. Creatures take turns against each hero, so a pack does not strike all at once, and a second player brings a second set of turns.

## What it does: `style` of an attack
| Value | Warning | Answer | Main fields |
|---|---|---|---|
| `Strike` | pose | dodge or block | `range`, `arcDegrees`, `lunge` |
| `Rush` | pose | step aside, or put a wall in its way | `speed`, `wallStun` |
| `Rings` | pose | jump | `count`, `speed`. A `speed` below 0 starts at the edge and closes in |
| `Volley` | red rings | leave them | `count`, `radius` |
| `Line` | a strip with chevrons | step sideways | `range`, `width` |
| `Leap` | red ring | leave it | `range`, `radius`, `active` is the time in the air |
| `Burrow` | moving earth, then a red ring | keep moving. Nothing can hit it below ground | `active` is the time below, `speed`, `radius` |
| `Rouse` | pose | beat it first | `range`, `boost`, `mend`, `seconds` |
| `Call` | pose | clear the young ones | `calls`, `count` |

`projectile` with `count` and `spread` fans out shots, and `shot` says what they look like. Any of them can also have:
- `then`: the attack that follows straight on. It has its own warning.
- `every`: least seconds between two uses. `weight`: how often it is chosen; at 0 only when something names it.
- `linger` and `lingerPower`: struck ground of a `Volley`, `Line`, `Leap` or `Burrow` goes on hurting. Drawn as plum cubes, never as a red ring.
- `fromPhase`, `toPhase`, and `needs`, the part it takes.
- `says`: a text key. The word stands over the creature for as long as the warning lasts.

## Shields and parts
- `guard`: a shield, a shell or thorns. Hits inside its `arc` do little until enough hard ones break it, and blows from the saddle count three times. Leave a way round, or `down` long enough to use. Put a shield that can be seen in the model group `guard`: it is gone while the guard is broken.
- `parts`: things that can be knocked off, each with a `side` in degrees from the front (90 is its left). A hit wears down the part nearest to it. Give the model a group with the part's name and it vanishes when the part goes.

## Bosses
`rank` is `Boss`, `phases` the shares of health at which the next phase begins (`[0.66, 0.33]` makes three). `stages` has one entry for each phase: `opens` names its first attack, `pace` and `haste` make it quicker (a `haste` below 1 shortens the waits), `power` stronger, and `sheds` drops a part.

An elite may have `phases` and `stages` too, as the Head Gardener does; only the health bar at the top is kept for bosses. A rush ends when it stops getting forward along its heading, so a post stops it even at a glancing touch.

Each boss must be beatable alone by every class, on foot and riding. Try `dotnet run -c Release --project tools/Trials`. The scripted player steps off marks, lines and bad ground, jumps rings and avoids rushes.

## Fraught beasts: `calmable`
At half health, or while dazed, the beast listens. A hero on foot within 5 m presses the use button and keeps still for about 2 seconds (`calmSeconds` changes that). Moving or being hurt breaks it off, and what was gained fades slowly. Each one calmed settles the rest of its pack a little. A calmed beast counts as beaten for loot, quests and its pack, and gives a quarter more experience.

Put the snapped cord, hackles and wide eyes in the model group `fraught`: it is hidden once the beast is calm. Quests can use the facts `calmed.<creature>` and `calmed.any`.

## What it sounds like
`voice` is the start of its sound names: `wolf` gives `wolf.alert`, `.hurt`, `.idle`, `.defeat`, and `.shoot` if its shots should not sound like spitting. A boss can also have `.roar` (each phase), `.topple`, `.ring`, `.splat` and `.bite`; any it lacks are Mother Snapper's. Music goes by name: a boss's theme is called after it (`enemy.tidemaw` plays `tidemaw`), a region's is `fernreach`, `rustlands`, `belltide`, `whitehorn` or `copperhold`. Until a theme exists, Marrow Ford's plays.

## See it
Record with `calm` or `foes` as the last word (see [STATUS.md](../STATUS.md)). `foes` lends the newer moves to creatures that already have models.

## Packs
`data/world/<region>/packs.json` says who stands where. `level` is the level they wake at. With `upTo` as well, they wake at the level of the hero who comes near, never below `level` or above `upTo`. Use it in the regions that can be played in any order.

`needs` names a fact: the pack wakes only for a hero who has it, for somebody the story brings. `unless` names one that keeps them away for good, for somebody the story has moved on.
