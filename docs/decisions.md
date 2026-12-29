# Decision log

Newest first. Each entry says what was decided and why.

- **2026-12-29. Hits rewind up to 350 ms, not 200.** At a 150 ms ping a player sees creatures about 300 ms late once drawing delay and jitter are counted. Players never fight each other, so the longer reach costs nobody.
- **2026-12-29. A creature's hit on a distant player waits until their answer could have arrived.** Otherwise a dodge made in time on screen would still be bitten. The host's own player is judged at once.
- **2026-12-29. Clients run slightly ahead of the host and send input for a numbered tick.** Input then arrives in time instead of late, and replaying it gives the host's own numbers. Your hits show at once and the host confirms them; only the host may say a creature has fallen.
- **2026-12-29. Events are sent by their constructor, and both sides must have the same content and event list.** New events work online without network code. Two different builds refuse each other in plain words.

- **2026-12-29. All sound is synthesised by `tools/audio`, and the finished OGG files are committed.** No outside samples means no licences to track, and the game and CI build without the audio tools. Listening is still needed: the checks measure sound, they do not judge it.
- **2026-12-29. Content JSON is built into the rules library.** The game, the tests and the server then always read the same `data/`.
- **2026-12-29. Flowers do not block.** A half-metre cube in the way at 13 m/s feels like a fault.
- **2026-12-29. The first field starts at level 9 with one rank of Saddle Strike**, so all four Warden skills and the LT rule can be tried at once.
- **2026-12-29. The repository uses SHA-256 object ids.** GitHub created it that way. Checkout actions older than v6.0.3 and .NET source link cannot read it, so the first is pinned newer and the second is off.

- **2026-12-29. No open licence yet.** An open licence cannot be withdrawn from copies already taken, so it is the owner's choice. Until then all rights are reserved.
- **2026-12-29. Pull requests are squash-merged once the checks pass.** Main must always play.
- **2026-12-29. Repository copies of the contracts and design documents are the true ones.** They came from the planning work and may be extended, not reshaped.
- **2026-12-29. Godot 4.8 .NET with an engine-free C# rules library.** Reasons in [design/02-engine-and-setup.md](design/02-engine-and-setup.md).
