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
        public const uint
            SingleTargetDPS = 1_000_000,
            AoEDPS = 1_000_001,
            SingleTargetHeals = 1_000_002,
            AoeHeals = 1_000_003,
            Cease = 1_000_004,
            Items = 2_000_000;

        public static class Buffs
        {
            public const ushort Raised = 148, Transcendent = 2648;
        }

        public static class Debuffs
        {
            public const ushort Stun = 2, Weakness = 43, BrinkOfDeath = 44;
        }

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

    internal static class HealRetargeting
    {
        public static bool RetargetSettingOn => true;
    }

    /// <summary>Nobody else has a burst that is known here.</summary>
    internal static class Bursting
    {
        public static bool PartyIsBursting => false;

        public static bool PlayerIsBursting => false;

        public static bool PlayerIsDamageBuffed => false;
    }

    // Where to stand is shown on the screen, and every hit comes from the right side here.
    internal partial class DRG
    {
        private static void ReportDRGPositionalHints()
        {
        }
    }

    internal partial class MNK
    {
        private static void ReportMNKPositionalHints()
        {
        }
    }

    internal partial class NIN
    {
        private static void ReportNINPositionalHints()
        {
        }
    }

    internal partial class RPR
    {
        private static void ReportRPRPositionalHints()
        {
        }
    }

    internal partial class SAM
    {
        private static void ReportSAMPositionalHints(bool gekko, bool kasha)
        {
        }
    }

    internal partial class VPR
    {
        private static void ReportVPRPositionalHints(bool vicewinderBuffPrio)
        {
        }
    }

    /// <summary>The clock of the computer, for the old code. It follows the simulated one.</summary>
    internal static class Environment
    {
        public static long TickCount64 => (long)((Seam.World.Now + 1000) * 1000);
    }

    internal static class Items
    {
        public enum PotionType
        {
            Strength,
            Dex,
            Vit,
            Int,
            Mind,
        }

        public static uint GetStrongestPotionRow(PotionType type) => 0;

        public static uint UseItem(uint item) => 0;
    }

    internal static class ContentSpecificActions
    {
        public static bool TryGet(ref uint actionID, out uint action, bool healing = false)
        {
            action = 0;
            return false;
        }
    }
}
