namespace TirelessCombat.Core.Jobs;

/// <summary>The attacks and heals of the White Mage and the Conjurer, from level 1 to 100. Where they come from: <see cref="Sources"/>.</summary>
public sealed partial class WhiteMage : IHealer
{
    public (uint Job, uint Class) Numbers => (24, 6);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => aimed == Aimed.Single ? [Stone, StoneII, StoneIII, StoneIV, Glare, GlareIII] : [Holy, HolyIII];

    public int GroupFrom(IBattle b) => !b.Knows(Holy) ? int.MaxValue : b.Level >= 72 ? 3 : 2;

    public Choice Next(IBattle b, Aimed aimed)
    {
        var ability = Between(b);
        return ability.IsNone ? NextTurn(b, aimed) : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        var walks = b.IsMoving && b.Mine(Role.HasSwiftcast) <= 0;
        var hits = aimed == Aimed.Group && b.Knows(Holy) ? b.Hits(b.Now(Holy)) : 1;
        var lilies = b.Count(Gauge.Lilies);
        var isBurst = b.Mine(HasPresenceOfMind) > 0;
        if (b.HasTarget)
        {
            var (dot, status) = b.Level >= 72 ? (Dia, HasDia) : b.Level >= 46 ? (AeroII, HasAeroII) : (Aero, HasAero);
            var life = Life(b, hits);
            var left = b.OnTarget(status);
            if (b.Knows(dot) && b.InReach(dot) && left <= 2 && b.TargetLife > life)
                return new(dot, "Burns for half a minute");
            // Several enemies that live long burn at the same time.
            if (b.Knows(dot) && b.CanSpread(dot, status, life))
                return new(dot, "Lets another enemy burn", status);
            if (b.Knows(AfflatusMisery) && b.Count(Gauge.BloodLilies) >= 3 && b.InReach(AfflatusMisery) && (walks || isBurst || hits >= 2 || lilies >= 2 || b.FightLeft < 20))
                return new(AfflatusMisery, "The blood lily blooms");
            if (b.Mine(HasSacredSight) > b.TurnLeft && b.InReach(GlareIV))
                return new(GlareIV, "Ready through Presence of Mind");
            // Three lilies give back in Misery what they cost.
            if (b.Knows(AfflatusMisery) && b.Knows(AfflatusRapture) && b.Count(Gauge.BloodLilies) < 3 && lilies >= 1 && b.FightLeft > 10
                && (lilies >= 3 || lilies >= 2 && b.Count(Gauge.NextLily) < 5 || walks))
                return new(AfflatusRapture, walks ? "Works while walking" : "Before a lily is lost");
            if (walks && b.CanSpread(dot, status, 6))
                return new(dot, "Works while walking", status);
            // Not twice in a row, that would cost more than to wait.
            if (walks && b.Knows(dot) && b.InReach(dot) && left < 26)
                return new(dot, "Works while walking");
        }

        // Between two groups it costs nothing. One lily stays for whoever gets hurt first.
        if (!b.HasTarget && b.Knows(AfflatusMisery) && b.Count(Gauge.BloodLilies) < 3 && lilies >= 2)
            return new(AfflatusRapture, "Nobody to fight, so it costs nothing");

        return hits >= 2 && b.Knows(Holy) ? new(b.Now(Holy), "Hits all of them") : new(b.Now(Stone), "Nobody needs help");
    }

    /// <summary>How long an enemy has to live so that burning it does more than another attack.</summary>
    private static float Life(IBattle b, int hits)
    {
        var (first, burn, attack, holy) = b.Level switch
        {
            < 18 => (50, 30, 140, 0),
            < 46 => (50, 30, 190, 140),
            < 54 => (50, 50, 190, 140),
            < 64 => (50, 50, 220, 140),
            < 72 => (50, 50, 260, 140),
            < 82 => (65, 65, 290, 140),
            < 94 => (65, 65, 310, 150),
            _ => (85, 85, 350, 150),
        };
        var life = (Math.Max(attack, holy * hits) - first) * 3f / burn + 1.5f;
        return life > 28 ? float.PositiveInfinity : life;
    }

    private static Choice Between(IBattle b)
    {
        if (!b.HasTarget || !b.Fits())
            return Choice.None;
        if (b.IsReady(Assize) && b.Hits(Assize) > 0)
            return new(Assize, "Hurts and heals");
        if (b.IsReady(PresenceOfMind) && b.FightLeft > 12 && b.InReach(b.Now(Stone)) && !b.IsMoving)
            return new(PresenceOfMind, "Faster for a while");
        if (b.IsReady(Role.LucidDreaming) && b.Mana < 8500 && b.FightLeft > 15)
            return new(Role.LucidDreaming, "Before mana runs out");
        if (b.Knows(ThinAir) && b.WaitForAll(ThinAir) <= 0 && b.Mana < 9000 && b.Mine(HasThinAir) <= 0)
            return new(ThinAir, "The next spell costs nothing");
        return Choice.None;
    }

    public IEnumerable<Remedy> Remedies(IBattle b)
    {
        var (strong, medica, grown, over) = b.Level >= 85 ? (800f, 400f, 150f, 250f) : (700f, 300f, 100f, 200f);
        var isSafe = b.Knows(AfflatusMisery) && b.Count(Gauge.BloodLilies) < 3;
        yield return new(Tetragrammaton, 700);
        yield return new(Benediction, 9999, IsBig: true);
        yield return new(DivineBenison, Barrier: 500, Status: HasDivineBenison, Length: 15);
        yield return new(Aquaveil, Off: 0.15f, Status: HasAquaveil, Length: 8);
        yield return new(Assize, 400, ForAll: true);
        yield return new(Asylum, Later: 800, Length: 24, Status: HasAsylum, ForAll: true, If: x => !x.IsMoving);
        yield return new(PlenaryIndulgence, Off: 0.1f, Status: HasPlenary, Length: 10, ForAll: true);
        yield return new(DivineCaress, Barrier: 400, Status: HasDivineCaress, Length: 10, ForAll: true, IsFree: true, If: x => x.Mine(HasDivineGrace) > 0);
        yield return new(Temperance, Off: 0.1f, Status: HasTemperance, Length: 20, ForAll: true, IsBig: true);
        yield return new(LiturgyOfTheBell, Later: 1000, Length: 20, Status: HasLiturgy, ForAll: true, IsBig: true);

        yield return new(AfflatusSolace, strong, IsSpell: true, Worth: isSafe ? 1.8f : 1.3f, If: x => x.Count(Gauge.Lilies) >= 1);
        yield return new(AfflatusRapture, medica, IsSpell: true, ForAll: true, Worth: isSafe ? 1.8f : 1.3f, If: x => x.Count(Gauge.Lilies) >= 1);
        yield return new(Regen, Later: over * 6, Length: 18, Status: HasRegen, IsSpell: true);
        yield return new(CureII, strong, Cast: 2, IsSpell: true);
        yield return new(Cure, strong == 800 ? 500 : 450, Cast: 1.5f, IsSpell: true);
        yield return new(CureIII, strong == 800 ? 600 : 550, Cast: 2, IsSpell: true, ForAll: true, Worth: 0.8f);
        var second = b.Now(MedicaII);
        yield return new(second, over, second == MedicaIII ? 875 : grown * 5, 15, second == MedicaIII ? HasMedicaIII : HasMedicaII, Cast: 2, IsSpell: true, ForAll: true);
        yield return new(Medica, medica, Cast: 2, IsSpell: true, ForAll: true);
    }
}
