namespace TirelessCombat.Core.Jobs;

/// <summary>Rogue and Ninja, from level 1 to 100. Where it comes from: <see cref="Sources"/>.</summary>
public sealed partial class Ninja : IRotation
{
    /// <summary>A hand sign was wrong. The game shows it as the highest number there is.</summary>
    private const int Rabbit = 255;

    public (uint Job, uint Class) Numbers => (30, 29);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? SpinningEdge : DeathBlossom];

    public int SideOf(uint skill) => skill switch
    {
        AeolianEdge or TrickAttack => 2,
        ArmorCrush => 1,
        _ => 0,
    };

    /// <summary>From level 94 on the hits for one enemy are so strong that three aren't enough.</summary>
    public int GroupFrom(IBattle b) => b.Knows(DeathBlossom) ? b.Level >= 94 ? 4 : 3 : int.MaxValue;

    /// <summary>Any other skill would spoil the hand signs.</summary>
    public bool IsBusy(IBattle b) => SignsOf(b) != 0 || b.Mine(HasTenChiJin) > 0;

    public Choice Next(IBattle b, Aimed aimed)
    {
        var turn = NextTurn(b, aimed);
        if (this.IsBusy(b))
            return turn;
        var ability = Between(b);
        return ability.IsNone ? turn : ability;
    }

    public Choice BeforePull(IBattle b, float left)
    {
        // Three signs take less than two seconds, and nobody can hold them for longer than six.
        if (!this.IsBusy(b) && left > 4)
            return Choice.None;
        var next = NextTurn(b, Aimed.Single);
        return next.Skill is Ten or Chi or Jin or TenAgain or ChiAgain or JinAgain || left <= Countdown.Early ? next : Choice.None;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        if (b.Mine(HasTenChiJin) > 0)
            return Free(b);
        var signs = SignsOf(b);
        // Before a fight the hand signs can be made on the way, they last for a while.
        var goal = GoalOf(b, signs != 0);
        if (signs != 0 || goal.Skill != 0)
            return Sign(b, signs, goal);

        // Every other hit from close by would end it.
        if (b.Mine(HasRaijuReady) > b.TurnLeft && b.InReach(FleetingRaiju) && b.Knows(FleetingRaiju))
            return new(FleetingRaiju, "Would be lost with the next hit of the combo");
        if (WantsPhantom(b))
            return new(PhantomKamaitachi, "Your shadow hits all of them");

        if (aimed == Aimed.Group && b.Knows(DeathBlossom) && b.InReach(DeathBlossom))
            return b.Combo == DeathBlossom && b.Knows(HakkeMujinsatsu) ? new(HakkeMujinsatsu, "Next hit of the combo") : new(DeathBlossom, "Hits all of them");
        if (!b.InReach(SpinningEdge) && b.HasTarget && b.Knows(ThrowingDagger))
            return new(ThrowingDagger, "Out of reach for anything else");
        return b.Combo switch
        {
            SpinningEdge when b.Knows(GustSlash) => new(GustSlash, "Next hit of the combo"),
            GustSlash when b.Knows(AeolianEdge) => new(LastHit(b), LastHit(b) == ArmorCrush ? "Makes the next Aeolian Edges stronger" : "Strongest hit of the combo"),
            _ => new(SpinningEdge, "Starts the combo"),
        };
    }

    /// <summary>How the combo ends.</summary>
    public static uint LastHit(IBattle b)
    {
        if (!b.Knows(ArmorCrush))
            return AeolianEdge;
        var stronger = b.Count(Gauge.Kazematoi);
        if (stronger <= 0)
            return ArmorCrush;
        // The strong ones belong where everything does more, and none should be left at the end.
        return stronger > 3 || IsOpen(b) || b.TargetLife < (stronger + 1) * 3 * b.Turn ? AeolianEdge : ArmorCrush;
    }

    private static int SignsOf(IBattle b) => b.Mine(HasMudra) > 0 ? b.Stacks(HasMudra) : 0;

    private static uint Trick(IBattle b) => b.Now(TrickAttack);

    /// <summary>Trick Attack or Kunai's Bane is on the enemy.</summary>
    private static bool IsOpen(IBattle b) => b.OnTarget(HasTrickAttack) > 0 || b.OnTarget(HasKunaisBane) > 0;

    /// <summary>Only Suiton and Huton open the way to Trick Attack.</summary>
    private static bool CanOpen(IBattle b) => b.Knows(TrickAttack) && b.Knows(Suiton);

    /// <summary>Seconds until the enemy can be hit harder again, endless if that never comes.</summary>
    private static float NextOpening(IBattle b)
    {
        if (!CanOpen(b))
            return float.PositiveInfinity;
        var wait = b.Wait(Trick(b));
        return b.FightLeft > wait + 5 ? wait : float.PositiveInfinity;
    }

    private static bool WantsPhantom(IBattle b)
    {
        var left = b.Mine(HasPhantomReady);
        if (left <= b.TurnLeft || !b.InReach(PhantomKamaitachi) || !b.HasTarget)
            return false;
        // The shadow gains nothing from Trick Attack.
        return !IsOpen(b) || left < 16 || !b.InReach(SpinningEdge) || b.Hits(Katon) > 2 || b.FightLeft < 8;
    }

    /// <summary>Which ninjutsu is wanted now.</summary>
    /// <param name="hasBegun">The first hand sign is made, so there has to be one.</param>
    private static (uint Skill, string Why) GoalOf(IBattle b, bool hasBegun)
    {
        if (!b.Knows(Ten))
            return default;

        var isFree = b.Mine(HasKassatsu) > (hasBegun ? 0 : b.TurnLeft);
        if (!isFree && !hasBegun && b.Charges(Ten) < 1 || !b.InReach(Raiton) && b.HasTarget)
            return hasBegun ? (FumaShuriken, "Out of reach for anything else") : default;

        var many = b.Hits(Katon);
        var left = b.FightLeft;
        var opening = NextOpening(b);
        var isOpen = IsOpen(b);
        if (isFree && b.Knows(HyoshoRanryu))
        {
            // It waits for Trick Attack, as long as it can.
            if (!hasBegun && !isOpen && b.Mine(HasKassatsu) > 4 && opening < b.Mine(HasKassatsu) - 4 && b.Mine(HasShadowWalker) > opening && left > 5)
                return default;
            return many > 1 ? (GokaMekkyaku, "Kassatsu makes it stronger, and it hits all of them") : (HyoshoRanryu, "Kassatsu makes it stronger");
        }

        var needsShadow = b.Mine(HasShadowWalker) <= 0 && opening < 15 && left > opening + 6;
        if (needsShadow && !isFree)
            return many > 2 && b.Knows(Huton) ? (Huton, "Opens the way to " + NameOf(b)) : (Suiton, "Opens the way to " + NameOf(b));

        if (!hasBegun && !isFree && !isOpen && !float.IsPositiveInfinity(opening) && left > 12)
        {
            // One is for Suiton, the others wait until everything does more, unless they would run over.
            var full = b.WaitForAll(Ten);
            if (full > 3 * b.Turn && !(opening > 25 && full < opening - 35))
                return default;
        }

        if (many > 2 && b.Knows(Doton) && !isFree && b.Mine(HasDoton) <= 0 && left > (b.Level >= 86 ? 8 : 13) && !b.IsMoving)
            return (Doton, "Damage over time for all of them");
        if (many > (b.Level >= 90 ? 2 : 1) && b.Knows(Katon))
            return (Katon, "Hits all of them");
        return b.Knows(Raiton) ? (Raiton, "Strongest ninjutsu") : (FumaShuriken, "Stronger than the combo");
    }

    private static string NameOf(IBattle b) => b.Knows(KunaisBane) ? "Kunai's Bane" : "Trick Attack";

    /// <summary>The last hand sign decides, together with how many there are. 1 is Ten, 2 is Chi, 3 is Jin.</summary>
    private static (int Count, int Last) RowOf(uint ninjutsu) => ninjutsu switch
    {
        Katon or GokaMekkyaku => (2, 1),
        Raiton => (2, 2),
        HyoshoRanryu => (2, 3),
        Huton => (3, 1),
        Doton => (3, 2),
        Suiton => (3, 3),
        _ => (1, 0),
    };

    /// <summary>The next hand sign, or the ninjutsu when all are made.</summary>
    private static Choice Sign(IBattle b, int signs, (uint Skill, string Why) goal)
    {
        // The fight has changed since the first sign, and it can't be the last one any more. The next best is this.
        goal.Skill = (signs, goal.Skill) switch
        {
            (1, Katon) => Raiton,
            (1, Huton) => Suiton,
            (1, GokaMekkyaku) => HyoshoRanryu,
            (2, Doton) => Katon,
            (3, Suiton) => Huton,
            (3, HyoshoRanryu) => GokaMekkyaku,
            _ => goal.Skill,
        };
        var (count, last) = RowOf(goal.Skill);
        var made = signs >= 16 ? 3 : signs >= 4 ? 2 : signs > 0 ? 1 : 0;
        if (signs == Rabbit || made >= count || made > 0 && Has(signs, last))
            return new(b.Now(Ninjutsu), goal.Why);
        // The game hasn't told yet which sign it was. A second one of the same kind would spoil it, so press what does nothing.
        if (made == 0 && b.TurnLeft is > 0 and <= 0.5f && Array.Exists([Ten, Chi, Jin, TenAgain, ChiAgain, JinAgain], b.HasWoven))
            return new(Ninjutsu, goal.Why);

        var next = made == count - 1 && last > 0 ? last : OrderFor(goal.Skill).First(x => x != last && !Has(signs, x) && b.Knows(x == 1 ? Ten : x == 2 ? Chi : Jin));
        return new(b.Now(next switch
        {
            1 => made > 0 ? TenAgain : Ten,
            2 => made > 0 ? ChiAgain : Chi,
            _ => made > 0 ? JinAgain : Jin,
        }), goal.Why);
    }

    /// <summary>Which signs to begin with, so that there is still a choice if an enemy dies meanwhile.</summary>
    private static int[] OrderFor(uint ninjutsu) => ninjutsu switch
    {
        Katon or Huton or Doton => [3, 2, 1],
        GokaMekkyaku or HyoshoRanryu => [2, 1, 3],
        _ => [1, 2, 3],
    };

    private static bool Has(int signs, int sign) => (signs & 3) == sign || (signs >> 2 & 3) == sign || (signs >> 4 & 3) == sign;

    /// <summary>The three ninjutsu of Ten Chi Jin.</summary>
    private static Choice Free(IBattle b)
    {
        const string why = "Ten Chi Jin is active";
        var signs = b.Stacks(HasTenChiJin);
        var many = b.Hits(FreeKaton);
        var isLong = many > 2 && b.FightLeft > 12 && b.Mine(HasDoton) < 6;
        if (signs == 0)
            return new(many < 2 ? FreeFumaTen : isLong ? FreeFumaJin : FreeFumaChi, why);
        if (signs < 4)
            return new(signs != 1 ? FreeKaton : FreeRaiton, why);
        return new(!Has(signs, 3) ? FreeSuiton : !Has(signs, 2) ? FreeDoton : FreeHuton, why);
    }

    private static Choice Between(IBattle b)
    {
        if (!b.HasTarget || !b.InFight || !b.Fits())
            return Choice.None;

        var left = b.FightLeft;
        var ninki = b.Count(Gauge.Ninki);
        var trick = Trick(b);
        var mug = b.Now(Mug);
        var isOpen = IsOpen(b);
        var opening = NextOpening(b);
        var shadow = b.Mine(HasShadowWalker);
        var isReady = CanOpen(b) && b.IsReady(trick) && shadow > 0;

        // Both together, and this one lasts longer. It also brings Ninki.
        if (b.IsReady(mug) && b.InReach(mug) && left > 4 && (ninki <= 60 || mug == Mug)
            && (isOpen || isReady || opening > 20 || left < 15))
            return new(mug, "The enemy takes more damage");
        if (b.IsReady(Kassatsu) && left > 4 && (isOpen || isReady || opening > 20 || shadow > 0 && opening < 8))
            return new(Kassatsu, "The next ninjutsu is free and stronger");
        if (isReady && b.InReach(trick) && (left > 4 || shadow < 3))
            return new(trick, "The enemy takes more damage from you");

        // Whatever is strong belongs behind that.
        var isTime = isOpen || opening > 15;
        if (b.IsReady(Bunshin) && ninki >= 50 && left > 5)
            return new(Bunshin, "Your shadow fights along");
        var dream = b.Now(Assassinate);
        if (isTime && b.IsReady(dream) && b.InReach(dream))
            return new(dream, "Strong, and costs nothing");
        if (b.Mine(HasTenriJindo) > 0 && b.IsReady(TenriJindo) && b.InReach(TenriJindo) && (isTime || b.Mine(HasTenriJindo) < 5))
            return new(TenriJindo, "Strong, and costs nothing");
        if (isTime && b.IsReady(TenChiJin) && b.Mine(HasTenriJindo) <= 0 && b.Mine(HasKassatsu) <= 0 && left > 4 && b.InReach(SpinningEdge)
            && b.WaitForAll(Ten) > 4 && b.Mine(HasRaijuReady) <= 0)
            return new(TenChiJin, "Three ninjutsu at once");
        if (b.IsReady(Meisui) && shadow > 0 && ninki <= 50 && (b.Wait(trick) > 20 || shadow < 3))
            return new(Meisui, "Brings Ninki");
        return Spend(b, ninki, isOpen, opening);
    }

    private static Choice Spend(IBattle b, float ninki, bool isOpen, float opening)
    {
        if (ninki < 50)
            return Choice.None;
        var left = b.FightLeft;
        // Bunshin does most with it, even if that is in the next fight.
        var keep = b.Knows(Bunshin) && b.Wait(Bunshin) < 15 ? 50 : 0;
        // It does more after Trick Attack, but may not run over.
        var isFull = ninki >= (keep > 0 && b.Wait(Bunshin) < 5 ? 95 : 85) || ninki > 60 && b.Knows(Dokumori) && b.Wait(Dokumori) < 8 && left > 8;
        if (!isFull && (ninki < 50 + keep || !isOpen && !float.IsPositiveInfinity(opening) && left > 10))
            return Choice.None;

        var area = b.Now(HellfrogMedium);
        var one = b.Now(Bhavacakra);
        if (b.IsReady(area) && b.InReach(area) && (b.Hits(area) > 1 || !b.Knows(Bhavacakra) || !b.InReach(one)))
            return new(area, "Uses Ninki");
        if (b.IsReady(one) && b.InReach(one))
            return new(one, "Uses Ninki");
        return Choice.None;
    }

    public Choice Defend(IBattle b, Threat threat)
    {
        // It would spoil the hand signs.
        if (this.IsBusy(b) || !b.Fits() || !b.IsReady(ShadeShift))
            return Choice.None;
        if (threat.HitForAllIn < 5 || threat.BigHitIn < 5 || threat.Health < 0.5f && threat.Loss > 0)
            return new(ShadeShift, "Takes something off the next hits");
        return Choice.None;
    }
}
