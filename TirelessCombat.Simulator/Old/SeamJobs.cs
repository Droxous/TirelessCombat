#pragma warning disable IDE1006, CA2211
using TirelessCombat.Core.Jobs;
using TirelessCombat.Simulator;
using WrathCombo.CustomComboNS.Functions;

namespace WrathCombo.Combos.PvE.ALL
{
    internal static class NothingHere;
}

namespace WrathCombo.Combos.PvE
{
    internal static class All
    {
        public const uint Cease = 0, Items = uint.MaxValue;

        public static class Enums
        {
            public enum PartyRequirement
            {
                No,
                Yes,
            }

            public enum BossAvoidance
            {
                Off = 1,
                On,
            }
        }
    }

    internal static class Items
    {
        public enum PotionType
        {
            Strength,
        }

        public static uint GetStrongestPotionRow(PotionType type) => 0;

        public static uint UseItem(uint item) => 0;
    }

    internal static class ContentSpecificActions
    {
        public static bool TryGet(ref uint actionID, out uint action)
        {
            action = 0;
            return false;
        }
    }

    internal static class RoleActions
    {
        public static class Melee
        {
            public static bool CanLegSweep() => false;
        }
    }

    internal sealed class MeleeRole
    {
        public uint TrueNorth => 7546;
        public uint Feint => 7549;
        public uint SecondWind => 7541;
        public uint Bloodbath => 7542;
        public uint LegSweep => 7863;

        public bool CanTrueNorth() => false;

        public bool CanFeint() => false;

        public bool CanSecondWind(int health) => false;

        public bool CanBloodBath(int health) => false;
    }

    internal static class TankRole
    {
        public static class Buffs
        {
            public const ushort Rampart = (ushort)TankSkillsIds.HasRampart, ArmsLength = (ushort)TankSkillsIds.HasArmsLength;
        }

        public static class Debuffs
        {
            public const ushort Reprisal = (ushort)TankSkillsIds.HasReprisal;
        }
    }

    internal static class TankSkillsIds
    {
        public const uint HasRampart = TirelessCombat.Core.Jobs.Paladin.HasRampart;
        public const uint HasArmsLength = TirelessCombat.Core.Jobs.Paladin.HasArmsLength;
        public const uint HasReprisal = TirelessCombat.Core.Jobs.Paladin.HasReprisal;
    }

    internal class Melee : CustomComboFunctions
    {
        protected static MeleeRole Role { get; } = new();
    }

    internal class Tank : CustomComboFunctions
    {
        internal static class Role
        {
            public const uint Rampart = 7531, Reprisal = 7535, ArmsLength = 7548, LowBlow = 7540, Interject = 7538;

            public static class Buffs
            {
                public const ushort Rampart = TankRole.Buffs.Rampart, ArmsLength = TankRole.Buffs.ArmsLength;
            }

            public static class Debuffs
            {
                public const ushort Reprisal = TankRole.Debuffs.Reprisal;
            }

            public static bool CanRampart(int health = 100) => ActionReady(Rampart) && PlayerHealthPercentageHp() <= health;

            public static bool CanReprisal(int healthPercent = 100, int? enemyCount = null, bool checkTargetForDebuff = true) =>
                ActionReady(Reprisal) && PlayerHealthPercentageHp() <= healthPercent && NumberOfEnemiesInRange(Reprisal) >= (enemyCount ?? 1);

            public static bool CanArmsLength(int count, int avoid) => ActionReady(ArmsLength) && NumberOfEnemiesInRange(Reprisal) >= count;

            public static bool CanLowBlow() => false;

            public static bool CanInterject() => false;
        }
    }

    internal partial class DRG : Melee
    {
        private static void ReportDRGPositionalHints()
        {
        }

        /// <summary>The settings as they come.</summary>
        internal static class Config
        {
            public static UserData DRG_BalanceContent = null!;
            public static bool DRG_Opener_Potion, DRG_Opener_PrepullBlock, DRG_ST_DoubleMirage;
            public static int DRG_SelectedOpener, DRG_ST_GeirskogulBossHPOption, DRG_ST_GeirskogulBossAddsHPOption, DRG_ST_GeirskogulTrashHPOption,
                DRG_ST_BattleLitanyHPBossOption, DRG_ST_BattleLitanyHPOption, DRG_ST_LanceChargeHPBossOption, DRG_ST_LanceChargeHPOption,
                DRG_ST_DragonfireDiveHPBossOption, DRG_ST_DragonfireDiveHPOption;
        }
    }

    internal partial class PLD : Tank
    {
        /// <summary>Only the simple mode is played, which has its own numbers.</summary>
        internal static class Config
        {
            public static UserData PLD_Balance_Content = null!;
            public static bool PLD_AoE_AdvancedMode_CircleOfScorn_ManualPooling, PLD_AoE_AdvancedMode_Intervene_ManualPooling, PLD_AoE_AdvancedMode_SpiritsWithin_ManualPooling, PLD_Mitigation_Boss_Bulwark_Align, PLD_Mitigation_Boss_Sentinel_First, PLD_Opener_Potion, PLD_Opener_PrepullBlock, PLD_ST_AdvancedMode_CircleOfScorn_ManualPooling, PLD_ST_AdvancedMode_Intervene_ManualPooling, PLD_ST_AdvancedMode_SpiritsWithin_ManualPooling;
            public static int PLD_AoE_AdvancedMode_GoringBladePrioritize,
                PLD_AoE_FoF_BossOption,
                PLD_AoE_FoF_HPOption,
                PLD_AoE_InterveneTimeStill,
                PLD_AoE_Intervene_Charges,
                PLD_AoE_Intervene_Distance,
                PLD_AoE_Intervene_Movement,
                PLD_AoE_MP_Reserve,
                PLD_AoE_MitOptions,
                PLD_AoE_ShieldLob_SubOption,
                PLD_Mit_ArmsLength_Boss,
                PLD_Mit_ArmsLength_EnemyCount,
                PLD_Mit_Clemency_Health,
                PLD_Mit_DivineVeil_PartyRequirement,
                PLD_Mitigation_Boss_Bulwark_Threshold,
                PLD_Mitigation_Boss_SheltronDelay,
                PLD_Mitigation_Boss_SheltronOvercap_HealthThreshold,
                PLD_Mitigation_Boss_SheltronOvercap_Threshold,
                PLD_Mitigation_NonBoss_DivineVeil_Health,
                PLD_Mitigation_NonBoss_HallowedGround_Health,
                PLD_Mitigation_NonBoss_MitigationThreshold,
                PLD_ST_AdvancedMode_BalanceOpener_Intervene,
                PLD_ST_AdvancedMode_GoringBladePrioritize,
                PLD_ST_FoF_BossOption,
                PLD_ST_FoF_HPOption,
                PLD_ST_InterveneTimeStill,
                PLD_ST_Intervene_Charges,
                PLD_ST_Intervene_Distance,
                PLD_ST_Intervene_Movement,
                PLD_ST_MP_Reserve,
                PLD_ST_MitOptions,
                PLD_ST_ShieldLob_SubOption,
                PLD_SelectedOpener;
            public static object? PLD_Boss_Mit_DifficultyListSet, PLD_Mitigation_Boss_Bulwark_Difficulty, PLD_Mitigation_Boss_DivineVeil_Difficulty, PLD_Mitigation_Boss_Rampart_Difficulty, PLD_Mitigation_Boss_Reprisal_Difficulty, PLD_Mitigation_Boss_Sentinel_Difficulty, PLD_Mitigation_Boss_SheltronTankbuster_Difficulty;
        }
    }
}
