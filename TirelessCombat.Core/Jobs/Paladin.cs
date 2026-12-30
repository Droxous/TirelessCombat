namespace TirelessCombat.Core.Jobs;

/// <summary>The attacks of Gladiator and Paladin, from level 1 to 100. Where they come from: <see cref="Sources"/>.</summary>
public sealed partial class Paladin : IRotation
{
    public (uint Job, uint Class) Numbers => (19, 1);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? FastBlade : TotalEclipse];

    public int GroupFrom(IBattle b)
    {
        if (!b.Knows(TotalEclipse))
            return int.MaxValue;
        // Rage of Halone makes the single combo a little better for two, until Prominence is learned.
        if (b.Knows(RageOfHalone) && !b.Knows(Prominence))
            return 3;
        return 2;
    }

    public Choice Next(IBattle b, Aimed aimed)
    {
        var ability = Between(b, aimed);
        return ability.IsNone ? NextTurn(b, aimed) : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        var isGroup = aimed == Aimed.Group && b.Knows(TotalEclipse) && b.InReach(TotalEclipse);
        var hits = isGroup ? b.Hits(TotalEclipse) : 1;
        var inReach = b.InReach(FastBlade);
        var hasMight = b.Mine(HasDivineMight) > 0 && HasMana(b, HolySpirit);

        // The blades aren't lost while there is nobody to hit, so they only wait for reach.
        var blade = b.Now(Confiteor);
        if ((b.Mine(HasConfiteorReady) > 0 || blade != Confiteor) && b.Mine(HasRequiescat) > 0 && b.Knows(Confiteor) && HasMana(b, Confiteor) && b.InReach(Confiteor))
            return new(blade, "Strongest skills of the burst");

        if (b.Mine(HasGoringBladeReady) > 0 && b.Knows(GoringBlade) && inReach && b.HasTarget && hits <= 3)
            return new(GoringBlade, "Part of the burst");

        // Without Holy Circle it is only good for one. To hit all of them is worth more, because they live longer together.
        if (b.Mine(HasRequiescat) > 0 && b.Knows(HolySpirit) && HasMana(b, HolySpirit) && b.HasTarget && (hits < 3 || b.Knows(HolyCircle)))
            return Holy(b, hits, "Stronger with Requiescat");

        if (!inReach && !isGroup && b.HasTarget)
        {
            if (hasMight || b.Knows(HolySpirit) && !b.IsMoving && HasMana(b, HolySpirit) && b.InReach(HolySpirit))
                return new(HolySpirit, "Out of reach for the sword");
            if (b.Knows(ShieldLob))
                return new(ShieldLob, "Out of reach for the sword");
        }

        return hits > 1 ? Group(b, hits, hasMight) : Single(b, hasMight);
    }

    private static Choice Single(IBattle b, bool hasMight)
    {
        var oath = b.Mine(HasAtonementReady) > 0 ? Atonement : b.Mine(HasSupplicationReady) > 0 ? Supplication : b.Mine(HasSepulchreReady) > 0 ? Sepulchre : 0;
        var isBurst = b.Mine(HasFightOrFlight) > b.TurnLeft;

        if (isBurst && (hasMight || oath != 0))
        {
            // The strongest first, in case the burst ends before all are used.
            var holyFirst = hasMight && (oath != Sepulchre || b.Level < 94);
            return holyFirst ? new(HolySpirit, "Saved for the burst") : new(oath, "Saved for the burst");
        }

        // Royal Authority gives new ones, so the old ones have to go first.
        if (b.Combo == RiotBlade)
        {
            if (oath != 0)
                return new(oath, "Before Royal Authority gives new ones");
            if (hasMight)
                return new(HolySpirit, "Before Royal Authority gives a new one");
            if (b.Knows(RageOfHalone))
                return new(b.Now(RageOfHalone), "Last hit of the combo");
        }

        if (oath == Atonement)
            return new(Atonement, "Opens the way to Supplication");
        var soon = b.TurnLeft + 2 * b.Turn;
        if (hasMight && b.Mine(HasDivineMight) < soon)
            return new(HolySpirit, "About to run out");
        if (oath != 0 && Math.Max(b.Mine(HasSupplicationReady), b.Mine(HasSepulchreReady)) < soon)
            return new(oath, "About to run out");

        return b.Combo == FastBlade && b.Knows(RiotBlade) ? new(RiotBlade, "Next hit of the combo") : new(FastBlade, "Starts the combo");
    }

    private static Choice Group(IBattle b, int hits, bool hasMight)
    {
        var isBurst = b.Mine(HasFightOrFlight) > b.TurnLeft;
        if (hasMight && b.Knows(HolyCircle) && (isBurst || b.Combo == TotalEclipse || b.Mine(HasDivineMight) < b.TurnLeft + 2 * b.Turn))
            return Holy(b, hits, "Before Prominence gives a new one");
        return b.Combo == TotalEclipse && b.Knows(Prominence) ? new(Prominence, "Next hit of the combo") : new(TotalEclipse, "Hits all of them");
    }

    private static Choice Holy(IBattle b, int hits, string why) => new(hits > 1 && b.Knows(HolyCircle) && b.InReach(HolyCircle) ? HolyCircle : HolySpirit, why);

    private static bool HasMana(IBattle b, uint skill) => b.Mana >= b.ManaFor(skill);

    private static Choice Between(IBattle b, Aimed aimed)
    {
        if (!b.Fits() || !b.HasTarget)
            return Choice.None;

        var left = b.FightLeft;
        var inReach = b.InReach(FastBlade);
        var isBurst = b.Mine(HasFightOrFlight) > 0;
        var untilBurst = b.Knows(FightOrFlight) ? b.Wait(FightOrFlight) : float.PositiveInfinity;

        if (b.IsReady(FightOrFlight) && inReach && left > 8 && IsReadyForBurst(b, aimed))
            return new(FightOrFlight, "Starts the burst");

        var requiescat = b.Now(Requiescat);
        if (requiescat == BladeOfHonor && b.IsReady(BladeOfHonor) && b.InReach(BladeOfHonor))
            return new(BladeOfHonor, "Follows the blades");
        if (requiescat != BladeOfHonor && b.IsReady(requiescat) && b.InReach(requiescat) && (isBurst || untilBurst > 10) && left > 5 && b.Mana >= 3 * b.ManaFor(HolySpirit))
            return new(requiescat, "Makes the holy skills stronger");

        if (b.IsReady(CircleOfScorn) && b.Hits(CircleOfScorn) > 0 && (isBurst || untilBurst > 10) && left > 5)
            return new(CircleOfScorn, "Ready again");
        var spirits = b.Now(SpiritsWithin);
        if (b.IsReady(spirits) && b.InReach(spirits) && (isBurst || untilBurst > 10))
            return new(spirits, "Ready again");
        if (b.IsReady(Intervene) && inReach && !b.IsMoving && !b.HasWoven(Intervene) && (isBurst || b.WaitForAll(Intervene) < untilBurst - 30))
            return new(Intervene, "Saved for the burst");

        return Choice.None;
    }

    /// <summary>The burst is better with everything that Royal Authority gives, but it is only worth waiting for at the start of a long fight.</summary>
    private static bool IsReadyForBurst(IBattle b, Aimed aimed) =>
        !b.Knows(aimed == Aimed.Group ? HolyCircle : HolySpirit) || b.FightLeft < 25 || b.FightTime > 9 || b.Mine(HasDivineMight) > 0 || b.Mine(HasAtonementReady) > 0 || b.Mine(HasSupplicationReady) > 0 || b.Mine(HasSepulchreReady) > 0;
}
