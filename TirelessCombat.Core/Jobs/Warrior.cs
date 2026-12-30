namespace TirelessCombat.Core.Jobs;

/// <summary>The attacks of Marauder and Warrior, from level 1 to 100. Where they come from: <see cref="Sources"/>.</summary>
public sealed partial class Warrior : IRotation
{
    /// <summary>How long three hits of the combo take, and some of the gauge in between.</summary>
    private const float Renew = 13;

    /// <summary>The gauge is only saved for Berserk if that is ready soon.</summary>
    private const float SaveFor = 20;

    public (uint Job, uint Class) Numbers => (21, 3);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? HeavySwing : Overpower];

    public int GroupFrom(IBattle b)
    {
        if (!b.Knows(Overpower))
            return int.MaxValue;
        // Storm's Path is worth at least as much as to hit two, and it heals.
        return b.Knows(StormsPath) ? 3 : 2;
    }

    public Choice Next(IBattle b, Aimed aimed)
    {
        var ability = Between(b, aimed);
        return ability.IsNone ? NextTurn(b, aimed) : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        var hits = aimed == Aimed.Group && b.Knows(Overpower) ? b.Hits(Overpower) : 1;
        var inReach = b.InReach(HeavySwing);
        var hasTempest = b.Mine(HasSurgingTempest) > b.TurnLeft || !b.Knows(MythrilTempest);

        if (b.HasTarget && hasTempest)
        {
            // These two are always critical, so they don't need the stacks of Inner Release.
            if (b.Mine(HasPrimalRuinationReady) > b.TurnLeft && b.InReach(PrimalRuination))
                return new(PrimalRuination, "Follows Primal Rend");
            if (b.Mine(HasPrimalRendReady) > b.TurnLeft && inReach && !b.IsMoving)
                return new(PrimalRend, "Ready through Inner Release");
        }

        if (WantsGauge(b, hits, hasTempest) is { IsNone: false } spender)
            return spender;

        if (!inReach && hits <= 1 && b.HasTarget && b.Knows(Tomahawk))
            return new(Tomahawk, "Out of reach for the axe");

        return hits > 1 || !inReach && b.Hits(Overpower) > 0 ? Group(b) : Single(b);
    }

    private static Choice Single(IBattle b)
    {
        // Before Storm's Eye only Mythril Tempest gives Surging Tempest. For one enemy it pays off if it lives long.
        if (b.Knows(MythrilTempest) && !b.Knows(StormsEye) && b.Hits(Overpower) > 0 && b.Combo is not (HeavySwing or Maim)
            && (b.Combo == Overpower || b.Mine(HasSurgingTempest) < b.TurnLeft + b.Turn && b.FightTime > 6 && b.TargetLife > 25))
            return Group(b);

        if (b.Combo == HeavySwing && b.Knows(Maim))
            return new(Maim, "Next hit of the combo");
        if (b.Combo != Maim || !b.Knows(StormsPath))
            return new(HeavySwing, "Starts the combo");
        return b.Knows(StormsEye) && b.Mine(HasSurgingTempest) - b.TurnLeft < Renew && b.FightLeft > b.Mine(HasSurgingTempest)
            ? new(StormsEye, "Renews Surging Tempest")
            : new(StormsPath, "Last hit of the combo");
    }

    private static Choice Group(IBattle b) =>
        b.Combo == Overpower && b.Knows(MythrilTempest) ? new(MythrilTempest, "Next hit of the combo") : new(Overpower, "Hits all of them");

    /// <summary>The strong hits that cost 50 of the gauge.</summary>
    private static Choice WantsGauge(IBattle b, int hits, bool hasTempest)
    {
        if (!b.Knows(InnerBeast) || !b.HasTarget)
            return Choice.None;
        var isFree = b.Mine(HasInnerRelease) > b.TurnLeft;
        var gauge = b.Count(Gauge.Beast);
        if (!isFree && gauge < 50)
            return Choice.None;

        var skill = Best(b, hits);
        if (!b.InReach(skill))
            return Choice.None;
        if (!hasTempest && b.FightLeft > 10)
            return Choice.None;
        if (isFree)
            return new(skill, "Free and critical with Inner Release");
        if (b.Mine(HasBerserk) > b.TurnLeft)
            return new(skill, "Always critical with Berserk");
        if (b.Mine(HasNascentChaos) > 0 && b.Knows(ChaoticCyclone))
            return new(skill, "Made stronger by Infuriate");

        // Berserk makes the next three critical, so the gauge waits for it. Inner Release needs no gauge.
        var burst = b.Knows(InnerRelease) ? float.PositiveInfinity : b.Wait(Berserk);
        var gain = b.Combo switch { HeavySwing => 10, Maim => 20, Overpower when b.Level >= 74 => 20, _ => 0 };
        return gauge + gain > 100 || burst > SaveFor || b.FightLeft < burst + 6
            ? new(skill, gauge + gain > 100 ? "Before the gauge is full" : "The gauge is ready")
            : Choice.None;
    }

    /// <summary>Whether to hit one of them hard or all of them, by what the skills do.</summary>
    private static uint Best(IBattle b, int hits)
    {
        var isChaos = b.Mine(HasNascentChaos) > b.TurnLeft && b.Count(Gauge.Beast) >= 50;
        if (hits <= 1 || !b.Knows(SteelCyclone))
            return b.Now(b.Knows(FellCleave) ? FellCleave : InnerBeast);
        var one = isChaos && b.Knows(InnerChaos) ? 700 : b.Level >= 94 ? 580 : b.Knows(FellCleave) ? 520 : 330;
        var all = isChaos && b.Knows(ChaoticCyclone) ? b.Knows(InnerChaos) ? 200 : 380 : b.Knows(Decimate) ? 180 : 160;
        return b.Now(all * hits > one ? b.Knows(Decimate) ? Decimate : SteelCyclone : b.Knows(FellCleave) ? FellCleave : InnerBeast);
    }

    private static Choice Between(IBattle b, Aimed aimed)
    {
        if (!b.Fits() || !b.HasTarget)
            return Choice.None;

        var left = b.FightLeft;
        var inReach = b.InReach(HeavySwing);
        var hasTempest = b.Mine(HasSurgingTempest) > 0 || !b.Knows(MythrilTempest);
        var gauge = b.Count(Gauge.Beast);
        var hits = aimed == Aimed.Group ? b.Hits(Overpower) : 1;

        if (b.Mine(HasWrathful) > 0 && b.Hits(PrimalWrath) > 0)
            return new(PrimalWrath, "Three hits with Inner Release");

        // Before Storm's Eye there is no Surging Tempest to wait for, unless there is a group.
        var release = b.Knows(InnerRelease) ? InnerRelease : Berserk;
        if (b.IsReady(release) && inReach && (hasTempest || hits <= 1 && !b.Knows(StormsEye)) && left > 6 && b.Mine(HasWrathful) <= 0 && IsReadyForBurst(b))
            return new(release, release == InnerRelease ? "Three free and critical hits" : "Three critical hits");

        if (b.IsReady(Infuriate) && b.InFight && gauge <= 50 && b.Mine(HasNascentChaos) <= 0 && b.Mine(HasInnerRelease) <= 0 && inReach && WantsInfuriate(b, left, hasTempest))
            return new(Infuriate, "Fills half of the gauge");

        var upheaval = hits > 1 && b.Knows(Orogeny) && 150 * hits > 400 ? Orogeny : Upheaval;
        if (b.IsReady(upheaval) && b.InReach(upheaval) && hasTempest)
            return new(upheaval, "Ready again");

        if (b.IsReady(Onslaught) && inReach && !b.IsMoving && hasTempest && !b.HasWoven(Onslaught))
            return new(Onslaught, "Ready again");
        return Choice.None;
    }

    /// <summary>Berserk is worth most with three hits of the gauge, two of which can be there and one comes from Infuriate.</summary>
    private static bool IsReadyForBurst(IBattle b) =>
        b.Knows(InnerRelease) || !b.Knows(InnerBeast) || b.Count(Gauge.Beast) >= 50 || b.Knows(Infuriate) && b.Charges(Infuriate) > 0 || b.FightTime > 12 || b.FightLeft < 20;

    private static bool WantsInfuriate(IBattle b, float left, bool hasTempest)
    {
        if (b.Knows(InnerRelease))
            return hasTempest || b.WaitForAll(Infuriate) < 5;
        // With Berserk there is one more of the strongest hits.
        return b.Mine(HasBerserk) > 0 || left < 15 || b.WaitForAll(Infuriate) < b.Wait(Berserk) - 5;
    }
}
