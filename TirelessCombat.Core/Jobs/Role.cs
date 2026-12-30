using static TirelessCombat.Core.Jobs.SkillKind;
using static TirelessCombat.Core.Jobs.SkillShape;

namespace TirelessCombat.Core.Jobs;

/// <summary>The skills that all jobs of a kind share.</summary>
public static class Role
{
    public const uint
        Rampart = 7531,
        Reprisal = 7535,
        ArmsLength = 7548,
        Swiftcast = 7561,
        LucidDreaming = 7562;

    public const uint
        HasSwiftcast = 167,
        HasRampart = 1191,
        HasReprisal = 1193,
        HasLucidDreaming = 1204,
        HasArmsLength = 1209;

    public static readonly SkillFact[]
        Tank =
        [
            new(Rampart, "Rampart", 8, Ability, 90),
            new(Reprisal, "Reprisal", 22, Ability, 60, 0, 5, Circle),
            new(ArmsLength, "Arm's Length", 32, Ability, 120),
        ],
        Magic =
        [
            new(LucidDreaming, "Lucid Dreaming", 14, Ability, 60),
            new(Swiftcast, "Swiftcast", 18, Ability, 40),
        ];
}
