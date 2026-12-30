namespace TirelessCombat.Core.Jobs;

/// <summary>The attacks of the Gunbreaker, from level 1 to 100. Where they come from: <see cref="Sources"/>.</summary>
public sealed partial class Gunbreaker : IRotation
{
    public (uint Job, uint Class) Numbers => (37, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? KeenEdge : DemonSlice];

    public int GroupFrom(IBattle b)
    {
        if (!b.Knows(DemonSlice))
            return int.MaxValue;
        // Before Demon Slaughter two are better hit one after the other, because Brutal Shell heals.
        return !b.Knows(DemonSlaughter) || b.Level >= 94 ? 3 : 2;
    }

    public Choice Next(IBattle b, Aimed aimed)
    {
        var ability = Between(b, aimed);
        return ability.IsNone ? NextTurn(b, aimed) : ability;
    }

    /// <summary>What Continuation has become. It is lost with the next weaponskill.</summary>
    private static uint FollowUp(IBattle b)
    {
        if (!b.Knows(Continuation))
            return 0;
        var skill = b.Mine(HasReadyToRip) > 0 ? JugularRip : b.Mine(HasReadyToTear) > 0 ? AbdomenTear : b.Mine(HasReadyToGouge) > 0 ? EyeGouge
            : b.Mine(HasReadyToBlast) > 0 ? Hypervelocity : b.Mine(HasReadyToRaze) > 0 ? FatedBrand : 0;
        return skill != 0 && b.InReach(skill) && b.Hits(skill) > 0 ? skill : 0;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        var hits = aimed == Aimed.Group && b.Knows(DemonSlice) ? b.Hits(DemonSlice) : 1;
        var inReach = b.InReach(KeenEdge);
        var mercy = b.Mine(HasNoMercy);
        var isBurst = mercy > b.TurnLeft;
        var until = b.Wait(NoMercy);
        var shells = b.Count(Gauge.Cartridges);

        if (b.HasTarget)
        {
            // Never leave one of the two combos in the middle.
            var fang = b.Now(GnashingFang);
            if (fang is SavageClaw or WickedTalon && inReach)
                return new(fang, "Next hit after Gnashing Fang");
            var reign = b.Now(ReignOfBeasts);
            if (reign is NobleBlood or LionHeart && b.InReach(reign))
                return new(reign, "Next hit after Reign of Beasts");

            var left = b.FightLeft;
            if (b.IsReady(DoubleDown) && shells >= 2 && b.Hits(DoubleDown) > 0 && (isBurst || until > 20))
                return new(DoubleDown, "Strongest hit of the burst");
            if (b.Mine(HasReadyToBreak) > b.TurnLeft && inReach && hits <= 3 && (isBurst || b.Mine(HasReadyToBreak) < b.TurnLeft + b.Turn * 2))
                return new(SonicBreak, "Part of the burst");
            if (b.Mine(HasReadyToReign) > b.TurnLeft && b.InReach(ReignOfBeasts) && (isBurst || b.Mine(HasReadyToReign) < 12))
                return new(ReignOfBeasts, "Ready through Bloodfest");

            var spender = hits >= 2 && b.Knows(FatedCircle) ? FatedCircle : BurstStrike;
            // The burst is short. In a group one hit at all of them does more in it than one of the three hits at one.
            var circleFirst = spender == FatedCircle && (hits >= 3 || b.Knows(FatedBrand));
            if (circleFirst && isBurst && shells > (b.Knows(DoubleDown) && b.Wait(DoubleDown) < 5 ? 2 : 0) && b.InReach(FatedCircle))
                return new(FatedCircle, "Stronger with No Mercy");
            if (b.IsReady(GnashingFang) && shells >= 1 && inReach && hits <= 3 && WantsFang(b, isBurst, until, left))
                return new(GnashingFang, isBurst ? "Part of the burst" : "Ready again");
            if (shells >= 1 && (hits < 3 || spender == FatedCircle) && b.Knows(spender) && b.InReach(spender) && WantsShell(b, shells, isBurst, until, left) is { } why)
                return new(spender, why);

            if (!inReach && hits <= 1 && b.Knows(LightningShot))
                return new(LightningShot, "Out of reach for the blade");
        }

        if (hits > 1 || !inReach && b.Hits(DemonSlice) > 0)
            return b.Combo == DemonSlice && b.Knows(DemonSlaughter) ? new(DemonSlaughter, "Next hit of the combo") : new(DemonSlice, "Hits all of them");
        return b.Combo == BrutalShell && b.Knows(SolidBarrel) ? new(SolidBarrel, "Last hit of the combo")
            : b.Combo == KeenEdge && b.Knows(BrutalShell) ? new(BrutalShell, "Next hit of the combo")
            : new(KeenEdge, "Starts the combo");
    }

    /// <summary>One charge is kept for No Mercy, but none is lost. After the burst the combo comes first, or it would run out.</summary>
    private static bool WantsFang(IBattle b, bool isBurst, float until, float left) =>
        isBurst || left < 20 || b.WaitForAll(GnashingFang) < (b.Knows(Bloodfest) ? 8 : Math.Min(until, 30)) || b.WaitForAll(GnashingFang) <= until && b.Combo is not (KeenEdge or BrutalShell or DemonSlice);

    private static string? WantsShell(IBattle b, float shells, bool isBurst, float until, float left)
    {
        var most = Most(b);
        // The last hit of the combo gives one more.
        if (shells >= most && (b.Combo == BrutalShell || b.Combo == DemonSlice && b.Knows(DemonSlaughter)))
            return "Before the cartridges run over";
        if (left < 12)
            return "The fight is almost over";
        // Double Down and Gnashing Fang are worth more.
        var kept = (b.Knows(DoubleDown) && b.Wait(DoubleDown) < 15 ? 2 : 0) + (b.Knows(GnashingFang) && b.Wait(GnashingFang) < 5 ? 1 : 0);
        if (isBurst && shells > kept)
            return "Stronger with No Mercy";
        // The shells that Bloodfest brings would be lost.
        if (b.Mine(HasBloodfest) > 0 && shells > (b.Knows(DoubleDown) ? 3 : 2) && b.Mine(HasBloodfest) < b.TurnLeft + b.Turn * (shells - 2))
            return "Before Bloodfest ends";
        return until > 30 && shells > Math.Max(kept, most - 1) ? "More are coming" : null;
    }

    private static int Most(IBattle b) => (b.Level >= 88 ? 3 : 2) * (b.Mine(HasBloodfest) > 0 ? 2 : 1);

    private static Choice Between(IBattle b, Aimed aimed)
    {
        if (!b.HasTarget)
            return Choice.None;

        var follow = FollowUp(b);
        if (!b.Fits())
            // It is worth a little delay.
            return follow != 0 && b.Locked <= 0.05f && b.Woven < 2 && b.TurnLeft > 0.2f ? new(follow, "It would be lost") : Choice.None;

        var left = b.FightLeft;
        var hits = aimed == Aimed.Group ? b.Hits(DemonSlice) : 1;
        var inReach = b.InReach(KeenEdge);
        var isBurst = b.Mine(HasNoMercy) > 0;
        var until = b.Wait(NoMercy);
        var shells = b.Count(Gauge.Cartridges);

        if (b.IsReady(NoMercy) && inReach && left > 7 && IsReadyForBurst(b, shells))
            return new(NoMercy, "Starts the burst");
        if (follow != 0)
            return new(follow, "Follows the last hit");
        if (b.IsReady(Bloodfest) && b.InReach(Bloodfest) && (isBurst || until > 20) && shells <= Most(b) * 2 - (b.Level >= 88 ? 3 : 2) && left > 5)
            return new(Bloodfest, "Fills the cartridges");
        if (b.IsReady(BowShock) && b.Hits(BowShock) > 0 && (isBurst || until > 15) && left > 6)
            return new(BowShock, "Ready again");
        var zone = b.Now(DangerZone);
        if (b.IsReady(zone) && b.InReach(zone) && (isBurst || until > 8))
            return new(zone, "Ready again");
        return Choice.None;
    }

    /// <summary>The burst needs cartridges. It only waits for them at the start.</summary>
    private static bool IsReadyForBurst(IBattle b, float shells) =>
        !b.Knows(BurstStrike) || shells >= 1 || b.Knows(Bloodfest) && b.IsReady(Bloodfest) || b.FightTime > 9 || b.FightLeft < 20;
}
