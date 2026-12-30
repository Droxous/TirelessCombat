using static TirelessCombat.Core.Jobs.SkillKind;
using static TirelessCombat.Core.Jobs.SkillShape;

namespace TirelessCombat.Core.Jobs;

public sealed partial class BlackMage
{
    public const uint
        Fire = 141,
        Blizzard = 142,
        Thunder = 144,
        Fire2 = 147,
        Transpose = 149,
        Fire3 = 152,
        Thunder3 = 153,
        Blizzard3 = 154,
        Scathe = 156,
        Manaward = 157,
        Manafont = 158,
        Freeze = 159,
        Flare = 162,
        LeyLines = 3573,
        Blizzard4 = 3576,
        Fire4 = 3577,
        Thunder4 = 7420,
        Triplecast = 7421,
        Foul = 7422,
        Thunder2 = 7447,
        Despair = 16505,
        UmbralSoul = 16506,
        Xenoglossy = 16507,
        Blizzard2 = 25793,
        HighFire2 = 25794,
        HighBlizzard2 = 25795,
        Amplifier = 25796,
        Paradox = 25797,
        HighThunder = 36986,
        HighThunder2 = 36987,
        FlareStar = 36989;

    public const uint
        HasThunder = 161,
        HasThunder2 = 162,
        HasThunder3 = 163,
        HasFirestarter = 165,
        HasLeyLines = 737,
        HasThunder4 = 1210,
        HasTriplecast = 1211,
        HasThunderhead = 3870,
        HasHighThunder = 3871,
        HasHighThunder2 = 3872;

    public static readonly SkillFact[] Facts =
    [
        .. Role.Magic,
        new(Blizzard, "Blizzard", 1, Spell, 2.5f, 25, Cast: 2),
        new(Fire, "Fire", 2, Spell, 2.5f, 25, Cast: 2),
        new(Transpose, "Transpose", 4, Ability, 5),
        new(Thunder, "Thunder", 6, Spell, 2.5f, 25),
        new(Blizzard2, "Blizzard II", 12, Spell, 2.5f, 25, 5, Circle, 3),
        new(Scathe, "Scathe", 15, Spell, 2.5f, 25),
        new(Fire2, "Fire II", 18, Spell, 2.5f, 25, 5, Circle, 3),
        new(Thunder2, "Thunder II", 26, Spell, 2.5f, 25, 5, Circle),
        new(Manaward, "Manaward", 30, Ability, 120),
        new(Manafont, "Manafont", 30, Ability, 120),
        new(Fire3, "Fire III", 35, Spell, 2.5f, 25, Cast: 3.5f),
        new(Blizzard3, "Blizzard III", 35, Spell, 2.5f, 25, Cast: 3.5f),
        new(UmbralSoul, "Umbral Soul", 35, Spell, 2.5f),
        new(Freeze, "Freeze", 40, Spell, 2.5f, 25, 5, Circle, 2),
        new(Thunder3, "Thunder III", 45, Spell, 2.5f, 25),
        new(Flare, "Flare", 50, Spell, 2.5f, 25, 5, Circle, 2),
        new(LeyLines, "Ley Lines", 52, Ability, 120, 0, 3, Circle, Charges: 2),
        new(Blizzard4, "Blizzard IV", 58, Spell, 2.5f, 25, Cast: 2),
        new(Fire4, "Fire IV", 60, Spell, 2.5f, 25, Cast: 2),
        new(Thunder4, "Thunder IV", 64, Spell, 2.5f, 25, 5, Circle),
        new(Triplecast, "Triplecast", 66, Ability, 60, Charges: 2),
        new(Foul, "Foul", 70, Spell, 2.5f, 25, 5, Circle, 2),
        new(Despair, "Despair", 72, Spell, 2.5f, 25, Cast: 2),
        new(Xenoglossy, "Xenoglossy", 80, Spell, 2.5f, 25),
        new(HighFire2, "High Fire II", 82, Spell, 2.5f, 25, 5, Circle, 3),
        new(HighBlizzard2, "High Blizzard II", 82, Spell, 2.5f, 25, 5, Circle, 3),
        new(Amplifier, "Amplifier", 86, Ability, 120),
        new(Paradox, "Paradox", 90, Spell, 2.5f, 25),
        new(HighThunder, "High Thunder", 92, Spell, 2.5f, 25),
        new(HighThunder2, "High Thunder II", 92, Spell, 2.5f, 25, 5, Circle),
        new(FlareStar, "Flare Star", 100, Spell, 2.5f, 25, 5, Circle, 2),
    ];

    public static readonly Sources Sources = new("Black Mage and Thaumaturge", "7.58",
    [
        "Data of the game itself (patch 7.58), for levels, recast times, traits and strength at level 100",
        "Consolegameswiki, for the strength below level 100",
        "The Balance: leveling and basic guide (19 December 2025, patch 7.4)",
        "Boss Mod, for what fire spells cost under Umbral Ice",
    ],
    [
        "The Balance always hits groups from 3 enemies on. Counted from the strength of the spells, below level 40 it only pays from 4 on, and from level 50 on already for 2.",
        "The Balance keeps Fire going until the mana is gone at the levels 50 to 59. Here the last of it goes into Flare, which does more.",
        "No source says so: Blizzard III gives back mana only if there was Umbral Ice before it, and as much as that one gives.",
        "The simulator lets the character stay inside of the Ley Lines, also while it walks. This is the same for both sides.",
    ]);
}
