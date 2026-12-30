namespace TirelessCombat.Core.Jobs;

/// <summary>The attacks of the Dark Knight, from level 1 to 100. Where they come from: <see cref="Sources"/>.</summary>
public sealed partial class DarkKnight : IRotation
{
    private const int EdgeCost = 3000;

    public (uint Job, uint Class) Numbers => (32, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? HardSlash : Unleash];

    public int GroupFrom(IBattle b)
    {
        if (!b.Knows(Unleash))
            return int.MaxValue;
        return b.Knows(Souleater) && !b.Knows(StalwartSoul) || b.Level >= 94 ? 3 : 2;
    }

    public Choice Next(IBattle b, Aimed aimed)
    {
        var ability = Between(b, aimed);
        return ability.IsNone ? NextTurn(b, aimed) : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        var hits = aimed == Aimed.Group && b.Knows(Unleash) ? b.Hits(Unleash) : 1;
        var inReach = b.InReach(HardSlash);

        if (b.Mine(HasScorn) > b.TurnLeft && b.HasTarget && b.InReach(Disesteem) && (b.Mine(HasStrongDelirium) <= 0 || b.Mine(HasScorn) < b.TurnLeft + 4 * b.Turn || b.Mine(HasStrongDelirium) > b.TurnLeft + 4 * b.Turn))
            return new(Disesteem, "Follows Living Shadow");

        if (WantsBlood(b, hits) is { IsNone: false } spender)
            return spender;

        if (!inReach && hits <= 1 && b.HasTarget && b.Knows(Unmend))
            return new(Unmend, "Out of reach for the sword");

        if (hits > 1 || !inReach && b.Hits(Unleash) > 0)
            return b.Combo == Unleash && b.Knows(StalwartSoul) ? new(StalwartSoul, "Next hit of the combo") : new(Unleash, "Hits all of them");
        return b.Combo == SyphonStrike && b.Knows(Souleater) ? new(Souleater, "Last hit of the combo")
            : b.Combo == HardSlash && b.Knows(SyphonStrike) ? new(SyphonStrike, "Next hit of the combo")
            : new(HardSlash, "Starts the combo");
    }

    private static Choice WantsBlood(IBattle b, int hits)
    {
        if (!b.Knows(Bloodspiller) || !b.HasTarget)
            return Choice.None;

        var isGroup = hits >= 3 && b.Knows(Quietus);
        if (b.Mine(HasStrongDelirium) > b.TurnLeft && b.InReach(HardSlash))
        {
            var next = b.Now(Bloodspiller);
            // The three hits get stronger, so they aren't left in the middle.
            return isGroup && next == ScarletDelirium ? new(b.Now(Quietus), "Free with Delirium") : new(next, "Free with Delirium");
        }

        var skill = isGroup ? Quietus : Bloodspiller;
        if (!b.InReach(skill))
            return Choice.None;
        if (b.Mine(HasDelirium) > b.TurnLeft)
            return new(skill, "Free with Delirium");

        var blood = b.Count(Gauge.Blood);
        if (blood < 50)
            return Choice.None;
        var weapon = b.Mine(HasBloodWeapon) > b.TurnLeft && b.Level >= 66 ? 10 : 0;
        var gain = weapon + (b.Combo is SyphonStrike or Unleash ? 20 : 0);
        // Blood Weapon will bring 30 more.
        var burst = b.Wait(b.Knows(Delirium) ? Delirium : BloodWeapon);
        return blood + gain > 100 || b.Mine(HasBloodWeapon) > 0 || burst > 15 || blood >= 70 && b.Level >= 66 || b.FightLeft < 15
            ? new(skill, blood + gain > 100 ? "Before the gauge is full" : "The gauge is ready")
            : Choice.None;
    }

    private static Choice Between(IBattle b, Aimed aimed)
    {
        if (!b.HasTarget)
            return Choice.None;

        var hits = aimed == Aimed.Group ? b.Hits(Unleash) : 1;
        if (!b.Fits())
            return Choice.None;

        var left = b.FightLeft;
        var inReach = b.InReach(HardSlash);
        var darkside = b.Count(Gauge.Darkside);
        var hasDarkside = darkside > 0 || !b.Knows(FloodOfDarkness);
        var edge = Edge(b, hits);
        var canEdge = edge != 0 && b.IsReady(edge) && b.InReach(edge) && (b.Mana >= EdgeCost || b.Count(Gauge.DarkArts) > 0);

        if (canEdge && darkside < 3)
            return new(edge, "Darkside makes everything stronger");

        if (b.IsReady(LivingShadow) && inReach && hasDarkside && left > 18)
            return new(LivingShadow, "Fights along with you");
        var delirium = b.Knows(Delirium) ? Delirium : BloodWeapon;
        if (b.IsReady(delirium) && inReach && hasDarkside && left > 6 && b.Count(Gauge.Blood) <= (b.Knows(ScarletDelirium) ? 70 : 100))
            return new(delirium, delirium == Delirium ? "Three free hits" : "Brings back mana");

        // This one is lost if the next barrier breaks.
        if (canEdge && b.Count(Gauge.DarkArts) > 0 && b.Mine(HasBlackestNight) > 0)
            return new(edge, "Free, because the barrier broke");

        if (b.IsReady(SaltedEarth) && b.Mine(HasSaltedEarth) <= 0 && b.Hits(SaltedEarth) > 0 && !b.IsMoving && hasDarkside && left > 9)
            return new(SaltedEarth, "Ready again");
        if (b.IsReady(SaltAndDarkness) && b.Mine(HasSaltedEarth) > 0 && b.Hits(SaltedEarth) > 0 && hasDarkside)
            return new(SaltAndDarkness, "Finishes Salted Earth");
        if (b.IsReady(Shadowbringer) && b.InReach(Shadowbringer) && darkside > 0 && !b.HasWoven(Shadowbringer))
            return new(Shadowbringer, "Ready again");

        var carve = hits >= 3 || !b.Knows(CarveAndSpit) ? AbyssalDrain : CarveAndSpit;
        if (b.IsReady(carve) && b.InReach(carve) && hasDarkside)
            return new(carve, "Ready again");

        if (canEdge && WantsEdge(b, left))
            return new(edge, b.Count(Gauge.DarkArts) > 0 ? "Free, because the barrier broke" : "Before the mana is full");
        return Choice.None;
    }

    /// <summary>One strong hit, or one through all of them.</summary>
    private static uint Edge(IBattle b, int hits)
    {
        if (!b.Knows(FloodOfDarkness))
            return 0;
        var isGroup = !b.Knows(EdgeOfDarkness) || hits >= (b.Knows(EdgeOfShadow) ? 3 : 4);
        return b.Now(isGroup ? FloodOfDarkness : EdgeOfDarkness);
    }

    /// <summary>It is used in the burst, when the mana would run over, and at the end. The Blackest Night keeps its mana.</summary>
    private static bool WantsEdge(IBattle b, float left)
    {
        if (b.Count(Gauge.DarkArts) > 0)
            return true;
        var keep = b.Knows(TheBlackestNight) && left > 15 ? EdgeCost : 0;
        if (b.Mana < EdgeCost + keep)
            return false;
        var soon = b.Mine(HasBloodWeapon) > 0 ? 1600 : 1000;
        return b.Mana + soon >= 10000 || left < 15 || IsBurst(b);
    }

    private static bool IsBurst(IBattle b)
    {
        var skill = b.Knows(LivingShadow) ? LivingShadow : b.Knows(Delirium) ? Delirium : BloodWeapon;
        return !b.Knows(skill) || b.Wait(skill) > (skill == LivingShadow ? 95 : 40);
    }
}
