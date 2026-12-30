# Tireless Combat

A Dalamud plugin for FFXIV that fights for you, or puts a whole rotation on one button.

> **New, and not tested in the running game yet.** Everything that touches the game only compiles against the current Dalamud so far. Start at a training dummy.

The choice of enemies, the automatic mode, the rotations of all jobs and the healing are its own. The detailed settings of each job still play those of Wrath Combo. What comes next is in the [comparison list](docs/COMPARISON.md).

## What it does

- **Every combat job**, the base classes and the limited jobs: attacks, heals, shields, defensive skills, interrupts, cleansing and raising.
- **Automatic**, **one button** for playing by hand, or **only suggestions** in a small window. Against other players there is only the one-button mode.
- **Works right away.** A job without any chosen skills gets the simple mode the first time it fights.
- **Own rotations for every job** and the classes before them, from level 1 to 100, for Blue Mage to 80 and Beastmaster to 50. Blue Mage works with any set of spells. How they compare with the old ones, and where they are worse, is in the [results](docs/ROTATIONS.md).
- **Heals by what is coming**, not only by current health: how fast health goes, hits that are announced, and heals already on the way. It gives up attacks only when it has to. The heal buttons for playing by hand choose with the same rules. Only for Astrologian they are still those of Wrath Combo, because those were better in the simulator.
- **Says why** it chose a skill, and warns when a game patch has changed one of the skills.
- **Defends itself.** Tanks use one strong skill after the other instead of all at once, keep the tank stance on in duties, and protect allies.
- **Picks enemies by role.** Tanks take enemies off the others, everybody else helps the tank or protects allies, also in story fights. When one enemy dies, the next one follows at once.
- **Fights back**, also while you or another plugin choose the enemies.
- **Never pulls more** than what already fights, unless you allow it. Lists for enemies to attack first and never, and signs over enemies count.
- **Starts with the countdown** of your group, if you have selected an enemy: everything is ready, and the first hit comes right at the end.
- **Walks up to the enemy** with Tireless Navigation, when Tireless Boss doesn't do it.
- **Only one plugin presses buttons.** While Wrath Combo or Rotation Solver runs, or the rotation of a boss plugin is on, Tireless Combat waits and says why.
- **Plans the fight.** The burst waits a little when the boss is about to go away or to take more damage, or when your group bursts soon, but never so long that a use is lost. Tireless Boss tells what is coming, and what bosses did in earlier fights is remembered.
- **Learns from your fights**: how hard enemies hit, how long they live, and how your group does. Where a group has had a hard time, it heals earlier, defends more and pulls less. You can switch this off, and make it forget everything.
- **Checks pulls**: says whether your group can survive the next enemies, once it knows them, and doesn't pull more during a fight if it can't.
- **Reports after each fight**: idle time, wasted resources, missed burst, deaths, and the three things that cost the most, with a hint how to do better. This also works when you press the buttons.
- **Emergency button**: `/tcombat save` uses everything that keeps you and your group alive, for eight seconds.
- **Tank swaps**, **food**, **potions** and **limit break**, each only if you turn it on.
- **Only weakens** an enemy that a quest needs alive, down to the health you choose.
- **Try it out**: plays fights in numbers inside the window. It shows from how many enemies on it is better to hit all at once, what each skill brings, and what the next levels change.
- **Says what is wrong**: one line in the overview when nothing happens, and a list of the skills you haven't unlocked, with their quests and how much damage they would bring.
- **You decide.** The overview shows which plugin has control and since when, with a button to take it back. `/tcombat stop` stops everything at once.

## Commands

| | |
|---|---|
| `/tcombat` | opens the window |
| `/tcombat auto` | fights, or stops |
| `/tcombat stop` | stops at once, and takes control back from other plugins |
| `/tcombat enemies` | opens the page about whom to attack |
| `/tcombat save` | emergency: everything that keeps you and the group alive |
| `/tcombat swap` | changes places with the other tank |
| `/tcombat report` | opens the reports of the last fights |
| `/tcombat try` | opens the page for trying things out |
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
| `GetTrouble` → string | in one line why nothing happens, or empty |
| `CheckPull` → int | can the group survive the closest enemies: 0 nobody knows, 1 safe, 2 tight, 3 dangerous |
| `GetMaxPull` → int | how many enemies like these should work at once, or 0 if nobody knows |
| `IsGroupWeak` → bool | the group had a hard time in this place lately |
| `CallEmergency` | the same as `/tcombat save` |
| `SetSpared` (uint baseId, int percent) | this kind of enemy is only weakened, down to this percent of its health. 0 ends it |

`SetAutoRotationConfigState` also takes 100 for `DPSRotationMode` (1): the choice by role. Wrath Combo doesn't know that one.

## Your data

Nothing about your fights or about players leaves your computer. What it learns is in `learned.json` in the folder of its settings, without any names of players. Reports show the names of allies who died, and are gone when the plugin is closed.

## Build

With the .NET 10 SDK and Dalamud, either from XIVLauncher or in the folder `DALAMUD_HOME`:

```
dotnet build -c Release
dotnet test TirelessCombat.Core.Tests -c Release --no-build
```

## Credits

Tireless Combat started from [Wrath Combo](https://github.com/PunishXIV/WrathCombo) by Team Wrath and Puni.sh. All credits and licenses are in [CREDITS.md](CREDITS.md).
