# POGMorePlayers

Add more players to pit of goblin servers

## Build

```powershell
dotnet build -c Debug
dotnet build -c Release
```

## Configuration

Open **MOD SETTINGS → POGMorePlayers** and set **Max Players** between 2 and 32. The value is saved to `UserData/ModManager/POGMorePlayers/config.json`; MelonPreferences is not used for this setting.

The limit is applied to both the Netcode host and the EOS lobby service. Recreate an existing public/private lobby after changing the value so its advertised member limit is refreshed. All joining players must use a compatible mod setup, and the host's machine/network must be able to handle the selected player count.

## Dependencies

- MelonLoader 0.7.3
- POG Config 1.1.1

## Mod details

- Project: POGMorePlayers
- Author: GlitchApotamus

