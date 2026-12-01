# EncounterBoost

A MelonLoader mod for dedicated A Township Tale servers. It scales the population caps and spawn amounts for heart flowers and phantoms while preserving the game's spawn timers, biome rules, and phantom night behavior.

## Install and configure

1. Copy `EncounterBoost.dll` from the release into the server's `Mods` directory.
2. Start the server to generate `UserData/EncounterBoost.cfg`.
3. Edit the settings below and restart the server to apply them.

```ini
[EncounterBoost]
Enabled = true
HeartFlowerMultiplier = 10.0
GhostMultiplier = 9.0
```

These are the built-in defaults. Use a multiplier from 1 to 10. A value of 1 keeps the normal cap and spawn amounts for that population. `GhostMultiplier` controls phantoms. Actual spawn counts depend on eligible locations and loaded chunks. The server log records phantom population checks and how many entities are live.

## Build and test

Use Mono with the .NET Framework 4.7.2 reference assemblies and a local A Township Tale server installation with the MelonLoader `net35` assemblies.

```sh
export ATT_GAME_PATH="/path/to/server"
bash build.sh
bash test.sh
```

The mod builds to `bin/EncounterBoost.dll`.
