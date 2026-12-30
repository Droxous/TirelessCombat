namespace TirelessCombat.Core.Jobs;

/// <summary>Viper, from level 1 to 100. Where it comes from: <see cref="Sources"/>.</summary>
public sealed partial class Viper : IRotation
{
    public (uint Job, uint Class) Numbers => (41, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? SteelFangs : SteelMaw];

    /// <summary>All hits of Reawaken, in turns of the usual length.</summary>
    private const float Awake = 5.4f;

    /// <summary>The same for the three hits with the double blade.</summary>
    private const float Doubled = 3.6f;

    /// <summary>A combo is lost after so many seconds.</summary>
    private const float ComboLasts = 29;

    public int SideOf(uint skill) => skill switch
    {
        FlankstingStrike or FlanksbaneFang or HuntersCoil => 1,
        HindstingStrike or HindsbaneFang or SwiftskinsCoil => 2,
        _ => 0,
    };

    public int GroupFrom(IBattle b) => b.Knows(SteelMaw) ? 3 : int.MaxValue;

    public Choice Next(IBattle b, Aimed aimed)
    {
        var ability = Between(b);
        return ability.IsNone ? NextTurn(b, aimed) : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        if (b.Mine(HasReawakened) > 0 && b.Count(Gauge.Tribute) > 0 && b.InReach(FirstGeneration))
            return Generation(b);
        if (!b.InReach(SteelFangs) && b.HasTarget && Away(b) is { IsNone: false } away)
            return away;

        var isGroup = aimed == Aimed.Group && b.Knows(SteelMaw) && b.InReach(SteelMaw);
        var blade = (int)b.Count(Gauge.DoubleBlade);
        // A big group that has come in the meantime is worth more than going on with it.
        if (blade is 1 or 2 or 3 && b.InReach(HuntersCoil) && !(isGroup && b.Hits(SteelMaw) >= (b.Knows(Twinfang) ? 4 : 3)))
            return blade == 2 || blade == 1 && WantsSwiftskin(b) ? new(SwiftskinsCoil, "Next hit with the double blade") : new(HuntersCoil, "Next hit with the double blade");
        if (blade is 4 or 5 or 6 && b.InReach(HuntersDen) && b.Hits(HuntersDen) > 1)
            return blade == 5 || blade == 4 && WantsSwiftskin(b) ? new(SwiftskinsDen, "Next hit with the double blade") : new(HuntersDen, "Next hit with the double blade");

        var special = Special(b, isGroup);
        return special.IsNone ? isGroup ? Group(b) : Single(b) : special;
    }

    /// <summary>The coil or den that brings the more urgent of both effects. The faster hits are worth more than the stronger ones.</summary>
    public static bool WantsSwiftskin(IBattle b)
    {
        var (swift, hunter) = (b.Mine(HasSwiftscaled), b.Mine(HasHuntersInstinct));
        return swift <= hunter;
    }

    /// <summary>Whether Vicewinder comes next.</summary>
    public static bool WantsVicewinder(IBattle b) =>
        b.Mine(HasReawakened) <= 0 && b.Count(Gauge.DoubleBlade) == 0 && b.InReach(Vicewinder) && Special(b, false).Skill == Vicewinder;

    private static Choice Generation(IBattle b)
    {
        // From level 96 on there is one more, for Ouroboros.
        var left = (int)b.Count(Gauge.Tribute) - (b.Knows(Ouroboros) ? 1 : 0);
        return left switch
        {
            >= 4 => new(FirstGeneration, "First hit after Reawaken"),
            3 => new(SecondGeneration, "Second hit after Reawaken"),
            2 => new(ThirdGeneration, "Third hit after Reawaken"),
            1 => new(FourthGeneration, "Fourth hit after Reawaken"),
            _ => new(Ouroboros, "Strongest hit, ends Reawaken"),
        };
    }

    /// <summary>Too far away for the blades.</summary>
    private static Choice Away(IBattle b)
    {
        if (b.Knows(UncoiledFury) && b.Count(Gauge.Coils) > 0 && b.InReach(UncoiledFury))
            return new(UncoiledFury, "Reaches the enemy from here");
        return b.Knows(WrithingSnap) && b.InReach(WrithingSnap) ? new(WrithingSnap, "Out of reach for anything else") : Choice.None;
    }

    /// <summary>Everything that doesn't belong to the combo of single blades, and doesn't break it.</summary>
    private static Choice Special(IBattle b, bool isGroup)
    {
        if (!b.HasTarget)
            return Choice.None;

        var turn = b.Turn;
        var (swift, hunter) = (b.Mine(HasSwiftscaled), b.Mine(HasHuntersInstinct));
        var effects = MathF.Min(swift, hunter);
        var age = ComboAge(b);
        var winder = isGroup && b.Knows(Vicepit) ? Vicepit : Vicewinder;
        // Between level 65 and 69 the double blade hits only one enemy, which is less than the combo does to a group.
        var canWind = (!isGroup || winder == Vicepit) && b.IsReady(winder) && b.InReach(winder) && age + Doubled * turn < ComboLasts;
        // What is left of a short fight isn't worth what the next one could use.
        var isOver = b.FightLeft < 4 && b.FightTime < 30;
        canWind &= !isOver || b.WaitForAll(Vicewinder) < 8;
        // Brings back both of them at once.
        if (canWind && effects < b.TurnLeft + turn)
            return new(winder, "Brings back both effects");

        if (b.Knows(Reawaken) && b.Wait(Reawaken) <= 0 && b.InReach(Reawaken) && effects > b.TurnLeft + Awake * turn && age + Awake * turn < ComboLasts && WantsReawaken(b))
            return new(Reawaken, "Starts the burst");

        var coils = b.Count(Gauge.Coils);
        var most = b.Level >= 88 ? 3 : 2;
        var canUncoil = coils > 0 && b.Knows(UncoiledFury) && b.InReach(UncoiledFury) && effects > b.TurnLeft + 2 * turn && age + 2 * turn < ComboLasts;
        // Before level 92 nothing follows it. Then it does less than the combo, which fills the gauge from level 90 on.
        var pays = b.Level >= 92 || (b.Level < 90 || isGroup || b.FightLeft < 8) && (!isGroup || b.Hits(UncoiledFury) <= 3);
        // One more would be lost.
        if (canUncoil && pays && coils >= most && (b.Charges(Vicewinder) > 0 || b.Knows(SerpentsIre) && b.Wait(SerpentsIre) < 2 * turn))
            return new(UncoiledFury, "Rattling Coils are full");
        if (canWind)
            return new(winder, isGroup && winder == Vicepit ? "Hits all of them" : "Strong, and renews both effects");
        // One is kept for the moments in which the enemy is out of reach.
        if (canUncoil && pays && !isOver && (coils > 1 || b.FightLeft < 25 || isGroup))
            return new(UncoiledFury, "Uses up a Rattling Coil");
        return Choice.None;
    }

    private static bool WantsReawaken(IBattle b)
    {
        if (b.Mine(HasReadyToReawaken) <= 0 && b.Count(Gauge.Offerings) < 50)
            return false;
        // The last hits of a fight are better kept for the next one, unless it was a long one.
        if (b.FightLeft < 3 && b.FightTime < 60)
            return false;
        if (b.Mine(HasReadyToReawaken) > 0 || b.Count(Gauge.Offerings) >= 90)
            return true;
        // Two in a row when the group bursts. Until then there are enough new offerings for another one.
        var ire = b.Knows(SerpentsIre) ? b.Wait(SerpentsIre) : 0;
        return ire > 50 || b.FightLeft < ire + 15;
    }

    /// <summary>How long ago the combo has begun, seen by the effect that its first hit gives. 0 if there is no combo.</summary>
    private static float ComboAge(IBattle b) =>
        b.Combo is SteelFangs or ReavingFangs or HuntersSting or SwiftskinsSting or SteelMaw or ReavingMaw or HuntersBite or SwiftskinsBite && (b.Knows(FlankstingStrike) || b.Combo is SteelFangs or ReavingFangs)
            ? 60 - MathF.Max(b.Mine(HasHonedSteel), b.Mine(HasHonedReavers))
            : 0;

    private static Choice Single(IBattle b)
    {
        switch (b.Combo)
        {
            case SteelFangs or ReavingFangs when b.Knows(HuntersSting):
                return WantsSwiftSting(b) ? new(SwiftskinsSting, "Faster hits") : new(HuntersSting, "Stronger hits");
            case HuntersSting when b.Knows(FlankstingStrike):
                return b.Mine(HasFlanksbaneVenom) > 0 ? new(FlanksbaneFang, "Stronger after Hindsting Strike") : new(FlankstingStrike, "Last hit of the combo");
            case SwiftskinsSting when b.Knows(HindstingStrike):
                return b.Mine(HasHindsbaneVenom) > 0 ? new(HindsbaneFang, "Stronger after Flanksbane Fang") : new(HindstingStrike, "Last hit of the combo");
            default:
                return b.Knows(ReavingFangs) && b.Mine(HasHonedSteel) <= b.TurnLeft ? new(ReavingFangs, "Starts the combo") : new(SteelFangs, "Starts the combo");
        }
    }

    /// <summary>In the middle of the combo: Swiftskin's Sting leads to the rear, Hunter's Sting to the flank.</summary>
    public static bool WantsSwiftSting(IBattle b)
    {
        if (!b.Knows(SwiftskinsSting))
            return false;
        var (swift, hunter) = (b.Mine(HasSwiftscaled), b.Mine(HasHuntersInstinct));
        // How long it takes until the other one has its turn, in the next combo.
        var next = b.TurnLeft + (b.Knows(FlankstingStrike) ? 3.5f : 2.5f) * b.Turn;
        if (swift < next || hunter < next)
            return swift <= hunter;
        if (MathF.Max(b.Mine(HasHindstungVenom), b.Mine(HasHindsbaneVenom)) > 0)
            return true;
        return MathF.Max(b.Mine(HasFlankstungVenom), b.Mine(HasFlanksbaneVenom)) <= 0 && swift <= hunter;
    }

    private static Choice Group(IBattle b)
    {
        // The combo for groups doesn't have all effects yet. They are worth some hits at one enemy.
        if (!b.Knows(SwiftskinsBite) && NeedsSting(b))
            return Single(b);

        switch (b.Combo)
        {
            case SteelMaw or ReavingMaw when b.Knows(HuntersBite):
                var isSwift = b.Knows(SwiftskinsBite) && b.Mine(HasSwiftscaled) <= b.Mine(HasHuntersInstinct);
                return isSwift ? new(SwiftskinsBite, "Faster hits") : new(HuntersBite, "Stronger hits");
            case HuntersBite or SwiftskinsBite when b.Knows(JaggedMaw):
                return b.Mine(HasGrimskinsVenom) > 0 ? new(BloodiedMaw, "Stronger after Jagged Maw") : new(JaggedMaw, "Last hit of the combo");
            default:
                return b.Knows(ReavingMaw) && b.Mine(HasHonedSteel) <= b.TurnLeft ? new(ReavingMaw, "Hits all of them") : new(SteelMaw, "Hits all of them");
        }
    }

    /// <summary>Whether a hit at one enemy is worth it in a group, for the effect that it brings.</summary>
    private static bool NeedsSting(IBattle b)
    {
        if (!b.InReach(SteelFangs) || b.Hits(SteelMaw) > 5)
            return false;
        var needsSwift = b.Knows(SwiftskinsSting) && b.Mine(HasSwiftscaled) <= b.TurnLeft && b.FightLeft > 12;
        var needsHunter = !b.Knows(HuntersBite) && b.Mine(HasHuntersInstinct) <= b.TurnLeft && b.FightLeft > 15;
        // A strong last hit at one of them does as much as the weak ones at three.
        var isLast = b.Combo is HuntersSting or SwiftskinsSting && b.Knows(FlankstingStrike) && b.Hits(SteelMaw) <= 3;
        return needsSwift || needsHunter || isLast;
    }

    private static Choice Between(IBattle b)
    {
        if (!b.HasTarget || !b.Fits())
            return Choice.None;

        // All of these are gone after the next weaponskill.
        var tail = b.Now(SerpentsTail);
        if (tail != SerpentsTail && b.IsReady(tail) && b.InReach(tail))
            return new(tail, "Follows the last hit");
        var (fang, blood) = (b.Now(Twinfang), b.Now(Twinblood));
        var canFang = fang != Twinfang && b.IsReady(fang) && b.InReach(fang);
        var canBlood = blood != Twinblood && b.IsReady(blood) && b.InReach(blood);
        var isBlood = b.Mine(HasSwiftskinsVenom) > 0 || b.Mine(HasFellskinsVenom) > 0 || b.Mine(HasPoisedForTwinblood) > 0;
        if (canBlood && (isBlood || !canFang))
            return new(blood, "Follows the last hit");
        if (canFang)
            return new(fang, "Follows the last hit");

        if (b.InFight && b.IsReady(SerpentsIre) && b.InReach(SteelFangs) && b.FightLeft > 10 && (b.Level is 90 or 91 || b.Count(Gauge.Coils) < (b.Level >= 88 ? 3 : 2)))
            return new(SerpentsIre, "Burst together with the group");
        return Choice.None;
    }
}
