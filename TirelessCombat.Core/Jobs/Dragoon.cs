namespace TirelessCombat.Core.Jobs;

/// <summary>Lancer and Dragoon, from level 1 to 100. Where it comes from: <see cref="Sources"/>.</summary>
public sealed partial class Dragoon : IRotation
{
    public (uint Job, uint Class) Numbers => (22, 4);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? TrueThrust : DoomSpike];

    /// <summary>An enemy that dies earlier isn't worth the damage over time: Full Thrust does more until then.</summary>
    private const float DotPays = 11;

    /// <summary>The same for a second enemy, which costs a whole combo with Full Thrust.</summary>
    private const float SpreadPays = 15;

    public int SideOf(uint skill) => skill switch
    {
        ChaosThrust or ChaoticSpring or WheelingThrust => 2,
        FangAndClaw => 1,
        _ => 0,
    };

    public int GroupFrom(IBattle b) => b.Knows(DoomSpike) ? 3 : int.MaxValue;

    public Choice Next(IBattle b, Aimed aimed)
    {
        var turn = NextTurn(b, aimed);
        var ability = Between(b, aimed, turn.Skill);
        return ability.IsNone ? turn : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        if (aimed == Aimed.Group && b.Knows(DoomSpike) && b.InReach(DoomSpike))
            return Group(b);
        if (!b.InReach(TrueThrust) && b.HasTarget && b.Knows(PiercingTalon))
            return new(PiercingTalon, "Out of reach for anything else");
        return Single(b);
    }

    private static Choice Single(IBattle b)
    {
        switch (b.Combo)
        {
            case TrueThrust or RaidenThrust when b.Knows(Disembowel) && WantsDisembowel(b):
                return new(b.Now(Disembowel), "Renews Power Surge");
            case TrueThrust or RaidenThrust when b.Knows(VorpalThrust):
                return new(b.Now(VorpalThrust), "Next hit of the combo");
            case Disembowel or SpiralBlow when b.Knows(ChaosThrust):
                var chaos = b.Now(ChaosThrust);
                return new(chaos, "Damage over time", b.OnTarget(DotOf(chaos)) > DotPays && b.CanSpread(chaos, DotOf(chaos), SpreadPays) ? DotOf(chaos) : 0);
            case VorpalThrust or LanceBarrage when b.Knows(FullThrust):
                return new(b.Now(FullThrust), "Strongest hit of the combo");
            case ChaosThrust or ChaoticSpring when b.Knows(WheelingThrust):
                return new(WheelingThrust, "Next hit of the combo");
            case FullThrust or HeavensThrust when b.Knows(FangAndClaw):
                return new(FangAndClaw, "Next hit of the combo");
            case WheelingThrust or FangAndClaw when b.Knows(Drakesbane):
                return new(Drakesbane, "Last hit of the combo");
            default:
                return new(b.Now(TrueThrust), "Starts the combo");
        }
    }

    /// <summary>After True Thrust: the way with Power Surge and the damage over time, or the stronger one.</summary>
    public static bool WantsDisembowel(IBattle b)
    {
        // How many hits the other way still has, and when Disembowel could come after it.
        var hits = b.Knows(Drakesbane) ? 4 : b.Knows(FangAndClaw) ? 3 : b.Knows(FullThrust) ? 2 : 1;
        var later = b.TurnLeft + (hits + 1) * b.Turn;
        var surge = b.Mine(HasPowerSurge);

        if (b.Knows(ChaosThrust))
        {
            var chaos = b.Now(ChaosThrust);
            var dot = b.OnTarget(DotOf(chaos));
            // A second enemy without it is as good as the first one.
            if (dot > 0 && b.CanSpread(chaos, DotOf(chaos), SpreadPays))
                return true;
            if (b.TargetLife > DotPays + b.TurnLeft + b.Turn)
                return surge < later || dot < later;
            return surge < later && b.FightLeft > 5;
        }

        // Without the damage over time it costs more, the longer the other combo is.
        return surge < later && b.FightLeft > surge + (b.Knows(FullThrust) ? 10 : 3);
    }

    private static uint DotOf(uint chaos) => chaos == ChaoticSpring ? HasChaoticSpring : HasChaosThrust;

    private static Choice Group(IBattle b)
    {
        switch (b.Combo)
        {
            case DoomSpike or DraconianFury when b.Knows(SonicThrust):
                return new(SonicThrust, "Next hit of the combo");
            case SonicThrust when b.Knows(CoerthanTorment):
                return new(CoerthanTorment, "Strongest hit of the combo");
        }

        // Below level 62 only the combo for one enemy gives Power Surge.
        if (!b.Knows(SonicThrust) && b.InReach(TrueThrust) && b.Hits(DoomSpike) <= 4)
        {
            if (b.Combo is Disembowel or SpiralBlow && b.Knows(ChaosThrust) && b.TargetLife > DotPays)
                return new(b.Now(ChaosThrust), "Damage over time");
            if (b.Mine(HasPowerSurge) <= b.Turn && b.FightLeft > 20)
                return b.Combo == TrueThrust ? new(Disembowel, "Renews Power Surge") : new(TrueThrust, "On the way to Power Surge");
        }

        return new(b.Now(DoomSpike), "Hits all of them");
    }

    private static Choice Between(IBattle b, Aimed aimed, uint turn)
    {
        if (!b.Fits())
            return Choice.None;

        var left = b.FightLeft;
        var charge = b.Mine(HasLanceCharge);
        var untilCharge = b.Knows(LanceCharge) ? b.Wait(LanceCharge) : 0;
        var dragon = b.Count(Gauge.Dragon);
        var isBurst = charge > 0 || dragon > 0 || !b.Knows(LanceCharge);
        // The buffs come after Power Surge, unless the fight is too short to wait for it.
        var hasSurge = !b.Knows(Disembowel) || b.Mine(HasPowerSurge) > 0 || left < 15 || aimed == Aimed.Group && !b.Knows(SonicThrust);
        var fights = b.HasTarget && (b.InReach(TrueThrust) || aimed == Aimed.Group && b.InReach(DoomSpike));

        if (fights && hasSurge)
        {
            if (b.IsReady(LanceCharge) && left > 6)
                return new(LanceCharge, "Starts the burst");
            if (b.IsReady(BattleLitany) && left > 8 && (charge > 0 || untilCharge > 15))
                return new(BattleLitany, "Burst together with the group");
        }

        if (b.HasTarget && hasSurge && b.IsReady(Geirskogul) && b.InReach(Geirskogul) && dragon <= 0 && left > 2 && (charge > 0 || untilCharge > 10))
            return new(Geirskogul, "Starts the dragon phase");

        if (fights && WantsLifeSurge(b, turn, isBurst, untilCharge))
            return new(LifeSurge, "Makes the next hit critical");

        if (!b.HasTarget)
            return Choice.None;

        if (b.IsReady(Nastrond) && b.Mine(HasNastrondReady) > 0 && b.InReach(Nastrond))
            return new(Nastrond, "Part of the dragon phase");

        // They hold the character longer.
        if (b.Fits(0.8f))
        {
            var jump = b.Now(Jump);
            if (jump is Jump or HighJump && b.IsReady(jump) && b.InReach(jump) && (isBurst || untilCharge > 5))
                return new(jump, "Ready again");
            if (b.IsReady(DragonfireDive) && b.InReach(DragonfireDive) && left > 2 && (isBurst || untilCharge > 20))
                return new(DragonfireDive, "Strong dive");
        }

        if (b.Mine(HasStarcrossReady) > 0 && b.IsReady(Starcross) && b.InReach(Starcross))
            return new(Starcross, "Follows Stardiver");
        if (b.IsReady(Stardiver) && dragon > 0 && b.Mine(HasStarcrossReady) <= 0 && b.InReach(Stardiver))
        {
            if (b.Woven == 0 && b.Fits(1.5f))
                return new(Stardiver, "Strongest dive");
            // The rest can wait for it when the phase is about to end.
            if (dragon < 2 * b.Turn)
                return Choice.None;
        }

        if (b.Mine(HasDragonsFlight) > 0 && b.IsReady(RiseOfTheDragon) && b.InReach(RiseOfTheDragon))
            return new(RiseOfTheDragon, "Follows Dragonfire Dive");
        if (b.Count(Gauge.Focus) >= 2 && b.IsReady(WyrmwindThrust) && b.InReach(WyrmwindThrust) && (isBurst || turn is RaidenThrust or DraconianFury || b.Hits(WyrmwindThrust) > 1))
            return new(WyrmwindThrust, "Focus is full");

        var dive = b.Mine(HasDiveReady);
        if (dive > 0 && b.IsReady(MirageDive) && b.InReach(MirageDive) && (isBurst || untilCharge > dive - b.Turn))
            return new(MirageDive, "Follows the jump");

        return Choice.None;
    }

    private static bool WantsLifeSurge(IBattle b, uint turn, bool isBurst, float untilCharge)
    {
        if (!b.IsReady(LifeSurge) || b.Mine(HasLifeSurge) > 0)
            return false;

        var isBest = turn is FullThrust or HeavensThrust or Drakesbane or CoerthanTorment
            || turn == SonicThrust && !b.Knows(CoerthanTorment)
            || turn == DoomSpike && !b.Knows(SonicThrust)
            || turn is VorpalThrust or Disembowel && !b.Knows(FullThrust);
        if (!isBest)
            return false;
        // The dragon phase is about to start, and makes the next strong hit even stronger.
        if (isBurst && b.Knows(Geirskogul) && b.Count(Gauge.Dragon) <= 0 && b.Wait(Geirskogul) < 5 && b.FightLeft > 10)
            return false;
        // With one charge it is worth more to use it often. The second one makes it possible to save them.
        if (isBurst || b.Level < 88 || b.FightLeft < untilCharge)
            return true;

        // Outside of the burst only what is back in time for it.
        return b.WaitForAll(LifeSurge) <= untilCharge - 40 + (b.Knows(BattleLitany) && b.Wait(BattleLitany) > untilCharge + 10 && b.Charges(LifeSurge) > 1 ? 40 : 0);
    }
}
