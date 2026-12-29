# Main story, 20 quests

For everyone who writes a region. It fixes what must agree; the rest is yours. Built on quests 1 to 4, which are in the game.

## What really happened
1. **Four great bells** stand in the Reach, one each in Fernreach, the Rustlands, the Belltide Sea and Whitehorn. The bell in Marrow Ford is a small fifth one that passed their ringing on.
2. Everyone thinks they were a comfort. **They were orders**, and beasts obeyed without a choice. The forest bell said *Come*, the canyon bell *Work*, the sea bell *Stay*, the snow bell *Go*. The little one said *Sleep*. They only ever ruled living things: tides, snow and stone move because some great creature does.
3. **Castellan Vane** of Copperhold lost thirty-one people one night eleven winters ago, when a frightened herd ran through the lower town. No bell was rung in time. He wants all of them rung together from the keep, so that no beast ever frightens anyone again.
4. **Odile Marrow**, the bellringer, refused. She cut her own rope in Marrow Ford, went to Fernreach, then silenced the other three. She was never taken.
5. Under the keep hangs a fifth great bell, the **Hollow Toll**. It holds every order ever obeyed. With the others silent it began to ring by itself, without a sound. That is what turned the beasts fraught. So she was right, and it went wrong.
6. She has gone to the keep alone and **tied its clapper still with her red rope**. She has been holding the other end ever since. Vane believes he commands the Toll. It is ringing him too.
7. The answer is a bell that **asks**: ring once, then wait. Wick already said it: "the quiet between two rings was the important part."

### When it happened
Everyone's dates are counted back from the day the player wakes.

| When | What |
|---|---|
| Sixty years ago | The *Long Vesper* rings her own bell to draw Tidemaw away from the harbour, and is lost |
| Nineteen, twenty-six and thirty years | How long Hesper, Maud and Odile each rang |
| Eleven winters ago | The herd runs through Copperhold's lower town |
| Five weeks ago | Vane's letter reaches Marrow Ford |
| About a month ago | Odile cuts the town rope and silences the four. The sea goes out. She ties the Toll |
| Midsummer's Day, just after | Whitehorn's winter should have ended |
| At the pit | She has held the rope for thirty-five days, or "five weeks". Nobody in the shard stories gives a nearer number than "a month" |

Fernreach lies **west** of Marrow Ford, over the river. The Old Mill is a windmill.

## Who may know what, and when
| | May be said | Kept back |
|---|---|---|
| Quests 5-7 | Points 1, 2 and 4. Quest 6 is where the player learns that the bells were orders. Something *under the keep* answered | Vane's reason, the Toll |
| Quests 8-16, in any order | All of that. Vane asked her to ring the four together | The name "Hollow Toll", where Odile is now, what Vane lost |
| Quests 17-20 | Everything | |

The three shard stories are played in any order. **Never mention another shard region's events, or say which bell she silenced first**, unless the line is behind a `when`.

## The quests
| Quest | Region | What must be true at the end | Needs |
|---|---|---|---|
| 5 | Fernreach | The player has Odile's trail; Wick has left his tower to help at the Cracked Bell | 4 |
| 6 | Fernreach | Odile's Hideaway: the bells were orders | 5 |
| 7 | Fernreach | Bramble Bully beaten, the cracked bell's **clapper** won. Someone says it could be the heart of a new bell, if there were good metal from the other three | 6 |
| 8, 9, 10 | Rustlands | Old Quarry rests, the **rust shard** is held | 7 |
| 11, 12, 13 | Belltide | Tidemaw is beaten, the **tide shard** is held | 7 |
| 14, 15, 16 | Whitehorn | The Pale Antler yields, the **horn shard** is held | 7 |
| 17 | Copperhold | One of three ways in: gate, sewer, roof | 10, 13 and 16 |
| 18 | Copperhold | Castellan Vane beaten, Odile found | 17 |
| 19 | Copperhold | The three doors held, then the Hollow Toll beaten with your mount | 18 |
| 20 | Marrow Ford | A bell that asks, hung in the town where it all began | 19 |

Ids are `quest.main.05` to `quest.main.20`. In each shard region: the first quest meets the keeper and shows what the silence did there, the second goes down a dungeon and finds Odile's note, the third wins the shard and returns to the keeper.

**Until quest 7 is on main, let 8, 11 and 14 need `quest.main.04`.** Fernreach changes all three to 7 when it merges, or whoever merges after it.

## What each region writes
| Region | Keeper of the bell | Fact when the shard is held |
|---|---|---|
| Rustlands | `npc.tuff`, one of the quarryfolk | `told.tuff.shard` |
| Belltide | `npc.dorrit`, at Belltide Harbour | `told.dorrit.shard` |
| Whitehorn | `npc.hesper`, Hesper Lorne, at Last Lantern | `told.hesper.shard` |
| Fernreach | `npc.maud`, Maud Ashby of Amberfall, who rang the forest bell | `told.maud.clapper` |

- **A shard is a fact, not an item**, so it cannot be lost, sold or traded.
- The keeper says that they will come when the keep is stormed. They do: Tuff at the gate, Dorrit at the sewer, Hesper at the roof, Maud at the furnace. Copperhold places them there; keep their `nameKey` and `look`.
- **Odile's note**, one in each region, tied with a length of red rope in a ringer's hitch, which means "leave this be". In her voice: plain, warm, dry, in a hurry. Each must stand alone:
  - Fernreach: the bells were orders, and she rang them for thirty years without asking.
  - Rustlands: Vane asked her to ring the four together, very politely. Her second glove is here. The first was in Snapper Hollow.
  - Belltide: since the ringing stopped she hears something under the keep, answering.
  - Whitehorn: she is taking what is left of her rope and going to see what it is. If someone is following her, they should bring a friend with four legs.
- **Ames Tully**, a keepguard deserter, is met at the Fallen Giant in Fernreach and again at the Tollkeeper's House, where he knows the three ways in.
- **A letter from Vane**, one in each region, to whoever is in charge there. Courteous, exact, reasonable. He never threatens. It ends "Yours in good order, Vane". He is not cruel; he is frightened and tidy.
- Side quests are `quest.<region>.<word>`, six in each region, and need no main quest beyond the ones in their own region.

## How to write it
- The voice is Marrow Ford's: short lines, dry kindness, one odd true detail each. Read `data/text/en/quests_marrow.json` aloud first.
- Nobody dies on screen. The drowned of Belltide were lost long before, and are rung to rest. Beasts are calmed, driven off or put to rest. The keepguard are people kept in step by a small copper bell on the belt; when it breaks they sit down, confused, and go home.
- Bosses are not wicked. Each was given an order, or lost one.
- Odile, Bettany, Juniper, Dorrit, Maud and Hesper: she. Wick, Penn, Vane and Ames Tully: he. Tuff: it. Hob Tansy and Pim Arkwright: they.

## Levels and how much to build
Counted in ordinary creatures of the hero's level ([05-balance.md](05-balance.md)):

| | Worth | Hero's level |
|---|---|---|
| Marrow Ford (measured) | 175, and some roaming | 1 to 7 or 8 |
| Fernreach | 400 | 8 to 11 |
| First shard region | 400 | 11 to 14 |
| Second | 400 | 14 to 16 |
| Third | 400 | 16 to 18 |
| Copperhold | 250 | 18 to 20 |

For 400, places give about 26, quests 42, the boss 15 and taming 5. **The other 310 are fights: about 50 packs of four or five, a third of them with an elite**, and 12 to 15 of those packs inside the dungeon or dungeons. Spread them so that a road between two places meets one or two.

**Any order must be fair.** A pack takes `upTo` beside its `level`: it wakes at the level of the hero who comes near, never below `level` or above `upTo`. In the three shard regions:

| | Ordinary packs | Boss |
|---|---|---|
| Rustlands | `level` 10-13, `upTo` 16-17 | 13, `upTo` 18 |
| Belltide | `level` 12-14, `upTo` 17-18 | 14, `upTo` 18 |
| Whitehorn | `level` 13-15, `upTo` 18-19 | 15, `upTo` 20 |

Within a region, give the later places the higher numbers, so it still gets harder as you go.

## Keeping out of each other's way
Everything of a region goes in files of its own: `data/world/<region>`, `data/quests/<region>`, `data/enemies/<region>.json`, `data/loot/<region>.json`, `data/treasure/<region>.json`, `data/text/en/quests_<region>.json`, `data/text/en/enemies_<region>.json` and `Sim/World/<Region>Buildings.cs`. Region folders are `fernreach`, `rustlands`, `belltide`, `whitehorn`, `copperhold`.
