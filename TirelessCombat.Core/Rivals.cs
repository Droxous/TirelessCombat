namespace TirelessCombat.Core;

/// <summary>A plugin as Dalamud lists it.</summary>
public readonly record struct OtherPlugin(string InternalName, string Name, bool IsLoaded);

/// <summary>What has to be done with the old names of the calls.</summary>
public enum OldNames
{
    /// <summary>Answer them.</summary>
    Answer,

    /// <summary>Stop answering and take them off.</summary>
    TakeOff,

    /// <summary>Wrath Combo has put its own answers in place. They must not be touched.</summary>
    LeaveAlone,
}

/// <summary>Other plugins that press buttons too.</summary>
public static class Rivals
{
    public const string WrathCombo = "WrathCombo";

    /// <summary>Plugins that fight on their own. While one of them runs, this one presses nothing.</summary>
    private static readonly string[] Fighters = [WrathCombo, "RotationSolver", "RotationSolverReborn"];

    public static OtherPlugin? RunningFighter(IEnumerable<OtherPlugin> plugins)
    {
        foreach (var plugin in plugins)
        {
            if (plugin.IsLoaded && Fighters.Contains(plugin.InternalName, StringComparer.OrdinalIgnoreCase))
                return plugin;
        }

        return null;
    }

    public static bool HasWrathCombo(IEnumerable<OtherPlugin> plugins) => plugins.Any(x => x.InternalName == WrathCombo);

    /// <summary>The calls named after Wrath Combo are only answered while it isn't installed.</summary>
    public static OldNames ForOldNames(IEnumerable<OtherPlugin> plugins)
    {
        var found = plugins.Where(x => x.InternalName == WrathCombo).ToArray();
        return found.Length == 0 ? OldNames.Answer : found.Any(x => x.IsLoaded) ? OldNames.LeaveAlone : OldNames.TakeOff;
    }
}

/// <summary>Why nothing is pressed automatically.</summary>
public enum HoldReason
{
    None,
    Off,
    OtherPlayers,
    OtherPlugin,
    BossRotation,
}

public static class Safety
{
    /// <summary>The one place that decides whether buttons may be pressed automatically at all.</summary>
    public static HoldReason Check(bool isOn, bool isFightingPlayers, bool hasRunningFighter, bool hasBossRotation) =>
        isFightingPlayers ? HoldReason.OtherPlayers
        : hasRunningFighter ? HoldReason.OtherPlugin
        : hasBossRotation ? HoldReason.BossRotation
        : isOn ? HoldReason.None : HoldReason.Off;
}
