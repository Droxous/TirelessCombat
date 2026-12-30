namespace TirelessCombat.Core.Jobs;

/// <summary>Red Mage, from level 1 to 100. Where it comes from: <see cref="Sources"/>.</summary>
public sealed partial class RedMage : IRotation
{
    public (uint Job, uint Class) Numbers => (35, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    /// <summary>With a bigger gap the lower mana grows only half as fast.</summary>
    private const float WidestGap = 30;

    /// <summary>What a turn of spells brings of each mana, on average.</summary>
    private const float ManaPerTurn = 2.8f;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? Jolt : Scatter];

    public int GroupFrom(IBattle b) => !b.Knows(Scatter) ? int.MaxValue : b.Knows(Impact) ? 2 : 3;

    // The long cast is free before the fight, and the next one comes at once.
    public Choice BeforePull(IBattle b, float left) => Countdown.Usual(this, b, left, b.Knows(Verthunder) ? b.Now(Verthunder) : 0);

    public Choice Next(IBattle b, Aimed aimed)
    {
        var turn = NextTurn(b, aimed);
        var ability = Between(b, aimed, turn.Skill);
        return ability.IsNone ? turn : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        if (!b.Knows(Jolt))
            return new(b.Now(Riposte), "There is nothing else yet");

        var enemies = aimed == Aimed.Group && b.Knows(Scatter) ? Math.Max(1, b.Hits(Scatter)) : 1;
        var ending = Ending(b);
        if (!ending.IsNone)
            return ending;
        var blade = Blade(b);
        if (!blade.IsNone)
            return blade;

        // While a spell is cast, the next one is already known to be instant.
        var isInstant = b.Mine(HasDualcast) > 0 || b.Mine(Role.HasSwiftcast) > 0 || b.Locked > 0.7f;
        var isAccelerated = b.Mine(HasAcceleration) > 0;
        var hasImpact = b.Mine(HasGrandImpactReady) > 0;
        if (hasImpact && (b.Mine(HasGrandImpactReady) < b.TurnLeft + 2 * b.Turn || enemies > 1 && isInstant))
            return new(GrandImpact, "Strong, and it needs no time to cast");
        if (isInstant || isAccelerated)
            return Long(b, enemies, isAccelerated);
        // Before Moulinet the blade hits only one, which is less than the spells do to so many.
        if ((enemies < 4 || b.Knows(Moulinet)) && WantsBlade(b))
            return Start(b, aimed);
        if (hasImpact)
            return new(GrandImpact, "Strong, and it needs no time to cast");
        if (b.Knows(EnchantedReprise) && b.InReach(EnchantedReprise) && Lowest(b) >= 5 && (b.IsMoving || b.TargetLife < 1.8f && b.FightLeft < 1.8f))
            return new(EnchantedReprise, b.IsMoving ? "The only thing that needs no standing still" : "The enemy won't live until the end of a spell");
        return Short(b, enemies);
    }

    private static float Lowest(IBattle b) => MathF.Min(b.Count(Gauge.WhiteMana), b.Count(Gauge.BlackMana));

    /// <summary>What a whole combo with the blade takes of each mana.</summary>
    private static int Price(IBattle b) => b.Knows(Redoublement) ? 50 : b.Knows(Zwerchhau) ? 35 : 20;

    private static bool IsFree(IBattle b) => b.Mine(HasMagickedSwordplay) > 0;

    /// <summary>The spells after the combo with the blade.</summary>
    private static Choice Ending(IBattle b)
    {
        if (b.Combo is Scorch && b.Knows(Resolution))
            return new(Resolution, "Last spell of the combo");
        if (b.Combo is Verflare or Verholy && b.Knows(Scorch))
            return new(Scorch, "Next spell of the combo");
        if (b.Count(Gauge.ManaStacks) < 3 || !b.Knows(Verflare))
            return Choice.None;
        return b.Knows(Verholy) && b.Count(Gauge.WhiteMana) < b.Count(Gauge.BlackMana)
            ? new(Verholy, "Strong spell after the blade, for the lower mana")
            : new(Verflare, "Strong spell after the blade, for the lower mana");
    }

    /// <summary>Goes on with a combo that has begun.</summary>
    private static Choice Blade(IBattle b)
    {
        var sweep = b.Now(Moulinet);
        if (b.Knows(Moulinet) && sweep is EnchantedMoulinetDeux or EnchantedMoulinetTrois)
            return b.InReach(sweep) ? new(sweep, "Next hit of the combo") : Choice.None;

        var next = b.Combo switch
        {
            Riposte or EnchantedRiposte or FarRiposte when b.Knows(Zwerchhau) => b.Now(Zwerchhau),
            Zwerchhau or EnchantedZwerchhau or FarZwerchhau when b.Knows(Redoublement) => b.Now(Redoublement),
            _ => 0u,
        };
        // Without mana it is weaker than any spell.
        if (next is 0 or Zwerchhau or Redoublement)
            return Choice.None;
        if (b.InReach(next))
            return new(next, "Next hit of the combo");
        // This one reaches far and leaves the combo as it is.
        var needs = next is EnchantedZwerchhau && b.Knows(Redoublement) ? 35 : 20;
        return b.Knows(EnchantedReprise) && b.InReach(EnchantedReprise) && Lowest(b) >= needs ? new(EnchantedReprise, "Out of reach, keeps the combo") : Choice.None;
    }

    private static bool WantsBlade(IBattle b)
    {
        if (!b.HasTarget || !b.InReach(b.Now(Riposte)))
            return false;
        if (IsFree(b))
            return true;
        var (mana, price) = (Lowest(b), Price(b));
        if (mana < price)
            return false;
        // There is nothing better to do while walking, and more mana would be lost.
        if (b.IsMoving || mana > 88 || !b.Knows(Embolden))
            return true;
        var wait = b.Wait(Embolden);
        if (wait <= 0 || b.Mine(HasEmbolden) > 0 || wait > 45 || b.FightLeft < wait + 10)
            return true;
        // Enough of it has to be back when the burst begins.
        var ending = b.Knows(Resolution) ? 13 : b.Knows(Scorch) ? 9 : b.Knows(Verflare) ? 5 : 0;
        var turns = (wait - 5 - ending / 4 * 2.5f) / 2.5f;
        return mana - price + ending + turns * ManaPerTurn >= price;
    }

    private static Choice Start(IBattle b, Aimed aimed)
    {
        var why = IsFree(b) ? "Costs no mana now" : "Enough mana for the whole combo";
        if (aimed == Aimed.Group && b.Knows(Moulinet) && b.InReach(Moulinet) && b.Hits(Moulinet) >= 3)
            return new(b.Now(Moulinet), why);
        return new(b.Now(Riposte), why);
    }

    /// <summary>A strong spell that would take too long without Dualcast.</summary>
    private static Choice Long(IBattle b, int enemies, bool isAccelerated)
    {
        const string why = "Needs no time to cast now";
        if (enemies > 1)
        {
            var (all, one) = b.Level switch
            {
                >= 94 => (210, 440),
                >= 84 => (210, 380),
                >= 82 => (200, 380),
                >= 66 => (200, 360),
                >= 62 => (120, 360),
                _ => (120, 300),
            };
            if (enemies * (all + (isAccelerated ? 50 : 0)) > one)
                return new(b.Now(Scatter), "Hits all of them");
        }

        if (!b.Knows(Verthunder))
            return new(b.Now(Jolt), why);
        if (!b.Knows(Veraero))
            return new(b.Now(Verthunder), why);
        var (white, black) = (b.Count(Gauge.WhiteMana), b.Count(Gauge.BlackMana));
        var (fire, stone) = (b.Mine(HasVerfireReady) > 0, b.Mine(HasVerstoneReady) > 0);
        var isWhite = white < black;
        // The chance for the other one would be lost, so it may grow a bit further.
        if (isWhite ? stone && !fire && black + 6 - white < WidestGap - 5 : fire && !stone && b.Knows(Verstone) && white + 6 - black < WidestGap - 5)
            isWhite = !isWhite;
        return new(b.Now(isWhite ? Veraero : Verthunder), why);
    }

    /// <summary>A quick spell that makes the next one instant.</summary>
    private static Choice Short(IBattle b, int enemies)
    {
        var (white, black) = (b.Count(Gauge.WhiteMana), b.Count(Gauge.BlackMana));
        if (enemies >= 3 && b.Knows(VerthunderII))
            return new(b.Knows(VeraeroII) && white < black ? VeraeroII : VerthunderII, "Hits all of them, the next one needs no time");

        var (fire, stone) = (b.Mine(HasVerfireReady), b.Mine(HasVerstoneReady));
        var soon = b.TurnLeft + 2;
        var (canFire, canStone) = (fire > soon && black + 5 - white < WidestGap, stone > soon && white + 5 - black < WidestGap);
        if (canFire && canStone)
            canFire = fire < 3 * b.Turn || stone > 3 * b.Turn && black <= white;
        if (canFire)
            return new(Verfire, "Ready, and stronger than Jolt");
        return canStone ? new(Verstone, "Ready, and stronger than Jolt") : new(b.Now(Jolt), "Makes the next spell instant");
    }

    private static Choice Between(IBattle b, Aimed aimed, uint next)
    {
        if (!b.InFight || !b.HasTarget)
            return Choice.None;

        var needsStanding = next is Jolt or JoltII or JoltIII or Verfire or Verstone or VerthunderII or VeraeroII || next is EnchantedReprise && b.IsMoving && Blade(b).IsNone;
        var canInstant = needsStanding && b.Mine(HasDualcast) <= 0;
        // Whoever walks can do nothing else, so it may cost a moment.
        if (canInstant && b.IsMoving && b.TurnLeft <= 0.6f && b.Locked <= 0)
        {
            if (b.IsReady(Acceleration) && b.Knows(Verthunder))
                return new(Acceleration, "The next spell works while walking");
            if (b.IsReady(Role.Swiftcast) && b.Knows(Verthunder))
                return new(Role.Swiftcast, "The next spell works while walking");
        }

        if (!b.Fits())
            return Choice.None;

        var embolden = b.Mine(HasEmbolden);
        if (b.IsReady(Embolden) && !(b.FightLeft <= 8))
            return new(Embolden, "Starts the burst");

        // It ends every combo.
        var isCombo = !Ending(b).IsNone || !Blade(b).IsNone;
        if (b.IsReady(Manafication) && !isCombo && !IsFree(b) && b.Mine(HasPrefulgenceReady) <= 0 && !(b.FightLeft <= 5))
        {
            var wait = b.Wait(Embolden);
            if (embolden > 0 || wait is < 5 or > 25 || b.FightLeft < wait + 5)
                return new(Manafication, "A combo without mana");
        }

        var prefulgence = b.Mine(HasPrefulgenceReady);
        if (prefulgence > 0 && (embolden > 0 || prefulgence < 5 || b.Wait(Embolden) > prefulgence - 3 || b.FightLeft < 10))
            return new(Prefulgence, "Strongest ability");
        if (b.Mine(HasThornedFlourish) > 0)
            return new(ViceOfThorns, "Strong ability after Embolden");
        if (aimed == Aimed.Group && b.IsReady(ContreSixte) && b.InReach(ContreSixte))
            return new(ContreSixte, "Hits all of them");
        if (b.IsReady(Fleche) && b.InReach(Fleche))
            return new(Fleche, "As often as possible");
        if (b.IsReady(ContreSixte) && b.InReach(ContreSixte))
            return new(ContreSixte, "As often as possible");

        // With both of them ready the chance for another one would be lost.
        canInstant &= b.Mine(HasGrandImpactReady) <= 0 && (aimed == Aimed.Group || b.Mine(HasVerfireReady) <= 0 || b.Mine(HasVerstoneReady) <= 0);
        // From two charges on, one is kept for walking.
        if (canInstant && b.IsReady(Acceleration) && (b.Level < 88 || b.WaitForAll(Acceleration) < 10 || embolden > 0 || b.FightLeft < 20))
            return new(Acceleration, "A strong spell without casting");
        if (b.IsReady(Engagement) && b.InReach(Engagement))
            return new(Engagement, "As often as possible");
        // It jumps, so only when that changes nothing.
        if (b.IsReady(CorpsACorps) && b.InReach(Riposte) && !b.IsMoving)
            return new(CorpsACorps, "As often as possible");
        // Before there is Acceleration, nothing else helps while walking.
        if (canInstant && b.IsReady(Role.Swiftcast) && b.Knows(Verthunder) && (b.Knows(Acceleration) || b.FightLeft < 20))
            return new(Role.Swiftcast, "A strong spell without casting");
        if (b.Mana <= 7000 && b.IsReady(Role.LucidDreaming))
            return new(Role.LucidDreaming, "Brings back mana");
        return Choice.None;
    }

    public Choice Defend(IBattle b, Threat threat) =>
        b.Fits() && threat.HitForAllIn < 5 && b.IsReady(MagickBarrier) && b.Mine(HasMagickBarrier) <= 0
            ? new(MagickBarrier, "A hit for everybody is coming")
            : Choice.None;

    public Help Protect(IBattle b, Threat threat, IReadOnlyList<Ally> allies, bool hasHealer, Func<uint, ulong, bool> mayUse)
    {
        // It costs a turn, so it is only for those who would die otherwise. The spell after it is instant, that one does damage again.
        if (hasHealer || b.IsMoving || !b.Knows(Vercure) || b.Mana < b.ManaFor(Vercure) || b.Locked > 0 || b.Mine(HasDualcast) > 0 || b.FightLeft <= 4)
            return Help.None;
        if (threat.Health < 0.35f && threat.Loss > 0 && threat.TimeLeft > 2.5f)
            return new(new(Vercure, "Nobody else heals you"), 0);
        var worst = allies.Where(x => x.IsAttacked).OrderBy(x => x.Health).FirstOrDefault();
        return worst.Id != 0 && worst.Health < 0.35f && mayUse(Vercure, worst.Id) ? new(new(Vercure, "Nobody else heals this ally"), worst.Id) : Help.None;
    }
}
