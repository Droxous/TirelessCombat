namespace TirelessCombat.Core.Jobs;

/// <summary>Pugilist and Monk, from level 1 to 100. Where it comes from: <see cref="Sources"/>.</summary>
public sealed partial class Monk : IRotation
{
    public (uint Job, uint Class) Numbers => (20, 2);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? Bootshine : ArmOfTheDestroyer];

    public int SideOf(uint skill) => skill switch
    {
        Demolish => 2,
        SnapPunch or PouncingCoeurl => 1,
        _ => 0,
    };

    public int GroupFrom(IBattle b) => b.Knows(ArmOfTheDestroyer) ? 3 : int.MaxValue;

    public Choice Next(IBattle b, Aimed aimed)
    {
        var turn = NextTurn(b, aimed);
        var ability = Between(b, turn.Skill);
        return ability.IsNone ? turn : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        if (!b.InFight && GetReady(b) is { IsNone: false } ready)
            return ready;

        // How many the skills around the character would hit. For one enemy they are never better.
        var enemies = aimed == Aimed.Group && b.Knows(ArmOfTheDestroyer) ? b.Hits(b.Now(ArmOfTheDestroyer)) : 1;
        if (b.HasTarget && !b.InReach(Bootshine) && enemies < 2)
            return Away(b);
        if (Strong(b) is { IsNone: false } strong)
            return strong;
        return b.Mine(HasPerfectBalance) > 0 ? Balanced(b, enemies) : Forms(b, enemies);
    }

    /// <summary>Big hits on their own, outside of the three forms.</summary>
    private static Choice Strong(IBattle b)
    {
        var fire = b.Mine(HasRiddleOfFire);
        var untilFire = b.Knows(RiddleOfFire) ? b.Wait(RiddleOfFire) : float.PositiveInfinity;
        // Whether the next Riddle of Fire still comes in time for something that is over in so many seconds.
        bool Waits(float left) => fire <= b.TurnLeft && untilFire + 2 * b.Turn < left && b.TargetLife > untilFire + 2 * b.Turn;

        var blitz = b.Now(MasterfulBlitz);
        if (b.Knows(MasterfulBlitz) && blitz != MasterfulBlitz)
            return Waits(b.Count(Gauge.Blitz)) || !b.InReach(blitz) ? Choice.None : new(blitz, "Three chakra are open");
        if (b.Mine(HasPerfectBalance) > 0)
            return Choice.None;

        var reply = b.Mine(HasFiresRumination);
        // It lets the next skill be used without its form. After an opo-opo skill that means one more of them.
        if (reply > b.TurnLeft && b.InReach(FiresReply) && b.Mine(HasFormlessFist) <= 0 && (b.Mine(HasRaptorForm) > 0 || reply < 3 * b.Turn || b.FightLeft < 3 * b.Turn))
            return new(FiresReply, "Belongs to Riddle of Fire");
        var wind = b.Mine(HasWindsRumination);
        if (wind > b.TurnLeft && b.InReach(WindsReply) && !Waits(wind))
            return new(WindsReply, "Belongs to Riddle of Wind");
        return Choice.None;
    }

    /// <summary>One form after the other.</summary>
    private static Choice Forms(IBattle b, int enemies)
    {
        if (b.Mine(HasFormlessFist) > 0)
            return Opo(b, enemies);
        if (b.Mine(HasRaptorForm) > 0 && b.Knows(TrueStrike))
            return Raptor(b, enemies);
        if (b.Mine(HasCoeurlForm) > 0 && b.Knows(SnapPunch))
            return Coeurl(b, enemies);
        return Opo(b, enemies);
    }

    /// <summary>Every form is allowed for three hits, and the kinds of them decide what comes after.</summary>
    private static Choice Balanced(IBattle b, int enemies)
    {
        // Before level 60 nothing comes after them, so the best one three times.
        if (!b.Knows(MasterfulBlitz))
            return enemies > 2 ? Coeurl(b, enemies) : Opo(b, enemies);

        // Three different ones open the second nadi. Otherwise the same one three times.
        var (opo, raptor, coeurl) = (b.Count(Gauge.OpoOpoChakra), b.Count(Gauge.RaptorChakra), b.Count(Gauge.CoeurlChakra));
        if (!WantsSolar(b) && raptor + coeurl <= 0 || opo > 1)
            return Opo(b, enemies);
        if (coeurl <= 0)
            return Coeurl(b, enemies);
        if (raptor <= 0)
            return Raptor(b, enemies);
        return Opo(b, enemies);
    }

    /// <summary>Only the second one is missing.</summary>
    public static bool WantsSolar(IBattle b) => b.Count(Gauge.LunarNadi) > 0 && b.Count(Gauge.SolarNadi) <= 0;

    private static Choice Opo(IBattle b, int enemies)
    {
        if (enemies > 2)
            return new(b.Now(ArmOfTheDestroyer), "Hits all of them");
        return b.Knows(DragonKick) && b.Count(Gauge.OpoOpoFury) <= 0
            ? new(DragonKick, "Makes the next opo-opo hit stronger")
            : new(b.Now(Bootshine), b.Mine(HasRaptorForm) + b.Mine(HasCoeurlForm) > 0 ? "Starts again" : "Always critical in this form");
    }

    private static Choice Raptor(IBattle b, int enemies)
    {
        if (b.Knows(FourPointFury) && enemies >= (b.Level >= 84 ? 4 : 3))
            return new(FourPointFury, "Hits all of them");
        // Before Rockbreaker there is only one skill for groups, and it goes in every form.
        if (!b.Knows(Rockbreaker) && enemies > 3 || !b.Knows(FourPointFury) && enemies > 6)
            return new(b.Now(ArmOfTheDestroyer), "Hits all of them");
        return b.Knows(TwinSnakes) && b.Count(Gauge.RaptorFury) <= 0
            ? new(TwinSnakes, "Makes the next raptor hit stronger")
            : new(b.Now(TrueStrike), "Next form");
    }

    private static Choice Coeurl(IBattle b, int enemies)
    {
        if (b.Knows(Rockbreaker) && enemies >= (b.Level >= 92 ? 4 : 3))
            return new(Rockbreaker, "Hits all of them");
        if (!b.Knows(Rockbreaker) && enemies > 2)
            return new(b.Now(ArmOfTheDestroyer), "Hits all of them");
        return b.Knows(Demolish) && b.Count(Gauge.CoeurlFury) <= 0
            ? new(Demolish, "Makes the next two coeurl hits stronger")
            : new(b.Now(SnapPunch), "Next form");
    }

    /// <summary>Nobody is near enough to be hit.</summary>
    private static Choice Away(IBattle b)
    {
        if (b.Mine(HasFiresRumination) > b.TurnLeft && b.InReach(FiresReply))
            return new(FiresReply, "Reaches far");
        if (b.Mine(HasWindsRumination) > b.TurnLeft && b.InReach(WindsReply))
            return new(WindsReply, "Reaches far");
        if (b.Knows(SteeledMeditation) && b.Count(Gauge.Chakra) < 5 && b.TurnLeft <= 0)
            return new(b.Now(SteeledMeditation), "Out of reach for anything else");
        if (b.Knows(FormShift) && b.Mine(HasFormlessFist) <= 0 && b.Mine(HasPerfectBalance) <= 0)
            return new(FormShift, "Out of reach for anything else");
        return Forms(b, 1);
    }

    /// <summary>Before the fight all five chakra open at once.</summary>
    private static Choice GetReady(IBattle b)
    {
        if (b.Knows(SteeledMeditation) && b.Count(Gauge.Chakra) < 5 && b.TurnLeft <= 0)
            return new(b.Now(SteeledMeditation), "Opens all chakra before the fight");
        if (b.Knows(FormShift) && b.Mine(HasFormlessFist) < 3 && b.Mine(HasPerfectBalance) <= 0)
            return new(FormShift, "The first hit counts as if it had the right form");
        return Choice.None;
    }

    private static Choice Between(IBattle b, uint turn)
    {
        if (!b.Fits() || !b.InFight || !b.HasTarget)
            return Choice.None;

        var left = b.FightLeft;
        var isNear = b.InReach(Bootshine) || b.Hits(ArmOfTheDestroyer) > 0;
        var fire = b.Mine(HasRiddleOfFire);
        var untilFire = b.Knows(RiddleOfFire) ? b.Wait(RiddleOfFire) : float.PositiveInfinity;
        var beasts = b.Count(Gauge.OpoOpoChakra) + b.Count(Gauge.RaptorChakra) + b.Count(Gauge.CoeurlChakra);

        if (isNear)
        {
            if (b.IsReady(Brotherhood) && left > 8 && (fire > 0 || untilFire <= 0 && WantsFire(b, beasts)))
                return new(Brotherhood, "Burst together with the group");
            if (b.IsReady(RiddleOfFire) && left > 5 && WantsFire(b, beasts))
                return new(RiddleOfFire, "Starts the burst");
            if (WantsBalance(b, fire, untilFire))
                return new(PerfectBalance, "Three hits of any form");
            if (b.IsReady(RiddleOfWind) && left > 6 && (!b.Knows(WindsReply) || fire > 0 || untilFire > 10))
                return new(RiddleOfWind, "Hits faster, and opens Wind's Reply");
        }

        // They count more a moment later.
        if (b.Count(Gauge.Chakra) >= 5 && (untilFire > b.Turn || left < 6 || !isNear))
        {
            var all = b.Now(HowlingFist);
            if (b.Knows(HowlingFist) && b.IsReady(all) && b.InReach(all) && b.Hits(all) >= (b.Level is >= 54 and < 74 ? 4 : b.Level >= 84 ? 3 : 2))
                return new(all, "Five chakra are open");
            var one = b.Now(SteelPeak);
            if (b.IsReady(one) && b.InReach(one))
                return new(one, "Five chakra are open");
        }

        return Choice.None;
    }

    /// <summary>It lasts for ten hits. The three of Perfect Balance may come before it, so that more of the strong ones fit in.</summary>
    private static bool WantsFire(IBattle b, float beasts)
    {
        if (!b.Knows(MasterfulBlitz) || b.FightLeft < 22)
            return true;
        return b.Mine(HasPerfectBalance) > 0 ? beasts > 0 : beasts > 2 || b.Charges(PerfectBalance) < 1;
    }

    private static bool WantsBalance(IBattle b, float fire, float untilFire)
    {
        if (!b.IsReady(PerfectBalance) || b.Mine(HasPerfectBalance) > 0 || b.Now(MasterfulBlitz) != MasterfulBlitz || b.Count(Gauge.Blitz) > 0)
            return false;
        // Three hits and what follows them.
        var length = b.TurnLeft + 3 * b.Turn + 0.5f;
        if (b.FightLeft < length)
            return false;
        // Fire's Reply doesn't fit in anymore after it.
        if (b.Mine(HasFiresRumination) > 0)
            return false;
        // In the other forms it would throw away the way to them.
        if (b.Mine(HasRaptorForm) <= 0 || b.Mine(HasFormlessFist) > 0)
            return false;
        if (!b.Knows(RiddleOfFire) || !b.Knows(MasterfulBlitz))
            return true;
        if (fire > length || untilFire <= length)
            return true;
        // It isn't worth it to wait for a burst that never comes, or to let time run off for a third use.
        return b.FightLeft < untilFire + length || b.WaitForAll(PerfectBalance) <= 0 && untilFire > 12;
    }

    public Choice Defend(IBattle b, Threat threat)
    {
        if (!b.Fits())
            return Choice.None;
        if (b.Mine(HasEarthsRumination) > 0 && b.Knows(EarthsReply) && (threat.Health < 0.7f || b.Mine(HasEarthsRumination) < 3) && b.Mine(HasRiddleOfEarth) <= 0)
            return new(EarthsReply, "Brings health back");
        if (b.IsReady(RiddleOfEarth) && b.Mine(HasEarthsRumination) <= 0 && (threat.HitForAllIn < 5 || threat.BigHitIn < 5 || threat.Attackers > 0 && threat.Health < 0.5f))
            return new(RiddleOfEarth, "Takes something off every hit");
        if (b.IsReady(Mantra) && threat.HitForAllIn < 3)
            return new(Mantra, "Healing brings more for the whole group");
        return Choice.None;
    }
}
