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
- Each class has two weapons, and from level 10 each brings a path. `Fighter.Path` picks the weapon, at any level, and `dotnet run -c Release --project tools/Balance paths` prints them side by side in under a minute. An elite takes about as long with either, within a seventh. Against four foes they differ by up to about a third, with the sword and the sickle ahead, and against bosses by up to a fifth, with the mace ahead. A lone creature can take one or two blows more with the slower weapon.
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

The second row carries Marrow Ford's pace over to the later regions. It is a projection. The whole story as played, below, ends at level 19 or 20 after about 15 hours.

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
`story` plays all six regions from a new character. These are 12 runs, 4 classes in 3 region orders, on the game as of commit `42c419e`. They reach the ending at level 19, one of them at 20, after 14.1 to 15.7 estimated hours for a person, 14.9 on average. At most 10 scripted minutes of a run go on beating packs only to gain levels, where it used to be about 2 hours.

One of the 12, a Stormhand, was played again. The first time the scripted player forgot where frost moss grows, and stood in Last Lantern until time ran out. The moss was on its ledge, so a person would not be stopped. The other 11 were played before that fix to the script.

| Region | Level in, out (average) | Hours, person | Most minutes waiting for a level |
|---|---|---|---|
| Marrow Ford | 1, 8 | 2.4 | 3 |
| Fernreach | 8, 11 | 2.3 | 0 |
| Rustlands first | 11, 13 | 2.2 | 8 |
| Belltide first | 11, 14 | 2.9 | 0 |
| Whitehorn first | 11, 13.5 | 2.7 | 0 |
| Rustlands later | 14.8, 16.4 | 1.9 | 0 |
| Belltide later | 14, 16.6 | 3.1 | 0 |
| Whitehorn later | 15, 17 | 2.5 | 0 |
| Copperhold | 17.7, 19.1 | 2.6 | 0 |

`bosses`, at the same commit: all seven, each at its own level, take a careful player of any class 3.1 to 5.4 minutes on foot or on an Emberjack, and are won at least 83% of the time. The one exception is a mounted Warden against Tidemaw, 2.9 minutes.

**Whitehorn**, one run of each class: from level 10, worth 455 to 500 creatures in 60 to 81 minutes of scripted play, ending at level 13 with no time spent only waiting for a level; from level 15, worth 395 to 405 in 53 to 65 minutes, ending at 17. That is about 2 to 2.8 hours for the person described above. The Pale Antler, at a hero's level of 11, takes 4.0 to 5.7 minutes and is won at least 6 times in 8; at 12, 3.4 to 4.8 minutes, won every time.

**The Rustlands**, played whole by `region Rustlands` from level 10: about 480 to 510 creatures' worth without the boss, 74 to 97 minutes of scripted play, or 2.7 to 3.6 hours for the person described above, ending at level 13. Measured before the last small easing of the Tally House. The level steps in its main quests are 11 and 13, because a hero of 10 runs out of new packs outside the dungeons soon after.

## Knobs
| Where | What |
|---|---|
| `Formulas.EnemyHealth`, `GearGrowth`, `SkillGrowth` | Kill times at every level |
| `Formulas.XpToNext`, `RankXp`, `PlaceXp`, `SideQuestXp`, `MainQuestXp` | Pace |
| `healthScale`, `damageScale` in `data/enemies` | One creature |
| `data/loot` | How fast a weapon fills with cubes: about 30 in Marrow Ford |
