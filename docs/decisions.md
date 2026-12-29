# Decision log

Newest first. Each entry says what was decided and why.

- **2026-12-29. All sound is synthesised by `tools/audio`, and the finished OGG files are committed.** No outside samples means no licences to track, and the game and CI build without the audio tools. Listening is still needed: the checks measure sound, they do not judge it.
- **2026-12-29. Content JSON is built into the rules library.** The game, the tests and the server then always read the same `data/`.
- **2026-12-29. Flowers do not block.** A half-metre cube in the way at 13 m/s feels like a fault.
- **2026-12-29. The first field starts at level 9 with one rank of Saddle Strike**, so all four Warden skills and the LT rule can be tried at once.
- **2026-12-29. The repository uses SHA-256 object ids.** GitHub created it that way. Checkout actions older than v6.0.3 and .NET source link cannot read it, so the first is pinned newer and the second is off.

- **2026-12-29. No open licence yet.** An open licence cannot be withdrawn from copies already taken, so it is the owner's choice. Until then all rights are reserved.
- **2026-12-29. Pull requests are squash-merged once the checks pass.** Main must always play.
- **2026-12-29. Repository copies of the contracts and design documents are the true ones.** They came from the planning work and may be extended, not reshaped.
- **2026-12-29. Godot 4.8 .NET with an engine-free C# rules library.** Reasons in [design/02-engine-and-setup.md](design/02-engine-and-setup.md).
