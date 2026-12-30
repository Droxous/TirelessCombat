namespace TirelessCombat.Core;

/// <summary>What can keep the plugin from fighting.</summary>
public readonly record struct CheckInput
{
    public HoldReason Hold { get; init; }

    /// <summary>Who fights instead, if it is another plugin.</summary>
    public string? Rival { get; init; }

    public bool IsDead { get; init; }

    public bool IsMounted { get; init; }

    /// <summary>A cutscene, a conversation or something like that.</summary>
    public bool IsOccupied { get; init; }

    public bool IsPaused { get; init; }

    /// <summary>The game would punish every attack now.</summary>
    public bool HasPenalty { get; init; }

    /// <summary>At least one skill is switched on for the job.</summary>
    public bool HasFeatures { get; init; }

    public bool InCombat { get; init; }

    /// <summary>It waits until the fight has begun.</summary>
    public bool WaitsForFight { get; init; }

    /// <summary>Only what is selected is attacked, and nothing is.</summary>
    public bool NeedsSelection { get; init; }

    public bool HasTarget { get; init; }

    /// <summary>Enemies around that aren't attacked, by the reason for it.</summary>
    public int NotFighting { get; init; }

    public int OnNeverList { get; init; }

    public int Spared { get; init; }

    public int BehindWalls { get; init; }

    public int Invincible { get; init; }

    public bool InReach { get; init; }

    public Walk Walk { get; init; }

    public bool IsHeldByBoss { get; init; }

    /// <summary>The rotation has something to press.</summary>
    public bool HasSkill { get; init; }

    /// <summary>Seconds since the last skill.</summary>
    public double Quiet { get; init; }
}

/// <summary>Says in one line why nothing happens.</summary>
public static class SelfCheck
{
    /// <summary>So long nothing may happen before it is worth a word.</summary>
    private const double Patience = 3;

    /// <summary>Null if everything is as it should be.</summary>
    public static string? Explain(CheckInput x)
    {
        switch (x.Hold)
        {
            case HoldReason.Off:
                return null;
            case HoldReason.OtherPlayers:
                return "It never fights other players for you.";
            case HoldReason.OtherPlugin:
                return $"{x.Rival ?? "Another plugin"} fights already.";
            case HoldReason.BossRotation:
                return "The rotation of your boss plugin is on.";
        }

        if (x.IsDead)
            return "You are dead.";
        if (x.IsOccupied)
            return "The game doesn't allow skills right now.";
        if (x.IsMounted)
            return "You are mounted.";
        if (x.IsPaused)
            return "Paused until this fight is over.";
        if (!x.HasFeatures)
            return "No skill is switched on for this job. See Overview.";
        if (x.HasPenalty)
            return "An attack would hurt you now, so it waits.";
        if (!x.HasTarget)
            return NoTarget(x);
        if (x.WaitsForFight && !x.InCombat)
            return "It waits until the fight begins. Attack once, or switch on \"Start fights\" under Enemies.";
        if (x.IsHeldByBoss)
            return "Tireless Boss holds the skills back until you are safe.";
        if (x.Quiet < Patience)
            return null;
        if (!x.InReach)
        {
            return x.Walk switch
            {
                Walk.Walks => "The target is too far away. It walks there.",
                Walk.WaitsForSafety => "The target is too far away, and the way isn't safe now.",
                _ => "The target is too far away.",
            };
        }

        return x.HasSkill ? "The game doesn't accept the skill. It tries again." : "No skill can be used now.";
    }

    private static string? NoTarget(CheckInput x)
    {
        if (x.Invincible > 0)
            return "The enemy can't be hurt now.";
        if (x.Spared > 0)
            return "The enemy is weak enough. It isn't killed, as you wanted.";
        if (x.BehindWalls > 0)
            return "The enemy is behind something, and nobody can walk there.";
        if (x.NeedsSelection)
            return "It attacks what you select. Select an enemy.";
        if (x.OnNeverList > 0)
            return "The enemies around are on your list of those never to attack.";
        // Before a fight that is how it should be.
        return x.InCombat && x.NotFighting > 0 ? "The enemies around don't fight you, so they are left alone." : null;
    }
}
