# Join Crash Fix

Fixes a bug in the base game that crashes WEBFISHING at random, usually a few seconds after someone joins your lobby. Windows shows it as a crash in `steamclient64.dll` (error 0xc0000005).

**This mod was created with the assistance of AI.**

## What goes wrong

When a player joins, the game opens a Steam connection to them with an empty list of settings. The game's Steam plugin (GodotSteam) has a bug: it always tells Steam that list has 8 settings in it. So Steam reads 8 settings from a list that is empty. Most of the time it just reads leftover junk and nothing happens. Once in a while the empty list sits at the very edge of the game's memory, and the game crashes.

It can hit anyone, but busy lobbies and long sessions hit it more often, because every join (and every reconnect attempt) is another roll of the dice.

## What this mod does

It gives the game 8 real settings to pass instead of the empty list, so every read lands on valid data. The setting used is Steam's "initial connection timeout", set to Steam's own default of 10 seconds, so connections behave exactly as before.

- Only affects your own game. Other players don't need it, and it works on any server or lobby.
- Doesn't change anything you can see or anything sent to other players.
- GDWeave's log says `[JoinCrashFix] connectP2P now gets 8 valid options` when it's working. If it says the fix is NOT active, the game or another mod changed that line. Please report it.

## Requirements

- GDWeave
