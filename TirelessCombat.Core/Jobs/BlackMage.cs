namespace TirelessCombat.Core.Jobs;

/// <summary>Thaumaturge and Black Mage, from level 1 to 100. Where it comes from: <see cref="Sources"/>.</summary>
public sealed partial class BlackMage : IRotation
{
    private const int FullMana = 10000;

    private static readonly uint[] Thunders = [HasThunder, HasThunder2, HasThunder3, HasThunder4, HasHighThunder, HasHighThunder2];

    public (uint Job, uint Class) Numbers => (25, 7);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => aimed == Aimed.Single ? [Blizzard] : [Blizzard2, HighBlizzard2];

    /// <summary>Flare makes groups strong, before it the spells for them are slow and weak.</summary>
    public int GroupFrom(IBattle b) => b.Knows(Flare) ? 2 : b.Knows(Thunder2) ? 3 : b.Knows(Blizzard2) ? 4 : int.MaxValue;

    public Choice Defend(IBattle b, Threat threat)
    {
        if (!b.IsReady(Manaward) || !b.Fits())
            return Choice.None;
        if (threat.HitForAllIn < 5 || threat.BigHitIn < 5)
            return new(Manaward, "A big hit is coming");
        return threat.Health < 0.6f && threat.Loss > 0 ? new(Manaward, "You are losing health") : Choice.None;
    }

    public Choice Next(IBattle b, Aimed aimed)
    {
        if (!b.InFight)
            return Rest(b);
        if (!b.HasTarget || !b.InReach(Blizzard))
            return b.Knows(UmbralSoul) && Element(b) < 0 ? new(UmbralSoul, "Gets ready while there is nothing to hit") : new(Now(b, Blizzard), "Starts with ice");

        var change = Change(b, aimed);
        if (!change.IsNone)
            return change;
        var turn = NextTurn(b, aimed);
        var ability = Between(b, aimed, turn.Skill);
        return ability.IsNone ? turn : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        var isGroup = aimed == Aimed.Group && b.Knows(Blizzard2);
        var hits = isGroup ? Math.Max(1, b.Hits(Blizzard2)) : 1;
        if (b.IsMoving && !IsQuick(b) && Walking(b, isGroup, hits) is { IsNone: false } walking)
            return walking;
        return isGroup ? Group(b, hits) : Single(b);
    }

    private static int Element(IBattle b) => (int)b.Count(Gauge.Element);

    /// <summary>The next spell needs no time to cast.</summary>
    private static bool IsQuick(IBattle b) => b.Mine(HasTriplecast) > 0 || b.Mine(Role.HasSwiftcast) > 0;

    /// <summary>Fire and Blizzard turn into Paradox, and the others into stronger ones.</summary>
    private static uint Now(IBattle b, uint skill) => b.Now(skill);

    private static uint MainFire(IBattle b) => b.Knows(Fire4) ? Fire4 : Fire;

    /// <summary>What has to be left for Despair.</summary>
    private static int Reserve(IBattle b) => b.Knows(Despair) ? 800 : 0;

    private static float ThunderLeft(IBattle b) => Thunders.Max(b.OnTarget);

    /// <summary>How long an enemy has to live, so that thunder does more than another spell.</summary>
    private static float ThunderPays(IBattle b, uint thunder, int hits) => thunder == Thunder && hits > 1 ? 5 * hits - 7 : thunder is Thunder2 or Thunder4 or HighThunder2 ? 6 : b.Level switch
    {
        < 45 => 10,
        < 60 => 11,
        < 92 => 20,
        _ => 18,
    };

    private static bool WantsThunder(IBattle b, uint thunder, float left = 2, int hits = 1) =>
        b.Knows(thunder) && b.Mine(HasThunderhead) > 0 && ThunderLeft(b) - b.TurnLeft <= left && b.TargetLife > ThunderPays(b, thunder, hits);

    private static uint Big(IBattle b, bool isGroup) => isGroup || !b.Knows(Xenoglossy) ? Foul : Xenoglossy;

    /// <summary>They come with the level, but what spends them comes from a quest.</summary>
    private static int Polyglots(IBattle b) => b.Knows(Foul) ? (int)b.Count(Gauge.Polyglot) : 0;

    /// <summary>It can wait, so some are kept for walking. But none may be lost.</summary>
    private static bool WantsPolyglot(IBattle b)
    {
        var count = Polyglots(b);
        if (count == 0)
            return false;
        // Foul alone has to be cast, so there is nothing to save it for.
        if (!b.Knows(Xenoglossy))
            return true;
        var max = b.Level >= 98 ? 3 : b.Level >= 80 ? 2 : 1;
        if (count == max && (b.Count(Gauge.NextPolyglot) < 5 || b.Knows(Amplifier) && b.Wait(Amplifier) < 2 * b.Turn))
            return true;
        // The burst of the group, and the end of the fight.
        return b.FightTime % 120 < 20 && b.FightTime > 5 || b.FightLeft < (count + 3) * b.Turn;
    }

    private static Choice Single(IBattle b)
    {
        if (WantsPolyglot(b))
            return new(Big(b, false), "Polyglot shouldn't be lost");
        if (WantsThunder(b, Now(b, Thunder)))
            return new(Now(b, Thunder), "Damage over time");

        var element = Element(b);
        if (element > 0)
            return InFire(b, element);
        if (element < 0)
            return InIce(b, -element);
        if (!b.Knows(Fire) || b.Mana < 5000)
            return b.Knows(Blizzard3) ? new(Blizzard3, "Starts with ice, mana is low") : new(Blizzard, "Starts with ice");
        return b.Knows(Fire3) ? new(Fire3, "Starts with fire") : new(Fire, "Starts with fire");
    }

    private static Choice InFire(IBattle b, int stacks)
    {
        if (b.Count(Gauge.Souls) >= 6)
            return new(FlareStar, "Astral Soul is full");
        var isMarked = b.Count(Gauge.Paradox) > 0;
        var hasStarter = b.Mine(HasFirestarter) > 0;
        if (hasStarter && b.Knows(Fire3) && (stacks < 3 || !b.Knows(Fire4)))
            return new(Fire3, "Costs nothing and needs no time");
        // Without Fire IV, Fire is the main spell, and Paradox takes its place on the button.
        if (isMarked && b.Mana >= 1600 && (stacks < 3 || b.Count(Gauge.Hearts) <= 0 || !b.Knows(Fire4)))
            return new(Paradox, "Makes the next Fire III free");

        var fire = MainFire(b);
        var cost = b.ManaFor(fire);
        // The last mana does more there.
        if (b.Knows(Flare) && !b.Knows(Fire4) && b.Mana >= 800 && b.Mana - cost < 800)
            return new(Flare, "Uses up the last mana");
        if (b.Mana - cost >= Reserve(b) && !(b.Knows(Despair) && b.FightLeft < b.TurnLeft + b.Turn))
            return new(fire, "Strong while Astral Fire lasts");
        if (b.Knows(Despair) && b.Mana >= 800)
            return new(Despair, "Uses up the last mana");
        return b.Knows(Blizzard3) ? new(Blizzard3, "Mana is gone, back to ice") : new(Blizzard, "Mana is gone, back to ice");
    }

    private static Choice InIce(IBattle b, int stacks)
    {
        if (b.Knows(Blizzard3) && stacks < 3)
            return new(Blizzard3, "Umbral Ice brings the mana back");
        if (b.Knows(Blizzard4) && b.Count(Gauge.Hearts) < 3)
            return new(Blizzard4, "Umbral Hearts make fire cheaper");
        if (b.Count(Gauge.Paradox) > 0)
            return new(Paradox, "Costs nothing under Umbral Ice");
        if (b.Mana < EnoughMana(b) || !b.Knows(Fire))
            return new(Now(b, Blizzard), "Brings the mana back");
        return b.Knows(Fire3) ? new(Fire3, "Mana is full, back to fire") : new(Fire, "Mana is full, back to fire");
    }

    /// <summary>To go back to fire. After an instant spell there is time to change, so it may be a little less then.</summary>
    private static int EnoughMana(IBattle b) => b.InFight && b.Fits() && !b.Knows(Fire3) ? 7000 : 9600;

    private static Choice Group(IBattle b, int hits)
    {
        var element = Element(b);
        var (fire, ice) = (Now(b, Fire2), Now(b, Blizzard2));
        var thunder = GroupThunder(b, hits);
        if (!b.Knows(Flare))
        {
            if (WantsThunder(b, thunder, 3, hits))
                return new(thunder, "Damage over time");
            if (element < 0)
            {
                if (b.Knows(Freeze))
                    return new(Freeze, "Hits all of them");
                return b.Knows(Fire2) && b.Mana >= EnoughMana(b) ? new(fire, "Mana is full, back to fire") : new(ice, "Brings the mana back");
            }

            return b.Knows(Fire2) && b.Mana >= (element > 0 ? b.ManaFor(fire) : 6000) ? new(fire, "Hits all of them") : new(ice, "Mana is gone, back to ice");
        }

        // It is worth a turn of its own only if they live long enough.
        if (b.TargetLife > 14 && WantsThunder(b, thunder, 1, hits))
            return new(thunder, "Damage over time");

        if (element > 0)
        {
            if (b.Count(Gauge.Souls) >= 6)
                return new(FlareStar, "Astral Soul is full");
            if (b.Mana >= 800)
            {
                // Without Umbral Hearts there is only one Flare, and it wants all of Astral Fire.
                return element < 3 && b.Count(Gauge.Hearts) <= 0 && b.Mana - b.ManaFor(fire) >= 800
                    ? new(fire, "Fills up Astral Fire")
                    : new(Flare, "Strongest hit for a group");
            }

            // Transpose isn't ready yet.
            return Filler(b, hits, thunder) is { IsNone: false } filler ? filler : new(ice, "Mana is gone, back to ice");
        }

        if (element < 0)
        {
            if (b.Knows(Blizzard4) ? b.Count(Gauge.Hearts) < 3 : b.Mana < 5000)
                return b.Knows(Blizzard4) && hits == 2 ? new(Blizzard4, "Umbral Hearts make fire cheaper") : new(Freeze, "Brings the mana back");
            return Filler(b, hits, thunder) is { IsNone: false } filler ? filler : new(b.Knows(Blizzard4) && hits == 2 ? Blizzard4 : Freeze, "Until Transpose is ready");
        }

        return b.Mana >= 6000 ? new(fire, "Starts with fire") : new(ice, "Starts with ice, mana is low");
    }

    /// <summary>Between ice and fire there is time for one other spell.</summary>
    private static Choice Filler(IBattle b, int hits, uint thunder)
    {
        if (WantsThunder(b, thunder, 5, hits))
            return new(thunder, "Damage over time");
        if (Polyglots(b) > 0)
            return new(Foul, "Strong hit for a group");
        return b.Count(Gauge.Paradox) > 0 && hits <= 4 && Element(b) < 0 ? new(Paradox, "Costs nothing under Umbral Ice") : Choice.None;
    }

    private static uint GroupThunder(IBattle b, int hits)
    {
        var (one, all) = (Now(b, Thunder), Now(b, Thunder2));
        return !b.Knows(all) || hits < 3 && b.Knows(Thunder3) && !b.Knows(Thunder4) ? one : all;
    }

    /// <summary>What can be done without standing still.</summary>
    private static Choice Walking(IBattle b, bool isGroup, int hits)
    {
        const string why = "Can be cast while walking";
        var element = Element(b);
        var thunder = isGroup ? GroupThunder(b, hits) : Now(b, Thunder);
        if (b.Count(Gauge.Paradox) > 0 && (element < 0 || b.Mana >= 1600))
            return new(Paradox, why);
        if (element > 0 && b.Mine(HasFirestarter) > 0 && (element < 3 || !b.Knows(Paradox)))
            return new(Fire3, why);
        if (WantsThunder(b, thunder, b.Knows(Scathe) ? 8 : 15, hits))
            return new(thunder, why);
        if (Polyglots(b) > 0 && b.Knows(Xenoglossy))
            return new(Big(b, isGroup), why);
        if (b.IsReady(Triplecast))
            return new(Triplecast, "Makes the next spells instant");
        if (b.IsReady(Role.Swiftcast))
            return new(Role.Swiftcast, "Makes the next spell instant");
        if (b.Level >= 100 && element > 0 && b.Mana is >= 800 and < 2400)
            return new(Despair, why);
        // The strong spells of later levels aren't worth a delay.
        return b.Knows(Scathe) && !b.Knows(Fire4) && b.Mana >= 800 ? new(Scathe, why) : Choice.None;
    }

    /// <summary>From fire to ice and back. This is worth it even if the next spell comes a moment later.</summary>
    private static Choice Change(IBattle b, Aimed aimed)
    {
        var element = Element(b);
        if (element == 0 || b.Locked > 0.6f)
            return Choice.None;
        var isGroup = aimed == Aimed.Group && b.Knows(Blizzard2);
        var canSwap = b.IsReady(Transpose);
        if (element > 0)
        {
            var fire = isGroup && b.Knows(Fire2) ? Now(b, Fire2) : MainFire(b);
            var isOver = b.Count(Gauge.Souls) < 6 && b.Mana < (b.Knows(Flare) ? 800 : b.ManaFor(fire))
                && !(b.Mine(HasFirestarter) > 0 && b.Knows(Fire3) && !b.Knows(Fire4) && !isGroup);
            if (!isOver)
                return Choice.None;
            if (b.IsReady(Manafont) && b.FightLeft > 8)
                return new(Manafont, "All the mana at once");
            if (!canSwap)
                return Choice.None;
            if (isGroup ? !b.Knows(Fire3) || b.Knows(Freeze) : !b.Knows(Blizzard3))
                return new(Transpose, "Mana is gone, back to ice");
            // Blizzard III is stronger without Astral Fire, but slow. It needs something that makes it instant.
            if (!isGroup && (IsQuick(b) || b.Fits(1.3f) && (b.IsReady(Role.Swiftcast) || b.Knows(Triplecast) && b.WaitForAll(Triplecast) < 10)))
                return new(Transpose, "Makes Blizzard III stronger");
            return Choice.None;
        }

        if (!canSwap)
            return Choice.None;
        const string back = "Mana is full, back to fire";
        if (isGroup)
        {
            if (b.Knows(Flare))
                return (b.Knows(Blizzard4) ? b.Count(Gauge.Hearts) >= 3 && b.Mana >= 2400 : b.Mana >= 5000) ? new(Transpose, back) : Choice.None;
            // Only the change of the element allows the next thunder.
            if (b.Knows(Freeze))
                return b.Mine(HasThunderhead) <= 0 && ThunderLeft(b) < 3 && b.Mana >= 6000 && b.TargetLife > 20 ? new(Transpose, "Allows the next thunder") : Choice.None;
            return !b.Knows(Fire3) && b.Knows(Fire2) && b.Mana >= EnoughMana(b) ? new(Transpose, back) : Choice.None;
        }

        if (b.Knows(Fire3))
        {
            return b.Mine(HasFirestarter) > 0 && b.Mana >= EnoughMana(b) && b.Count(Gauge.Paradox) <= 0 && (!b.Knows(Blizzard4) || b.Count(Gauge.Hearts) >= 3)
                ? new(Transpose, "The next Fire III needs no time")
                : Choice.None;
        }

        return b.Mana >= EnoughMana(b) ? new(Transpose, back) : Choice.None;
    }

    private static Choice Between(IBattle b, Aimed aimed, uint turn)
    {
        var element = Element(b);
        var left = b.FightLeft;
        // Most spells leave too little time in between. These two are worth a short delay.
        if (b.Woven == 0 && b.TurnLeft > 0 && b.Locked <= 0.6f || b.Fits())
        {
            var max = b.Level >= 98 ? 3 : b.Level >= 80 ? 2 : 1;
            if (b.IsReady(Amplifier) && element != 0 && b.Count(Gauge.Polyglot) < max)
                return new(Amplifier, "Another Polyglot");
            if (b.IsReady(LeyLines) && b.Mine(HasLeyLines) <= 0 && !b.IsMoving && left > 15)
                return new(LeyLines, "Everything goes faster");
        }

        if (IsQuick(b))
            return Choice.None;
        var isSlow = turn == Blizzard3 && element is < 0 and > -3 || turn is Fire3 or Fire2 or HighFire2 && element == 0;
        if (isSlow && b.IsReady(Role.Swiftcast))
            return new(Role.Swiftcast, "The next spell is slow");
        if (b.IsReady(Triplecast) && b.Fits() && (isSlow || aimed == Aimed.Group && element > 0 && turn == Flare))
            return new(Triplecast, "Makes the next spells instant");
        return Choice.None;
    }

    /// <summary>Between fights: back to full mana, and ready for a strong start.</summary>
    private static Choice Rest(IBattle b)
    {
        const string why = "Gets ready for the next fight";
        var element = Element(b);
        if (element == 0)
            return Choice.None;
        if (!b.Knows(UmbralSoul))
        {
            var isFull = b.Mana >= EnoughMana(b);
            return b.IsReady(Transpose) && element > 0 != isFull ? new(Transpose, why) : Choice.None;
        }

        var wantsParadox = b.Knows(Paradox) && b.Count(Gauge.Paradox) <= 0;
        if (element > 0)
            return b.IsReady(Transpose) ? new(Transpose, why) : Choice.None;
        if (element > -3 || b.Mana < FullMana || b.Knows(Blizzard4) && b.Count(Gauge.Hearts) < 3)
            return new(UmbralSoul, why);
        return wantsParadox && b.IsReady(Transpose) ? new(Transpose, why) : Choice.None;
    }
}
