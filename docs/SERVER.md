# Saddlewild server

Keeps a world open without anyone playing on this computer. You do not need it to play with friends: the game itself can let them in, from the Friends page of its menu.

## Start it
Open a terminal in this folder and type:

    saddlewild-server.exe --address 203.0.113.5

Put your own internet address in place of 203.0.113.5. Leave `--address` out if everyone is on your home network. The server prints an invite. Send it only to people you trust, since it holds that address. They paste it on the Friends page of the game.

The server does not ask your router for anything. Pass UDP port 28001 on to this computer yourself, in the router's settings, and allow it in the firewall if asked.

## While it runs
- `players` lists who is there.
- `remove name` sends someone home. They keep everything, and that character cannot return until the server is started again.
- `stop` closes the world. Everyone keeps what they earned.

## Choices
- `--key 4EA5-EFG` keeps the same key each time, so an old invite goes on working. Use a key the server has printed.
- `--port 28001` uses another port.
- `--seed 7` picks the land.

Players bring their own characters and take them home again. The server writes no files. Until it is stopped it remembers where each player stood. The game and the server must be the same version.

## Licences

The `licences` folder holds the licences of the parts made by others, such as the engine. By using this program you accept them. Everything else belongs to the makers of Saddlewild; all rights reserved.
