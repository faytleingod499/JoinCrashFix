# Join Crash Fix

A GDWeave mod for WEBFISHING that fixes a base-game crash in `steamclient64.dll` that happens at random around player joins. See [thunderstore/README.md](thunderstore/README.md) for what it does and why.

This mod was created with the assistance of AI.

## Building

- **GitHub:** every push runs the Build workflow (Actions tab). The first build of each version is saved as `releases/JoinCrashFix-<version>.zip`, and every run also has it as an artifact.
- **Windows:** run `build-windows.bat` (needs the .NET SDK 8 or newer and GDWeave installed). It writes `out\JoinCrashFix-<version>.zip`.

## Technical details

`SteamNetwork.gd` calls `Steam.connectP2P(player_id, VIRTUAL_PORT, [])`. GodotSteam's `connectP2P` converts the options with `options.size() * 16` bytes, then calls `ISteamNetworkingSockets::ConnectP2P` with `nOptions` hard-coded to 8 (`sizeof(Array)`). Steam then walks 8 `SteamNetworkingConfigValue_t` entries (16 bytes each) looking for `LocalVirtualPort` and reads past the allocation. The patch (`source/JoinCrashFix/Mod.cs`) rewrites the `[]` tokens into 8 entries of `[24, 1, 10000]` (`k_ESteamNetworkingConfig_TimeoutInitial`, Int32, 10000 ms). It only touches the exact vanilla form and logs a warning if it can't find it.
