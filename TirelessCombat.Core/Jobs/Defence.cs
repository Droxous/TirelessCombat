namespace TirelessCombat.Core.Jobs;

/// <summary>What threatens the character.</summary>
public readonly record struct Threat
{
    /// <summary>0 to 1.</summary>
    public required float Health { get; init; }

    /// <summary>Part of all health that goes in a second.</summary>
    public float Loss { get; init; }

    /// <summary>Enemies that hit the character.</summary>
    public int Attackers { get; init; }

    /// <summary>Until a big hit at the character. Infinite if none is known.</summary>
    public float BigHitIn { get; init; }

    /// <summary>Until a hit at the whole group. Infinite if none is known.</summary>
    public float HitForAllIn { get; init; }

    /// <summary>The group had a hard time lately, so it is better to be careful.</summary>
    public bool IsWeak { get; init; }

    /// <summary>Seconds until the character is dead if nothing is done.</summary>
    public float TimeLeft => this.Loss <= 0 ? float.PositiveInfinity : this.Health / this.Loss;
}

/// <param name="Health">0 to 1.</param>
/// <param name="IsAttacked">By at least one enemy.</param>
public readonly record struct Ally(ulong Id, float Health, bool IsAttacked);

/// <summary>A skill for somebody else.</summary>
/// <param name="Id">0 for the character.</param>
public readonly record struct Help(Choice Choice, ulong Id)
{
    public static readonly Help None = new(Choice.None, 0);
}

public enum Guarding
{
    /// <summary>One of these at a time.</summary>
    Strong,

    /// <summary>Short or small, goes together with a strong one.</summary>
    Small,

    /// <summary>Helps the whole group.</summary>
    ForAll,

    /// <summary>Nothing hurts for some seconds, or it can't kill.</summary>
    Invulnerable,

    /// <summary>Brings back own health.</summary>
    Heal,
}

/// <param name="Status">Of the character, or of the enemy if <paramref name="IsOnEnemy"/>.</param>
/// <param name="Strength">Part of a hit that it takes away.</param>
/// <param name="Enemies">With fewer enemies around it isn't worth it.</param>
/// <param name="IsFree">Ready again so soon that there is nothing to save.</param>
/// <param name="Below">Only with less health than this, 0 to 1. The small ones are always used in a big pull.</param>
/// <param name="Loss">Only if the hits take at least this part of all health in a second, a big one is coming, or the pull is big.</param>
/// <param name="If">What else it needs, for example a part of the gauge.</param>
public sealed record Protection(uint Skill, uint Status, Guarding Kind, float Strength, float Length, bool IsOnEnemy = false, int Enemies = 1, bool IsFree = false, float Below = 2, Func<IBattle, bool>? If = null, float Loss = 0);

/// <summary>Spreads the defensive skills of a tank over a fight, instead of using all at once.</summary>
public static class Defence
{
    /// <summary>A pull of this size always needs a strong one.</summary>
    private const int BigPull = 3;

    /// <summary>Part of all health in a second. More than a healer likes to see.</summary>
    private const float HardHits = 0.035f;

    /// <summary>The last strong one of three or more is kept for the next pull as long as there is more health than this.</summary>
    private const float SaveLast = 0.55f;

    /// <summary>The same for a group that has a hard time.</summary>
    private const float SaveLastIfWeak = 0.8f;

    /// <summary>A big hit so soon is worth keeping one for it.</summary>
    private const float BigHitSoon = 20;

    /// <param name="all">The strongest first. Skills that turn into others are named as they are at the moment.</param>
    public static Choice Next(IBattle b, Threat threat, IReadOnlyList<Protection> all)
    {
        if (!b.HasTarget && threat.Attackers == 0)
            return Choice.None;

        // This can't wait for a good moment.
        if (all.FirstOrDefault(x => x.Kind == Guarding.Invulnerable) is { } last && b.IsReady(last.Skill) && b.Locked <= 0.6f && IsLastChance(threat, all, b))
            return new(last.Skill, "The last way to survive");

        if (!b.Fits())
            return Choice.None;
        if (all.Any(x => x.Kind == Guarding.Invulnerable && Left(b, x) > 1))
            return Choice.None;

        var strong = all.Where(x => x.Kind == Guarding.Strong).Select(x => Left(b, x)).DefaultIfEmpty(0).Max();
        if (threat.BigHitIn < 3)
        {
            if (strong < threat.BigHitIn && Ready(b, all, Guarding.Strong, threat) is { } big)
                return new(big.Skill, "A big hit is coming");
            if (Ready(b, all, Guarding.Small, threat) is { } small)
                return new(small.Skill, "A big hit is coming");
        }

        if (threat.HitForAllIn < 5 && !all.Any(x => x.Kind == Guarding.ForAll && Left(b, x) > threat.HitForAllIn) && Ready(b, all, Guarding.ForAll, threat) is { } forAll)
            return new(forAll.Skill, "A hit for everybody is coming");

        // Against enemies that are nearly dead they would be wasted.
        if (threat.Attackers == 0 || threat.Loss <= 0 && threat.Attackers < BigPull || b.FightLeft < 5)
            return Choice.None;

        // While the pull is still being gathered they would be over before it really begins.
        if (b.IsMoving && b.FightTime < 15 && threat.Health > 0.6f)
            return Choice.None;

        if (Ready(b, all, Guarding.Heal, threat) is { } heal)
            return new(heal.Skill, "Brings health back");

        var isHard = threat.Attackers >= BigPull || threat.Loss > (threat.IsWeak ? HardHits * 0.6f : HardHits) || threat.Health < 0.5f;
        // Whoever is about to die has nothing to save.
        var isDanger = threat.Health < 0.5f && threat.TimeLeft < 9;
        var saves = threat.BigHitIn < BigHitSoon && all.Count(x => x.Kind == Guarding.Strong && IsReady(b, x, threat)) == 1;
        var isWorth = saves ? threat.Health < 0.4f : threat.Health < (threat.IsWeak ? SaveLastIfWeak : SaveLast) || all.Count(x => x.Kind == Guarding.Strong && b.Knows(x.Skill)) < 3 || all.Count(x => x.Kind == Guarding.Strong && IsReady(b, x, threat)) > 1;
        if (isHard && (strong <= 0.5f && isWorth || isDanger) && Ready(b, all, Guarding.Strong, threat) is { } next)
            return new(next.Skill, isDanger ? "Health is going down fast" : "One after the other, not all at once");

        // The small ones fill the time in which there is no strong one, and those that are always there are always used.
        var covered = all.Any(x => x.Kind == Guarding.Small && Left(b, x) > 0.5f);
        if (all.FirstOrDefault(x => x.Kind == Guarding.Small && (x.IsFree || isDanger || !covered && (strong <= 0.5f || threat.Attackers >= BigPull && threat.Health < 0.6f) && isHard) && IsReady(b, x, threat)) is { } filler)
            return new(filler.Skill, "Takes something off every hit");

        return Choice.None;
    }

    private static bool IsLastChance(Threat threat, IReadOnlyList<Protection> all, IBattle b)
    {
        if (threat.Attackers == 0 && threat.BigHitIn > 3)
            return false;
        if (threat.Health < 0.2f && threat.Loss > 0)
            return true;
        // In a very big pull it is meant to be used, but the others go first.
        return threat.TimeLeft < 7 && threat.Health < 0.5f && !all.Any(x => x.Kind == Guarding.Strong && IsReady(b, x, threat));
    }

    private static Protection? Ready(IBattle b, IReadOnlyList<Protection> all, Guarding kind, Threat threat) =>
        all.FirstOrDefault(x => x.Kind == kind && IsReady(b, x, threat));

    private static bool IsReady(IBattle b, Protection x, Threat threat) =>
        b.IsReady(x.Skill) && Left(b, x) <= 0.5f && (threat.Health < x.Below || x.Kind == Guarding.Small && threat.Attackers >= BigPull) && (threat.Loss >= x.Loss || threat.BigHitIn < 3 || threat.Attackers >= BigPull) && x.If?.Invoke(b) != false && Math.Max(threat.Attackers, x.IsOnEnemy ? b.Hits(x.Skill) : 0) >= x.Enemies && (!x.IsOnEnemy || b.Hits(x.Skill) > 0);

    private static float Left(IBattle b, Protection x) => x.IsOnEnemy ? b.OnTarget(x.Status) : b.Mine(x.Status);
}
