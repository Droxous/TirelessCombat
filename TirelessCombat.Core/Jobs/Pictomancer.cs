namespace TirelessCombat.Core.Jobs;

/// <summary>Pictomancer, from level 1 to 100. Where it comes from: <see cref="Sources"/>.</summary>
public sealed partial class Pictomancer : IRotation
{
    public (uint Job, uint Class) Numbers => (42, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => aimed == Aimed.Single ? [FireInRed] : [FireInRed2];

    /// <summary>Holy in White is worth it for two already.</summary>
    public int GroupFrom(IBattle b) => b.Knows(HolyInWhite) ? 2 : b.Knows(FireInRed2) ? 3 : int.MaxValue;

    public Choice Defend(IBattle b, Threat threat)
    {
        if (!b.Fits())
            return Choice.None;
        if (threat.HitForAllIn < 5 && b.Mine(HasTemperaCoat) > 0 && b.IsReady(TemperaGrassa))
            return new(TemperaGrassa, "Shares the barrier with the group");
        var isComing = threat.HitForAllIn < 5 || threat.BigHitIn < 5;
        return b.IsReady(TemperaCoat) && (isComing || threat.Health < 0.6f && threat.Loss > 0)
            ? new(TemperaCoat, isComing ? "A big hit is coming" : "You are losing health")
            : Choice.None;
    }

    // Nobody notices the four seconds of this cast before the fight.
    public Choice BeforePull(IBattle b, float left) => Countdown.Usual(this, b, left, b.Knows(RainbowDrip) ? RainbowDrip : 0);

    public Choice Next(IBattle b, Aimed aimed)
    {
        var turn = NextTurn(b, aimed);
        if (!b.InFight || !b.HasTarget)
            return turn;
        var ability = Between(b);
        return ability.IsNone ? turn : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        var isGroup = aimed == Aimed.Group;
        var spell = Colour(b, isGroup);
        // Nothing takes time here, and nothing else can be done.
        if (!b.InFight || !b.HasTarget)
            return Paint(b, true) is { IsNone: false } early ? early : spell;

        var left = b.FightLeft;
        var untilStarry = UntilStarry(b);
        var isStarry = b.Mine(HasStarryMuse) > 0;
        var isInspired = b.Mine(HasHyperphantasia) > 0;
        var hammers = b.Stacks(HasHammerTime);
        var hammer = new Choice(b.Now(HammerStamp), "Always a critical hit");
        var canCast = !b.IsMoving || b.Mine(Role.HasSwiftcast) > 0;
        var hasComet = b.Mine(HasMonochromeTones) > 0 && b.Count(Gauge.Paint) > 0 && b.Knows(CometInBlack);
        var hasHoly = !hasComet && b.Mine(HasMonochromeTones) <= 0 && b.Count(Gauge.Paint) > 0 && b.Knows(HolyInWhite);

        if (b.Mine(HasStarstruck) > 0)
            return new(StarPrism, "Only possible for a short time");
        if (b.Mine(HasRainbowBright) > 0)
            return new(RainbowDrip, "Needs no time to cast now");
        if (hammers > 0 && (!canCast || b.Mine(HasHammerTime) < hammers * 2.5f + 4 || left < 12 || isGroup || !isInspired && (isStarry || untilStarry < 20)))
            return hammer;
        if (hasComet && (!canCast || isGroup || isInspired || untilStarry > 15 || left < 15))
            return new(CometInBlack, "Strong and needs no time to cast");
        if (canCast && !isInspired && Paint(b, false) is { IsNone: false } motif)
            return motif;
        if (hasHoly && (!canCast || isGroup && b.Hits(HolyInWhite) > 1))
            return new(HolyInWhite, canCast ? "Hits all of them" : "Can be cast while walking");
        if (!canCast && b.IsReady(Role.Swiftcast))
            return new(Role.Swiftcast, "Makes the next spell instant");
        return spell;
    }

    private static float UntilStarry(IBattle b) => b.Knows(ScenicMuse) ? b.Wait(ScenicMuse) : float.PositiveInfinity;

    /// <summary>The next one of the three spells.</summary>
    private static Choice Colour(IBattle b, bool isGroup)
    {
        var isCold = b.Mine(HasSubtractivePalette) > 0;
        var one = b.Now(isCold ? BlizzardInCyan : FireInRed);
        if (isGroup && b.Hits(FireInRed2) > 2)
            return new(b.Now(isCold ? BlizzardInCyan2 : FireInRed2), "Hits all of them");
        return new(one, isCold ? "Stronger with the palette" : "Fills the palette");
    }

    /// <summary>What has to be painted. In a fight it takes four seconds, so only if it will be used.</summary>
    private static Choice Paint(IBattle b, bool isFree)
    {
        var left = b.FightLeft;
        if (b.Knows(CreatureMotif) && b.Count(Gauge.Creature) <= 0 && (isFree || left > 6 && b.Wait(LivingMuse) < 6))
            return new(b.Now(CreatureMotif), "Paints the next creature");
        if (b.Knows(WeaponMotif) && b.Count(Gauge.Weapon) <= 0 && b.Mine(HasHammerTime) <= 0 && (isFree || left > 6 && b.Wait(SteelMuse) < 6))
            return new(b.Now(WeaponMotif), "Paints the hammer");
        if (b.Knows(LandscapeMotif) && b.Count(Gauge.Landscape) <= 0 && b.Mine(HasStarryMuse) <= 0 && (isFree || left > 25 && UntilStarry(b) < 12))
            return new(b.Now(LandscapeMotif), "Paints the sky");
        return Choice.None;
    }

    private static Choice Between(IBattle b)
    {
        if (!b.Fits())
            return Choice.None;

        var left = b.FightLeft;
        var isStarry = b.Mine(HasStarryMuse) > 0;
        // Without a painted sky nothing is worth waiting for.
        var untilStarry = b.Count(Gauge.Landscape) > 0 || UntilStarry(b) > 12 ? UntilStarry(b) : 12;

        if (b.Count(Gauge.Landscape) > 0 && b.IsReady(StarryMuse) && left > 10)
            return new(StarryMuse, "Burst together with the group");

        if (b.Knows(SubtractivePalette) && b.Mine(HasSubtractivePalette) <= 0 && b.Mine(HasMonochromeTones) <= 0 && left > 3 && b.IsReady(SubtractivePalette)
            && (b.Mine(HasSubtractiveSpectrum) > 0 || b.Count(Gauge.Palette) >= 50 && (isStarry || untilStarry > 15 || b.Count(Gauge.Palette) >= 100 || left < 20)))
            return new(SubtractivePalette, "Makes the next three spells stronger");

        if (b.Count(Gauge.Weapon) > 0 && b.Charges(SteelMuse) > 0 && b.Mine(HasHammerTime) <= 0 && left > 3 && (isStarry || untilStarry > 40 || b.WaitForAll(SteelMuse) < 4 && b.Knows(HammerBrush) || left < untilStarry + 8))
            return new(b.Now(SteelMuse), "Three strong hits, also while walking");

        var portrait = b.Now(MogOfTheAges);
        if (b.Count(Gauge.Portrait) > 0 && b.IsReady(portrait) && (isStarry || untilStarry > 25 || left < untilStarry + 5))
            return new(portrait, "Brings the portrait to life");

        if (b.Count(Gauge.Creature) > 0 && b.Charges(LivingMuse) > 0 && (isStarry || untilStarry > 25 || b.WaitForAll(LivingMuse) < 8 || left < untilStarry + 5))
            return new(b.Now(LivingMuse), "Brings the painting to life");

        return b.IsReady(Role.LucidDreaming) && b.Mana < 7000 ? new(Role.LucidDreaming, "Mana is getting low") : Choice.None;
    }
}
