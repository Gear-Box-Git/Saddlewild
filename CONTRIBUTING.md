# Working on Saddlewild

1. Read [STATUS.md](STATUS.md) and the documents in [docs/design](docs/design).
2. Branch, keep the change focused, and open a pull request. Main must always play.
3. Run `dotnet test` and start the game before asking for a merge.
4. Rules go in `src/Saddlewild.Sim`, which never references Godot. Numbers for content and balance go in `data/`.
5. Avoid allocating memory in anything that runs every tick or for every chunk.
6. Record choices in [docs/decisions.md](docs/decisions.md) and outside parts in [docs/third-party.md](docs/third-party.md).

All art, sound, text and code must be original or licensed for this use. Do not copy from other games.
