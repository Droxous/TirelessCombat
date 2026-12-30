namespace TirelessCombat.Core.Jobs;

/// <summary>
/// What to do while the group counts down. Everything is timed so that the first hit comes when the countdown ends, never before.
/// </summary>
public static class Countdown
{
    /// <summary>So early an instant skill is pressed. It takes that long until the game answers.</summary>
    public const float Early = 0.1f;

    /// <param name="left">Seconds until the end of the countdown.</param>
    public static Choice Next(IRotation rotation, IBattle b, float left) => left > 0 && b is { InFight: false, HasTarget: true } ? rotation.BeforePull(new Calm(b), left) : Choice.None;

    /// <summary>What most jobs do.</summary>
    /// <param name="start">The first skill. 0 for the one that the rotation would begin with anyway.</param>
    public static Choice Usual(IRotation rotation, IBattle b, float left, uint start = 0)
    {
        var first = start != 0 ? new(start, "") : rotation.NextTurn(b, Aimed.Single);
        var cast = rotation.CastOf(first.Skill) * Math.Min(1, b.Turn / 2.5f);
        if (first.IsNone || !b.InReach(first.Skill))
            return Choice.None;
        if (left <= Math.Max(cast, Early))
            return first with { Why = cast > 0 ? "It lands when the countdown ends" : "The countdown ends" };

        // What is chosen without an enemy, and hits nobody, only gets something ready.
        var ready = rotation.Next(new Alone(b), Aimed.Single);
        return rotation.Skills.FirstOrDefault(x => x.Id == ready.Skill) is { Range: 0, Radius: 0 } fact && left > fact.Cast + cast + 1 ? ready : Choice.None;
    }

    private static float CastOf(this IRotation rotation, uint skill) => rotation.Skills.FirstOrDefault(x => x.Id == skill)?.Cast ?? 0;

    /// <summary>Nobody knows how long the enemy will live. But nobody counts down for one that dies at once.</summary>
    private sealed class Calm(IBattle battle) : BattleView(battle)
    {
        // Damage over time can wait until the first cast has landed, that one is free.
        public override float TargetLife => 0;

        public override float FightLeft => float.PositiveInfinity;
    }

    /// <summary>As if no enemy was selected yet.</summary>
    private sealed class Alone(IBattle battle) : BattleView(battle)
    {
        public override bool HasTarget => false;

        public override bool InReach(uint skill) => false;

        public override int Hits(uint skill) => 0;
    }
}
