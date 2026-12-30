using static TirelessCombat.Core.Jobs.SkillKind;
using static TirelessCombat.Core.Jobs.SkillShape;

namespace TirelessCombat.Core.Jobs;

public sealed partial class Beastmaster
{
    public const uint
        SmashAxe = 44879,
        FirstBattlehorn = 44881,
        AxebladeBite = 44883,
        AvalancheAxe = 44884,
        Shieldsplitter = 44885,
        BeastMode = 44886,
        MistralAxe = 44887,
        SpinningAxe = 44888,
        GaleAxe = 44889,
        TemperedRelease = 44890,
        PartingBlow = 44891,
        SecondBattlehorn = 44892,
        ShieldCharge = 44893,
        ThirdBattlehorn = 44894,
        Borrow = 44895,
        Beastskin = 44896,
        Vileskin = 44897,
        Seedsower = 44899,
        QuellingWave = 44900,
        Scaleskin = 44901,
        RallyingCheer = 44904,
        Rally = 44905,
        BrutalRage = 44930,
        HawkishTalons = 44931,
        RisenFall = 44932,
        Calamity = 44933,
        Trick = 47093,
        BorrowBeast = 47238,
        BorrowVile = 47239,
        BorrowSeed = 47241,
        BorrowScale = 47243;

    public const uint
        HasVolantHeart = 4595,
        HasRampantHeart = 4596,
        HasDurantHeart = 4597,
        HasEldritchHeart = 4598,
        HasSunstrider = 4599,
        HasMoonstalker = 4600,
        HasOneWithNature = 4601,
        HasLingeringVantage = 4614,
        HasVileskin = 4620,
        HasBeastskin = 4621,
        HasSeedsSown = 4622,
        HasScaleskin = 4623;

    public static readonly SkillFact[] Facts =
    [
        new(SmashAxe, "Smash Axe", 1, Weaponskill, 2.5f, 3),
        new(FirstBattlehorn, "First Battlehorn", 1, Ability, 2, Cast: 1),
        new(AxebladeBite, "Axeblade Bite", 2, Weaponskill, 2.5f, 3),
        new(AvalancheAxe, "Avalanche Axe", 4, Weaponskill, 5, 3),
        new(PartingBlow, "Parting Blow", 6, Ability, 10, 25, 8),
        new(MistralAxe, "Mistral Axe", 8, Weaponskill, 5, 3),
        new(Trick, "Trick", 8, Ability, 3, 30),
        new(SecondBattlehorn, "Second Battlehorn", 10, Ability, 2, Cast: 1),
        new(Shieldsplitter, "Shieldsplitter", 12, Weaponskill, 2.5f, 3),
        new(SpinningAxe, "Spinning Axe", 14, Weaponskill, 5, 3),
        new(GaleAxe, "Gale Axe", 16, Weaponskill, 5, 3),
        new(TemperedRelease, "Tempered Release", 18, Ability, 30),
        new(ThirdBattlehorn, "Third Battlehorn", 20, Ability, 2, Cast: 1),
        new(Borrow, "Borrow", 22, Ability, 30),
        new(BorrowBeast, "Borrow", 22, Ability, 30),
        new(BorrowVile, "Borrow", 22, Ability, 30),
        new(BorrowSeed, "Borrow", 22, Ability, 30),
        new(BorrowScale, "Borrow", 22, Ability, 30),
        new(BeastMode, "Beast Mode", 22, Ability, 2.5f),
        new(Beastskin, "Beastskin", 22, Ability, 90),
        new(Vileskin, "Vileskin", 22, Ability, 90),
        new(Seedsower, "Seedsower", 22, Ability, 90, 0, 6, Circle),
        new(QuellingWave, "Quelling Wave", 22, Spell, 2.5f, 30),
        new(Scaleskin, "Scaleskin", 22, Ability, 90),
        new(ShieldCharge, "Shield Charge", 24, Ability, 60, 20, 6, Circle),
        new(Rally, "Rally", 28, Ability, 120),
        new(RallyingCheer, "Rallying Cheer", 40, Ability, 120),
        new(BrutalRage, "Brutal Rage", 50, Weaponskill, 5, 25, 6, Circle),
        new(HawkishTalons, "Hawkish Talons", 50, Weaponskill, 5, 25, 6, Circle),
        new(RisenFall, "Risen Fall", 50, Weaponskill, 5, 25, 6, Circle),
        new(Calamity, "Calamity", 50, Weaponskill, 5, 10, 10, Line),
    ];

    public static readonly Sources Sources = new("Beastmaster", "7.58",
    [
        "Data of the game itself: skills, traits, effects and all 50 beasts (patch 7.58)",
        "Consolegameswiki: Beastmaster, Trick, Tempered Release, Parting Blow, First Battlehorn, Wild Heart II, Master's Bestiary (pages about patch 7.56)",
        "Eorzean Tavern: Beastmaster (page about patch 7.56)",
        "Boss Mod, its module for Beastmaster (BSD-3, 27 December 2026), for how a combo goes on after Sunstrider and Moonstalker",
    ],
    [
        "The official job guide has no strengths for this job. They come from the texts in the game.",
        "The game's data names 2 seconds for the horns. The pages say 90 seconds in a fight, from the moment the beast leaves.",
        "The official text of a horn says that it resets Tempered Release and Borrow. The traits for it only come at level 30 and 34, and these are used.",
        "Eorzean Tavern says that auto-attacks fill both gauges. The traits name them only for the gauge of the beast, and combos for the own one. That is used.",
        "No source tells how strong a combo is in potency, only 1.2, 1.5 and 2 times, and up to 3 times for five in a row. It is taken as so many times the skill that completes it, on top of its own damage.",
        "No source tells how much TP a beast gets for each hit and how strong its hits are. The simulator uses 10 TP and 90 potency every 3 seconds.",
        "No source tells how strong Smash Axe and Shield Charge are below level 38, and how long a beast needs to leave. The simulator uses 120 and 200 potency, and 1.5 seconds.",
        "Whether a normal axe or Trick goes on with a combo after Sunstrider or Moonstalker isn't written anywhere. The simulator lets it, with 1.2 times.",
    ]);
}
