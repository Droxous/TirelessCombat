using static TirelessCombat.Core.Jobs.SkillKind;
using static TirelessCombat.Core.Jobs.SkillShape;

namespace TirelessCombat.Core.Jobs;

public sealed partial class Bard
{
    public const uint
        HeavyShot = 97,
        StraightShot = 98,
        VenomousBite = 100,
        RagingStrikes = 101,
        QuickNock = 106,
        Barrage = 107,
        Bloodletter = 110,
        Windbite = 113,
        MagesBallad = 114,
        ArmysPaeon = 116,
        RainOfDeath = 117,
        BattleVoice = 118,
        EmpyrealArrow = 3558,
        WanderersMinuet = 3559,
        IronJaws = 3560,
        Sidewinder = 3562,
        PitchPerfect = 7404,
        Troubadour = 7405,
        CausticBite = 7406,
        Stormbite = 7407,
        NaturesMinne = 7408,
        RefulgentArrow = 7409,
        Shadowbite = 16494,
        BurstShot = 16495,
        ApexArrow = 16496,
        Ladonsbite = 25783,
        BlastArrow = 25784,
        RadiantFinale = 25785,
        WideVolley = 36974,
        HeartbreakShot = 36975,
        ResonantArrow = 36976,
        RadiantEncore = 36977;

    public const uint
        HasVenomousBite = 124,
        HasRagingStrikes = 125,
        HasBarrage = 128,
        HasWindbite = 129,
        HasBattleVoice = 141,
        HasCausticBite = 1200,
        HasStormbite = 1201,
        HasNaturesMinne = 1202,
        HasArmysMuse = 1932,
        HasArmysEthos = 1933,
        HasTroubadour = 1934,
        HasBlastArrowReady = 2692,
        HasRadiantFinale = 2722,
        HasHawksEye = 3861,
        HasResonantArrowReady = 3862,
        HasRadiantEncoreReady = 3863;

    /// <summary>What <see cref="Gauge.Song"/> says.</summary>
    public const int NoSong = 0, Ballad = 1, Paeon = 2, Minuet = 3;

    public static readonly SkillFact[] Facts =
    [
        new(HeavyShot, "Heavy Shot", 1, Weaponskill, 2.5f, 25),
        new(StraightShot, "Straight Shot", 2, Weaponskill, 2.5f, 25),
        new(RagingStrikes, "Raging Strikes", 4, Ability, 120),
        new(VenomousBite, "Venomous Bite", 6, Weaponskill, 2.5f, 25),
        new(Bloodletter, "Bloodletter", 12, Ability, 15, 25, Charges: 2),
        new(QuickNock, "Quick Nock", 18, Weaponskill, 2.5f, 12, 12, Cone),
        new(WideVolley, "Wide Volley", 25, Weaponskill, 2.5f, 25, 5, Circle),
        new(Windbite, "Windbite", 30, Weaponskill, 2.5f, 25),
        new(MagesBallad, "Mage's Ballad", 30, Ability, 120),
        new(Barrage, "Barrage", 38, Ability, 120),
        new(ArmysPaeon, "Army's Paeon", 40, Ability, 120),
        new(RainOfDeath, "Rain of Death", 45, Ability, 15, 25, 8, Circle, Charges: 2),
        new(BattleVoice, "Battle Voice", 50, Ability, 120, 0, 30, Circle),
        new(WanderersMinuet, "the Wanderer's Minuet", 52, Ability, 120),
        new(PitchPerfect, "Pitch Perfect", 52, Ability, 1, 25, 5, Circle),
        new(EmpyrealArrow, "Empyreal Arrow", 54, Ability, 15, 25),
        new(IronJaws, "Iron Jaws", 56, Weaponskill, 2.5f, 25),
        new(Sidewinder, "Sidewinder", 60, Ability, 60, 25),
        new(Troubadour, "Troubadour", 62, Ability, 120, 0, 30, Circle),
        new(CausticBite, "Caustic Bite", 64, Weaponskill, 2.5f, 25),
        new(Stormbite, "Stormbite", 64, Weaponskill, 2.5f, 25),
        new(NaturesMinne, "Nature's Minne", 66, Ability, 120, 0, 30, Circle),
        new(RefulgentArrow, "Refulgent Arrow", 70, Weaponskill, 2.5f, 25),
        new(Shadowbite, "Shadowbite", 72, Weaponskill, 2.5f, 25, 5, Circle),
        new(BurstShot, "Burst Shot", 76, Weaponskill, 2.5f, 25),
        new(ApexArrow, "Apex Arrow", 80, Weaponskill, 2.5f, 25, 25, Line),
        new(Ladonsbite, "Ladonsbite", 82, Weaponskill, 2.5f, 12, 12, Cone),
        new(BlastArrow, "Blast Arrow", 86, Weaponskill, 2.5f, 25, 25, Line),
        new(RadiantFinale, "Radiant Finale", 90, Ability, 110, 0, 30, Circle),
        new(HeartbreakShot, "Heartbreak Shot", 92, Ability, 15, 25, Charges: 3),
        new(ResonantArrow, "Resonant Arrow", 96, Weaponskill, 2.5f, 25, 5, Circle),
        new(RadiantEncore, "Radiant Encore", 100, Weaponskill, 2.5f, 25, 5, Circle),
    ];

    public static readonly Sources Sources = new("Bard and Archer", "7.58",
    [
        "The Balance: leveling guide and basic guide (27 December 2025, patch 7.4)",
        "Guild Order: Bard guide (30 November 2026, patch 7.58)",
        "Consolegameswiki, for the strength below level 100",
        "Data of the game itself, through XIVAPI (patch 7.58)",
    ],
    [
        "The Balance uses the group shots from two enemies on at low levels, Guild Order from three on at level 100. By the numbers two are enough at every level, except for Quick Nock from level 76 to 81.",
        "The guides hold two stacks of Pitch Perfect against an Empyreal Arrow that would give too many. Here Empyreal Arrow goes first and Pitch Perfect with three stacks right after it.",
        "The guides leave Iron Jaws to the last weaponskill of the burst, with 4 to 7 s left of the bites otherwise. Here it comes later, just before they run out.",
        "The simulator lets Repertoire come at 42, 39, 36 and so on seconds of a song, as The Balance says, and Quick Nock and Ladonsbite roll once for Hawk's Eye, no matter how many they hit.",
        "What the songs, Battle Voice and Radiant Finale do for the rest of the group is not counted.",
    ]);
}
