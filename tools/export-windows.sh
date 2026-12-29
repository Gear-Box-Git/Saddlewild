#!/usr/bin/env bash
# Exports the Windows build to out/windows and fails if the C# code was left out.
set -euo pipefail
cd "$(dirname "$0")/.."
GODOT=${GODOT:-godot}
rm -rf out/windows; mkdir -p out/windows
dotnet build -v q --nologo game/Saddlewild.Game.sln
"$GODOT" --headless --path game --import
"$GODOT" --headless --path game --export-release windows
test -s out/windows/Saddlewild.exe
test -s out/windows/Saddlewild.pck
test -s out/windows/data_Saddlewild.Game_windows_x86_64/Saddlewild.Game.dll
test -s out/windows/data_Saddlewild.Game_windows_x86_64/Saddlewild.Sim.dll
GODOT="$GODOT" tools/licences/write.sh game out/windows
du -sh out/windows
