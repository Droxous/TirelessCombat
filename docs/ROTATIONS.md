# Rotations

Tireless Combat has its own rotations for these jobs. All others, and the detailed mode of every job, still play those of Wrath Combo. Under "Rotations" in the window you can switch the simple mode back to Wrath Combo at any time.

| Job | Levels | Checked with patch |
|---|---|---|
| Gladiator, Paladin | 1 to 100 | 7.58 |
| Marauder, Warrior | 1 to 100 | 7.58 |
| Dark Knight | 1 to 100 | 7.58 |
| Gunbreaker | 1 to 100 | 7.58 |
| Lancer, Dragoon | 1 to 100 | 7.58 |

There is no opener of its own yet: the first burst follows the same rules as all others.

## How they are compared

`TirelessCombat.Simulator` plays both against enemies made of numbers. The opponent is the simple mode of Wrath Combo, in its own code, as it comes after installing. Both get the same enemies, the same friends and the same 24 kinds of luck.

What the simulator does **not** know: bosses that jump away, food, equipment, skill speed, lag, the bursts of other players, and attacks from the wrong side. So small differences mean nothing. Below 0.3 % both are as good as the same.

Tanks are hit during these fights, because some of their skills need it. For the boss that makes you walk, the character walks for three of every fifteen seconds and stays in reach.

It is all calculated. Nothing of this was measured in the game.

The tests let a new version pass if it is on average not more than 0.2 % worse than Wrath Combo at each level, and in no single kind of fight more than 4 % worse. So "passed" doesn't mean "better everywhere". The tables and the lists below them tell where it isn't.

```
dotnet run -c Release --project TirelessCombat.Simulator -- dragoon 53,100
dotnet run -c Release --project TirelessCombat.Simulator -- paladin
dotnet run -c Release --project TirelessCombat.Simulator -- tank warrior 53
```

The tables show the own damage in a second, compared with Wrath Combo, in percent. More than 0 is better.

## Gladiator, Paladin

| Level | Weak enemies, one by one | One enemy, 45 s | Boss, 3 min | Boss, 7 min | Groups of 2 | Groups of 3 | Groups of 5 | Boss that makes you walk, 3 min |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 6 | +2.4 | 0.0 | +0.2 | +0.1 | +12.2 | +3.5 | +0.7 | +0.2 |
| 15 | +2.4 | 0.0 | +0.2 | +0.1 | +12.2 | +3.5 | +0.7 | +0.2 |
| 18 | +2.4 | 0.0 | +0.2 | +0.1 | +12.2 | +3.5 | +0.7 | +0.2 |
| 26 | +2.2 | 0.0 | +0.2 | +0.1 | +0.1 | +1.0 | +0.1 | +0.2 |
| 30 | +2.6 | +1.3 | +0.4 | +0.2 | +1.2 | +0.9 | -0.2 | +0.4 |
| 38 | +2.9 | +1.3 | +0.3 | +0.1 | +0.6 | +1.2 | -0.2 | +0.3 |
| 40 | +2.9 | +1.3 | +0.3 | +0.1 | +23.8 | +4.5 | +1.9 | +0.3 |
| 45 | +2.9 | +1.3 | +0.3 | +0.1 | +23.8 | +4.5 | +1.9 | +0.3 |
| 50 | +3.7 | +3.2 | +0.4 | -0.3 | +22.0 | +2.7 | +1.3 | +0.4 |
| 53 | +3.7 | +3.2 | +0.4 | -0.3 | +22.0 | +2.7 | +1.3 | +0.4 |
| 54 | +7.9 | +3.5 | +0.5 | -0.3 | +17.8 | +4.0 | +1.2 | +0.5 |
| 58 | +7.9 | +3.5 | +0.5 | -0.3 | +17.8 | +4.0 | +1.2 | +0.5 |
| 60 | +7.7 | +3.4 | +0.5 | -0.3 | +16.4 | +4.3 | +1.3 | +0.5 |
| 64 | +3.5 | +0.6 | -0.2 | -0.1 | +8.5 | +3.6 | +1.6 | -0.2 |
| 68 | +6.1 | +0.7 | +0.3 | +0.1 | +5.0 | +1.5 | +2.4 | +0.2 |
| 70 | +6.1 | +0.7 | +0.3 | +0.1 | +5.0 | +1.5 | +2.4 | +0.2 |
| 76 | +7.0 | +0.5 | +0.3 | +0.1 | +10.7 | +3.9 | +1.1 | +0.2 |
| 80 | +7.5 | +0.5 | +0.2 | +0.1 | +9.9 | +3.3 | +0.8 | +0.1 |
| 86 | +8.6 | +1.3 | +0.2 | +0.1 | +4.9 | +2.0 | +1.6 | +0.1 |
| 88 | +8.6 | +1.3 | +0.2 | +0.1 | +4.9 | +2.0 | +1.6 | +0.1 |
| 90 | +7.5 | +1.4 | +0.2 | 0.0 | +1.5 | +2.8 | +1.7 | 0.0 |
| 92 | +7.5 | +1.4 | +0.2 | 0.0 | +1.5 | +2.8 | +1.7 | 0.0 |
| 94 | +7.0 | +0.8 | +0.1 | 0.0 | -2.7 | +0.2 | +1.8 | 0.0 |
| 96 | +8.1 | +0.9 | 0.0 | 0.0 | -1.9 | +1.0 | +2.4 | -0.1 |
| 100 | +6.1 | -0.1 | +0.1 | 0.0 | -0.5 | +0.1 | +0.4 | 0.0 |

Better nearly everywhere against weak enemies and groups. For bosses it is about the same at every level. A part of the lead against 2 enemies comes from the number of enemies from which a group is hit all at once: Wrath Combo comes with 3 for every job and level, here it is 2 where that is better.

**Where it is worse:**

- Boss, 7 min: level 50 (-0.3 %), 53 (-0.3 %), 54 (-0.3 %), 58 (-0.3 %), 60 (-0.3 %)
- Groups of 2: level 94 (-2.7 %), 96 (-1.9 %), 100 (-0.5 %)

## Marauder, Warrior

| Level | Weak enemies, one by one | One enemy, 45 s | Boss, 3 min | Boss, 7 min | Groups of 2 | Groups of 3 | Groups of 5 | Boss that makes you walk, 3 min |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 6 | +1.3 | 0.0 | 0.0 | 0.0 | 0.0 | -0.1 | -0.1 | 0.0 |
| 15 | +1.2 | 0.0 | 0.0 | 0.0 | +6.8 | +1.9 | +0.5 | 0.0 |
| 18 | +1.2 | 0.0 | 0.0 | 0.0 | +6.8 | +1.9 | +0.5 | 0.0 |
| 26 | -0.2 | 0.0 | 0.0 | 0.0 | 0.0 | -0.3 | 0.0 | 0.0 |
| 30 | -0.2 | 0.0 | 0.0 | 0.0 | 0.0 | -0.3 | 0.0 | 0.0 |
| 38 | -0.7 | -0.5 | -0.1 | +0.3 | -0.1 | -0.6 | 0.0 | -0.1 |
| 40 | -1.1 | +5.8 | +4.2 | +4.4 | -0.5 | +0.1 | +0.2 | +4.2 |
| 45 | -1.1 | +5.8 | +4.2 | +4.4 | -0.5 | +0.3 | +0.2 | +4.2 |
| 50 | -1.6 | 0.0 | +0.5 | +0.8 | -0.1 | +1.3 | +1.9 | +0.5 |
| 53 | -1.6 | 0.0 | +0.5 | +0.8 | -0.2 | +1.3 | +1.8 | +0.5 |
| 54 | +2.7 | 0.0 | +2.8 | +3.3 | +0.9 | -0.6 | +2.5 | +2.8 |
| 58 | +2.5 | 0.0 | +2.9 | +3.3 | +0.9 | -0.9 | +2.5 | +2.9 |
| 60 | +2.5 | 0.0 | +2.9 | +3.4 | +1.0 | +0.2 | +0.1 | +2.9 |
| 64 | +3.9 | +1.9 | +2.9 | +3.2 | +2.2 | +0.6 | +0.2 | +2.8 |
| 68 | +3.8 | +0.9 | +2.4 | +3.4 | +0.9 | +1.0 | +0.1 | +2.4 |
| 70 | +1.4 | +3.0 | +0.4 | +0.3 | -0.6 | -0.2 | +0.4 | +0.4 |
| 76 | -0.1 | +2.1 | +0.5 | +0.2 | +0.1 | -0.1 | -1.1 | +0.5 |
| 80 | +3.6 | +3.9 | +0.5 | +0.2 | -0.5 | -0.3 | -0.2 | +0.5 |
| 86 | +2.6 | +3.8 | +0.4 | +0.1 | -0.7 | +0.3 | -0.3 | +0.4 |
| 88 | +3.3 | +4.5 | +0.4 | +0.2 | -0.9 | +0.4 | -0.6 | +0.4 |
| 90 | -0.3 | +7.2 | +0.5 | +0.1 | +0.2 | -0.1 | +0.2 | +0.6 |
| 92 | -0.3 | +7.2 | +0.5 | +0.1 | +0.2 | -0.1 | +0.2 | +0.6 |
| 94 | -1.8 | +6.5 | +0.5 | +0.1 | +0.1 | -0.7 | -1.5 | +0.5 |
| 96 | -2.1 | +6.9 | +0.5 | +0.1 | +0.9 | -0.2 | +0.3 | +0.5 |
| 100 | -1.3 | +6.0 | +0.3 | +0.2 | +0.2 | +1.7 | -0.9 | +0.3 |

About the same as Wrath Combo at most levels, and better in short fights with one enemy. Weak enemies one by one are the weak side: several levels are 1 to 2 % worse there.

**Where it is worse:**

- Weak enemies, one by one: level 38 (-0.7 %), 40 (-1.1 %), 45 (-1.1 %), 50 (-1.6 %), 53 (-1.6 %), 90 (-0.3 %), 92 (-0.3 %), 94 (-1.8 %), 96 (-2.1 %), 100 (-1.3 %)
- One enemy, 45 s: level 38 (-0.5 %)
- Groups of 2: level 40 (-0.5 %), 45 (-0.5 %), 70 (-0.6 %), 80 (-0.5 %), 86 (-0.7 %), 88 (-0.9 %)
- Groups of 3: level 26 (-0.3 %), 30 (-0.3 %), 38 (-0.6 %), 54 (-0.6 %), 58 (-0.9 %), 80 (-0.3 %), 94 (-0.7 %)
- Groups of 5: level 76 (-1.1 %), 86 (-0.3 %), 88 (-0.6 %), 94 (-1.5 %), 100 (-0.9 %)

## Dark Knight

| Level | Weak enemies, one by one | One enemy, 45 s | Boss, 3 min | Boss, 7 min | Groups of 2 | Groups of 3 | Groups of 5 | Boss that makes you walk, 3 min |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 6 | 0.0 | 0.0 | 0.0 | 0.0 | +15.2 | +2.4 | +0.5 | 0.0 |
| 15 | 0.0 | 0.0 | 0.0 | 0.0 | +15.2 | +2.4 | +0.5 | 0.0 |
| 18 | 0.0 | 0.0 | 0.0 | 0.0 | +15.2 | +2.4 | +0.5 | 0.0 |
| 26 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 30 | +5.0 | +5.6 | +1.4 | +0.6 | +4.5 | +1.6 | -0.7 | +1.4 |
| 38 | +2.6 | +2.6 | +0.7 | +0.3 | +1.5 | +1.0 | -0.3 | +0.7 |
| 40 | +7.2 | +3.0 | +1.4 | +0.5 | +8.6 | -0.4 | +1.0 | +1.4 |
| 45 | +7.2 | +3.0 | +1.4 | +0.5 | +8.6 | -0.4 | +1.0 | +1.4 |
| 50 | +7.2 | +3.0 | +1.4 | +0.5 | +8.6 | -0.4 | +1.0 | +1.4 |
| 53 | +6.3 | +2.7 | +1.3 | +0.3 | +8.8 | -0.7 | +2.4 | +1.3 |
| 54 | +6.3 | +2.7 | +1.3 | +0.3 | +8.8 | -0.7 | +2.4 | +1.3 |
| 58 | +16.5 | +8.3 | +5.3 | +4.0 | +16.4 | +7.3 | +10.7 | +5.3 |
| 60 | +11.7 | +4.2 | +1.0 | +0.2 | +7.9 | +3.2 | +7.9 | +1.0 |
| 64 | +13.0 | +5.3 | +2.2 | +0.6 | +7.6 | +3.8 | +7.7 | +2.2 |
| 68 | +17.2 | +4.6 | +2.5 | +0.7 | +6.6 | +2.9 | +7.4 | +2.5 |
| 70 | +18.7 | +6.8 | +2.4 | +0.6 | +10.3 | +5.0 | +9.2 | +2.4 |
| 76 | +26.7 | +8.6 | +2.6 | +0.8 | +12.3 | +8.2 | +10.0 | +2.6 |
| 80 | +18.8 | +11.9 | +2.4 | +1.3 | +13.6 | +12.7 | +12.0 | +2.4 |
| 86 | +18.4 | +10.4 | +2.7 | +1.2 | +9.8 | +11.4 | +13.3 | +2.7 |
| 88 | +19.8 | +11.4 | +2.5 | +1.2 | +9.7 | +13.3 | +12.8 | +2.5 |
| 90 | +30.4 | +16.2 | +2.7 | +1.3 | +12.5 | +9.1 | +11.3 | +2.7 |
| 92 | +30.4 | +16.2 | +2.7 | +1.3 | +12.5 | +9.1 | +11.3 | +2.7 |
| 94 | +21.5 | +9.3 | +2.3 | +1.1 | +8.6 | +11.7 | +10.6 | +2.3 |
| 96 | +21.8 | +9.9 | +2.3 | +1.1 | +8.2 | +11.6 | +10.4 | +2.3 |
| 100 | +19.3 | +15.3 | +2.3 | +1.3 | +9.9 | +10.6 | +9.7 | +2.3 |

Better against weak enemies and groups at most levels. For bosses it is a little better or the same. From level 74 on a part of this lead is paid for with safety, see the defence below.

**Where it is worse:**

- Groups of 3: level 40 (-0.4 %), 45 (-0.4 %), 50 (-0.4 %), 53 (-0.7 %), 54 (-0.7 %)
- Groups of 5: level 30 (-0.7 %), 38 (-0.3 %)

## Gunbreaker

| Level | Weak enemies, one by one | One enemy, 45 s | Boss, 3 min | Boss, 7 min | Groups of 2 | Groups of 3 | Groups of 5 | Boss that makes you walk, 3 min |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 6 | +10.6 | +9.8 | +7.2 | +6.9 | +8.4 | +7.4 | +6.5 | +7.2 |
| 15 | +10.6 | +9.8 | +7.2 | +6.9 | +8.4 | +7.2 | +8.1 | +7.2 |
| 18 | +29.0 | +24.9 | +16.2 | +15.6 | +18.5 | +13.6 | +11.8 | +16.2 |
| 26 | +26.9 | +22.8 | +15.4 | +14.8 | +17.4 | +13.6 | +10.8 | +15.4 |
| 30 | -0.2 | +3.3 | +0.3 | +0.1 | +0.7 | +5.2 | +9.8 | +0.3 |
| 38 | -0.2 | +3.3 | +0.3 | +0.1 | +0.7 | +5.2 | +9.8 | +0.3 |
| 40 | -0.2 | +3.3 | +0.3 | +0.1 | +4.4 | +11.7 | +21.9 | +0.3 |
| 45 | -0.2 | +3.3 | +0.3 | +0.1 | +4.4 | +11.7 | +22.1 | +0.3 |
| 50 | -0.2 | +3.3 | +0.3 | +0.1 | +4.4 | +11.7 | +22.1 | +0.3 |
| 53 | -0.2 | +3.3 | +0.3 | +0.1 | +4.4 | +11.7 | +22.1 | +0.3 |
| 54 | +1.9 | +3.1 | +0.2 | 0.0 | +4.0 | +9.9 | +20.7 | +0.2 |
| 58 | +1.9 | +3.1 | +0.2 | 0.0 | +4.0 | +9.9 | +20.7 | +0.2 |
| 60 | +3.3 | +0.6 | +0.2 | +0.6 | +3.2 | +2.6 | +17.1 | +0.2 |
| 64 | +4.2 | +0.1 | +0.2 | +0.5 | +4.0 | +4.6 | +15.1 | +0.2 |
| 68 | +4.0 | +0.1 | +0.2 | +0.5 | +3.8 | +4.7 | +15.1 | +0.2 |
| 70 | +4.0 | -1.5 | +0.1 | +0.6 | +3.6 | +8.6 | +18.0 | +0.1 |
| 76 | -3.0 | +1.6 | +1.1 | +0.3 | +7.8 | +1.0 | -0.3 | +1.1 |
| 80 | -0.4 | +0.5 | +0.9 | +0.3 | +7.1 | +0.1 | -0.3 | +0.9 |
| 86 | -0.1 | +0.6 | +0.9 | +0.3 | +2.8 | -0.2 | -1.4 | +0.9 |
| 88 | +0.1 | 0.0 | +0.9 | +0.3 | +3.4 | +0.4 | -0.2 | +0.9 |
| 90 | +4.4 | -1.4 | +0.8 | +0.6 | +2.8 | +5.3 | -0.2 | +0.8 |
| 92 | +4.4 | -3.0 | +0.2 | +0.3 | +2.8 | +5.3 | -0.2 | +0.2 |
| 94 | +3.3 | -3.2 | +0.2 | +0.3 | +0.3 | +2.6 | +0.2 | +0.2 |
| 96 | +3.3 | -3.2 | +0.2 | +0.3 | +0.3 | -1.8 | +0.9 | +0.2 |
| 100 | +4.0 | +4.5 | +0.2 | +0.2 | +2.4 | +2.0 | +1.7 | +0.2 |

The big lead from level 2 to 29 has one reason: Wrath Combo waits for a cartridge before it uses No Mercy, and there are none before level 30. From level 30 on bosses are about the same, and small groups mostly better.

**Where it is worse:**

- Weak enemies, one by one: level 76 (-3.0 %), 80 (-0.4 %)
- One enemy, 45 s: level 70 (-1.5 %), 90 (-1.4 %), 92 (-3.0 %), 94 (-3.2 %), 96 (-3.2 %)
- Groups of 3: level 96 (-1.8 %)
- Groups of 5: level 76 (-0.3 %), 80 (-0.3 %), 86 (-1.4 %)

## Lancer, Dragoon

| Level | Weak enemies, one by one | One enemy, 45 s | Boss, 3 min | Boss, 7 min | Groups of 2 | Groups of 3 | Groups of 5 | Boss that makes you walk, 3 min |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 6 | -0.1 | 0.0 | 0.0 | 0.0 | +0.2 | +0.2 | +0.2 | 0.0 |
| 15 | -0.1 | 0.0 | 0.0 | 0.0 | +0.2 | +0.2 | +0.2 | 0.0 |
| 18 | +0.6 | +1.1 | +0.8 | +0.5 | +0.4 | +0.5 | 0.0 | +0.8 |
| 26 | +2.5 | +1.5 | +1.6 | +1.6 | +1.4 | +0.5 | +1.4 | +1.6 |
| 30 | +1.4 | +1.6 | +1.4 | +1.4 | +1.0 | +0.6 | +1.4 | +1.4 |
| 38 | +1.8 | +1.6 | +1.4 | +1.4 | +1.0 | +0.6 | +1.3 | +1.4 |
| 40 | +1.9 | +1.6 | +1.4 | +1.4 | +1.0 | +0.6 | +0.6 | +1.4 |
| 45 | +1.9 | +1.6 | +1.4 | +1.4 | +1.0 | +0.6 | +0.6 | +1.4 |
| 50 | +2.5 | +1.4 | +1.4 | +0.5 | +5.3 | +0.5 | +0.8 | +1.4 |
| 53 | +1.3 | +1.0 | +1.3 | +0.5 | +5.2 | +0.9 | +0.4 | +1.3 |
| 54 | +1.7 | +0.8 | +1.3 | +0.5 | +4.8 | +0.8 | +0.3 | +1.3 |
| 58 | +4.1 | +0.3 | +0.1 | +0.1 | +2.6 | +0.7 | -0.8 | +0.1 |
| 60 | +6.6 | +0.4 | +0.1 | +0.1 | +2.5 | +1.1 | -0.8 | +0.1 |
| 64 | +1.9 | 0.0 | 0.0 | +0.2 | +2.4 | +0.7 | -0.2 | 0.0 |
| 68 | -0.7 | 0.0 | 0.0 | +0.2 | +2.2 | +1.5 | -0.5 | 0.0 |
| 70 | +1.0 | -0.1 | 0.0 | +0.1 | +1.5 | +0.5 | +0.1 | 0.0 |
| 76 | -0.2 | -0.3 | 0.0 | +0.1 | +1.7 | +1.4 | +0.5 | 0.0 |
| 80 | +0.8 | -0.1 | 0.0 | 0.0 | -0.2 | +1.8 | +0.3 | 0.0 |
| 86 | -0.1 | -0.1 | 0.0 | +0.1 | +0.4 | +1.3 | +0.4 | 0.0 |
| 88 | -1.0 | +0.1 | +0.2 | +0.1 | +0.8 | +0.8 | +0.2 | +0.2 |
| 90 | -0.3 | -0.1 | +0.2 | +0.1 | -0.4 | +1.4 | -0.3 | +0.2 |
| 92 | +0.3 | +0.1 | +0.2 | +0.1 | +0.4 | +2.3 | -0.9 | +0.2 |
| 94 | +1.2 | 0.0 | +0.2 | +0.1 | -0.5 | +2.0 | -0.7 | +0.2 |
| 96 | +1.7 | -0.1 | +0.2 | +0.1 | -0.4 | +1.1 | -0.6 | +0.2 |
| 100 | +3.1 | +0.1 | +0.2 | +0.2 | -1.0 | +6.5 | -0.8 | +0.2 |

Better in nearly every kind of fight from level 26 to 54. From 58 on bosses are about the same, and groups of 5 are often a little worse.

**Where it is worse:**

- Weak enemies, one by one: level 68 (-0.7 %), 88 (-1.0 %), 90 (-0.3 %)
- One enemy, 45 s: level 76 (-0.3 %)
- Groups of 2: level 90 (-0.4 %), 94 (-0.5 %), 96 (-0.4 %), 100 (-1.0 %)
- Groups of 5: level 58 (-0.8 %), 60 (-0.8 %), 68 (-0.5 %), 90 (-0.3 %), 92 (-0.9 %), 94 (-0.7 %), 96 (-0.6 %), 100 (-0.8 %)

## Defence of the tanks

Health that is lost in a fight (1 is a full health bar), the lowest health, and how often the tank died in 24 runs. How hard the enemies hit and how much is healed is made up, the same for both. The groups come in four waves.

One strong skill follows the other instead of several at once, nothing is used up on enemies that are almost dead, and the big ones wait until the pull has been gathered. A tank with three or more strong skills keeps the last one while there is enough health.

Skills for allies aren't part of this comparison.

### Gladiator, Paladin

| Level | Enemies | Old: lost | Ours: lost | Old: lowest | Ours: lowest | Old: deaths | Ours: deaths |
|---|---|---:|---:|---:|---:|---:|---:|
| 15 | 1 | 1.76 | 1.61 | dead | 7% | 8 | 0 |
| 15 | 2 | 5.84 | 5.78 | dead | dead | 23 | 24 |
| 15 | 3 | 7.46 | 7.41 | dead | dead | 8 | 6 |
| 15 | 5 | 12.06 | 12.03 | dead | dead | 41 | 40 |
| 30 | 1 | 1.74 | 1.58 | dead | 7% | 6 | 0 |
| 30 | 2 | 5.81 | 5.33 | dead | 9% | 20 | 0 |
| 30 | 3 | 8.04 | 7.83 | dead | dead | 16 | 6 |
| 30 | 5 | 13.13 | 13.00 | dead | dead | 41 | 29 |
| 45 | 1 | 1.68 | 1.38 | dead | 30% | 2 | 0 |
| 45 | 2 | 5.62 | 4.96 | dead | 1% | 9 | 0 |
| 45 | 3 | 6.82 | 6.11 | 14% | 42% | 0 | 0 |
| 45 | 5 | 10.06 | 9.86 | 14% | 23% | 0 | 0 |
| 53 | 1 | 1.61 | 1.36 | 16% | 30% | 0 | 0 |
| 53 | 2 | 5.26 | 4.76 | dead | 33% | 1 | 0 |
| 53 | 3 | 6.46 | 5.90 | 23% | 36% | 0 | 0 |
| 53 | 5 | 8.95 | 9.34 | 22% | 30% | 0 | 0 |
| 74 | 1 | 1.50 | 1.30 | 17% | 36% | 0 | 0 |
| 74 | 2 | 5.16 | 4.70 | 14% | 33% | 0 | 0 |
| 74 | 3 | 6.49 | 5.89 | 26% | 41% | 0 | 0 |
| 74 | 5 | 9.09 | 9.47 | 30% | 34% | 0 | 0 |
| 92 | 1 | 1.48 | 1.20 | 17% | 44% | 0 | 0 |
| 92 | 2 | 4.91 | 4.31 | 17% | 37% | 0 | 0 |
| 92 | 3 | 6.21 | 5.51 | 41% | 51% | 0 | 0 |
| 92 | 5 | 8.72 | 9.09 | 36% | 38% | 0 | 0 |
| 100 | 1 | 1.43 | 1.18 | 17% | 44% | 0 | 0 |
| 100 | 2 | 4.86 | 4.28 | 17% | 34% | 0 | 0 |
| 100 | 3 | 6.12 | 5.45 | 38% | 49% | 0 | 0 |
| 100 | 5 | 8.73 | 8.96 | 33% | 40% | 0 | 0 |

**Where it is worse:** against 5 enemies from level 53 on it loses a little more health in total. Wrath Combo uses Hallowed Ground at once in every such pull, which works once in seven minutes. Here it is saved for the moment when the tank would die, so the lowest health is still better.

### Marauder, Warrior

| Level | Enemies | Old: lost | Ours: lost | Old: lowest | Ours: lowest | Old: deaths | Ours: deaths |
|---|---|---:|---:|---:|---:|---:|---:|
| 15 | 1 | 1.77 | 1.62 | dead | 7% | 8 | 0 |
| 15 | 2 | 5.75 | 5.86 | dead | dead | 18 | 24 |
| 15 | 3 | 7.58 | 7.58 | dead | dead | 10 | 9 |
| 15 | 5 | 12.49 | 12.47 | dead | dead | 43 | 44 |
| 30 | 1 | 1.79 | 1.61 | 15% | 43% | 0 | 0 |
| 30 | 2 | 5.76 | 5.33 | 28% | 54% | 0 | 0 |
| 30 | 3 | 8.06 | 8.09 | 1% | 26% | 0 | 0 |
| 30 | 5 | 13.54 | 13.48 | dead | dead | 23 | 19 |
| 45 | 1 | 1.77 | 1.38 | 11% | 49% | 0 | 0 |
| 45 | 2 | 5.72 | 5.20 | 16% | 48% | 0 | 0 |
| 45 | 3 | 6.94 | 6.97 | 33% | 42% | 0 | 0 |
| 45 | 5 | 11.51 | 11.45 | 17% | 17% | 0 | 0 |
| 53 | 1 | 1.78 | 1.45 | 3% | 44% | 0 | 0 |
| 53 | 2 | 5.73 | 5.13 | dead | 43% | 1 | 0 |
| 53 | 3 | 7.32 | 7.29 | 31% | 38% | 0 | 0 |
| 53 | 5 | 12.45 | 12.10 | dead | 11% | 1 | 0 |
| 74 | 1 | 1.46 | 1.41 | 61% | 60% | 0 | 0 |
| 74 | 2 | 5.16 | 5.11 | 54% | 57% | 0 | 0 |
| 74 | 3 | 7.42 | 7.27 | 61% | 54% | 0 | 0 |
| 74 | 5 | 11.87 | 12.20 | 58% | 58% | 0 | 0 |
| 92 | 1 | 1.21 | 1.06 | 73% | 70% | 0 | 0 |
| 92 | 2 | 4.72 | 4.61 | 60% | 62% | 0 | 0 |
| 92 | 3 | 7.21 | 6.62 | 61% | 58% | 0 | 0 |
| 92 | 5 | 11.76 | 12.15 | 55% | 57% | 0 | 0 |
| 100 | 1 | 1.17 | 1.05 | 75% | 70% | 0 | 0 |
| 100 | 2 | 4.68 | 4.50 | 56% | 64% | 0 | 0 |
| 100 | 3 | 6.63 | 6.38 | 61% | 59% | 0 | 0 |
| 100 | 5 | 10.56 | 11.13 | 61% | 57% | 0 | 0 |

**Where it is worse:** pulls of 2 at level 15 (24 deaths instead of 18; hardly anybody survives them), and from level 74 on it loses a little more health against 5 enemies.

### Dark Knight

| Level | Enemies | Old: lost | Ours: lost | Old: lowest | Ours: lowest | Old: deaths | Ours: deaths |
|---|---|---:|---:|---:|---:|---:|---:|
| 15 | 1 | 1.80 | 1.65 | dead | 7% | 10 | 0 |
| 15 | 2 | 5.84 | 5.74 | dead | dead | 21 | 24 |
| 15 | 3 | 7.33 | 7.30 | dead | dead | 2 | 2 |
| 15 | 5 | 11.98 | 11.97 | dead | dead | 38 | 38 |
| 30 | 1 | 1.81 | 1.57 | 19% | 34% | 0 | 0 |
| 30 | 2 | 5.80 | 5.28 | 40% | 52% | 0 | 0 |
| 30 | 3 | 7.65 | 7.60 | dead | dead | 3 | 4 |
| 30 | 5 | 12.59 | 12.62 | dead | dead | 38 | 35 |
| 45 | 1 | 1.63 | 1.31 | 25% | 63% | 0 | 0 |
| 45 | 2 | 5.78 | 5.15 | 36% | 11% | 0 | 0 |
| 45 | 3 | 6.98 | 6.62 | 29% | 43% | 0 | 0 |
| 45 | 5 | 11.24 | 11.25 | 22% | dead | 0 | 1 |
| 53 | 1 | 1.61 | 1.30 | 25% | 63% | 0 | 0 |
| 53 | 2 | 5.74 | 5.19 | 35% | 31% | 0 | 0 |
| 53 | 3 | 6.90 | 6.57 | 27% | 43% | 0 | 0 |
| 53 | 5 | 11.17 | 11.12 | 17% | 17% | 0 | 0 |
| 74 | 1 | 0.92 | 1.17 | 77% | 65% | 0 | 0 |
| 74 | 2 | 3.60 | 4.06 | 67% | 62% | 0 | 0 |
| 74 | 3 | 5.31 | 5.13 | 62% | 61% | 0 | 0 |
| 74 | 5 | 8.54 | 9.05 | 64% | 50% | 0 | 0 |
| 92 | 1 | 0.62 | 0.82 | 77% | 75% | 0 | 0 |
| 92 | 2 | 3.49 | 3.89 | 65% | 60% | 0 | 0 |
| 92 | 3 | 4.90 | 4.74 | 65% | 63% | 0 | 0 |
| 92 | 5 | 7.53 | 8.37 | 66% | 58% | 0 | 0 |
| 100 | 1 | 0.67 | 0.87 | 77% | 67% | 0 | 0 |
| 100 | 2 | 3.45 | 3.68 | 67% | 71% | 0 | 0 |
| 100 | 3 | 5.18 | 4.88 | 62% | 65% | 0 | 0 |
| 100 | 5 | 7.73 | 8.63 | 72% | 60% | 0 | 0 |

**Where it is worse:** from level 74 on it loses more health in most pulls, up to a third more against a single enemy. The Blackest Night costs mana that would otherwise be damage, so here it is only used when it is needed. Nobody died from that in the simulator. At level 45 it died once against 5 enemies, Wrath Combo never did, and with 2 enemies the health went down to 11 % instead of 36 %.

### Gunbreaker

| Level | Enemies | Old: lost | Ours: lost | Old: lowest | Ours: lowest | Old: deaths | Ours: deaths |
|---|---|---:|---:|---:|---:|---:|---:|
| 15 | 1 | 1.79 | 1.42 | 22% | 52% | 0 | 0 |
| 15 | 2 | 5.84 | 5.00 | 40% | 53% | 0 | 0 |
| 15 | 3 | 7.58 | 7.29 | dead | dead | 1 | 1 |
| 15 | 5 | 12.49 | 11.85 | dead | dead | 22 | 17 |
| 30 | 1 | 1.77 | 1.47 | 10% | 40% | 0 | 0 |
| 30 | 2 | 5.77 | 5.14 | 3% | 47% | 0 | 0 |
| 30 | 3 | 8.31 | 8.12 | dead | dead | 5 | 1 |
| 30 | 5 | 15.14 | 14.14 | dead | dead | 46 | 24 |
| 45 | 1 | 1.77 | 1.40 | 10% | 67% | 0 | 0 |
| 45 | 2 | 5.77 | 5.18 | 3% | 44% | 0 | 0 |
| 45 | 3 | 6.81 | 6.97 | 53% | 43% | 0 | 0 |
| 45 | 5 | 12.37 | 11.58 | 40% | 25% | 0 | 0 |
| 53 | 1 | 1.62 | 1.29 | 28% | 75% | 0 | 0 |
| 53 | 2 | 5.35 | 5.10 | 41% | 44% | 0 | 0 |
| 53 | 3 | 6.07 | 6.96 | 50% | 43% | 0 | 0 |
| 53 | 5 | 11.47 | 11.49 | 45% | 34% | 0 | 0 |
| 74 | 1 | 1.39 | 1.15 | 31% | 73% | 0 | 0 |
| 74 | 2 | 5.10 | 4.66 | 36% | 54% | 0 | 0 |
| 74 | 3 | 7.22 | 6.47 | 37% | 50% | 0 | 0 |
| 74 | 5 | 10.03 | 10.82 | 54% | 37% | 0 | 0 |
| 92 | 1 | 1.32 | 1.04 | 47% | 75% | 0 | 0 |
| 92 | 2 | 4.82 | 4.21 | 47% | 67% | 0 | 0 |
| 92 | 3 | 6.96 | 5.87 | 43% | 62% | 0 | 0 |
| 92 | 5 | 9.05 | 9.94 | 54% | 63% | 0 | 0 |
| 100 | 1 | 1.42 | 1.04 | 37% | 75% | 0 | 0 |
| 100 | 2 | 4.82 | 3.92 | 40% | 69% | 0 | 0 |
| 100 | 3 | 6.75 | 5.68 | 45% | 63% | 0 | 0 |
| 100 | 5 | 8.89 | 9.68 | 53% | 62% | 0 | 0 |

**Where it is worse:** against 3 enemies at level 45 and 53, and against 5 from level 53 on it loses a little more health, up to 15 %. Up to level 74 the lowest health in these pulls is lower as well.

## Sources

**Gladiator, Paladin**

- The Balance: leveling, basic guide, openers and questions (17 December 2025, patch 7.4)
- Guild Order: Paladin guide (30 November 2026, patch 7.58)
- Official job guide, for levels, recast times and strength at level 100
- Consolegameswiki, for the strength below level 100
- Data of the game itself, through XIVAPI (patch 7.58)

Where they disagree, or say nothing:

- When to hit a group: the basic guide of The Balance says from 3 enemies on, its openers page says from 2 on up to level 93 and from 3 on after that. The numbers support the second, except from level 26 to 39, where 2 enemies are better hit one after the other.
- The Balance says nothing about levels 1 to 14. The numbers of the skills are used there.
- The strengths of Confiteor and its three blades below level 94 are the ones of patch 7.0.

**Marauder, Warrior**

- Data of the game itself (patch 7.58), for levels, recast times, traits and strength at level 100
- Consolegameswiki, for the strength below level 100
- The Balance: leveling and basic guide (patch 7.4)
- Guild Order: Warrior guide (30 November 2026, patch 7.58)

Where they disagree, or say nothing:

- When to hit a group with the gauge: The Balance says Decimate from 3 enemies on for the levels 50 to 63, and Fell Cleave for up to 3 at level 100. Here it is counted from the strength of both, for each level.
- The strength of Mythril Tempest at level 40 is taken to be that of level 100, no source names another one.

**Dark Knight**

- Data of the game itself (patch 7.58), for levels, recast times, traits and strength at level 100
- Consolegameswiki, for the strength below level 100
- The Balance: leveling and basic guide (14 August 2026, patch 7.5)

Where they disagree, or say nothing:

- The basic guide of The Balance hits groups from 3 enemies on from level 94, its leveling page has more steps: 2 up to level 25, then 3, then 2 again from Stalwart Soul on. The numbers support the leveling page.
- No source says how much mana the hits of Delirium bring back. The simulator uses 200 for each.
- How strong each hit of the Living Shadow is depends on the level in a way that no source describes in full. Both sides get the same.

**Gunbreaker**

- Data of the game itself (patch 7.58), for levels, recast times, traits and strength at level 100
- Consolegameswiki, for the strength below level 100 and the changes of patch 7.4
- The Balance: leveling and basic guide (patch 7.4)

Where they disagree, or say nothing:

- The Balance hits groups from 2 enemies on up to level 25, from 3 on up to 39, from 2 on up to 93, and from 3 on after that. The numbers support it, but up to level 25 the tank dies more often that way, because only the combo for one enemy heals. So it is 3 there too.
- Patch 7.4 changed the job: Gnashing Fang has two charges, Double Down costs two cartridges, Bloodfest is ready every minute. Older guides don't fit any more.

**Lancer, Dragoon**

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
