# Tireless Combat

A Dalamud plugin for FFXIV that fights for you, or puts a whole rotation on one button.

> **New, and not tested in the running game yet.** Everything that touches the game only compiles against the current Dalamud so far. Start at a training dummy.

This is the base so far. The rotations are still those of Wrath Combo. What comes next is in the [comparison list](docs/COMPARISON.md).

## What it does

- **Every combat job**, the base classes and the limited jobs: attacks, heals, shields, defensive skills, interrupts, cleansing and raising.
- **Automatic**, or **one button** for playing by hand. Against other players there is only the one-button mode.
- **Only one plugin presses buttons.** While Wrath Combo or Rotation Solver runs, or the rotation of a boss plugin is on, Tireless Combat waits and says why.
- **You decide.** The overview shows which plugin has control and since when, with a button to take it back. `/tcombat stop` stops everything at once.

## Commands

| | |
|---|---|
| `/tcombat` | opens the window |
| `/tcombat auto` | fights, or stops |
| `/tcombat stop` | stops at once, and takes control back from other plugins |
| `/tcombat drg` | opens the skills of a job, here Dragoon |

## What it works with

| Plugin | For |
|---|---|
| **Tireless Boss** | moves the character and knows the mechanics. It keeps its own rotations off while Tireless Combat fights |
| **Tireless**, **Tireless Duty** | let it fight for them |

Without Tireless Boss nobody walks up to the enemy for you yet.

## For other plugins

The calls have the names `TirelessCombat.*`. They are the same as those of Wrath Combo, with the same types and numbers: `IPCReady`, `RegisterForLease`, `RegisterForLeaseWithCallback`, `SetAutoRotationState`, `SetCurrentJobAutoRotationReady`, `SetAutoRotationConfigState`, `ReleaseControl` and the rest. They are also answered under `WrathCombo.*`, but only while Wrath Combo isn't installed.

- They may come in any order, and control stays after a change of the job.
- Control ends when your plugin gives it back or is unloaded.
- When the player takes control back, the next call answers `InvalidLease` (11), and registering answers null for two minutes.

## Your data

Nothing about your fights or about players leaves your computer.

## Build

With the .NET 10 SDK and Dalamud, either from XIVLauncher or in the folder `DALAMUD_HOME`:

```
dotnet build -c Release
dotnet test TirelessCombat.Core.Tests -c Release --no-build
```

## Credits

Tireless Combat started from [Wrath Combo](https://github.com/PunishXIV/WrathCombo) by Team Wrath and Puni.sh. All credits and licenses are in [CREDITS.md](CREDITS.md).
