# Tireless Combat: comparison list

What the existing plugins can do, what Tireless Combat takes, what it does better, and what it leaves out.
As of 30 December 2026, game patch 7.58.

All of this was read in the source code of the plugins. Nothing was run in the game. "Better" says what is planned. Whether a rotation really is better will be decided by the simulator.

| Short | Plugin | Version read | License |
|---|---|---|---|
| **W** | Wrath Combo | 1.0.4.29 | BSD-3. This is the base |
| **R** | Rotation Solver Reborn | 7.5.8.34 | GPL/LGPL. Ideas only, no code |
| **B** | Boss Mod | 27 December 2026 | BSD-3. Code with credit |
| **BR** | BossMod Reborn | 28 December 2026 | BSD-3. Code with credit, except its windows |

**Contents:** 1 What went wrong before · 2 Your decisions · 3 All features · 4 Left out · 5 Jobs and sources · 6 Calls between the plugins · 7 New ideas to choose from · 8 Not checked

---

## 1. What went wrong before, and why

| Problem | Cause in the old plugins | Tireless Combat |
|---|---|---|
| Melee jobs only throw something | Neither W nor R ever moves the character. As soon as the target is out of reach, they press the ranged attack, again and again | Tells Tireless Boss to go there. The ranged attack is only for the way, or when it isn't safe to go closer |
| Nothing happens after an enemy dies | W attacks only what the player has selected, unless that is changed. Then there is no next target | Picks the next target in the same moment |
| Doesn't fight back | W knows who attacked last, but never uses it. R has it switched off | Whoever attacks you or your group is always a target |
| No defensive skills in story fights | W doesn't use Rampart, Sentinel and the like outside boss fights against one or two enemies, whatever your health is | Looks at health, incoming damage and how long the fight will last, not at the number of enemies |
| Hallowed Ground is wasted | W uses it first against five or more enemies, even at full health. A low-level Gunbreaker does the same with Superbolide, already at three | Only when it is needed, or when the fight plan says so |
| Allies die in story fights | W ignores allies outside the party unless that is switched on, and never raises NPCs. R has it as an experiment, switched off | Allies who can die count like party members |
| Nobody knows when a fight is over | None of the four says it | Says it, with the reason: won, wiped, left, or the enemy can't be attacked for now |
| Control is lost after a job change | W cancels every other plugin's control when the job changes | Control stays, and the settings are applied to the new job |

---

## 2. Your decisions

Answer with the letters. If you say nothing else, I take the recommendation.

**A. Walking without Tireless Boss.** Tireless Boss walks up to the enemy. Without it nobody would.
Recommendation: if Tireless Navigation is installed, Tireless Combat asks it to walk up to the target, in fights only, and never while another plugin is walking. Without both, it says so in the window.

**B. The new expansion.** Evercold comes on 23 February 2027, with early access on 19 February. It raises the level cap to 110, adds two jobs, and gives existing jobs a second way to play. Rotations for level 100 may be outdated in about eight weeks.
Recommendation: levels 1 to 90 first for every job, because they matter to you now. Levels 91 to 100 follow, with openers last.
Done by now: fixed openers were hardly ever better than our own start, so there are none. The numbers are in [ROTATIONS.md](ROTATIONS.md).

**C. The exact Dragoon opener.** The Balance only shows it as a picture that I couldn't open. Guild Order has it as text, and that is what I would use.
By now it isn't needed any more: with the opener that Wrath Combo has for level 100, Dragoon does the same as without it.
If you want it checked, look at [this page](https://www.thebalanceffxiv.com/jobs/melee/dragoon/openers/) and send me the picture.

**D. Which new ideas do you want?** They are in section 7. Recommendation: 1 to 8.

---

## 3. All features

**Take** = as it is in W. **Better** = taken and improved. **New** = none of the four has it. **Idea** = built from scratch, after the idea of another plugin.

### 3.1 Ways to play

| Feature | Who has it | Tireless Combat |
|---|---|---|
| Fully automatic | W, R, B | **Better**: with target choice by role, right after installing |
| One button for playing by hand | W, B | **Take** from W |
| Suggestions only | R (shows the next skill), B | **Better**: next skill and target on screen, with the reason |
| Only choose targets, press nothing | R, B | **Idea**: small switch |
| Simple mode | W | **Better**: without gaps. In W, Samurai has no self-healing in simple mode |
| Detailed settings for each job | W, R, B | **Take**, sorted by topic instead of 1,939 single switches |
| Switch parts off by hand: burst, area skills, defense | W, R, B | **Take** |
| "Heal now", "defend now", "save burst" for a few seconds | R | **Idea** |
| Different settings while holding Shift, Ctrl or Alt | B | Later, if you want it |
| Own key presses are fitted into the rotation | R, B, W partly | **Better**: your press always comes first |
| Starts with a countdown | R, B; W only for openers | **Take**: for every job and level, if you have selected an enemy |
| On and off when entering or leaving a duty | W, R | **Take** |
| Off after death, area change or cutscene | R, W partly | **Better**: it pauses and goes on by itself |
| Buttons for the hotbar: attack, area attack, heal, area heal, on/off | W, B | **Take** |
| Turning the character towards the target | W, B, BR | **Take**, never while Tireless Boss turns away from a gaze |

### 3.2 Choosing targets

| Feature | Who has it | Tireless Combat |
|---|---|---|
| By most or least health, nearest, furthest | W, R | **Take**, with W's numbers so that your other plugins keep working |
| What the tank attacks | W | **Better**: W attacks nothing if there is no tank |
| By role | nobody | **New**: tanks take enemies that nobody holds, melee jobs the ones in reach, ranged jobs those the tank attacks |
| Next enemy at once | W and R in automatic mode | **Better**: chosen before the old one is dead, if it is about to die |
| Enemies that attack me or my group first | B counts only those | **Better**: always first |
| No extra pulls | B by default; R and W as an option | **Take** from B, always on unless you allow more. Also for area skills that would hit others |
| How many enemies may be pulled | B, BR | **Take** |
| Never attack: own list | W | **Take** |
| Attack first: own list | R for other plugins only | **New**: with names, by area if you like |
| FATE, quest and treasure enemies first | W, R, B | **Take** |
| Marks: attack signs first, stop signs never | R | **Idea** |
| Enemies that can't be hurt now | W, R, B | **Better**: uses Tireless Boss, plus W's list for 36 areas |
| The target the fight asks for | B, BR | **Take**: through the new calls of Tireless Boss |
| Area skill where it hits most | R, B; W counts only | **Better** |
| How many enemies for area skills | W: 3 everywhere; R and B by skill | **Better**: by job **and level**, see section 5 |
| Second target for damage over time | W, B | **Take**, if it lives long enough |
| How long an enemy lives | R, B for some jobs | **Better**: also remembers enemies from earlier fights, so there is an answer from the first second |
| Only what can be seen, in reach | W, R, B | **Take** |

### 3.3 Attacking

| Feature | Who has it | Tireless Combat |
|---|---|---|
| Rotation for one and several enemies, all jobs | W, R, B | **Better**: see section 5 |
| Base classes before the job | all three, inside the job | **Better**: tested on their own, with their own levels |
| Openers | W for 70 to 100, mostly only 100; R few; B some | **Different**: no fixed lists. The normal rotation uses the countdown and waits for the burst of the group, at every level. How that compares is in ROTATIONS.md |
| Burst together with the party | B for some jobs; W only Dark Knight | **Better**: every job, reads the real buffs, waits only a few seconds |
| Hold burst for a dying enemy or a break in the fight | B for some jobs | **Better**: every job, with the fight plan |
| Damage over time only if it is worth it | W by health in percent, R tries, B for some jobs | **Better**: by the time the enemy still lives |
| No wasted resources | all, by job | **Better**: every resource has a test |
| Damage while moving | W, R, B | **Take** |
| Flank and rear, True North | W, R, B | **Better**: tells Tireless Boss which side is needed |
| Jumping to the target | W only from 3 yalms, B as an option | **Better**: as a way to the target, only when the landing spot is safe |
| Two skills between attacks, without delaying them | W, B | **Take** the rule of B: nothing may delay something more important |
| Status list of the enemy is full | R | **Idea** |
| Remembers what an enemy is immune to | W | **Take** |

### 3.4 Defending

| Feature | Who has it | Tireless Combat |
|---|---|---|
| Defensive skills against tankbusters | W by the marker, R by lists, B by fight | **Better**: Tireless Boss first, then marker, then what was learned |
| Defensive skills against area damage | W, R, B | **Better**: party skills are shared out, not all at once |
| Spread over a whole pull | nobody | **New**: one after the other, by how much damage comes in and how long the pull will last |
| Against one or two enemies | B; R from two; W hardly | **Better** |
| Invulnerability | W, R; B for two tanks | **Better**: at the last moment, not at full health |
| Tank stance | R, B; W in some cases | **Better**: only one tank has it, also Gladiator and Marauder |
| Take enemies off others (Provoke) | R from 5 yalms, B | **Better**: at any distance, also for NPCs |
| Tank swap | nobody | **New**: when a debuff asks for it. Off by default |
| Hand over enmity (Shirk) | W and R by hand | Part of the tank swap |
| Protect others: Cover, Intervention, Clemency | R, B partly | **Better**: for whoever is about to die |
| Interrupt and stun | W, R, B | **Better**: only what is worth it, not two players at once if it can be seen |
| Knockback protection | R; Tireless Boss | **Tireless Boss does it** |
| Self-healing for damage dealers | W, R, B | **Better**: every job, also in simple mode |
| Stop when acting would hurt you | W, R, B | **Take**, plus the new calls of Tireless Boss |
| Voice and text warnings | W | **Take**, off by default |

### 3.5 Healing

| Feature | Who has it | Tireless Combat |
|---|---|---|
| Heal by current health | W, R, B | Only the last safety net |
| Look at incoming damage | R for heals on the way; B in fights it knows | **Better**: damage per second of each member, known hits, and heals already on the way |
| Skills without cast before spells | W, R, B | **Take** |
| Shields before a hit | W (off), B | **Better**: on, and not doubled |
| Attack while nobody needs help | all | **Better**: W stops attacking even when the heal can't be cast |
| Order of heals and thresholds by job | W, R | **Take**, with fewer settings |
| Trust, duty support and squadron | W, R | **Better**: also raised, where the game allows it |
| Story allies outside the party | W and R as an option, off | **Better**: on. Tanks and damage dealers help too |
| Chocobo | R, off | **Idea** |
| Cleanse | W, R, B | **Better**: deadly ones first |
| Raise | W, R, B | **Better**: healer, tank, others who can raise, rest. Asks how many healers are left, and doesn't raise into danger |
| Kardia, dance partner, cards | W, R | **Take** |
| Mana: Lucid Dreaming | W, R | **Better**: before it runs out, not at a fixed number |
| Heal between fights | R | **Idea** |
| Saved spots for ground heals | R | Left out. The spot is chosen from where the group stands |

### 3.6 Items and limit break

| Feature | Who has it | Tireless Combat |
|---|---|---|
| Strength potions and the like | W only in openers, R, B | **Better**: in burst windows. **Off** until you turn it on |
| Food | nobody, except B in three fights | **New**: **off** until you turn it on |
| Healing potions, Phoenix Down | R | **Idea**: off |
| Limit break | B for damage dealers, **on** by default | **Better**: **off** until you turn it on, never taken from real players |

### 3.7 Special content

| Feature | Who has it | Tireless Combat |
|---|---|---|
| Occult Crescent with phantom jobs | W, R, B | **Take** |
| Bozja and Zadnor | W for tanks only, R, B partly | **Take**, for all roles later |
| Variant dungeons | W, R, B | **Take** |
| Deep dungeons | W potions; R; B most | **Take** from W and B |
| Eureka | R potions; B unfinished | Later |
| Blue Mage | W six roles; R; B unfinished | **Better**: one rotation for damage, tank and healer that works with any set of spells. It uses only the spells you have |
| Beastmaster | all thin | **Better**: from the start, up to level 50. There is no fixed guide yet |
| Fixes for certain quests | W | **Take** |
| Story fights as somebody else | B, BR | **Tireless Boss does it**. Tireless Combat stays off then |
| Fishing, mining, botany buttons | W | Left out, see section 4 |

### 3.8 Fighting other players

| Feature | Who has it | Tireless Combat |
|---|---|---|
| One-button PvP for 20 jobs | W | **Take** |
| Guard, Purify and healing by button | W | **Take** |
| Automatic PvP | R by default, B, W hidden | **Never**: blocked in one place that no setting and no other plugin can change |

### 3.9 Window, help and control

| Feature | Who has it | Tireless Combat |
|---|---|---|
| Settings window with search | W, R | **Better**: in the style of your other plugins |
| Tour at the first start | R | **Idea**: three short steps |
| Entry in the server info bar | W, R | **Take** |
| Small window with the next skills | R, B | **Idea** |
| Commands | W, R | **Better**: everything under `/tcombat`. `/wrath` works too while Wrath Combo isn't installed |
| Warning about other rotation plugins | W, R only warn | **Better**: Tireless Combat stays off until only one is left |
| Backup of the settings | R | **Idea** |
| Languages | W and R seven, very uneven | English first, then German, French, Spanish and Japanese as in Tireless Duty |
| Import your Wrath Combo settings | nobody | See idea 9 |
| Tests and simulator | nobody | **New** |

---

## 4. Left out, and why

| What | Who has it | Why |
|---|---|---|
| Remote switch that turns off the calls, message of the day | W | Somebody else could switch off your plugin |
| Loading packet numbers from the internet at the start | W | Not needed. Fewer things that break after a patch |
| The library with W's calls | W | Its license doesn't fit. The numbers are the same, written new |
| Skills for fishing, mining, botany | W | Not combat |
| Placing boss mechanics, radar, replays, planning of whole raids | B, BR | That is Tireless Boss |
| Walking and dodging | B, BR | That is Tireless Boss |
| Shortening the animation lock and cooldowns | R, B, BR | Changes the timing of the game itself. Tireless Boss has it as an option already |
| Alternative rotations by several authors | R, B | One good one per job is easier to test |
| 316 general settings and about 549 for jobs | R | Too many. Most of them exist because something isn't decided well by itself |
| Macros after certain skills | R | Hardly used, easily disturbs the rotation |
| Random waiting times | R | Costs damage |
| Fight recordings with player names | R | You don't want names stored |
| Joke mode, game of tic-tac-toe | W, R | |

---

## 5. Jobs and sources

### Where the rotations come from

1. **[The Balance](https://www.thebalanceffxiv.com/)**: guides by job, most with a guide for leveling. First choice.
2. **[Guild Order](https://guildorder.com/games/ffxiv)**: by Mochimaru, for 7.58, all 21 regular jobs. It says that it follows The Balance, so it isn't a second opinion.
3. **[Official job guide](https://na.finalfantasyxiv.com/jobguide/battle/)** and the game's own data: level, range and strength of every skill.
4. **[Final Fantasy XIV wiki](https://ffxiv.consolegameswiki.com/)**: strength below level 100, because the official guide only shows level 100.

What was really read for each job, with its date and patch, is at the end of the [results](ROTATIONS.md).

### By job

"Best start" is my judgement from reading the code: which existing rotation handles levels, dying enemies and burst most carefully.

| Job | Best start | The Balance is for patch | What to fix |
|---|---|---|---|
| **Paladin, Gladiator** | B | 7.4, no changes since | Fight or Flight waits 8 seconds in W. No defense against one or two enemies |
| Warrior, Marauder | B | 7.4 | New numbers since 7.5 |
| Dark Knight | W and B | 7.5 | W throws Unmend first, which pulls more enemies |
| Gunbreaker | B | 7.4 | Reworked in 7.4. Superbolide much too early |
| White Mage, Conjurer | B | 7.3 and 7.4 | W puts damage over time on dying enemies |
| Scholar | W, B for damage | 7.4 | Same |
| Astrologian | W | 7.3 | Same |
| Sage | B | 7.3 | Same. New numbers since 7.5 |
| **Dragoon, Lancer** | B | 7.5, no changes since | Winged Glide never used. Life Surge may be wasted before level 26 |
| Monk, Pugilist | W and B | 7.4 | Presses nothing at all when out of reach |
| Ninja, Rogue | W | 7.4 and 7.05 | **No guide below level 50** |
| Samurai | B | 7.4 | No self-healing in simple mode. **No guide below level 50** |
| Reaper | B | 7.55 | Few rules for low levels |
| Viper | B | 7.55 | **No guide below level 70** |
| Bard, Archer | B and W | 7.4 | |
| Machinist | B | 7.2 and 7.3 | W uses its strongest skills only against bosses |
| Dancer | B | 7.4 | |
| Black Mage, Thaumaturge | B | 7.4 | |
| Summoner, Arcanist | W | 7.55 | Arcanist isn't used for raising |
| Red Mage | W | 7.4 | Several changes in 7.4 |
| Pictomancer | B | 7.4 | Few rules for low levels |
| Blue Mage, up to 80 | W | none, newest found is for 6.45 | |
| Beastmaster, up to 50 | new | none | Only since 7.56, and guides disagree even on the names |

Where there is no guide, the simulator tries the possible orders with the game's own numbers. It will say so in the notes of the job.

### Where the sources disagree

| Topic | One says | The other says | What I use |
|---|---|---|---|
| Paladin, area skills | The Balance, basic guide: from 3 enemies | The Balance, openers page: from 2 up to level 93, from 3 at 94 | The second. I calculated it: right, except at 26 to 39, where 2 enemies are about 3 % worse |
| Dragoon, Doom Spike and Sonic Thrust | The Balance: in the parts from 26 and from 58 | Official: level 40 and 62 | Official |
| Dragoon, end of the combo from 64 | The Balance, example lines: Wheeling Thrust, Fang and Claw | Its own text, and official: Drakesbane | Drakesbane |
| Dragoon, strength of three skills | The Balance, skill list | Official guide | Official |
| Machinist, Auto Crossbow | Basic guide: from 6, or 4 | Questions page and leveling guide: from 3 | Simulator |
| Machinist, Bioblaster | From 3 | From 2 | Simulator |
| Warrior, Decimate at 3 enemies | Leveling guide: yes | Basic guide: Fell Cleave is still better | Probably both right, by level. Simulator |
| Monk, area skills | Leveling guide: from 3 | Basic guide: from 3 or 4, by skill | Probably by level. Simulator |
| Ninja, Katon | Leveling guide: also below 3 enemies | Basic guide: from 3, or 2 with Doton | Simulator |

One fixed number for area skills is wrong for many jobs. Gunbreaker, for example, uses them from 2 enemies at level 1 to 25, from 3 at 26 to 39, from 2 at 40 to 93, and from 3 again at 94. W uses 3 everywhere.

Many skills also need a class or job quest. Tireless Combat checks what you have really learned, and tells you which quest is missing.

### The simulator

Every job at many levels, against 1, 2, 3 and more enemies, in short and long fights. The old rotation of W plays the same fight with the same luck. You get a table of all results, also where ours is worse.

It calculates with skill strength, cooldowns, resources and buffs. It can't show lag, movement or mistakes in how the game is read. For that there is the test list in the game.

---

## 6. Calls between the plugins

### Offered by Tireless Combat

The same seven that your plugins use: `IPCReady`, `RegisterForLease`, `RegisterForLeaseWithCallback`, `SetAutoRotationState`, `SetCurrentJobAutoRotationReady`, `SetAutoRotationConfigState`, `ReleaseControl`. Same types, same numbers for all 26 options.

- Under `TirelessCombat.*` always. Under `WrathCombo.*` only while Wrath Combo isn't installed. If it is, the window says so.
- Control survives a job change, and ends when the other plugin is switched off or crashes.
- The order of the calls doesn't matter. In W, setting an option before switching on leads to an error, and nothing fights.
- Two options that W accepts but ignores will work.
- New: is a fight going on, how did it end, what comes next, and why.

### Which calls of Boss Mod really exist

| What we need | Boss Mod | BossMod Reborn | Tireless Boss 1.1.1.0 | Tireless Boss, new branch |
|---|---|---|---|---|
| Am I in danger | no | for a spot | yes | yes, with the time left |
| Wait with this attack | no | partly | only inside | **yes** |
| Next big hits | no | yes | no | **yes** |
| When the boss can't be attacked | no | yes | no | **yes** |
| Who must be cleansed | no | no | no | **yes** |
| Switch its rotation off for sure | no, comes back after the fight | has none | no, as Boss Mod | **yes** |
| Which side of the target is needed | no | reads it from R | no | **yes** |

BossMod Reborn answers under its own name (`BossModReborn.*`). Tireless Combat understands both, so it also works with that one, with less knowledge.

### Changes in your other plugins

| Plugin | Change | State |
|---|---|---|
| **Tireless Boss** | Leaves the fight to Tireless Combat while it goes on moving, and tells what it knows. Comes back by itself after 3 seconds if Tireless Combat crashes | Done, in Tireless Boss 1.2.0.0. Tested without the game |
| **Tireless Duty** | Uses Tireless Combat first. Gets control back after a job change. Switches on before setting options | Done. Tested without the game |
| **Tireless** | Should name Tireless Combat as a combat plugin, and start it in story fights | Waiting, because work is going on there. Until then, choosing Wrath Combo as the combat plugin should work, because it uses the old names. Its plugin page will still call Wrath Combo missing |
| **Aethervault** | Lists Tireless Combat after its first release | Done |

---

## 7. New ideas to choose from

From your own list, and in any case: fight plan, "Why this skill?", report after each fight, learning from fights, check after a game patch.

On top of that, my ideas:

| | Idea | What you get | Effort |
|---|---|---|---|
| **1** | **Pull check** | Says before a pull whether you, or your NPC group, can survive it, from what it learned in this dungeon. Tireless Duty could use it to pull more or less | medium |
| **2** | **Coach** | One-button and suggestion mode show after the fight the three things that cost you most, and how to do them better | small |
| **3** | **Missing skills** | Shows which class or job quests you skipped, and what each skill would bring in damage | small |
| **4** | **Weak group mode** | Notices when the group does little damage or takes a lot, and plays safer: more defense, smaller pulls, earlier heals | medium |
| **5** | **Emergency button** | One key: everything that keeps you or the group alive, in the right order | small |
| **6** | **Try it out in the window** | The simulator inside the plugin: change a setting and see at once what it costs or brings at your level | medium |
| **7** | **Loot and quest goals** | Doesn't kill an enemy that a quest needs weakened, and stops where a quest asks for it | small, but only for known quests |
| **8** | **Self-check** | Finds out why nothing happens ("target is too far away", "skill not learned", "another plugin has control") and shows it in one line | small |
| **9** | **Take over your Wrath Combo settings** | Once, at the first start | small |
| **10** | **Party of several own characters** | Your characters share out burst, raises and defensive skills, without the internet, only on this computer | large |
| **11** | **Training dummy test** | Plays or watches one minute at a dummy and compares it with the simulator | medium |

1 to 8 are built, as recommended. 7 has no list of quests: you set the enemy and its health under Safety, or another plugin does it through a call. 9 to 11 aren't.

---

## 8. Not checked

- Nothing was tried in the game.
- Icy Veins couldn't be opened.
- What the maintenance on 30 November 2026 changed.
- Whether the strengths of low-level skills in the wiki are right. Samples will be compared with the game's data.

## Next

1. This list, and your decisions
2. Base under the new name, with the calls working
3. Automatic mode and target choice
4. Jobs: Dragoon with Lancer and Paladin with Gladiator, then tanks, healers, melee, ranged, casters, limited jobs
5. The new features
