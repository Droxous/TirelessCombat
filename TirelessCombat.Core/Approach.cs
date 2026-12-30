namespace TirelessCombat.Core;

public enum Walk
{
    /// <summary>There is nothing to do.</summary>
    None,

    /// <summary>It walks up to the enemy.</summary>
    Walks,

    /// <summary>The boss plugin, another plugin or the player moves the character.</summary>
    LeftToOthers,

    /// <summary>The way isn't safe now.</summary>
    WaitsForSafety,

    /// <summary>The enemy is out of reach, and nobody can walk there.</summary>
    Impossible,
}

public readonly record struct ApproachInput
{
    /// <summary>It is allowed, and there is a fight to be fought.</summary>
    public bool IsWanted { get; init; }

    public ulong? Target { get; init; }

    /// <summary>From edge to edge.</summary>
    public float Distance { get; init; }

    public float Reach { get; init; }

    public bool InSight { get; init; }

    public bool IsMoving { get; init; }

    public bool IsCasting { get; init; }

    /// <summary>The boss plugin moves the character by itself.</summary>
    public bool BossPluginMoves { get; init; }

    /// <summary>The boss plugin is there, and may or may not be set up to move the character.</summary>
    public bool HasBossPlugin { get; init; }

    public bool OthersWalk { get; init; }

    public bool IsSafe { get; init; }

    /// <summary>There is a plugin that can walk, and it knows this place.</summary>
    public bool CanWalk { get; init; }
}

/// <summary>Walks up to an enemy that is out of reach, if nobody else does.</summary>
public sealed class Approach
{
    /// <summary>It stops a little inside the reach, because enemies move.</summary>
    public const float Margin = 0.6f;

    /// <summary>The player may have stopped only for a moment.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(0.4);

    /// <summary>The boss plugin gets the chance to start first.</summary>
    private static readonly TimeSpan PatienceWithBossPlugin = TimeSpan.FromSeconds(1.5);

    /// <summary>It says that it moves the character, but it can be set up not to do so.</summary>
    private static readonly TimeSpan PatienceWithMover = TimeSpan.FromSeconds(4);

    private DateTime? stoodSince;
    private bool isOn;

    public Walk State { get; private set; }

    public Walk Update(ApproachInput now, DateTime time)
    {
        this.State = this.Decide(now, time);
        this.isOn = this.State == Walk.Walks;
        return this.State;
    }

    private Walk Decide(ApproachInput now, DateTime time)
    {
        var goal = this.isOn ? now.Reach - Margin : now.Reach;
        if (!now.IsWanted || now.Target is null || now.Distance <= goal && now.InSight)
        {
            this.stoodSince = null;
            return Walk.None;
        }

        if (now.OthersWalk)
        {
            this.stoodSince = null;
            return Walk.LeftToOthers;
        }

        if (!now.IsSafe)
            return Walk.WaitsForSafety;
        if (!now.CanWalk)
            return now.BossPluginMoves ? Walk.LeftToOthers : Walk.Impossible;
        if (this.isOn)
            return Walk.Walks;
        if (now.IsMoving)
        {
            this.stoodSince = null;
            return Walk.LeftToOthers;
        }

        if (now.IsCasting)
            return Walk.None;
        this.stoodSince ??= time;
        var stood = time - this.stoodSince;
        if (stood >= (now.BossPluginMoves ? PatienceWithMover : now.HasBossPlugin ? PatienceWithBossPlugin : Patience))
            return Walk.Walks;
        return now.BossPluginMoves ? Walk.LeftToOthers : Walk.None;
    }
}

public static class RangedFiller
{
    /// <summary>The usual speed on foot.</summary>
    public const float Speed = 6;

    /// <summary>
    ///     A skill for the way to the enemy costs a whole turn. It is only worth it when the character wouldn't be there
    ///     before about half of that turn is over.
    /// </summary>
    public static bool IsWorthIt(bool isOnTheWay, float distance, float reach, float turn) =>
        !isOnTheWay || (distance - reach) / Speed > turn * 0.5f;
}
