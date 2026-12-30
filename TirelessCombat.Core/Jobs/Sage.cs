namespace TirelessCombat.Core.Jobs;

/// <summary>The attacks and heals of the Sage, from level 1 to 100. Where they come from: <see cref="Sources"/>.</summary>
public sealed partial class Sage : IHealer
{
    public (uint Job, uint Class) Numbers => (40, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => aimed == Aimed.Single ? [Dosis, DosisII, DosisIII] : [Dyskrasia, DyskrasiaII];

    public int GroupFrom(IBattle b) => b.Knows(Dyskrasia) ? b.Level is >= 64 ? 3 : 2 : int.MaxValue;

    public Choice BeforePull(IBattle b, float left)
    {
        if (!b.Knows(Eukrasia))
            return Countdown.Usual(this, b, left);
        if (b.Mine(HasEukrasia) > 0)
            return Countdown.Usual(this, b, left, b.Level >= 82 ? EukrasianDosisIII : b.Level >= 72 ? EukrasianDosisII : EukrasianDosis);
        return left < 3 ? new(Eukrasia, "Gets the first spell ready") : Choice.None;
    }

    public Choice Next(IBattle b, Aimed aimed)
    {
        var ability = Between(b);
        return ability.IsNone ? NextTurn(b, aimed) : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        var isPrepared = b.Mine(HasEukrasia) > 0;
        if (!b.HasTarget)
            return new(b.Now(Dosis), "Nobody needs help");
        var walks = b.IsMoving && b.Mine(Role.HasSwiftcast) <= 0;
        var hits = aimed == Aimed.Group && b.Knows(Dyskrasia) ? b.Hits(b.Now(Dyskrasia)) : 1;
        var (dot, status) = b.Level >= 82 ? (EukrasianDosisIII, HasEukrasianDosisIII) : b.Level >= 72 ? (EukrasianDosisII, HasEukrasianDosisII) : (EukrasianDosis, HasEukrasianDosis);
        var life = Life(b, hits);
        var left = Math.Max(b.OnTarget(status), b.OnTarget(HasEukrasianDyskrasia));

        // It burns all of them at once.
        var burnsAll = hits >= 2 && b.Level >= 82 && b.Knows(EukrasianDyskrasia) && left <= 2 && b.FightLeft > 12;
        var burnsOne = b.Knows(dot) && b.InReach(dot) && left <= 2 && b.TargetLife > life;
        var burnsOther = b.Knows(dot) && hits < 3 && b.CanSpread(dot, status, life);
        if (isPrepared)
        {
            return burnsAll ? new(EukrasianDyskrasia, "Burns all of them for half a minute")
                : burnsOther && !burnsOne ? new(dot, "Lets another enemy burn", status)
                : new(dot, "Burns for half a minute");
        }

        if (burnsAll || burnsOne || burnsOther)
            return new(Eukrasia, "The next one burns for half a minute");

        var phlegma = b.Now(Phlegma);
        if (b.Knows(phlegma) && b.IsReady(phlegma) && b.InReach(phlegma)
            && (hits >= 2 || walks || b.WaitForAll(phlegma) < 6 || b.FightLeft < 45 || b.Knows(Psyche) && b.Wait(Psyche) < 5 || b.Wait(Psyche) > 55))
            return new(phlegma, "The strongest one");
        var toxikon = b.Now(Toxikon);
        if (b.Knows(toxikon) && b.Count(Gauge.Addersting) >= 1 && b.InReach(toxikon) && (walks || hits >= 2))
            return new(toxikon, walks ? "Works while walking" : "Hits all of them");
        if (hits >= 2 && b.IsReady(Pneuma) && b.InReach(Pneuma) && !walks)
            return new(Pneuma, "Hits all of them and heals");
        if (hits >= 2 && b.Knows(Dyskrasia))
            return new(b.Now(Dyskrasia), "Hits all of them");
        if (walks)
        {
            if (b.Knows(phlegma) && b.IsReady(phlegma) && b.InReach(phlegma))
                return new(phlegma, "Works while walking");
            if (b.Knows(Dyskrasia) && b.Hits(b.Now(Dyskrasia)) >= 1)
                return new(b.Now(Dyskrasia), "Works while walking");
            if (b.Knows(dot) && b.InReach(dot) && left < 26)
                return new(Eukrasia, "Works while walking");
        }

        return new(b.Now(Dosis), "Nobody needs help");
    }

    /// <summary>How long an enemy has to live so that burning it does more than another attack.</summary>
    private static float Life(IBattle b, int hits)
    {
        var (burn, attack, all) = b.Level switch
        {
            < 46 => (30, 180, 0),
            < 54 => (30, 180, 160),
            < 64 => (35, 250, 160),
            < 72 => (40, 300, 160),
            < 82 => (60, 320, 160),
            < 94 => (75, 330, 170),
            _ => (90, 380, 170),
        };
        var life = Math.Max(attack, hits >= 2 ? all * hits : 0) * 3f / burn + 1.5f;
        return life > 28 ? float.PositiveInfinity : life;
    }

    private static Choice Between(IBattle b)
    {
        if (!b.HasTarget || !b.Fits())
            return Choice.None;
        var phlegma = b.Now(Phlegma);
        if (b.IsReady(Psyche) && b.InReach(Psyche))
            return new(Psyche, "Costs no spell");
        if (b.IsReady(Role.LucidDreaming) && b.Mana < 8000 && b.FightLeft > 15)
            return new(Role.LucidDreaming, "Before mana runs out");
        if (b.IsReady(Rhizomata) && b.Count(Gauge.Addersgall) <= 1)
            return new(Rhizomata, "Fills up Addersgall");
        if (b.IsReady(Druochole) && b.Count(Gauge.Addersgall) >= 3 && b.Mana < 9300)
            return new(Druochole, "Gives mana back before Addersgall is lost");
        if (b.IsReady(Soteria) && b.Mine(HasKardia) > 0 && b.FightLeft > 10 && b.InReach(b.Now(Dosis)))
            return new(Soteria, "Kardia heals more");
        return Choice.None;
    }

    public IEnumerable<Remedy> Remedies(IBattle b)
    {
        var isStrong = b.Level >= 85;
        var hasGall = b.Count(Gauge.Addersgall) >= 1;
        yield return new(Taurochole, 700, Off: 0.1f, Status: HasTaurochole, Length: 15, If: _ => hasGall);
        yield return new(Druochole, 600, If: _ => hasGall);
        yield return new(Haima, Barrier: 900, Status: HasHaima, Length: 15, Rests: HasPanhaima);
        yield return new(Ixochole, 400, ForAll: true, If: _ => hasGall);
        yield return new(Kerachole, Later: b.Level >= 78 ? 500 : 0, Off: 0.1f, Status: HasKerachole, Length: 15, ForAll: true, If: _ => hasGall);
        yield return b.Level >= 60
            ? new(PhysisII, Later: 650, Length: 15, Status: HasPhysisII, ForAll: true)
            : new(Physis, Later: 500, Length: 15, Status: HasPhysis, ForAll: true);
        yield return new(Pepsis, 350, ForAll: true, If: x => x.Mine(HasEukrasianPrognosis) > 1);
        yield return new(Holos, 300, Barrier: 300, Off: 0.1f, Status: HasHolos, Length: 20, ForAll: true, IsBig: true);
        yield return new(Panhaima, Barrier: 600, Status: HasPanhaima, Length: 15, ForAll: true, IsBig: true, Rests: HasHaima);
        yield return new(Philosophia, Later: 1000, Status: HasEudaimonia, Length: 20, ForAll: true, IsBig: true);

        var isPrepared = b.Mine(HasEukrasia) > 0;
        var first = isPrepared ? 0 : Eukrasia;
        yield return new(EukrasianDiagnosis, 300, Barrier: isStrong ? 540 : 375, Status: HasEukrasianDiagnosis, Length: 30, IsSpell: true, Worth: b.Knows(Toxikon) ? 1.15f : 1, Rests: HasEukrasianPrognosis, First: first, With: Krasis);
        yield return new(b.Now(EukrasianPrognosis), 100, Barrier: b.Level >= 96 ? 360 : isStrong ? 320 : 230, Status: HasEukrasianPrognosis, Length: 30, IsSpell: true, ForAll: true, Rests: HasEukrasianDiagnosis, First: first);
        if (isPrepared)
            yield break;
        yield return new(Pneuma, 600, Cast: 1.5f, IsSpell: true, ForAll: true, Worth: 1.5f, With: Zoe, If: x => x.HasTarget && x.InReach(Pneuma));
        yield return new(Diagnosis, isStrong ? 450 : 400, Cast: 1.5f, IsSpell: true);
        yield return new(Prognosis, 300, Cast: 2, IsSpell: true, ForAll: true, With: b.Knows(Pneuma) ? 0 : Zoe);
    }

    public Help Care(IBattle b, Ward ward)
    {
        if (!b.Fits())
            return Help.None;
        // Every attack heals whoever has Kardia. That is the tank, or whoever is hit instead of one.
        var holder = ward.Patients.FirstOrDefault(x => x.IsTank && x.Left(HasKardion) > 0) ?? ward.Patients.FirstOrDefault(x => x.IsTank) ?? ward.Patients.MaxBy(x => x.Loss + (x.IsMe ? 0.001f : 0))!;
        if (b.IsReady(Kardia) && holder.Left(HasKardion) <= 0 && (b.Mine(HasKardia) <= 0 || holder.IsTank || holder.Loss > 0.02f))
            return new(new(Kardia, "Attacks heal this one"), holder.Id);
        if (b.IsReady(Druochole) && b.Count(Gauge.Addersgall) >= 3 && b.Count(Gauge.NextAddersgall) < 5)
            return new(new(Druochole, "Before Addersgall is lost"), ward.Patients.MinBy(x => x.Health)!.Id);
        return Help.None;
    }
}
