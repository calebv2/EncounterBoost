#!/usr/bin/env bash
set -euo pipefail
cd -- "$(dirname -- "$0")"
game_path="$(cd -- "${ATT_GAME_PATH:?Set ATT_GAME_PATH to the A Township Tale server directory}" && pwd)"
mkdir -p bin
mcs -sdk:4.7.2 -target:library -out:bin/EncounterBoost.dll \
  -r:"$game_path/MelonLoader/net35/0Harmony.dll" \
  -r:"$game_path/MelonLoader/net35/MelonLoader.dll" \
  -r:"$game_path/A Township Tale_Data/Managed/Root.Township.dll" \
  -r:"$game_path/A Township Tale_Data/Managed/UnityEngine.CoreModule.dll" \
  -r:"$game_path/A Township Tale_Data/Managed/Alta.Values.dll" \
  Properties/AssemblyInfo.cs EncounterBoost/*.cs
