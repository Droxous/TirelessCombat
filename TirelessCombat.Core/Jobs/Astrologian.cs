namespace TirelessCombat.Core.Jobs;

/// <summary>The attacks and heals of the Astrologian, from level 1 to 100. Where they come from: <see cref="Sources"/>.</summary>
public sealed partial class Astrologian : IHealer
{
    public (uint Job, uint Class) Numbers => (33, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => aimed == Aimed.Single ? [Malefic, MaleficII, MaleficIII, MaleficIV, FallMalefic] : [Gravity, GravityII];

    public int GroupFrom(IBattle b) => b.Knows(Gravity) ? 2 : int.MaxValue;

    public Choice Next(IBattle b, Aimed aimed)
    {
        var ability = Between(b);
        return ability.IsNone ? NextTurn(b, aimed) : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        if (!b.HasTarget)
            return new(b.Now(Malefic), "Nobody needs help");
        var walks = b.IsMoving && b.Mine(Role.HasSwiftcast) <= 0 && b.Mine(HasLightspeed) <= 0;
        var hits = aimed == Aimed.Group && b.Knows(Gravity) ? b.Hits(b.Now(Gravity)) : 1;
        var (dot, status) = b.Level >= 72 ? (CombustIII, HasCombustIII) : b.Level >= 46 ? (CombustII, HasCombustII) : (Combust, HasCombust);
        var life = Life(b, hits);
        if (b.Knows(dot) && b.InReach(dot) && b.OnTarget(status) <= 2 && b.TargetLife > life)
            return new(dot, "Burns for half a minute");
        if (b.Knows(dot) && b.CanSpread(dot, status, life))
            return new(dot, "Lets another enemy burn", status);
        if (b.Knows(Macrocosmos) && b.IsReady(Macrocosmos) && b.Now(Macrocosmos) == Macrocosmos && b.Hits(Macrocosmos) >= (walks ? 1 : 2) && b.FightLeft > 6)
            return new(Macrocosmos, walks ? "Works while walking" : "Hits all of them");
        if (walks)
        {
            if (b.CanSpread(dot, status, 9))
                return new(dot, "Works while walking", status);
            // Not twice in a row, that would cost more than to wait.
            if (b.Knows(dot) && b.InReach(dot) && b.OnTarget(status) < 26)
                return new(dot, "Works while walking");
        }

        return hits >= 2 ? new(b.Now(Gravity), "Hits all of them") : new(b.Now(Malefic), "Nobody needs help");
    }

    /// <summary>How long an enemy has to live so that burning it does more than another attack.</summary>
    private static float Life(IBattle b, int hits)
    {
        var (burn, attack, all) = b.Level switch
        {
            < 46 => (50, 150, 120),
            < 54 => (60, 150, 120),
            < 64 => (60, 160, 120),
            < 72 => (60, 190, 120),
            < 82 => (65, 230, 120),
            < 94 => (65, 250, 130),
            _ => (70, 270, 140),
        };
        var life = Math.Max(attack, hits >= 2 ? all * hits : 0) * 3f / burn + 1.5f;
        return life > 28 ? float.PositiveInfinity : life;
    }

    private static Choice Between(IBattle b)
    {
        if (!b.Fits())
            return Choice.None;
        var card = b.Count(Gauge.DamageCard);
        var draw = b.Now(AstralDraw);
        if (!b.InFight || !b.HasTarget)
            return card <= 0 && b.IsReady(draw) ? new(draw, "New cards") : Choice.None;
        // Several seconds of walking would cost more than one spell.
        if (b.IsMoving && b.Mine(HasLightspeed) <= 0 && b.Mine(Role.HasSwiftcast) <= 0 && b.IsReady(Lightspeed) && b.FightLeft > 4)
            return new(Lightspeed, "Works while walking");
        if (b.IsReady(Divination) && b.FightLeft > 14 && b.InReach(b.Now(Malefic)) && b.Mine(HasDivining) <= 0)
            return new(Divination, "Everybody hits harder");
        if (b.Mine(HasDivining) > 0 && b.IsReady(Oracle) && b.InReach(Oracle))
            return new(Oracle, "Ready through Divination");
        // The strong cards wait for Divination, if it comes soon.
        var wait = b.Knows(Divination) ? b.Wait(Divination) : float.PositiveInfinity;
        var isSoon = wait < 16 && b.FightLeft > wait + 10;
        if (card > 0 && !isSoon && b.IsReady(b.Now(PlayI)) && b.FightLeft > 6)
            return new(b.Now(PlayI), "Somebody hits harder");
        if (b.Count(Gauge.CrownCard) == 1 && !isSoon && b.IsReady(LordOfCrowns) && b.Hits(LordOfCrowns) > 0)
            return new(LordOfCrowns, "Hits all of them");
        if (b.Mine(HasGiantDominance) > 0 && b.IsReady(StellarDetonation) && b.Hits(StellarDetonation) > 0 && b.FightLeft < 3)
            return new(StellarDetonation, "Before they are all dead");
        if (b.IsReady(EarthlyStar) && b.Now(EarthlyStar) == EarthlyStar && b.FightLeft > 11 && !b.IsMoving && b.Hits(StellarDetonation) > 0)
            return new(EarthlyStar, "Hurts and heals in a moment");
        if (card <= 0 && b.Count(Gauge.CrownCard) != 1 && b.IsReady(draw))
            return new(draw, "New cards");
        if (b.IsReady(Role.LucidDreaming) && b.Mana < 8000 && b.FightLeft > 15)
            return new(Role.LucidDreaming, "Before mana runs out");
        return Choice.None;
    }

    public IEnumerable<Remedy> Remedies(IBattle b)
    {
        var isStrong = b.Level >= 85;
        var isNeutral = b.Mine(HasNeutralSect) > 0;
        var (guard, heal, crown) = (b.Count(Gauge.GuardCard), b.Count(Gauge.HealCard), b.Count(Gauge.CrownCard));
        // The potency grows with what is missing. This is what it does on average for somebody who needs it.
        yield return new(EssentialDignity, 700);
        yield return new(CelestialIntersection, 200, Barrier: 400, Status: HasIntersection, Length: 30);
        yield return new(Exaltation, Off: 0.1f, Status: HasExaltation, Length: 8);
        yield return new(TheBole, Off: 0.1f, Status: HasTheBole, Length: 15, If: _ => guard == 2);
        yield return new(TheEwer, Later: 1000, Status: HasTheEwer, Length: 15, If: _ => heal == 2);
        yield return new(TheSpire, Barrier: 400, Status: HasTheSpire, Length: 30, If: _ => heal == 1);
        yield return new(LadyOfCrowns, 400, ForAll: true, IsFree: true, If: _ => crown == 2);
        yield return new(StellarDetonation, 720, ForAll: true, IsFree: true, If: x => x.Mine(HasGiantDominance) > 0);
        yield return new(ReadHoroscope, 400, ForAll: true, IsFree: true, If: x => x.Mine(HasHoroscopeHelios) > 0);
        yield return new(Microcosmos, 500, ForAll: true, IsFree: true, If: x => x.Mine(HasMacrocosmos) is > 0 and < 11);
        yield return new(CelestialOpposition, 200, Later: 500, Status: HasOpposition, Length: 15, ForAll: true);
        yield return new(CollectiveUnconscious, Later: 500, Off: 0.1f, Status: HasWheelOfFortune, Length: 15, ForAll: true, If: x => !x.IsMoving);
        yield return new(SunSign, Off: 0.1f, Status: HasSuntouched, Length: 15, ForAll: true, IsFree: true, If: x => x.Mine(HasSuntouched) > 0);
        yield return new(NeutralSect, Later: 800, Length: 20, Status: HasNeutralSect, ForAll: true, IsBig: true);

        yield return new(AspectedBenefic, isStrong ? 250 : 200, isStrong ? 1250 : 1000, 15, HasAspectedBenefic, Barrier: isNeutral ? 625 : 0, IsSpell: true);
        yield return new(BeneficII, isStrong ? 800 : 700, Cast: 1.5f, IsSpell: true);
        yield return new(Benefic, isStrong ? 500 : 450, Cast: 1.5f, IsSpell: true);
        var over = b.Now(AspectedHelios);
        yield return new(over, isStrong ? 250 : 200, over == HeliosConjunction ? 875 : isStrong ? 750 : 500, 15, over == HeliosConjunction ? HasHeliosConjunction : HasAspectedHelios,
            Barrier: isNeutral ? 312 : 0, Cast: 1.5f, IsSpell: true, ForAll: true, With: Horoscope);
        yield return new(Helios, isStrong ? 400 : 300, Cast: 1.5f, IsSpell: true, ForAll: true, With: Horoscope);
    }

    public Help Care(IBattle b, Ward ward)
    {
        if (!b.InFight)
            return Help.None;
        var target = ward.Patients.Where(x => x.IsTank || x.Loss > 0.02f).MaxBy(x => x.Loss);
        if (b.Fits())
        {
            // The next cards come soon, and these would be lost.
            var isLate = b.Wait(b.Now(AstralDraw)) < 12;
            if (target is not null && b.Count(Gauge.GuardCard) == 1 && b.IsReady(TheArrow) && (isLate || target.Health < 0.7f))
                return new(new(TheArrow, "Heals do more for whoever is hit most"), target.Id);
            if (target is not null && isLate && b.Count(Gauge.GuardCard) == 2 && b.IsReady(TheBole))
                return new(new(TheBole, "Before new cards come"), target.Id);
            if (target is not null && isLate && b.Count(Gauge.HealCard) == 2 && b.IsReady(TheEwer))
                return new(new(TheEwer, "Before new cards come"), target.Id);
            if (target is not null && isLate && b.Count(Gauge.HealCard) == 1 && b.IsReady(TheSpire))
                return new(new(TheSpire, "Before new cards come"), target.Id);
            if (b.Mine(HasHoroscopeHelios) is > 0 and < 5 && b.IsReady(ReadHoroscope) && ward.Patients.Any(x => x.IsNear && x.Health < 0.9f))
                return new(new(ReadHoroscope, "Before it runs out"), 0);
        }

        // It keeps half of what everybody loses and gives it back. It also hits as hard as another attack.
        if (b.TurnLeft <= 0.1f && b.IsReady(Macrocosmos) && b.Now(Macrocosmos) == Macrocosmos && b.Hits(Macrocosmos) > 0 && b.FightLeft > 8
            && (ward.HitForAllIn < 8 || ward.Patients.Count(x => x.IsNear && x.Loss > 0.02f) >= 2 || ward.Patients.Any(x => x.IsTank && x.IsNear && x.Loss > 0.05f)))
            return new(new(Macrocosmos, "Gives back what everybody loses now"), 0);
        return Help.None;
    }
}
