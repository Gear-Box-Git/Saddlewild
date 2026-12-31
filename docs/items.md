# Items, loot and weapon cubes

| File in `src/Saddlewild.Sim/Items` | Holds |
|---|---|
| `Items.cs`, `ItemDefs.cs` | the records: items, slots, gifts, loot tables |
| `Inventory.cs` | one hero's bag, chest and worn gear, and every rule about them |
| `ItemOrders.cs` | what a player can ask for |
| `WeaponShape.cs` | which cells a weapon fills and where cubes may go |
| `HeroStats.cs` | what gear adds up to |
| `LootSystem.cs` | orders carried out, loot rolled and handed over |

## Using it
- **Read:** `hero.Items` has `Bag`, `Equipped`, `Chest`, `Worn(slot)` and `Count(id)`. `Version` goes up with every change. It is null for other players' heroes in a world you have joined; use `hero.Look` to draw their weapon.
- **Change, as a player:** ask `Items.WhyNot(order)` for a reason to show, then send the order with `ISession.Do(order)`. A joined player sees it at once, and the host has the last word.
- **Give, as a rule:** `LootSystem.Give(ctx, hero, id, count, at)` or `GiveTable(ctx, hero, table, level, at)`. It cannot fail: what does not fit goes to the chest.
- **Use up:** `hero.Items.Take(id, count)` returns false and changes nothing if there are too few.
- **Hit:** power comes from `hero.HitPower(source)`. After changing level or gear by hand, call `HeroStats.Refresh(hero)`.

## Kinds of weapon
`data/items/weapon_frames.json` has a row for each kind: the class that uses it, its attacks (`moves`, so `sword` uses `attack.sword.1` to `.3` and `.mounted`), the path it brings from level 10, and the space to keep clear for cubes. `Hero.Weapon` is the row of what a hero holds and `Hero.Path` the path that follows from it. Neither is saved or sent; both come from `Hero.Look` and the level. A new kind also needs a model, clips named after its moves, and items in `gear.json`.

## Cubes
A cube must touch the weapon or another cube that holds on to it, at most 4 cells out, and never where a hand, a bowstring or an arrow needs room. The weapon's own cells are read from its model in `game/models`, so a changed model changes the rules with it. Space to keep clear is in `data/items/weapon_frames.json`.

Each cube adds 1.25%, so a full weapon adds 40% whatever the mix.

| Cube | Adds |
|---|---|
| Skysteel | attack speed; a skill's wind-up and recovery, but not its active part |
| Copper | damage of the weapon itself |
| Oak | skills return sooner, and swinging slows you less |
| Saddle gold | damage from the saddle: swings, charge, fire and leaping off |

`dotnet run -c Release --project tools/Trials` compares the four.

## Loot
Tables are in `data/loot`. Gear always suits the hero who finds it. After three times the usual wait with none, the next roll gives a piece. By simulation, the 85 kills to level 5 give about 10 pieces and enough cubes to fill one weapon.

The bag and smithy screens are `game/ui/BagScreen.cs` and `game/ui/SmithyScreen.cs`. An icon is found by id: `gear.head.cap` looks for `head`, then `cap`, in `PixelIcons`.

## Treasure chests
Add a row to `data/treasure`: the place, metres east and south of its centre, which way the front faces, and a loot table. Or name a Chest spot instead of a place, and it stands there. `needs` names a fact, such as a boss beaten, without which it stays shut. No code is needed. A hero opens each chest once, remembered as the fact `opened.<chest>`, and other players still find it full. Its gear is of the hero's level, within the levels of the place. A test checks that every chest stands in the open. `TreasureSystem` has the rules, `game/play/TreasureView.cs` draws them.

## Cooking and crafting
A recipe is a row in `data/recipes`: where it is made (`Campfire` or `Smith`), what it makes, what it needs, and the level it opens at. No code is needed. Players ask with the order `Make`, and `Eat` for a meal. Cooking works within 12 m of the campfire a hero last reached, and a smith is any `Smith` spot, within 14 m. The page is `game/ui/CraftScreen.cs`; Interact at a campfire or a smith opens it.

- **Meals** are items with a `meal`: minutes, and shares of health, armour, potion healing and mount recovery. One at a time, never in a fight, and never damage. What is left of a meal is saved.
- **Gear** comes out at the maker's own level with the rarity and gifts in its row. It must cost more scrap than breaking it down returns; a test checks that.
- **Ingredients** grow in patches: `data/forage` says what, where and how many. `SimWorld.AddPatchesFromData` finds each plant open, dry ground. They grow back after 90 seconds. A new plant needs a row in `data/mounts/forage.json`, a model `forage.<name>`, an icon, and the texts `forage.<name>` and `forage.<name>.pick`.
- **Foraging**, in the skills menu, gives a 15% chance per rank of one more each time.

## Tack

Tack is gear for mounts: a saddle, a barding (coat) and a bell. It lies in the hero's bag like other gear, has a level and a rarity, and can be tempered or broken down. `MountRecord.Tack` holds the ids of the pieces a mount wears, and `Inventory.IsWorn` counts them. One piece of gear in seven is tack for a hero with a mount.

`data/items/tack.json` says what each piece does (`perks`: fractions, but armour in points) for a common piece of the hero's level, and which palette colours it changes. `MountCare.GearOf` adds up tack, bond and the Riding skills into `Mount.Gear`, which is sent to the rider so that both sides move the mount alike.

A mount's model needs three box groups for tack to show: `tack` (the saddle), `barding` and `bell`, with the palette names `saddle`, `saddle_dark`, `roll`, `roll_dark`, `buckle`, `barding`, `barding_dark` and `bell`. See `tools/models/emberjack.py`.
