# Tireless Combat

A Dalamud plugin for FFXIV that fights for you, or puts a whole rotation on one button.

> **New, and not tested in the running game yet.** Everything that touches the game only compiles against the current Dalamud so far. Start at a training dummy.

The choice of enemies, the automatic mode, the rotations of all 21 regular jobs and the healing are its own. Blue Mage, Beastmaster and the detailed settings of each job still play those of Wrath Combo. What comes next is in the [comparison list](docs/COMPARISON.md).

## What it does

- **Every combat job**, the base classes and the limited jobs: attacks, heals, shields, defensive skills, interrupts, cleansing and raising.
- **Automatic**, **one button** for playing by hand, or **only suggestions** in a small window. Against other players there is only the one-button mode.
- **Works right away.** A job without any chosen skills gets the simple mode the first time it fights.
- **Own rotations for all 21 regular jobs** and the classes before them, from level 1 to 100. How they compare with the old ones, and where they are worse, is in the [results](docs/ROTATIONS.md).
- **Heals by what is coming**, not only by current health: how fast health goes, hits that are announced, and heals already on the way. It gives up attacks only when it has to. This is for when it fights for you. The heal button you press yourself is still the one of Wrath Combo.
- **Says why** it chose a skill, and warns when a game patch has changed one of the skills.
- **Defends itself.** Tanks use one strong skill after the other instead of all at once, keep the tank stance on in duties, and protect allies.
- **Picks enemies by role.** Tanks take enemies off the others, everybody else helps the tank or protects allies, also in story fights. When one enemy dies, the next one follows at once.
- **Fights back**, also while you or another plugin choose the enemies.
- **Never pulls more** than what already fights, unless you allow it. Lists for enemies to attack first and never, and signs over enemies count.
- **Walks up to the enemy** with Tireless Navigation, when Tireless Boss doesn't do it.
- **Only one plugin presses buttons.** While Wrath Combo or Rotation Solver runs, or the rotation of a boss plugin is on, Tireless Combat waits and says why.
- **You decide.** The overview shows which plugin has control and since when, with a button to take it back. `/tcombat stop` stops everything at once.

## Commands

| | |
|---|---|
| `/tcombat` | opens the window |
| `/tcombat auto` | fights, or stops |
| `/tcombat stop` | stops at once, and takes control back from other plugins |
| `/tcombat enemies` | opens the page about whom to attack |
| `/tcombat first`, `/tcombat ignore` | puts the selected enemy on the list: always first, or never |
| `/tcombat drg` | opens the skills of a job, here Dragoon |

## What it works with

| Plugin | For |
|---|---|
| **Tireless Boss** | moves the character and knows the mechanics. It keeps its own rotations off while Tireless Combat fights |
| **Tireless Navigation** | walks up to an enemy that is out of reach, in a fight and only if nothing else moves the character |
| **Tireless**, **Tireless Duty** | let it fight for them |

Without both, nobody walks up to the enemy for you. The overview says so.

## For other plugins

The calls have the names `TirelessCombat.*`. They are the same as those of Wrath Combo, with the same types and numbers: `IPCReady`, `RegisterForLease`, `RegisterForLeaseWithCallback`, `SetAutoRotationState`, `SetCurrentJobAutoRotationReady`, `SetAutoRotationConfigState`, `ReleaseControl` and the rest. They are also answered under `WrathCombo.*`, but only while Wrath Combo isn't installed.

- They may come in any order, and control stays after a change of the job.
- Control ends when your plugin gives it back or is unloaded.
- When the player takes control back, the next call answers `InvalidLease` (11), and registering answers null for two minutes.

About the fight, only under `TirelessCombat.*`:

| Call | Answer |
|---|---|
| `IsFighting` → bool | true from the first hit until the fight is really over |
| `GetFightState` → int | 0 no fight yet, 1 fighting, 2 won, 3 the player died, 4 broken off |
| `GetFightsEnded` → int | goes up by one with every fight that ends |
| `FightOver` (int state, float seconds) | is sent when a fight is over |
| `GetTarget` → ulong | the enemy that is attacked, or 0 |
| `IsWalking` → bool | it walks up to an enemy by itself |
| `GetHoldReason` → int | why nothing is pressed: 0 it fights, 1 it is off, 2 other players, 3 another plugin fights, 4 the boss plugin fights |

`SetAutoRotationConfigState` also takes 100 for `DPSRotationMode` (1): the choice by role. Wrath Combo doesn't know that one.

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
