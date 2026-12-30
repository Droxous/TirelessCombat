namespace TirelessCombat.Core.Jobs;

/// <summary>The attacks and heals of the Scholar, from level 1 to 100. Where they come from: <see cref="Sources"/>.</summary>
public sealed partial class Scholar : IHealer
{
    public (uint Job, uint Class) Numbers => (28, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => aimed == Aimed.Single ? [Ruin, Broil, BroilII, BroilIII, BroilIV] : [ArtOfWar, ArtOfWarII];

    public int GroupFrom(IBattle b) => b.Knows(ArtOfWar) ? 2 : int.MaxValue;

    public Choice Next(IBattle b, Aimed aimed)
    {
        var ability = Between(b);
        return ability.IsNone ? NextTurn(b, aimed) : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        var walks = b.IsMoving && b.Mine(Role.HasSwiftcast) <= 0;
        if (b.Knows(SummonEos) && b.Count(Gauge.Faerie) < 1 && b.Mine(HasDissipation) <= 0 && !walks)
            return new(SummonEos, "The faerie is gone");
        if (!b.HasTarget)
            return new(b.Now(Ruin), "Nobody needs help");
        var hits = aimed == Aimed.Group && b.Knows(ArtOfWar) ? b.Hits(b.Now(ArtOfWar)) : 1;
        var (dot, status) = b.Level >= 72 ? (Biolysis, HasBiolysis) : b.Level >= 26 ? (BioII, HasBioII) : (Bio, HasBio);
        var life = Life(b, hits);
        if (b.Knows(dot) && b.InReach(dot) && b.OnTarget(status) <= 2 && b.TargetLife > life)
            return new(dot, "Burns for half a minute");
        if (b.Knows(dot) && b.CanSpread(dot, status, life))
            return new(dot, "Lets another enemy burn", status);
        if (hits >= 2)
            return new(b.Now(ArtOfWar), "Hits all of them");
        if (walks)
        {
            if (b.CanSpread(dot, status, 9))
                return new(dot, "Works while walking", status);
            if (b.Knows(RuinII) && b.InReach(RuinII))
                return new(RuinII, "Works while walking");
            if (b.Knows(dot) && b.InReach(dot) && b.OnTarget(status) < 26)
                return new(dot, "Works while walking");
        }

        return new(b.Now(Ruin), "Nobody needs help");
    }

    /// <summary>How long an enemy has to live so that burning it does more than another attack.</summary>
    private static float Life(IBattle b, int hits)
    {
        var (burn, attack, all) = b.Level switch
        {
            < 26 => (20, 150, 0),
            < 54 => (40, 150, 150),
            < 64 => (40, 220, 165),
            < 72 => (40, 240, 165),
            < 82 => (70, 255, 165),
            < 94 => (70, 295, 180),
            _ => (85, 320, 180),
        };
        var life = Math.Max(attack, hits >= 2 ? all * hits : 0) * 3f / burn + 1.5f;
        return life > 28 ? float.PositiveInfinity : life;
    }

    private static Choice Between(IBattle b)
    {
        if (!b.HasTarget || !b.InFight || !b.Fits())
            return Choice.None;
        var stacks = b.Count(Gauge.Flow);
        if (b.IsReady(Aetherflow) && stacks < 1)
            return new(Aetherflow, "Fills up Aetherflow");
        if (b.IsReady(BanefulImpaction) && b.Mine(HasImpactImminent) > 0 && b.InReach(BanefulImpaction) && b.TargetLife > 6)
            return new(BanefulImpaction, "Burns all of them");
        if (b.IsReady(ChainStratagem) && b.InReach(ChainStratagem) && b.FightTime > 4 && b.TargetLife > 15)
            return new(ChainStratagem, "Everybody hits harder");
        // What is left has to be gone before the next ones come. Until then it is kept for heals.
        if (b.IsReady(EnergyDrain) && stacks >= 1 && b.InReach(EnergyDrain) && (b.Wait(Aetherflow) < stacks * b.Turn + 2 || b.FightLeft < stacks * b.Turn + 2))
            return new(EnergyDrain, "Before new Aetherflow comes");
        if (b.IsReady(Role.LucidDreaming) && b.Mana < 8000 && b.FightLeft > 15)
            return new(Role.LucidDreaming, "Before mana runs out");
        return Choice.None;
    }

    public IEnumerable<Remedy> Remedies(IBattle b)
    {
        var isStrong = b.Level >= 85;
        var hasFlow = b.Count(Gauge.Flow) >= 1;
        var isFree = b.Mine(HasRecitation) > 0;
        var hasFaerie = b.Count(Gauge.Faerie) >= 1;
        var hasEos = hasFaerie && b.Count(Gauge.Seraph) <= 0;
        var bond = b.Count(Gauge.FaeriePower);
        yield return new(Excogitation, Later: 800, Length: 45, Status: HasExcogitation, Worth: 1.6f, If: _ => hasFlow || isFree, With: Recitation);
        yield return new(Aetherpact, Later: bond * 30, Length: bond * 0.3f, Status: HasFeyUnion, If: x => hasEos && bond >= 40 && x.Now(Aetherpact) == Aetherpact);
        yield return new(Protraction, 400, Status: HasProtraction, Length: 10);
        yield return new(Lustrate, 600, If: _ => hasFlow);
        yield return new(Consolation, 230, Barrier: 230, Status: HasSeraphicVeil, Length: 30, ForAll: true, IsFree: true, If: x => x.Count(Gauge.Seraph) > 0);
        yield return new(WhisperingDawn, Later: 510, Length: 21, Status: HasWhisperingDawn, ForAll: true, If: _ => hasFaerie);
        yield return new(FeyBlessing, 295, ForAll: true, If: _ => hasEos);
        yield return new(Indomitability, 400, ForAll: true, If: _ => hasFlow || isFree, With: b.Level >= 98 ? Recitation : 0);
        yield return new(SacredSoil, Later: b.Level >= 78 ? 500 : 0, Off: 0.1f, Status: HasSacredSoil, Length: 15, ForAll: true, If: x => hasFlow && !x.IsMoving);
        yield return new(FeyIllumination, Off: 0.05f, Status: HasFeyIllumination, Length: 20, ForAll: true, If: _ => hasFaerie);
        yield return new(Expedient, Off: 0.1f, Status: HasDesperateMeasures, Length: 20, ForAll: true, IsBig: true);
        yield return new(SummonSeraph, Later: 900, Length: 22, ForAll: true, If: _ => hasEos);
        yield return new(Seraphism, Later: 700, Length: 20, Status: HasSeraphism, ForAll: true, IsBig: true, If: x => hasFaerie && x.Mine(HasDissipation) <= 0);

        // With Emergency Tactics the barrier heals at once.
        var turns = b.Mine(HasEmergencyTactics) > 0;
        var (one, all) = (b.Now(Adloquium), b.Now(b.Knows(Concitation) ? Concitation : Succor));
        var (oneHeals, oneHolds) = (one == Manifestation ? 360f : 300f, isStrong ? 1.8f : 1.25f);
        var (allHeals, allHolds) = (all == Accession ? 240f : 200f, b.Level >= 96 ? 1.8f : isStrong ? 1.6f : 1.15f);
        var (oneCast, allCast) = (one == Manifestation ? 0 : 2, all == Accession ? 0 : 2);
        if (turns || b.IsReady(EmergencyTactics) && b.Fits())
        {
            yield return new(one, oneHeals * (1 + oneHolds), Cast: oneCast, IsSpell: true, First: turns ? 0 : EmergencyTactics);
            yield return new(all, allHeals * (1 + allHolds), Cast: allCast, IsSpell: true, ForAll: true, First: turns ? 0 : EmergencyTactics);
        }

        if (!turns)
        {
            yield return new(one, oneHeals, Barrier: oneHeals * oneHolds, Status: HasGalvanize, Length: 30, Cast: oneCast, IsSpell: true);
            yield return new(all, allHeals, Barrier: allHeals * allHolds, Status: HasGalvanize, Length: 30, Cast: allCast, IsSpell: true, ForAll: true);
        }

        yield return new(Physick, isStrong ? 450 : 400, Cast: 1.5f, IsSpell: true);
    }

    public Help Care(IBattle b, Ward ward)
    {
        if (!b.InFight || !b.Fits())
            return Help.None;
        if (b.IsReady(Aetherflow) && b.Count(Gauge.Flow) < 1)
            return new(new(Aetherflow, "Fills up Aetherflow"), 0);
        // The faerie goes for half a minute, for three heals that cost no spell.
        if (b.IsReady(Dissipation) && b.Count(Gauge.Flow) < 1 && b.Wait(Aetherflow) > 8 && b.Count(Gauge.Faerie) >= 1 && b.Count(Gauge.Seraph) <= 0
            && b.Mine(HasSeraphism) <= 0 && ward.Patients.Any(x => x.Health < 0.6f))
            return new(new(Dissipation, "Aetherflow is empty and somebody needs it"), 0);
        if (b.IsReady(Consolation) && b.Count(Gauge.Seraph) is > 0 and < 12 && ward.Patients.Any(x => x.IsNear && x.Health < 0.9f))
            return new(new(Consolation, "Before Seraph leaves"), 0);
        // It heals by itself as soon as the tank needs it.
        if (b.IsReady(Excogitation) && (b.Count(Gauge.Flow) >= 1 || b.Mine(HasRecitation) > 0) && ward.Patients.FirstOrDefault(x => x.IsTank || ward.Patients.Count == 1) is { Loss: > 0.01f } tank && tank.Left(HasExcogitation) <= 1)
            return b.IsReady(Recitation) ? new(new(Recitation, "The next heal is free and strong"), 0) : new(new(Excogitation, "Heals as soon as it is needed"), tank.Id);
        return Help.None;
    }
}
