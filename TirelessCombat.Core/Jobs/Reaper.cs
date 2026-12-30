namespace TirelessCombat.Core.Jobs;

/// <summary>Reaper, from level 1 to 100. Where it comes from: <see cref="Sources"/>.</summary>
public sealed partial class Reaper : IRotation
{
    public (uint Job, uint Class) Numbers => (39, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? Slice : SpinningScythe];

    /// <summary>An enemy that dies earlier isn't worth Death's Design: the combo does more until then.</summary>
    private const float DesignPays = 7;

    /// <summary>How long the avatar is needed: some quick hits, and Communio.</summary>
    private const float Shrouded = 9;

    public int SideOf(uint skill) => skill switch
    {
        Gibbet or ExecutionersGibbet => 1,
        Gallows or ExecutionersGallows => 2,
        _ => 0,
    };

    public int GroupFrom(IBattle b) => b.Knows(SpinningScythe) ? 3 : int.MaxValue;

    public Choice Next(IBattle b, Aimed aimed)
    {
        var turn = NextTurn(b, aimed);
        var ability = Between(b, aimed, turn.Skill);
        return ability.IsNone ? turn : ability;
    }

    public Choice Defend(IBattle b, Threat threat)
    {
        if (!b.Fits() || !b.IsReady(ArcaneCrest) || threat.Attackers == 0 && float.IsInfinity(threat.BigHitIn) && float.IsInfinity(threat.HitForAllIn))
            return Choice.None;
        // It lasts for five seconds only.
        if (threat.HitForAllIn < 4 || threat.BigHitIn < 4)
            return new(ArcaneCrest, "A big hit is coming");
        return threat is { Loss: > 0, Health: < 0.85f } ? new(ArcaneCrest, "Barrier against the next hits") : Choice.None;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        if (!b.HasTarget)
            return b.Knows(Soulsow) && b.Mine(HasSoulsow) <= 0 && (!b.InFight || !b.IsMoving) ? new(Soulsow, "Gets Harvest Moon ready") : Combo(b, aimed);

        var isReaper = b.Mine(HasSoulReaver) > 0 || b.Mine(HasExecutioner) > 0;
        if (!b.InReach(Slice) && Away(b, isReaper) is { IsNone: false } away)
            return away;

        // Any other weaponskill would lose it.
        if (isReaper && b.Knows(Gibbet))
            return Reap(b, aimed);

        var design = b.OnTarget(HasDeathsDesign);
        if (b.Mine(HasEnshrouded) > 0)
            return Avatar(b, aimed, design);

        if (b.Mine(HasPerfectioParata) > 0 && b.InReach(Perfectio))
            return new(Perfectio, "Strongest hit of all");

        if (WantsDesign(b, design, b.TurnLeft + b.Turn + 0.5f))
            return Design(b, aimed);

        // It is ready again after the fight, so it only has to be used in time.
        var hasMoon = b.Mine(HasSoulsow) > 0 && b.InReach(HarvestMoon) && b.Count(Gauge.Soul) < 100;
        if (hasMoon && (b.Hits(HarvestMoon) > 1 || b.FightLeft < 15))
            return new(HarvestMoon, "Stronger than the combo");

        if (b.Mine(HasImmortalSacrifice) > b.TurnLeft && b.Mine(HasBloodsownCircle) <= b.TurnLeft && b.InReach(PlentifulHarvest))
            return new(PlentifulHarvest, "Strong, and calls the avatar for free");

        var scythe = Many(b, aimed, SoulScythe, 3) ? SoulScythe : SoulSlice;
        if (b.Count(Gauge.Soul) <= 50 && b.IsReady(scythe) && b.InReach(scythe))
            return new(scythe, "Fills half of the Soul Gauge");

        // Below level 94 one enemy gets more from the last hit of the combo.
        if (hasMoon && (b.Level >= 94 || b.Combo != WaxingSlice))
            return new(HarvestMoon, "Stronger than the combo");

        return Combo(b, aimed);
    }

    /// <summary>Too far away for the scythe.</summary>
    private static Choice Away(IBattle b, bool isReaper)
    {
        // These reach a bit further.
        if (isReaper && b.Knows(Guillotine) && b.InReach(b.Now(Guillotine)))
            return new(b.Now(Guillotine), "Reaches further than the others");
        if (b.Mine(HasEnshrouded) > 0)
        {
            if (b.Knows(Communio) && b.Count(Gauge.Lemure) <= 1 && !b.IsMoving && b.InReach(Communio))
                return new(Communio, "Ends the time of the avatar");
            if (b.InReach(GrimReaping))
                return new(GrimReaping, "Reaches further than the others");
        }

        if (b.Mine(HasPerfectioParata) > 0 && b.InReach(Perfectio))
            return new(Perfectio, "Reaches the enemy from here");
        if (b.Mine(HasImmortalSacrifice) > 0 && b.Mine(HasBloodsownCircle) <= b.TurnLeft && b.Mine(HasEnshrouded) <= 0 && !isReaper && b.InReach(PlentifulHarvest))
            return new(PlentifulHarvest, "Reaches the enemy from here");
        if (b.Mine(HasSoulsow) > 0 && b.InReach(HarvestMoon))
            return new(HarvestMoon, "Reaches the enemy from here");
        return b.Knows(Harpe) && b.InReach(Harpe) && (!b.IsMoving || b.Mine(HasEnhancedHarpe) > 0) ? new(Harpe, "Out of reach for anything else") : Choice.None;
    }

    private static Choice Reap(IBattle b, Aimed aimed)
    {
        var all = b.Now(Guillotine);
        // One of the two is stronger after the other one. From level 94 on this is more than Guillotine does to three.
        if (Many(b, aimed, all, b.Level >= 94 ? 4 : 3))
            return new(all, "Reaps all of them");
        return b.Mine(HasEnhancedGibbet) > 0 ? new(b.Now(Gibbet), "Stronger after Gallows") : new(b.Now(Gallows), b.Mine(HasEnhancedGallows) > 0 ? "Stronger after Gibbet" : "Uses up Soul Reaver");
    }

    /// <summary>What to do while the avatar is there.</summary>
    private static Choice Avatar(IBattle b, Aimed aimed, float design)
    {
        var left = b.Count(Gauge.Lemure);
        // A slow turn now costs less than hitting without it.
        if (WantsDesign(b, design, b.TurnLeft + 1.5f))
            return Design(b, aimed);
        if (left <= 1 && b.Knows(Communio) && b.InReach(Communio))
        {
            if (!b.IsMoving)
                return new(Communio, "Ends the time of the avatar");
            // It can't be cast on the way. These two keep the avatar.
            if (b.Mine(HasEnshrouded) > b.TurnLeft + 2 * b.Turn)
            {
                if (b.Mine(HasSoulsow) > 0 && b.InReach(HarvestMoon))
                    return new(HarvestMoon, "Until Communio can be cast");
                return new(Many(b, aimed, WhorlOfDeath, 3) ? WhorlOfDeath : ShadowOfDeath, "Until Communio can be cast");
            }
        }

        if (Many(b, aimed, GrimReaping, 3))
            return new(GrimReaping, "Hits all of them");
        return new(b.Mine(HasEnhancedVoidReaping) > 0 ? VoidReaping : CrossReaping, "Quick hit of the avatar");
    }

    /// <summary>Death's Design has to be renewed before it runs out.</summary>
    private static bool WantsDesign(IBattle b, float left, float within) =>
        b.Knows(ShadowOfDeath) && left < within && Lives(b, left + (b.Knows(InfernalSlice) ? DesignPays : 3));

    /// <summary>In the first moment of a fight nobody knows, and then the enemy counts as one that lives long.</summary>
    private static bool Lives(IBattle b, float seconds) => !(b.TargetLife <= seconds);

    private static Choice Design(IBattle b, Aimed aimed)
    {
        if (aimed == Aimed.Single || !b.Knows(SpinningScythe) || !b.InReach(SpinningScythe) || b.Hits(SpinningScythe) < 3)
            return new(ShadowOfDeath, "Makes all other hits stronger");
        // Between level 25 and 34 there is nothing for groups, and one of them alone isn't worth it.
        return b.Knows(WhorlOfDeath) ? new(WhorlOfDeath, "Makes all other hits stronger") : Combo(b, aimed);
    }

    private static Choice Combo(IBattle b, Aimed aimed)
    {
        // From level 94 on the combo for one enemy does more than the other one to three.
        if (Many(b, aimed, SpinningScythe, b.Level >= 94 ? 4 : 3))
            return b.Combo == SpinningScythe && b.Knows(NightmareScythe) ? new(NightmareScythe, "Next hit of the combo") : new(SpinningScythe, "Hits all of them");
        return b.Combo switch
        {
            Slice when b.Knows(WaxingSlice) => new(WaxingSlice, "Next hit of the combo"),
            WaxingSlice when b.Knows(InfernalSlice) => new(InfernalSlice, "Strongest hit of the combo"),
            _ => new(Slice, "Starts the combo"),
        };
    }

    private static bool Many(IBattle b, Aimed aimed, uint skill, int from) => aimed == Aimed.Group && b.Knows(skill) && b.InReach(skill) && b.Hits(skill) >= from;

    private static Choice Between(IBattle b, Aimed aimed, uint turn)
    {
        if (!b.HasTarget || !b.Fits())
            return Choice.None;

        var left = b.FightLeft;
        var soul = b.Count(Gauge.Soul);
        var design = b.OnTarget(HasDeathsDesign);
        var hasDesign = design > 0 || !Lives(b, DesignPays);
        var isNear = b.InReach(Slice) || aimed == Aimed.Group && b.InReach(GrimSwathe);

        if (isNear && hasDesign && b.IsReady(ArcaneCircle) && left > 10)
            return new(ArcaneCircle, "Burst together with the group");

        if (b.Mine(HasEnshrouded) > 0)
        {
            if (b.Mine(HasOblatio) > 0 && b.IsReady(Sacrificium) && b.InReach(Sacrificium) && (b.Count(Gauge.Void) < 2 || b.Count(Gauge.Lemure) <= 1))
                return new(Sacrificium, "Strong, once for each visit of the avatar");
            var slice = Many(b, aimed, LemuresScythe, 3) ? LemuresScythe : LemuresSlice;
            return b.Count(Gauge.Void) >= 2 && b.IsReady(slice) && b.InReach(slice) ? new(slice, "Uses up Void Shroud") : Choice.None;
        }

        // Another one would replace what is left of it.
        if (b.Mine(HasSoulReaver) > 0 || b.Mine(HasExecutioner) > 0 || !isNear)
            return Choice.None;

        if (WantsAvatar(b, design, left))
            return new(Enshroud, b.Mine(HasIdealHost) > 0 ? "Costs nothing now" : "Calls the avatar");

        if (soul < 50 || turn is Perfectio)
            return Choice.None;

        // Death's Design must hold until the hits that follow.
        var isSafe = design > b.TurnLeft + b.Turn || !Lives(b, DesignPays);
        if (b.IsReady(Gluttony) && b.InReach(Gluttony) && isSafe)
            return new(Gluttony, "Strong, and two strong hits follow");

        var stalk = Many(b, aimed, GrimSwathe, b.Level >= 94 ? 4 : 3) ? GrimSwathe : b.Now(BloodStalk);
        if (b.IsReady(stalk) && b.InReach(stalk) && isSafe && WantsStalk(b, soul, left))
            return new(stalk, "Uses up the Soul Gauge");

        return Choice.None;
    }

    private static bool WantsAvatar(IBattle b, float design, float left)
    {
        if (!b.Knows(Enshroud) || b.Wait(Enshroud) > 0 || b.Mine(HasPerfectioParata) > 0)
            return false;
        var host = b.Mine(HasIdealHost);
        var shroud = b.Count(Gauge.Shroud);
        if (host <= 0 && shroud < 50)
            return false;
        // Nothing is left to save it for.
        if (left < 20)
            return true;
        if (design < Shrouded && host > Shrouded)
            return false;
        if (host > 0)
            return true;
        if (design < Shrouded)
            return false;
        // The group is about to burst: then two in a row are possible.
        var circle = b.Wait(ArcaneCircle);
        if (!b.Knows(PlentifulHarvest) || circle > 50 || circle <= 2 * b.Turn || b.Mine(HasArcaneCircle) > 0)
            return true;
        return shroud >= 90;
    }

    private static bool WantsStalk(IBattle b, float soul, float left)
    {
        if (!b.Knows(Gluttony) || soul >= 100)
            return true;
        var gluttony = b.Wait(Gluttony);
        if (left < gluttony + 3)
            return true;
        // Gluttony needs half of the gauge when it is ready again. Each turn brings a bit of it.
        var later = soul - 50 + 10 * (int)((gluttony - 2 * b.Turn) / b.Turn) + (b.WaitForAll(SoulSlice) - 30 < gluttony - b.Turn ? 50 : 0);
        return later >= 50;
    }
}
