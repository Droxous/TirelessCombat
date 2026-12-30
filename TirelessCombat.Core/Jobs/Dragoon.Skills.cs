using static TirelessCombat.Core.Jobs.SkillKind;
using static TirelessCombat.Core.Jobs.SkillShape;

namespace TirelessCombat.Core.Jobs;

public sealed partial class Dragoon
{
    public const uint
        TrueThrust = 75,
        VorpalThrust = 78,
        LifeSurge = 83,
        FullThrust = 84,
        LanceCharge = 85,
        DoomSpike = 86,
        Disembowel = 87,
        ChaosThrust = 88,
        PiercingTalon = 90,
        Jump = 92,
        DragonfireDive = 96,
        FangAndClaw = 3554,
        Geirskogul = 3555,
        WheelingThrust = 3556,
        BattleLitany = 3557,
        SonicThrust = 7397,
        MirageDive = 7399,
        Nastrond = 7400,
        CoerthanTorment = 16477,
        HighJump = 16478,
        RaidenThrust = 16479,
        Stardiver = 16480,
        DraconianFury = 25770,
        HeavensThrust = 25771,
        ChaoticSpring = 25772,
        WyrmwindThrust = 25773,
        Drakesbane = 36952,
        RiseOfTheDragon = 36953,
        LanceBarrage = 36954,
        SpiralBlow = 36955,
        Starcross = 36956;

    public const uint
        HasLifeSurge = 116,
        HasChaosThrust = 118,
        HasBattleLitany = 786,
        HasDiveReady = 1243,
        HasDraconianFire = 1863,
        HasLanceCharge = 1864,
        HasChaoticSpring = 2719,
        HasPowerSurge = 2720,
        HasNastrondReady = 3844,
        HasDragonsFlight = 3845,
        HasStarcrossReady = 3846;

    public static readonly SkillFact[] Facts =
    [
        new(TrueThrust, "True Thrust", 1, Weaponskill, 2.5f, 3),
        new(VorpalThrust, "Vorpal Thrust", 4, Weaponskill, 2.5f, 3),
        new(LifeSurge, "Life Surge", 6, Ability, 40),
        new(PiercingTalon, "Piercing Talon", 15, Weaponskill, 2.5f, 20),
        new(Disembowel, "Disembowel", 18, Weaponskill, 2.5f, 3),
        new(FullThrust, "Full Thrust", 26, Weaponskill, 2.5f, 3),
        new(LanceCharge, "Lance Charge", 30, Ability, 60),
        new(Jump, "Jump", 30, Ability, 30, 20),
        new(DoomSpike, "Doom Spike", 40, Weaponskill, 2.5f, 10, 10, Line),
        new(ChaosThrust, "Chaos Thrust", 50, Weaponskill, 2.5f, 3),
        new(DragonfireDive, "Dragonfire Dive", 50, Ability, 120, 20, 5, Circle),
        new(BattleLitany, "Battle Litany", 52, Ability, 120, 0, 30, Circle),
        new(FangAndClaw, "Fang and Claw", 56, Weaponskill, 2.5f, 3),
        new(WheelingThrust, "Wheeling Thrust", 58, Weaponskill, 2.5f, 3),
        new(Geirskogul, "Geirskogul", 60, Ability, 60, 15, 15, Line),
        new(SonicThrust, "Sonic Thrust", 62, Weaponskill, 2.5f, 10, 10, Line),
        new(Drakesbane, "Drakesbane", 64, Weaponskill, 2.5f, 3),
        new(MirageDive, "Mirage Dive", 68, Ability, 1, 20),
        new(Nastrond, "Nastrond", 70, Ability, 2, 15, 15, Line),
        new(CoerthanTorment, "Coerthan Torment", 72, Weaponskill, 2.5f, 10, 10, Line),
        new(HighJump, "High Jump", 74, Ability, 30, 20),
        new(RaidenThrust, "Raiden Thrust", 76, Weaponskill, 2.5f, 3),
        new(Stardiver, "Stardiver", 80, Ability, 30, 20, 5, Circle),
        new(DraconianFury, "Draconian Fury", 82, Weaponskill, 2.5f, 10, 10, Line),
        new(HeavensThrust, "Heavens' Thrust", 86, Weaponskill, 2.5f, 3),
        new(ChaoticSpring, "Chaotic Spring", 86, Weaponskill, 2.5f, 3),
        new(WyrmwindThrust, "Wyrmwind Thrust", 90, Ability, 10, 15, 15, Line),
        new(RiseOfTheDragon, "Rise of the Dragon", 92, Ability, 1, 20, 5, Circle),
        new(LanceBarrage, "Lance Barrage", 96, Weaponskill, 2.5f, 3),
        new(SpiralBlow, "Spiral Blow", 96, Weaponskill, 2.5f, 3),
        new(Starcross, "Starcross", 100, Ability, 1, 20, 5, Circle),
    ];

    public static readonly Sources Sources = new("Dragoon and Lancer", "7.58",
    [
        "The Balance: leveling, basic guide, openers and questions (27 June 2026, patch 7.5)",
        "Guild Order: Dragoon guide (30 November 2026, patch 7.58)",
        "Official job guide, for levels, recast times and strength at level 100",
        "Consolegameswiki, for the strength below level 100",
        "Data of the game itself, through XIVAPI (patch 7.58)",
    ],
    [
        "The Balance has Doom Spike before level 40 and Sonic Thrust before 62. The game says 40 and 62.",
        "The leveling page of The Balance still ends the combos of level 64 with Wheeling Thrust and Fang and Claw. It is Drakesbane since patch 7.0.",
        "The skill list of The Balance has other strengths for Spiral Blow, Stardiver and Starcross than the official guide. The official ones are used.",
        "No source names the strength of Drakesbane below level 86, of Wyrmwind Thrust below 94, and of Fang and Claw and Wheeling Thrust below 94. The simulator uses 380, 420 and 40 less than at 94.",
    ]);
}
