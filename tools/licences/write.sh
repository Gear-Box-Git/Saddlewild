#!/usr/bin/env bash
# Puts the licence of every part that ships into <folder>/licences. Usage: write.sh game|server <folder>
# The texts of the engine and of .NET come from the copies that were just built in, so they always match.
set -euo pipefail
HERE=$(cd "$(dirname "$0")" && pwd); KIND=$1; TO=$2/licences; GODOT=${GODOT:-godot}
rm -rf "$TO"; mkdir -p "$TO"; TO=$(cd "$TO" && pwd)
PACK=$(ls -d "${NUGET_PACKAGES:-$HOME/.nuget/packages}"/microsoft.netcore.app.runtime.win-x64/*/ | sort -V | tail -1)
cp "$PACK/LICENSE.TXT" "$TO/dotnet.txt"; cp "$PACK/THIRD-PARTY-NOTICES.TXT" "$TO/dotnet-parts.txt"
cp "$HERE/Microsoft .NET Library.txt" "$HERE/LiteNetLib.txt" "$TO/"
cp "$HERE/../../docs/third-party.md" "$TO/README.txt"
if [ "$KIND" = game ]; then
  cp "$HERE/../../game/ui/font/OFL.txt" "$TO/Fredoka.txt"
  "$GODOT" --headless --path "$HERE" --script res://godot.gd -- "$TO/godot.txt" >/dev/null
  grep -q "FreeType" "$TO/godot.txt"
fi
for f in "$TO"/*; do test -s "$f"; done
