# Decision log

Newest first. Each entry says what was decided and why.

- **2026-12-29. A skill whose ranks do nothing yet takes no points.** Its tile says "Coming later". A point spent on nothing would feel like a fault. Whoever makes a rank count sets `works` in `data/progression/skills.json`.
- **2026-12-29. Taking a control that is in use swaps the two.** Nothing is ever left without a button by accident. Esc and the pad's menu button cannot be given away, so the menu can always be reached.
- **2026-12-29. One character for each class.** The start screen carries on with whoever was last played in the class you choose, so there is no list of saves to manage.
- **2026-12-29. The smithy is open from any menu until the town has a smith.** Then building cubes on a weapon may need a visit.
- **2026-12-29. A fallen player with a friend within 60 m waits 20 seconds to be helped up.** A friend holds the use button beside them for 2.5 seconds, and they rise with 40% health. Holding the same button while down goes to the campfire at once. With nobody near it takes three seconds, as it does alone.
- **2026-12-29. Creatures gain 60% health for each hero after the first, and hit no harder.** Less than a full share, so company always makes a fight shorter. It grows when a friend arrives during a fight, never shrinks until the fight is over, and keeps the part of the health that was left.
- **2026-12-29. Creatures notice the nearest hero, and turn to another when theirs falls.** Before, whoever joined last was always noticed first.
- **2026-12-29. A removed player keeps everything, and that character cannot return until the world is opened again.** This stops a nuisance, not a cheat: a new character would get in. Invite codes will be the real lock.
- **2026-12-29. A boss cannot be knocked about, but hard blows and walls topple it.** Rival: bosses that shrug everything off. Then the Warden's heavy skills and the Emberjack's charge would mean nothing against her. The gold line under her health shows how near she is.
- **2026-12-29. Each of Mother Snapper's attacks has its own answer: jump the wave, leave the marks, sidestep the rush, brace or dodge the bite and the tail.** All can be answered on foot or mounted. A scripted Warden of level 7 who answers most of them won 17 of 24 fights, and one who answers few usually loses.
- **2026-12-29. For players far away, a wave or a landing shot is judged by where they stood on their own screen, like a bite.** At 220 ms, twelve waves in twelve hit someone standing still and none hit someone who jumped.
- **2026-12-29. Snapper Hollow is open to the sky.** Rival: a closed cave. The camera sits several metres behind a mount, and low roofs would press it into the ground. Daylight also shows her warnings.
- **2026-12-29. Packs sleep until someone is within 115 m.** The valley would otherwise think for eighty creatures nobody can see.
- **2026-12-29. Leave her for long enough and she starts afresh, whole.** Otherwise she could be worn down over many deaths.
- **2026-12-29. A treasure chest is full for every player, once.** Rival: chests that refill, which turn exploring into a round to repeat. Its gear follows the hero's level within the levels of the place, so coming back later is not a waste.
- **2026-12-29. A weapon follows its owner's level, losing 4% for each level it is behind and never more than 20%.** Rival: power from the weapon's own level alone, as the brief's formula could be read. A weapon three levels old would then lose 29%, and one built cube by cube would be thrown away within the hour. Scrap tempers gear back up to its owner's level.
- **2026-12-29. Rarity adds at most 8% weapon damage. Rare gear and better also has one to three gifts, none of them plain damage.** With 40% from cubes as well, more would push kill times under the brief's 3 seconds.
- **2026-12-29. Every weapon takes 32 cubes, whatever its rarity.** The best part of the smithy should not wait for a lucky drop.
- **2026-12-29. Copper counts for the weapon, not for a charge or its fire.** Measured with 32 cubes of one kind and a scripted Warden, copper had beaten saddle gold even in the saddle (3.9 s a pack against 4.4 s). Now each has its place. On foot, a pack takes 15.7 s with none, 12.1 s with copper, 13.7 s with skysteel and 13.9 s with oak. Mounted, it takes 7.5 s with none, 4.4 s with saddle gold, 5.9 s with copper and 6.2 s with skysteel.
- **2026-12-29. Loot goes straight to the bag and is only shown flying there.** Rival: things lying on the ground. Those can be missed, lost to a disconnect or argued over.
- **2026-12-29. Removing a cube also returns any that hung only from it.** Refusing would make people take a build apart from the outside in.
- **2026-12-29. Quest state is worked out from facts, not stored.** Only that a quest was started and finished is remembered. So early kills count, order does not matter, and a changed quest cannot leave an old save stuck half-way through a step that no longer exists.
- **2026-12-29. People are content, not actors.** Each player sees them where their own story puts them, nobody can hurt or block them, and nothing about them is sent.
- **2026-12-29. Finding a place is worth about three fights.** Riding out to look should help a character grow, not only fighting.
- **2026-12-29. Taming is a test of keeping still, not of luck.** Each of the four trust parts asks something different: let it come closer, let it circle you, do not flinch when it rushes up, let it walk up openly. Moving loses only the part being won. Looking around is free, so nobody is punished for using the camera.
- **2026-12-29. Freeing a snared mount wins the first trust part.** The rescue then needs three peppers, and six grow within sight.
- **2026-12-29. A snared mount returns only for a player who has none.** In a party everyone gets their first mount, and nobody can farm them.
- **2026-12-29. Only a mount without its rider can be hurt.** In the saddle, blows still land on the rider, so riding is as dangerous as before. A beaten mount rests 15 seconds and returns whole.
- **2026-12-29. Corrections over a poor line are judged over twelve riders, not one.** Whether a single rider stayed under the limit depended on which fight the seed gave them: 3 of 12 went over it before taming was added.
- **2026-12-29. Each save is a new numbered file, never a rewrite of the old one.** The plan was one file with five backups moved along behind it. With numbered files there is no moment when a crash leaves nothing under the expected name. The newest five are kept, and the last one of each of the three play days before.
- **2026-12-29. A save from a newer game is refused, not replaced by an older copy.** Falling back would quietly lose what was done in the newer game.
- **2026-12-29. Removing a character moves its folder aside.** Erasing it could not be undone.
- **2026-12-29. The Reach is an island.** Cliffs and open water on every side end the world without a wall. All water, rivers included, shares one level, because the rules know a single water level.
- **2026-12-29. Roads are worked out, not drawn by hand.** The shortest set of roads joins every place that is not an isle, each no steeper than about 18 degrees along its line, so the whole mainland can be walked without a mount. Rivers are crossed at shallow fords.
- **2026-12-29. Distant land is the same land in bigger cubes.** Tiles of 1, 2 and 4 m cubes come from the same generator, trees and buildings included, so nothing in the distance can disagree with what is there.
- **2026-12-29. `FieldGenerator` stays for tests** that need land which never changes.
- **2026-12-29. Hits rewind up to 350 ms, not 200.** At a 150 ms ping a player sees creatures about 300 ms late once drawing delay and jitter are counted. Players never fight each other, so the longer reach costs nobody.
- **2026-12-29. A creature's hit on a distant player waits until their answer could have arrived.** Otherwise a dodge made in time on screen would still be bitten. The host's own player is judged at once.
- **2026-12-29. Clients run slightly ahead of the host and send input for a numbered tick.** Input then arrives in time instead of late, and replaying it gives the host's own numbers. Your hits show at once and the host confirms them; only the host may say a creature has fallen.
- **2026-12-29. Events are sent by their constructor, and both sides must have the same content and event list.** New events work online without network code. Two different builds refuse each other in plain words.

- **2026-12-29. All sound is synthesised by `tools/audio`, and the finished OGG files are committed.** No outside samples means no licences to track, and the game and CI build without the audio tools. Listening is still needed: the checks measure sound, they do not judge it.
- **2026-12-29. Riding: the animal runs where it faces.** Rival: velocity follows the stick and the body turns to match. Measured by `tools/Trials`: slalom 7.8 s against 9.3 s, a right-angle turn 0.47 s against 0.87 s keeping 82% of the speed against 69%, and the body faces 3.4° off its path against 6.2°. The rival was only quicker off the mark (0.62 s against 0.90 s).
- **2026-12-29. Left alone, the camera turns to the middle of a fight, and otherwise settles behind the mount.** Rivals: never turn, or always settle behind the mount. In 90 scripted seconds the nearest enemy was in view 65% of mounted fighting time at the gentle setting and 83% at the firm one, against 53% and 50% for the rivals. The cost is more turning (49° a second against 23°), so "Less camera motion" slows it to a third. These are measurements by a scripted player. How it feels needs a person.
- **2026-12-29. Trunks are brushed past.** Scripted riders were found pinned head-on against tree trunks. If there is room to one side, everyone now slides round.
- **2026-12-29. Swings turn to the enemy the player probably means.** Rival: swing exactly where the stick points. With the stick up to 40° off, 91% of swings hit against 87%, and a snapper falls in 3.8 s against 3.9 s. A small gain, but it never works against the player.
- **2026-12-29. Content JSON is built into the rules library.** The game, the tests and the server then always read the same `data/`.
- **2026-12-29. Flowers do not block.** A half-metre cube in the way at 13 m/s feels like a fault.
- **2026-12-29. The first field starts at level 9 with one rank of Saddle Strike**, so all four Warden skills and the LT rule can be tried at once.
- **2026-12-29. The repository uses SHA-256 object ids.** GitHub created it that way. Checkout actions older than v6.0.3 and .NET source link cannot read it, so the first is pinned newer and the second is off.

- **2026-12-29. No open licence yet.** An open licence cannot be withdrawn from copies already taken, so it is the owner's choice. Until then all rights are reserved.
- **2026-12-29. Pull requests are squash-merged once the checks pass.** Main must always play.
- **2026-12-29. Repository copies of the contracts and design documents are the true ones.** They came from the planning work and may be extended, not reshaped.
- **2026-12-29. Godot 4.8 .NET with an engine-free C# rules library.** Reasons in [design/02-engine-and-setup.md](design/02-engine-and-setup.md).
