#!/usr/bin/env bash
set -euo pipefail
cd -- "$(dirname -- "$0")"
game_path="$(cd -- "${ATT_GAME_PATH:?Set ATT_GAME_PATH to the A Township Tale server directory}" && pwd)"
bash build.sh
mkdir -p bin/tests
mcs -sdk:4.7.2 -out:bin/tests/Verify.exe \
  -r:"$game_path/MelonLoader/net35/MelonLoader.dll" \
  -r:"$game_path/MelonLoader/net35/0Harmony.dll" \
  tests/Verify.cs
MONO_PATH="$game_path/MelonLoader/net35" mono bin/tests/Verify.exe \
  "$PWD/bin/EncounterBoost.dll" "$game_path"
