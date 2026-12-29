#!/usr/bin/env bash
# Installs the .NET SDK, Godot and its export templates on Ubuntu 24.04. Pass --export to include the Windows templates.
set -euo pipefail
V=4.8-stable; TV=4.8.stable.mono
BASE=https://github.com/godotengine/godot-builds/releases/download/$V
DEST=${GODOT_HOME:-$HOME/godot}
SUDO=$([ "$(id -u)" = 0 ] || echo sudo)
command -v dotnet >/dev/null && dotnet --list-sdks | grep -q '^10\.' || { $SUDO apt-get update; $SUDO apt-get install -y dotnet-sdk-10.0; }
W=$(mktemp -d); trap 'rm -rf "$W"' EXIT
get() { curl -sSfL --retry 3 -o "$W/$1" "$BASE/$1"; (cd "$W" && grep " $1\$" SHA512-SUMS.txt | sha512sum -c -); }
curl -sSfL --retry 3 -o "$W/SHA512-SUMS.txt" "$BASE/SHA512-SUMS.txt"
if [ ! -x "$DEST/godot" ]; then
  get Godot_v${V}_mono_linux_x86_64.zip
  mkdir -p "$DEST"; unzip -qo "$W/Godot_v${V}_mono_linux_x86_64.zip" -d "$DEST"
  ln -sf "$DEST/Godot_v${V}_mono_linux_x86_64/Godot_v${V}_mono_linux.x86_64" "$DEST/godot"
fi
T=$HOME/.local/share/godot/export_templates/$TV
if [ "${1:-}" = --export ] && [ ! -f "$T/windows_release_x86_64.exe" ]; then
  get Godot_v${V}_mono_export_templates.tpz
  mkdir -p "$T"; unzip -qoj "$W/Godot_v${V}_mono_export_templates.tpz" 'templates/version.txt' 'templates/windows_*x86_64*' 'templates/linux_*x86_64' -d "$T"
fi
echo "Godot is at $DEST/godot"
