# Network

## Try it
```
dotnet run -c Release --project src/Saddlewild.Server                                   # hosts on port 28001
dotnet run -c Release --project src/Saddlewild.Server -- --bad-line 28002 --ping 150 --jitter 20 --loss 2
dotnet run -c Release --project src/Saddlewild.Server -- --join 127.0.0.1:28002 --name Ada
```
The last one joins as a scripted player for 30 seconds and reports how it went. Type `players` or `stop` at the host. To host for people elsewhere, let UDP port 28001 through your router and firewall.

From the game: open the menu, Friends, then "Let friends join", or type a friend's address and choose "Join". The same from a command line, after `--`: `--host [port]`, `--join address`, `--name Ada`. For checks, `--bot` lets the scripted player play and `--for seconds [picture.jpg]` reports who was there and stops.

## Who decides what
The host runs the only real `SimWorld`. Clients send buttons, never positions, so there is nothing to forge about where they are. The one addition is `InputFrame.Facing`: which way and how far an attack on foot would lunge on the player's own screen. The host still limits the length. Without it, a creature that had died or been thrown on one side only made the lunge differ, and the player was dragged back.

| | Where it is worked out | What a player sees |
|---|---|---|
| Your hero and mount | Client guesses with the same rules, host decides | At once; corrected and eased if the guess was wrong |
| Your hits | Client shows them, host confirms | At once; the creature is thrown at once too |
| A creature falling, loot, experience | Host only | One round trip later |
| Everyone else | Host only | 100 ms in the past, along a path already known |

## How delay is hidden
- **Clock.** A client runs just far enough ahead that its input arrives before the host needs it. The host reports how early each arrived, and the client plays up to 5% fast or slow to stay there.
- **Replay.** Twenty times a second the host sends the exact state of your hero. The client goes back to it and plays the newer inputs again.
- **Your hits.** Each input says how far in the past creatures were drawn. While your hero acts, `LagPolicy` stands creatures where you saw them. Those you have just thrown are left where they are, because your screen threw them already.
- **Hits on you.** A creature's hit on a distant player is held until their dodge or brace could have arrived, then judged again.

## Messages
Little-endian, first byte is the kind (`Messages.cs`). Input goes unreliably with the last three repeated. Snapshots go unreliably, newest wins, under 980 bytes; if a crowd does not fit, near ones are sent more often. Everything that happens goes reliably and in order. Anything malformed drops the sender.

## Choices
Anything buttons cannot say, such as equipping an item, is an `IHeroCommand` record sent with `ISession.Do`. Systems read them from `SimContext.Commands` and must check them, because they come from another person's machine. At most 30 a second are handled. An `IPersonalEvent` is told only to the hero it is about; the host's own world still lists everyone's, so check whose it is before showing one.

## Characters
Players own their characters. A `JoinRequest` may bring a `CharacterSave`; the host reads it through `SaveFormats.Character`, refuses a damaged one or a second copy of someone already there, and puts it in the hero with `HeroSave.Apply`. This stops broken data, not cheating.

The host sends it back every 15 seconds, within 2 seconds of anything that would hurt to lose (`Autosave.Matters`: a level, a quest step, rare loot, a tamed mount), when the player asks to leave (`NetClient.Leave`, then keep stepping until the session ends) and when the world closes. `NetClient.Kept` says when, and `NetClient.Character` is the newest. If the connection drops, at most 15 seconds of ordinary fighting are lost. A host cannot change which character it is, their name, class, or where they stand at home.

In the game, `Online.Character` is who is being played. `Online.Finish` updates it whenever a world is left. A guest brings the character from the save files, and each one the host sends back is written there.

Quests run on the host only. A guest hears `FactRaised` and `TalkTurned` about their own hero, and their screens work the rest out from the facts. Everyone has their own progress.

`FriendSystem` runs on the host only. It lets a fallen hero wait for help (`Hero.DownLeft`, `Hero.Help`) and gives creatures more health for more heroes (`Enemy.Crowd`). The fallen hero is told both numbers. Others see only that they are down and how far the help has come, in the mood byte.

`NetHost.Dismiss(hero)` sends a guest home with their character. `NetHost.Guests` lists them. On the console server, type `remove name`.

`Hero.PartyLow` and `PartyHigh` hold the levels of the company near by. `CombatResolver` uses them to match levels, on both sides, so a guest's own hits show the right numbers at once.

## Trading
`TradeSystem` runs on the host. `AskToTrade` opens a table once both have sent it, `OfferItem` puts things on it, and `AgreeToTrade` names the version of the table agreed to. Each side hears `TradeAsked`, `TradeTable` after every change, and `TradeEnded`. After a trade the host sends both characters home at once, so a crash cannot leave a thing with both.

## Invites
`Invite` packs one or two IPv4 addresses, the port and `NetHost.Key` into letters and digits, with a check against typing mistakes. `UdpTransport.JoinBy` takes an invite, or an address with or without a key after it, tries every place at once and stays with the first to answer. In the game, `Doorway` asks the router (UPnP) and writes the invite. The console server prints one; give it `--address` for friends elsewhere, and `--key` to keep the same invite. It opens the same world as the story, by `Story.Open`. `docs/SERVER.md` is its manual and goes into the release. From the command line `--host` lets in anyone; add `--invite` to need one.

A host remembers where each guest stood until the world closes, so a dropped connection costs nothing but time.

## Joining
Hello (version, build stamp, name, class, key), Welcome (seed, terrain hash, time of day at the first tick; the weather follows from these), Ready (the client's own terrain hash), then the hero appears. A mismatch, or a full world, is refused in plain words.

## Not here yet
Invites have never been tried with a real home router.
