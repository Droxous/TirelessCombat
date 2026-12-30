namespace TirelessCombat.Core;

// The numbers in this file are what other plugins send and expect, so they never change.

/// <summary>What another plugin can set while it has control.</summary>
public enum AutoRotationConfigOption
{
    InCombatOnly = 0,
    DPSRotationMode = 1,
    HealerRotationMode = 2,
    FATEPriority = 3,
    QuestPriority = 4,
    SingleTargetHPP = 5,
    AoETargetHPP = 6,
    SingleTargetRegenHPP = 7,
    ManageKardia = 8,
    AutoRez = 9,
    AutoRezDPSJobs = 10,
    AutoCleanse = 11,
    IncludeNPCs = 12,
    OnlyAttackInCombat = 13,
    OrbwalkerIntegration = 14,
    AutoRezOutOfParty = 15,
    DPSAoETargets = 16,
    SingleTargetExcogHPP = 17,
    AutoRezDPSJobsHealersOnly = 18,
    DPSAlwaysHardTarget = 19,
    HealerAlwaysHardTarget = 20,
    BypassQuest = 21,
    BypassFATE = 22,
    IgnoreRangeInBoss = 23,
    UnTargetAndDisableForPenalty = 24,
    IncludeShields = 25,
}

/// <summary>Which enemy is attacked.</summary>
public enum DPSRotationMode
{
    Manual = 0,
    Highest_Max = 1,
    Lowest_Max = 2,
    Highest_Current = 3,
    Lowest_Current = 4,
    Tank_Target = 5,
    Nearest = 6,
    Furthest = 7,

    /// <summary>The choice of Tireless Combat itself. Wrath Combo doesn't know this one.</summary>
    Smart = 100,
}

/// <summary>Who is healed first.</summary>
public enum HealerRotationMode
{
    Manual = 0,
    Highest_Current = 1,
    Lowest_Current = 2,
}

/// <summary>The answer to a call that sets something.</summary>
public enum SetResult
{
    IGNORED = -1,
    Okay = 0,
    OkayWorking = 1,
    IPCDisabled = 10,
    InvalidLease = 11,
    BlacklistedLease = 12,
    Duplicate = 13,
    PlayerNotAvailable = 14,
    InvalidConfiguration = 15,
    InvalidValue = 16,
}

/// <summary>Why a plugin lost control. The names are the ones other plugins know.</summary>
public enum CancellationReason
{
    WrathUserManuallyCancelled = 0,
    LeaseePluginDisabled = 1,
    WrathPluginDisabled = 2,
    LeaseeReleased = 3,
    AllServicesSuspended = 4,
    JobChanged = 5,
}

public enum ComboTargetTypeKeys
{
    SingleTargetDPS = 0,
    AoEDPS = 1,
    SingleTargetHeals = 2,
    AoEHeals = 3,
    Other = 4,
}

public enum ComboSimplicityLevelKeys
{
    Simple = 0,
    Advanced = 1,
    Other = 2,
}

public enum ComboStateKeys
{
    Enabled = 0,
    AutoMode = 1,
}

/// <summary>Where the next attack wants the player to stand.</summary>
public enum PositionalDirection : byte
{
    None = 0,
    Rear = 1,
    Flank = 2,
    Unknown = 3,
}

public static class ControlOptions
{
    /// <summary>What kind of value an option takes.</summary>
    public static Type TypeOf(AutoRotationConfigOption option) => option switch
    {
        AutoRotationConfigOption.DPSRotationMode => typeof(DPSRotationMode),
        AutoRotationConfigOption.HealerRotationMode => typeof(HealerRotationMode),
        AutoRotationConfigOption.SingleTargetHPP
            or AutoRotationConfigOption.AoETargetHPP
            or AutoRotationConfigOption.SingleTargetRegenHPP
            or AutoRotationConfigOption.SingleTargetExcogHPP
            or AutoRotationConfigOption.DPSAoETargets => typeof(int),
        _ => typeof(bool),
    };

    /// <summary>
    ///     Reads an option and its value as another plugin sent them: numbers of any kind, enums of its own, or booleans.
    ///     Dalamud hands them over as plain objects.
    /// </summary>
    public static SetResult Read(object? option, object? value, out AutoRotationConfigOption known, out int number)
    {
        known = default;
        number = 0;
        if (!TryNumber(option, out var id) || !Enum.IsDefined((AutoRotationConfigOption)id))
            return SetResult.InvalidConfiguration;
        known = (AutoRotationConfigOption)id;

        if (!TryNumber(value, out number))
            return SetResult.InvalidValue;
        var type = TypeOf(known);
        if (type == typeof(bool))
            number = number != 0 ? 1 : 0;
        else if (type.IsEnum && !Enum.IsDefined(type, number))
            return SetResult.InvalidValue;
        return SetResult.Okay;
    }

    /// <summary>The value in the kind the option has.</summary>
    public static object ToValue(AutoRotationConfigOption option, int number)
    {
        var type = TypeOf(option);
        return type == typeof(bool) ? number != 0 : type.IsEnum ? Enum.ToObject(type, number) : number;
    }

    public static bool TryNumber(object? value, out int number)
    {
        number = 0;
        if (value is null)
            return false;
        try
        {
            number = Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);
            return true;
        }
        catch (Exception e) when (e is FormatException or InvalidCastException or OverflowException)
        {
            return false;
        }
    }
}
