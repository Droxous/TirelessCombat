using System.Collections.Generic;
using TirelessCombat.Core;

namespace WrathCombo.AutoRotation;

public class AutoRotationConfig
{
    public bool Enabled;
    public bool InCombatOnly = true;
    public bool BypassQuest;
    public bool BypassFATE;
    public bool BypassBuffs;
    public int CombatDelay = 1;
    public bool EnableInInstance;
    public bool DisableAfterInstance;
    public DPSRotationMode DPSRotationMode = DPSRotationMode.Smart;
    public HealerRotationMode HealerRotationMode = HealerRotationMode.Lowest_Current;
    public HealerSettings HealerSettings = new();
    public DPSSettings DPSSettings = new();
    public int Throttler = 50;
    public bool OrbwalkerIntegration;
    public float QueueWindow = 0.3f;
    public bool PauseWhenNoTarget;

    /// <summary>What helps while the player presses the buttons.</summary>
    public PlayStyle ByHand;

    /// <summary>Walk up to an enemy that is out of reach, if nobody else does.</summary>
    public bool WalksToEnemies = true;

    /// <summary>Attack back when nothing is selected, also when the player or another plugin does the choosing.</summary>
    public bool FightsBack = true;

    /// <summary>The simple mode plays the rotations of Tireless Combat where there is one. Otherwise those of Wrath Combo.</summary>
    public bool PlaysOwnRotations = true;

    /// <summary>A tank keeps the stance on in duties, unless another tank has it.</summary>
    public bool KeepsStance = true;

    /// <summary>Skills that help others, also without being a healer.</summary>
    public bool ProtectsAllies = true;

    /// <summary>How much health enemies lose in a second, learned from fights. The key is made of job, level and group.</summary>
    public Dictionary<uint, double> UsualPower = [];

    /// <summary>The burst waits when the enemy is about to go away or to become weak, or when the group bursts soon.</summary>
    public bool PlansFights = true;

    /// <summary>The first hit comes when the countdown of the group ends, if an enemy is selected.</summary>
    public bool StartsWithCountdown = true;

    /// <summary>Keeps in mind how hard enemies hit, how long they live, and how the group does.</summary>
    public bool Learns = true;

    /// <summary>Earlier heals and more defence.</summary>
    public CareMode Care;

    /// <summary>While fighting it doesn't gather more enemies than the group can survive.</summary>
    public bool ChecksPulls = true;

    /// <summary>Provoke and Shirk when another tank has to take over. Off at first, because other players may have agreed on something else.</summary>
    public bool SwapsTanks;

    /// <summary>A short report in the chat after a fight in which something could be better.</summary>
    public bool TellsReport;

    public bool EatsFood;

    /// <summary>The meal, 0 if none was chosen.</summary>
    public uint Food;

    /// <summary>Potions that bring back health.</summary>
    public bool UsesPotions;

    /// <summary>Potions that make stronger, in the burst against a boss.</summary>
    public bool UsesStrengthPotions;

    public LimitBreakUse LimitBreak;

    /// <summary>Enemies that should only be weakened: the kind, and the percent of health at which it stops.</summary>
    public Dictionary<uint, int> Spared = [];

    /// <summary>The good defaults of 0.2 were put in place once.</summary>
    public bool HasNewDefaults;

    /// <summary>Jobs that already got the simple mode by themselves. It isn't switched on again when the player switches it off.</summary>
    public HashSet<uint> PreparedJobs = [];
}

public enum CareMode
{
    /// <summary>When the group had a hard time in this place lately.</summary>
    WhenNeeded = 0,
    Always = 1,
    Never = 2,
}

public enum PlayStyle
{
    /// <summary>The normal button turns into the right skill.</summary>
    OneButton = 0,

    /// <summary>The next skill is shown, and nothing else happens.</summary>
    Suggestions = 1,
}

public class DPSSettings
{
    public bool FATEPriority = false;
    public bool QuestPriority = false;
    public bool TreasureHuntPriority = false;
    public int? DPSAoETargets = 3;
    public bool PreferNonCombat = false;
    public bool OnlyAttackInCombat = true;
    public bool DPSAlwaysHardTarget = false;
    public float MaxDistance = 30;
    public bool IgnoreRangeInBoss = true;
    public bool AoEIgnoreManual = false;
    public bool AoEOnlyWhenTargeting = false;
    public bool UnTargetAndDisableForPenalty = true;
}

public class HealerSettings
{
    public int SingleTargetHPP = 70;
    public int AoETargetHPP = 80;
    public int SingleTargetRegenHPP = 60;
    public int SingleTargetExcogHPP = 50;
    public bool IncludeShields = false;
    public int? AoEHealTargetCount = 2;
    public int HealDelay = 1;
    public bool ManageKardia = true;
    public bool KardiaTanksOnly = false;
    public bool AutoRez = true;
    public bool AutoRezRequireSwift = false;
    public bool AutoRezDPSJobs = true;
    public bool AutoRezDPSJobsHealersOnly = false;
    public bool AutoRezOutOfParty = false;
    public bool AutoCleanse = true;
    public bool PreEmptiveHoT = false;
    public bool IncludeNPCs = true;
    public bool HealerAlwaysHardTarget = false;
    public bool HandleRaidwides = true;
    public bool HandleTankbusters = true;

}
