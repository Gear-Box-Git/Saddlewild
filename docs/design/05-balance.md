# Balance: what is aimed for, what is measured

Run `dotnet run -c Release --project tools/Balance` (half a minute). It plays the real rules with scripted players. `fights` or `first` runs only that part. `story` plays the whole game from a new character in three region orders, and `bosses` measures every boss at its own level. `BalanceTests` holds the results in place. New mounts, creatures and skill ranks are measured as soon as they are in `data/`.

**Everyday gear** means one level behind, Fine or Rare, with cubes filling the weapon by level 9. **Best** means Bellforged with 32 copper cubes, or saddle gold for riders.

## Fights, everyday gear, levels 1 to 30
| | Aim | On foot | Emberjack | Hushwing | Cragram | Pondback |
|---|---|---|---|---|---|---|
| Ordinary creature, alone | 3-6 s | 3.6-5.5 s | 2.2-4.5 s | 3.5-4.8 s | 3.6-5.9 s | 3.2-5.2 s |
| Elite, alone | 20-30 s | 21-31 s | 20-27 s | 20-26 s | 19-27 s | 20-31 s |
| Mother Snapper, hero of her level | 3-6 min | 3.3-5.9 min | 3.2-4.8 min | 3.1-4.8 min | 3.2-4.8 min | 3.2-5.2 min |

- A charge is meant to nearly finish a lone creature, so riders fall below 3 seconds there. The meter pays for it.
- With the best gear an ordinary creature lasts 2.6-3.9 s on foot and an elite 14-25 s.
- All four mounts exist, so this is all 16 class and mount pairs, plus the 4 classes on foot. Careful scripted heroes win at least three in four of their boss fights, and most pairs win all of them. A Fletcher of level 7 does worst.
- Each class has two paths from level 10. `Fighter.Path` picks one, and `fights` prints them side by side: they end the same fight within a fifth of each other.
- Bramble Bully lasts 3 to 6 minutes at level 12 and is won at least 55% of the time by scripted players of ordinary skill, for every class, on foot and mounted. `BalanceTests` holds this.
- Mother Snapper's figures at other levels come from placing her there.
- Castellan Vane takes 2.9-4.6 minutes and the Hollow Toll 2.9-5.3, alone, for every class on foot and riding. The scripted player wins 83-100% of six fights each. `CopperholdTests` holds both.
- Copperhold Keep holds about 350 creatures' worth, enough to go from halfway through level 17 to 19: `dotnet run -c Release --project tools/Balance -- region CopperholdKeep`.

## Pace
A scripted player finishes all of Marrow Ford in 53 to 68 minutes and leaves it at level 8. A person reads, looks round, fumbles and opens menus. `Person` in `Sim/Balance/Journey.cs` adds that: reading at 200 words a minute, 2.2 times as long on the way, 1.3 times as long in fights, and so on. **Those are guesses.** Timing one real player would be worth more than any run here.

| | Aim | Now |
|---|---|---|
| Level 5 | 1 hour | 50-63 minutes, 12 runs |
| Level 20 | 15-20 hours | 16-17 hours, projected |

One run swings by half an hour on luck alone, and anything new on the map changes the luck, so judge by a dozen runs, not one.

The second row carries Marrow Ford's measured pace over to regions that do not exist. It is a projection, not a measurement.

## After the story
`Beyond.Play` in `Sim/Balance` plays the Far Reach: every fight is fought, every way between is charged for at a mount's pace with a person's wandering.

| | Aim | Now |
|---|---|---|
| Level 20 to 30 | 10-14 hours | 11-12.5 hours, one run of each class |
| Worth, in creatures an hour | | 240-275 |
| Falls | A few | 0-4 in about 190 fights for a hero who never goes further than one level past their own |

Creatures are never below your level, and at least 19 and the league, so how hard it is depends on how far out you go. Nobody is paid as if a creature were more than five levels above them. `AfterTests` holds the pace.

A medal is worth 5, 10 or 16 creatures the first time and 2, 4 or 6 after that. A toll pays a quarter again of everything beaten inside, and 4 more.

## What a region must hold
XP is counted in ordinary creatures of the hero's level. All of Marrow Ford, without its boss, is worth about 360 in 2.2 to 2.6 hours: 283 from fights, 45 from quests, 26 from places, 5 from taming. About 165 of that comes before level 5 or lies off the way. Packs with `from` 5 stay away until a hero of level 5 is near, so the first hour is as it was.

| Source | Worth |
|---|---|
| Elite, boss | 4, 15 |
| Finding a place | 2 |
| Side quest, main quest | 4, 6 (`Formulas.QuestXp`; a test allows half either way) |

Fernreach, measured the same way with one run of each class: worth 350 to 375 (fights 285 to 306, quests 41, places 26), 60 to 64 script minutes, about 2.3 hours for a person. A hero who arrives at level 8 leaves at 11. Before the level 10 gate of `quest.main.06` there is always something to do: eight runs from level 8 spent no time only waiting for a level, runs from level 7 about 15 minutes, and from level 6 far more.

### The whole story, played
`story` plays all six regions from a new character. These are 12 runs, 4 classes in 3 region orders, at commit `b76f9ba`. 11 reached the ending, all at level 19, after 14.1 to 16.3 estimated hours for a person. In the other, a Fletcher's scripted player rode in circles in Copperhold; it now steps off and fights, but that run has not been repeated.

| Region | Level in, out | Hours, person | Script minutes | Of those, waiting for a level |
|---|---|---|---|---|
| Marrow Ford | 1, 5.6 | 1.3 | 30 | 3 |
| Fernreach | 5.6, 10.8 | 3.4 | 96 | 61 |
| Rustlands first | 10.8, 13 | 2.3 | 61 | 9 |
| Belltide first | 11, 14 | 3.1 | 89 | 44 |
| Whitehorn first | 10.5, 15 | 4.0 | 116 | 69 |
| A second or third shard | | 1.8-2.0 | 48-52 | 0 |
| Copperhold | 16.6, 19 | 3.4 | 99 | 32 |

The length and the last level fit the brief, but about 2 of every 7 scripted hours go on beating packs only to gain levels. (Marrow Ford has since been filled: all 12 runs of `first` leave at level 8, with 0 to 4 minutes of waiting. The table has not been run again.) That time should become things to do, in longer quests, places and dungeons, not more XP for each. Wanted, in creatures' worth: Marrow Ford 190 after level 5 (done), Fernreach 80 before its level 10 gate, Belltide 130, Whitehorn 100, Copperhold 90. Belltide and Whitehorn should also start lower for a hero who comes there first.

**Whitehorn**, one run of each class: from level 10, worth 455 to 500 creatures in 60 to 81 minutes of scripted play, ending at level 13 with no time spent only waiting for a level; from level 15, worth 395 to 405 in 53 to 65 minutes, ending at 17. That is about 2 to 2.8 hours for the person described above. The Pale Antler, at a hero's level of 11, takes 4.0 to 5.7 minutes and is won at least 6 times in 8; at 12, 3.4 to 4.8 minutes, won every time.

**The Rustlands**, played whole by `region Rustlands` from level 10: about 480 to 510 creatures' worth without the boss, 74 to 97 minutes of scripted play, or 2.7 to 3.6 hours for the person described above, ending at level 13. Measured before the last small easing of the Tally House. The level steps in its main quests are 11 and 13, because a hero of 10 runs out of new packs outside the dungeons soon after.

## Knobs
| Where | What |
|---|---|
| `Formulas.EnemyHealth`, `GearGrowth`, `SkillGrowth` | Kill times at every level |
| `Formulas.XpToNext`, `RankXp`, `PlaceXp`, `SideQuestXp`, `MainQuestXp` | Pace |
| `healthScale`, `damageScale` in `data/enemies` | One creature |
| `data/loot` | How fast a weapon fills with cubes: about 30 in Marrow Ford |
