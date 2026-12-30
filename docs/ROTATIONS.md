# Rotations

Tireless Combat has its own rotations for these jobs. All others, and the detailed mode of every job, still play those of Wrath Combo. Under "Rotations" in the window you can switch the simple mode back to Wrath Combo at any time.

| Job | Levels | Checked with patch |
|---|---|---|
| Lancer, Dragoon | 1 to 100 | 7.58 |
| Gladiator, Paladin | 1 to 100 | 7.58 |

There is no opener of its own yet: the first burst follows the same rules as all others.

## How they are compared

`TirelessCombat.Simulator` plays both against enemies made of numbers. The opponent is the simple mode of Wrath Combo, in its own code, as it comes after installing. Both get the same enemies, the same friends and the same 24 kinds of luck.

What the simulator does **not** know: bosses that jump away, mechanics that make you walk, food, equipment, skill speed, lag, and attacks from the wrong side. So small differences mean nothing. Below 0.3 % both are as good as the same.

It is all calculated. Nothing of this was measured in the game.

```
dotnet run -c Release --project TirelessCombat.Simulator -- dragoon 53,100
dotnet run -c Release --project TirelessCombat.Simulator -- paladin
dotnet run -c Release --project TirelessCombat.Simulator -- tank 53
```

## Dragoon

Own damage in a second, compared with Wrath Combo, in percent. More than 0 is better.

| Level | Weak enemies, one by one | One enemy, 45 s | Boss, 3 min | Boss, 7 min | Groups of 2 | Groups of 3 | Groups of 5 |
|---|---:|---:|---:|---:|---:|---:|---:|
| 1 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 6 | -0.1 | 0.0 | 0.0 | 0.0 | +0.3 | +0.2 | +0.2 |
| 15 | -0.1 | 0.0 | 0.0 | 0.0 | +0.3 | +0.2 | +0.2 |
| 18 | +0.2 | +1.2 | +0.8 | +0.3 | +0.5 | +0.9 | +0.4 |
| 26 | +2.3 | +1.5 | +1.6 | +1.5 | +1.4 | +0.5 | +1.3 |
| 30 | +2.2 | +1.6 | +1.4 | +1.4 | +1.0 | +0.4 | +1.5 |
| 38 | +2.6 | +1.6 | +1.4 | +1.4 | +1.0 | +0.4 | +1.5 |
| 40 | +2.6 | +1.6 | +1.4 | +1.4 | +1.0 | +0.6 | +0.6 |
| 45 | +2.6 | +1.6 | +1.4 | +1.4 | +1.0 | +0.6 | +0.6 |
| 50 | +1.9 | +2.9 | +1.9 | +0.8 | +5.8 | +0.8 | +0.7 |
| 53 | +1.2 | +2.5 | +1.9 | +0.8 | +6.1 | +1.3 | +0.6 |
| 54 | +1.7 | +2.3 | +1.8 | +0.7 | +5.9 | +1.4 | +0.3 |
| 58 | +3.9 | +0.6 | +0.1 | +0.1 | +2.4 | +0.6 | -0.7 |
| 60 | +9.0 | +0.4 | +0.1 | +0.1 | +2.4 | +1.3 | -0.8 |
| 64 | +2.4 | 0.0 | +0.1 | +0.2 | +2.7 | +0.8 | -0.2 |
| 68 | -0.4 | 0.0 | 0.0 | +0.2 | +2.3 | +1.6 | -0.5 |
| 70 | +0.6 | +0.3 | -0.1 | +0.1 | +2.3 | +1.0 | +0.1 |
| 76 | +0.4 | +0.4 | -0.1 | 0.0 | +1.9 | +1.0 | +0.4 |
| 80 | +0.6 | +0.4 | +0.1 | +0.1 | 0.0 | +1.5 | +0.3 |
| 86 | -0.1 | +0.2 | +0.1 | 0.0 | +0.6 | +1.8 | +0.4 |
| 88 | -1.7 | +0.3 | +0.1 | +0.1 | +1.0 | +1.1 | +0.2 |
| 90 | -0.3 | +0.2 | +0.2 | +0.1 | -0.6 | +1.7 | -0.5 |
| 92 | +0.2 | +0.2 | +0.1 | +0.1 | +0.1 | +2.6 | -0.8 |
| 94 | +1.2 | +0.5 | +0.1 | +0.2 | -0.1 | +2.1 | -0.6 |
| 96 | +1.6 | +0.5 | +0.1 | +0.1 | -0.4 | +2.2 | -0.6 |
| 100 | +2.6 | +0.5 | +0.1 | +0.2 | -1.1 | +7.3 | -0.9 |

Better in every kind of fight from level 26 to 54. From 58 on bosses are about the same, and groups of 5 are often a little worse.

**Where it is worse:**

- Weak enemies: level 68 (-0.4 %), level 88 (-1.7 %), level 90 (-0.3 %)
- Groups of 2: level 90 (-0.6 %), level 96 (-0.4 %), level 100 (-1.1 %)
- Groups of 5: level 58 (-0.7 %), level 60 (-0.8 %), level 68 (-0.5 %), level 90 (-0.5 %), level 92 (-0.8 %), level 94 (-0.6 %), level 96 (-0.6 %), level 100 (-0.9 %)

## Paladin

| Level | Weak enemies, one by one | One enemy, 45 s | Boss, 3 min | Boss, 7 min | Groups of 2 | Groups of 3 | Groups of 5 |
|---|---:|---:|---:|---:|---:|---:|---:|
| 1 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 6 | +1.3 | 0.0 | +0.2 | +0.1 | +12.3 | +3.5 | +0.7 |
| 15 | +1.3 | 0.0 | +0.2 | +0.1 | +12.3 | +3.5 | +0.7 |
| 18 | +1.3 | 0.0 | +0.2 | +0.1 | +12.3 | +3.5 | +0.7 |
| 26 | +1.2 | 0.0 | +0.2 | +0.1 | +0.4 | +1.0 | 0.0 |
| 30 | +2.8 | +1.3 | +0.3 | +0.2 | +1.0 | +1.1 | -0.4 |
| 38 | +2.8 | +1.3 | +0.3 | +0.2 | +1.0 | +1.1 | -0.4 |
| 40 | +2.8 | +1.3 | +0.3 | +0.2 | +23.7 | +4.9 | +2.3 |
| 45 | +2.8 | +1.3 | +0.3 | +0.2 | +23.7 | +4.9 | +2.3 |
| 50 | +3.7 | +3.4 | +0.6 | +0.2 | +22.0 | +3.5 | +2.5 |
| 53 | +3.7 | +3.4 | +0.6 | +0.2 | +22.0 | +3.6 | +2.5 |
| 54 | +11.1 | +4.1 | +0.7 | +0.2 | +18.7 | +5.1 | +1.9 |
| 58 | +11.1 | +4.1 | +0.7 | +0.2 | +18.7 | +5.1 | +1.9 |
| 60 | +9.9 | +3.8 | +0.7 | +0.2 | +16.7 | +5.0 | +1.9 |
| 64 | +4.5 | +0.1 | -0.1 | -0.1 | +8.3 | +4.6 | +2.1 |
| 68 | +6.9 | +0.5 | +0.4 | 0.0 | +5.1 | +1.6 | +2.7 |
| 70 | +6.9 | +0.5 | +0.4 | 0.0 | +5.1 | +1.6 | +2.7 |
| 76 | +6.1 | +0.5 | +0.2 | +0.1 | +11.0 | +3.7 | +1.4 |
| 80 | +4.5 | +0.5 | +0.3 | 0.0 | +9.8 | +4.0 | +1.7 |
| 86 | +6.5 | +1.2 | +0.3 | 0.0 | +5.7 | +2.6 | +2.3 |
| 88 | +6.5 | +1.2 | +0.3 | 0.0 | +5.7 | +2.6 | +2.3 |
| 90 | +5.0 | +1.3 | +0.3 | 0.0 | +1.6 | +2.2 | +1.6 |
| 92 | +5.0 | +1.3 | +0.3 | 0.0 | +1.6 | +2.2 | +1.6 |
| 94 | +5.7 | +0.8 | +0.3 | 0.0 | -1.5 | +0.5 | +1.0 |
| 96 | +5.1 | +0.8 | +0.2 | 0.0 | -1.1 | +1.4 | +1.9 |
| 100 | +4.2 | -0.1 | +0.3 | 0.0 | +0.4 | +0.9 | +0.9 |

Better nearly everywhere against weak enemies and groups. For bosses it is about the same at every level. A part of the lead against 2 enemies comes from the number of enemies from which a group is hit all at once: Wrath Combo comes with 3 for every job and level, here it is 2 where that is better.

**Where it is worse:**

- Groups of 2: level 94 (-1.5 %), level 96 (-1.1 %)
- Groups of 5: level 30 (-0.4 %), level 38 (-0.4 %)

## Defence of the paladin

Health that is lost in a fight (1 is a full health bar), the lowest health, and how often the tank died in 24 runs. How hard the enemies hit and how much is healed is made up, the same for both. The groups come in four waves.

| Level | Enemies | Old: lost | Ours: lost | Old: lowest | Ours: lowest | Old: deaths | Ours: deaths |
|---|---|---:|---:|---:|---:|---:|---:|
| 15 | 1 | 1.76 | 1.61 | dead | 7% | 8 | 0 |
| 15 | 2 | 5.85 | 5.79 | dead | dead | 24 | 24 |
| 15 | 3 | 7.46 | 7.41 | dead | dead | 7 | 6 |
| 15 | 5 | 12.07 | 12.03 | dead | dead | 41 | 40 |
| 30 | 1 | 1.74 | 1.58 | dead | 7% | 6 | 0 |
| 30 | 2 | 5.82 | 5.31 | dead | 8% | 22 | 0 |
| 30 | 3 | 8.05 | 7.83 | dead | dead | 15 | 6 |
| 30 | 5 | 13.14 | 13.00 | dead | dead | 41 | 29 |
| 38 | 1 | 1.68 | 1.35 | dead | 33% | 2 | 0 |
| 38 | 2 | 5.63 | 4.94 | dead | 25% | 9 | 0 |
| 38 | 3 | 7.81 | 6.96 | dead | 36% | 3 | 0 |
| 38 | 5 | 12.23 | 11.89 | dead | 1% | 2 | 0 |
| 45 | 1 | 1.68 | 1.35 | dead | 33% | 2 | 0 |
| 45 | 2 | 5.63 | 5.00 | dead | 1% | 9 | 0 |
| 45 | 3 | 6.84 | 6.08 | 8% | 33% | 0 | 0 |
| 45 | 5 | 10.10 | 9.85 | 15% | 15% | 0 | 0 |
| 53 | 1 | 1.61 | 1.32 | 16% | 36% | 0 | 0 |
| 53 | 2 | 5.27 | 4.67 | dead | 31% | 1 | 0 |
| 53 | 3 | 6.47 | 5.82 | 21% | 39% | 0 | 0 |
| 53 | 5 | 8.97 | 9.26 | 21% | 33% | 0 | 0 |
| 60 | 1 | 1.59 | 1.29 | 16% | 37% | 0 | 0 |
| 60 | 2 | 5.19 | 4.65 | 13% | 34% | 0 | 0 |
| 60 | 3 | 6.61 | 5.89 | 29% | 40% | 0 | 0 |
| 60 | 5 | 9.29 | 9.54 | 26% | 31% | 0 | 0 |
| 74 | 1 | 1.50 | 1.27 | 17% | 32% | 0 | 0 |
| 74 | 2 | 5.17 | 4.63 | 14% | 33% | 0 | 0 |
| 74 | 3 | 6.50 | 5.79 | 26% | 41% | 0 | 0 |
| 74 | 5 | 9.12 | 9.37 | 26% | 37% | 0 | 0 |
| 82 | 1 | 1.48 | 1.24 | 17% | 36% | 0 | 0 |
| 82 | 2 | 5.08 | 4.54 | 16% | 32% | 0 | 0 |
| 82 | 3 | 6.31 | 5.58 | 43% | 53% | 0 | 0 |
| 82 | 5 | 8.94 | 9.17 | 40% | 47% | 0 | 0 |
| 92 | 1 | 1.48 | 1.18 | 17% | 40% | 0 | 0 |
| 92 | 2 | 4.91 | 4.27 | 16% | 27% | 0 | 0 |
| 92 | 3 | 6.19 | 5.39 | 41% | 51% | 0 | 0 |
| 92 | 5 | 8.72 | 8.92 | 36% | 44% | 0 | 0 |
| 100 | 1 | 1.42 | 1.17 | 17% | 40% | 0 | 0 |
| 100 | 2 | 4.87 | 4.25 | 17% | 33% | 0 | 0 |
| 100 | 3 | 6.12 | 5.44 | 38% | 42% | 0 | 0 |
| 100 | 5 | 8.70 | 8.78 | 33% | 43% | 0 | 0 |

One strong skill follows the other instead of several at once, nothing is used up on enemies that are almost dead, and the big ones wait until the pull has been gathered.

**Where it is worse:** against 5 enemies from level 53 on it loses a little more health in total. Wrath Combo uses Hallowed Ground at once in every such pull, which works once in seven minutes. Here it is saved for the moment when the tank would die, so the lowest health is still better.

Skills for allies (Cover, Intervention, Divine Veil, Clemency) aren't part of this comparison. Of these, Wrath Combo's simple mode only uses Divine Veil.

## Sources

**Dragoon**

- The Balance: leveling, basic guide, openers and questions (27 June 2026, patch 7.5)
- Guild Order: Dragoon guide (30 November 2026, patch 7.58)
- Official job guide, for levels, recast times and strength at level 100
- Consolegameswiki, for the strength below level 100
- Data of the game itself, through XIVAPI (patch 7.58)

Where they disagree, or say nothing:

- The Balance has Doom Spike before level 40 and Sonic Thrust before 62. The game says 40 and 62.
- The leveling page of The Balance still ends the combos of level 64 with Wheeling Thrust and Fang and Claw. It is Drakesbane since patch 7.0.
- The skill list of The Balance has other strengths for Spiral Blow, Stardiver and Starcross than the official guide. The official ones are used.
- No source names the strength of Drakesbane below level 86, of Wyrmwind Thrust below 94, and of Fang and Claw and Wheeling Thrust below 94. The simulator uses 380, 420 and 40 less than at 94.

**Paladin**

- The Balance: leveling, basic guide, openers and questions (17 December 2025, patch 7.4)
- Guild Order: Paladin guide (30 November 2026, patch 7.58)
- Official job guide, for levels, recast times and strength at level 100
- Consolegameswiki, for the strength below level 100
- Data of the game itself, through XIVAPI (patch 7.58)

Where they disagree, or say nothing:

- When to hit a group: the basic guide of The Balance says from 3 enemies on, its openers page says from 2 on up to level 93 and from 3 on after that. The numbers support the second, except from level 26 to 39, where 2 enemies are better hit one after the other.
- The Balance says nothing about levels 1 to 14. The numbers of the skills are used there.
- The strengths of Confiteor and its three blades below level 94 are the ones of patch 7.0.
