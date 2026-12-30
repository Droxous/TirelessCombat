namespace TirelessCombat.Core.Jobs;

/// <summary>What a Blue Mage does for itself and for others, depending on whose abilities it mirrors.</summary>
public sealed partial class BlueMage
{
    /// <summary>Part of all health in a second that a tank shouldn't take without doing something.</summary>
    private const float HardHits = 0.035f;

    /// <summary>All of these are spells, so each costs a turn.</summary>
    public Choice Defend(IBattle b, Threat threat)
    {
        if (this.IsBusy(b) || b.TurnLeft > 0.5f || b.Locked > 0.6f || b.IsMoving || b.Mine(HasWaxingNocturne) > 0 || !b.HasTarget || !IsTank(b))
            return Choice.None;
        if (b.Knows(MightyGuard) && b.Mine(HasMightyGuard) <= 0)
            return Stance(b);
        if (threat.Health < 0.4f && threat.Health > 0.15f && threat.Loss > 0 && b.IsReady(WhiteWind) && Has(b, WhiteWind))
            return new(WhiteWind, "Doubles your health, and that of the others gets better too");

        var isHard = threat.Loss >= HardHits && b.FightLeft > 6;
        var isBig = threat.BigHitIn is > 1.5f and < 5;
        if (threat.Attackers == 0 && !isBig)
            return Choice.None;
        var isGuarded = b.Mine(HasDragonForce) > 1 || b.Mine(HasPhysicalGuard) > 1 || b.Mine(HasMagicGuard) > 1;
        if (!isGuarded && (isBig || isHard && (threat.Health < 0.8f || threat.Attackers >= 3)))
        {
            if (b.IsReady(DragonForce) && Has(b, DragonForce))
                return new(DragonForce, isBig ? "A big hit is coming" : "Much less gets through");
            if (b.IsReady(ForceField) && Has(b, ForceField))
                return new(ForceField, isBig ? "A big hit is coming" : "Less gets through");
        }

        // It gives back more than it costs if three tenths of all health really go in ten seconds.
        if (b.IsReady(ChelonianGate) && Has(b, ChelonianGate) && threat.Health > 0.5f && b.FightLeft > 12 && !isGuarded && threat.Loss * 0.8f * 8 > 0.3f && b.Hits(DivineCataract) >= 3)
            return new(ChelonianGate, "Takes a part of every hit, and gives it back");
        if (threat.Health < 0.8f && threat.Loss > 0 && b.IsReady(Devour) && Has(b, Devour) && b.InReach(Devour))
            return new(Devour, "Brings health back, and more of it fits in");
        if ((isHard || threat.Health < 0.75f || threat.Attackers >= 2) && b.IsReady(BadBreath) && Has(b, BadBreath) && b.InReach(BadBreath) && b.OnTarget(HasMalodorous) <= 0 && b.FightLeft > 6)
            return new(BadBreath, "They hit less hard");
        return Choice.None;
    }

    private static bool Has(IBattle b, uint skill) => b.Mana >= b.ManaFor(skill);

    /// <summary>A lone player is healed here. Whoever mirrors a healer heals with <see cref="Remedies"/>.</summary>
    public Help Protect(IBattle b, Threat threat, IReadOnlyList<Ally> allies, bool hasHealer, Func<uint, ulong, bool> mayUse)
    {
        if (this.IsBusy(b) || b.IsMoving || b.Locked > 0 || b.TurnLeft > 0.5f || b.FightLeft <= 4 || IsHealer(b))
            return Help.None;
        if (IsTank(b) && allies.Any(x => x is { IsAttacked: true, Health: < 0.7f }) && b.Knows(FrogLegs) && Has(b, FrogLegs) && b.Hits(FrogLegs) > b.Count(Gauge.Attackers))
            return new(new(FrogLegs, "They should attack you, not the others"), 0);
        if (hasHealer || threat.Health >= 0.45f || threat.Loss <= 0 || threat.TimeLeft < 2.2f)
            return Help.None;
        // What brings back the most in its time, as a part of all health. White Wind gives as much as there is left.
        var strength = Healing.UsualStrength(b.Level) / 100;
        var best = new (uint Skill, float Part, float Cast)[]
        {
            (AngelsSnack, 400 * strength, 2), (WhiteWind, threat.Health, 2), (Rehydration, 600 * strength, 5),
            (Devour, b.InReach(Devour) ? 0.2f : 0, 1), (PomCure, 100 * strength, 1.5f), (Exuviation, 50 * strength, 2),
        }.Where(x => x.Part > 0.03f && b.IsReady(x.Skill) && Has(b, x.Skill) && threat.TimeLeft > x.Cast + 0.3f).OrderByDescending(x => x.Part / Math.Max(b.Turn, x.Cast)).FirstOrDefault();
        return best.Skill != 0 ? new(new(best.Skill, "Nobody else heals you"), 0) : Help.None;
    }

    public IEnumerable<Remedy> Remedies(IBattle b)
    {
        // Without the abilities of a healer these spells hardly heal at all.
        if (!IsHealer(b) || this.IsBusy(b))
            yield break;
        yield return new(AngelsSnack, 480, Later: 1200, Length: 15, Status: HasAngelsSnack, Cast: 2, IsSpell: true, ForAll: true, Worth: 1.2f);
        // It isn't made stronger by anything, and gives everybody as much as the character has.
        yield return new(WhiteWind, b.Count(Gauge.OwnHealth) * 100 / Healing.UsualStrength(b.Level), Cast: 2, IsSpell: true, ForAll: true);
        yield return new(b.Now(Stotram), 360, Cast: 2, IsSpell: true, ForAll: true);
        yield return new(Exuviation, 360, Cast: 2, IsSpell: true, ForAll: true, Worth: b.Knows(Stotram) ? 0.95f : 1);
        yield return new(Gobskin, Barrier: 300, Length: 30, Status: HasGobskin, Cast: 2, IsSpell: true, ForAll: true);
        yield return new(PomCure, 600, Cast: 1.5f, IsSpell: true);
    }
}
