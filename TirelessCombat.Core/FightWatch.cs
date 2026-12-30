namespace TirelessCombat.Core;

// The numbers go to other plugins, so they never change.
public enum FightState
{
    /// <summary>There was no fight yet.</summary>
    None = 0,
    Fighting = 1,

    /// <summary>All enemies are defeated.</summary>
    Won = 2,

    /// <summary>The player died, and the fight went on or ended without them.</summary>
    Lost = 3,

    /// <summary>The fight ended, but not every enemy is defeated.</summary>
    BrokenOff = 4,
}

public readonly record struct FightInput
{
    public bool InCombat { get; init; }

    public bool IsDead { get; init; }

    /// <summary>Living enemies that fight with the player, the group or an ally.</summary>
    public IReadOnlyCollection<ulong> Enemies { get; init; }

    /// <summary>Of those that fought before: still there and alive.</summary>
    public Func<ulong, bool> IsAlive { get; init; }
}

/// <summary>Knows when a fight begins and when it is over.</summary>
public sealed class FightWatch
{
    /// <summary>The next group often follows within a moment, and then it is the same fight.</summary>
    public static readonly TimeSpan Calm = TimeSpan.FromSeconds(1);

    private readonly HashSet<ulong> seen = [];
    private DateTime? calmSince;
    private bool died;

    public FightState State { get; private set; }

    public DateTime Started { get; private set; }

    public TimeSpan Length { get; private set; }

    /// <summary>Goes up by one with every fight that ends.</summary>
    public int Ended { get; private set; }

    /// <summary>True in the moment when the fight is over.</summary>
    public bool Update(FightInput now, DateTime time)
    {
        if (now.InCombat && !now.IsDead || this.State == FightState.Fighting && now.Enemies.Count > 0 && !now.IsDead)
        {
            if (this.State != FightState.Fighting)
            {
                this.State = FightState.Fighting;
                this.Started = time;
                this.seen.Clear();
                this.died = false;
            }

            this.seen.UnionWith(now.Enemies);
            this.calmSince = null;
            this.Length = time - this.Started;
            return false;
        }

        if (this.State != FightState.Fighting)
            return false;
        this.died |= now.IsDead;
        this.calmSince ??= time;
        if (time - this.calmSince < Calm)
            return false;

        this.calmSince = null;
        this.State = this.died ? FightState.Lost : this.seen.Any(now.IsAlive) ? FightState.BrokenOff : FightState.Won;
        this.Ended++;
        return true;
    }

    /// <summary>For a change of the place: nothing of the last fight is there any more.</summary>
    public bool Leave()
    {
        if (this.State != FightState.Fighting)
            return false;
        this.State = this.died ? FightState.Lost : FightState.BrokenOff;
        this.calmSince = null;
        this.Ended++;
        return true;
    }
}
