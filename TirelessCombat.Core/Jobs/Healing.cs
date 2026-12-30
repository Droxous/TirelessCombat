namespace TirelessCombat.Core.Jobs;

/// <summary>Somebody who can be healed, the character included.</summary>
/// <param name="Health">0 to 1.</param>
/// <param name="Loss">Part of all health that goes in a second.</param>
/// <param name="Shield">Part of all health that a barrier still takes.</param>
/// <param name="Strength">Part of all health that 100 potency of healing brings back.</param>
/// <param name="IsNear">Reached by skills around the character.</param>
/// <param name="Left">How long an effect of the character lasts on this one, 0 if there is none.</param>
public sealed record Patient(ulong Id, float Health, float Loss, float Shield, float Strength, bool IsTank, bool IsMe, bool IsNear, Func<uint, float> Left)
{
    public float Missing => 1 - this.Health;

    /// <summary>Seconds until this one is dead if nobody helps.</summary>
    public float TimeLeft => this.Loss <= 0 ? float.PositiveInfinity : (this.Health + this.Shield) / this.Loss;
}

/// <summary>The group, and what is coming.</summary>
public sealed record Ward(IReadOnlyList<Patient> Patients)
{
    /// <summary>Until a hit at everybody. Infinite if none is known.</summary>
    public float HitForAllIn { get; init; } = float.PositiveInfinity;

    /// <summary>Until a big hit at one of them. Infinite if none is known.</summary>
    public float BigHitIn { get; init; } = float.PositiveInfinity;

    /// <summary>Who gets it, 0 if nobody knows.</summary>
    public ulong BigHitAt { get; init; }

    /// <summary>The group had a hard time lately, so it is healed earlier.</summary>
    public bool IsWeak { get; init; }

    /// <summary>Somebody waits to be raised, so mana is kept for that.</summary>
    public bool HasDead { get; init; }
}

/// <summary>A skill that heals or protects.</summary>
/// <param name="Now">Potency that comes at once.</param>
/// <param name="Later">Potency that comes over time, all of it.</param>
/// <param name="Length">Of what comes later, or of the protection.</param>
/// <param name="Status">Shows that it is still there.</param>
/// <param name="Barrier">Potency that a barrier takes.</param>
/// <param name="Off">Part of a hit that it takes away.</param>
/// <param name="ForAll">For everybody around the character.</param>
/// <param name="Cast">Seconds. 0 also works while walking.</param>
/// <param name="IsSpell">Takes the place of an attack. Everything else fits in between.</param>
/// <param name="IsBig">Kept for real trouble.</param>
/// <param name="IsFree">Would be lost if it isn't used, so a little too much is fine.</param>
/// <param name="Worth">More than 1 if it gives something back, for example damage later.</param>
/// <param name="If">What else it needs.</param>
/// <param name="Rests">Another effect with which it doesn't go together.</param>
/// <param name="First">A skill that has to come right before it.</param>
/// <param name="With">An ability that makes it stronger, used before it if it is ready.</param>
public sealed record Remedy(uint Skill, float Now = 0, float Later = 0, float Length = 0, uint Status = 0, float Barrier = 0, float Off = 0, bool ForAll = false, float Cast = 0, bool IsSpell = false, bool IsBig = false, bool IsFree = false, float Worth = 1, Func<IBattle, bool>? If = null, uint Rests = 0, uint First = 0, uint With = 0)
{
    public bool Heals => this.Now > 0 || this.Later > 0;

    public bool Protects => this.Barrier > 0 || this.Off > 0;
}

/// <summary>A job that heals others.</summary>
public interface IHealer : IRotation
{
    /// <summary>What it can do at this level, in the shape the skills have at the moment.</summary>
    IEnumerable<Remedy> Remedies(IBattle battle);

    /// <summary>What it does for others besides that, for example who gets a card.</summary>
    Help Care(IBattle battle, Ward ward) => Help.None;
}

/// <summary>Decides who is healed with what. Attacks go on as long as nobody needs a spell.</summary>
public static class Healing
{
    /// <summary>With less than this something has to happen at once.</summary>
    private const float Danger = 0.3f;

    /// <summary>With less than this a spell is worth an attack.</summary>
    private const float Hurt = 0.45f;

    /// <summary>With less than this the skills that cost nothing are used.</summary>
    private const float Scratched = 0.75f;

    /// <summary>So much earlier everything happens in a group that has a hard time.</summary>
    private const float Earlier = 0.1f;

    /// <summary>A guess for the part of all health that 100 potency bring back to somebody who isn't a tank.</summary>
    public static float UsualStrength(int level) => level switch
    {
        <= 30 => 0.07f,
        <= 50 => 0.07f - (level - 30) * 0.00125f,
        <= 80 => 0.045f - (level - 50) * 0.00033f,
        _ => 0.035f - (level - 80) * 0.00025f,
    };

    /// <summary>Tanks have more health.</summary>
    public const float TankShare = 0.7f;

    /// <summary>With less mana than this attacks have to wait as long as somebody is hurt.</summary>
    private const int LastMana = 1400;

    /// <summary>With less mana than this a barrier for everybody has to wait until somebody needs it.</summary>
    private const int PlentyOfMana = 7000;

    /// <summary>The next heal needs the mana that an attack would cost.</summary>
    public static bool KeepsMana(IBattle b, Ward ward) => b.Mana < LastMana && ward.Patients.Any(x => x.Health < 0.7f && x.Loss > 0 || x.Health < 0.45f);

    /// <summary>What brings back mana or whatever else heals are made of.</summary>
    private static readonly uint[] Supplies = [Role.LucidDreaming, Scholar.Aetherflow, Scholar.Dissipation, Sage.Rhizomata, WhiteMage.ThinAir, WhiteMage.Assize];

    public static Help Next(IBattle b, Ward ward, IHealer healer)
    {
        if (b.Locked > 0.6f || ward.Patients.Count == 0)
            return Help.None;
        // What isn't ready may still work on somebody.
        var known = healer.Remedies(b).ToArray();
        var all = known.Where(x => IsUsable(b, x)).ToArray();
        var patients = ward.Patients;

        if (InDanger(b, all, ward) is { Choice.IsNone: false } rescue)
            return rescue;
        if (b.Fits())
        {
            if (BeforeAHit(known, all, ward) is { Choice.IsNone: false } guard)
                return guard;
            if (Between(known, all, ward) is { Choice.IsNone: false } ability)
                return ability;
        }

        var care = healer.Care(b, ward);
        return care.Choice.IsNone ? Spell(b, known, all, ward) : care;
    }

    /// <summary>Somebody presses a heal button, so a heal is wanted. This only chooses which one.</summary>
    /// <param name="id">Who gets it, if it isn't for everybody.</param>
    public static Help ByHand(IBattle b, Ward ward, IHealer healer, Aimed aimed, ulong id)
    {
        if (ward.Patients.FirstOrDefault(x => x.Id == id) is not { } patient)
            return Help.None;
        var isForAll = aimed == Aimed.Group;
        var known = healer.Remedies(b).ToArray();
        var all = known.Where(x => IsUsable(b, x)).ToArray();
        var near = ward.Patients.Where(x => x.IsNear).ToArray();
        var lowest = isForAll ? near.Min(x => x.Health) : patient.Health;

        // With little health everything that comes at once is better than the next spell.
        if (b.InFight && (b.Fits() || b.Locked <= 0.05f && lowest < 0.6f))
        {
            var abilities = all.Where(x => !x.IsSpell && (x.ForAll == isForAll || !isForAll && patient.IsNear) && (!x.IsBig || lowest < Hurt) && !(isForAll ? near : [patient]).All(p => HasIt(p, x))).ToArray();
            var heal = abilities.Where(x => x.Heals && Gain(x) >= Potency(x) * 0.4f).MaxBy(x => Gain(x) * x.Worth - (x.IsBig ? 0.2f : 0));
            if (heal is not null)
                return Cast(b, heal, "Costs no attack", id);
            if (healer.Next(b, aimed) is var supply && Supplies.Contains(supply.Skill))
                return new(supply, 0);
            if (healer.Care(b, ward) is { Choice.IsNone: false } care && Supplies.Contains(care.Choice.Skill))
                return care;
            var isHit = isForAll ? ward.HitForAllIn < 5 || near.Count(x => x.Loss > 0.02f) >= 2 : patient.Loss > 0.025f || ward.BigHitIn < 5 && (ward.BigHitAt == id || patient.IsTank);
            if (isHit && abilities.FirstOrDefault(x => x.Protects && !x.IsBig && x.ForAll == isForAll) is { } guard)
                return Cast(b, guard, "Takes away a part of the next hits", id);
        }

        // Whoever walks still sees a spell on the button, and can stop for it.
        var spells = all.Where(x => x.IsSpell && x.ForAll == isForAll).ToArray();
        if (spells.Length == 0)
            spells = [.. known.Where(x => x.IsSpell && x.ForAll == isForAll && b.IsReady(x.Skill) && x.If?.Invoke(b) != false)];
        if (spells.Length == 0)
            return Help.None;
        if (!isForAll && lowest >= 0.55f && spells.FirstOrDefault(x => x is { Later: > 0, Cast: 0 } && !HasIt(patient, x)) is { } over)
            return Cast(b, over, "Heals for a while", id);
        var spell = spells.MaxBy(x => Score(b, x, Gain(x)))!;
        return Cast(b, spell, isForAll ? "Best heal for everybody now" : "Best heal for this one now", id);

        float Gain(Remedy x) => isForAll ? UseForAll(x, ward) : Use(x, patient, ward);
        float Potency(Remedy x) => (x.Now + x.Later * 0.6f) / 100 * (isForAll ? near.Sum(p => p.Strength) : patient.Strength);
    }

    private static bool IsUsable(IBattle b, Remedy x) =>
        b.IsReady(x.Skill) && b.Mana >= b.ManaFor(x.Skill) && (x.Cast <= 0 || !b.IsMoving || b.Mine(Role.HasSwiftcast) > 0) && x.If?.Invoke(b) != false;

    private static bool HasIt(Patient p, Remedy x) => x.Status != 0 && p.Left(x.Status) > 1 || x.Rests != 0 && p.Left(x.Rests) > 1;

    /// <summary>What heals over time and is already on this one brings back in a second.</summary>
    private static float Regrowth(IEnumerable<Remedy> all, Patient p) =>
        all.Where(x => x is { Later: > 0, Status: not 0 } && p.Left(x.Status) > 1).Sum(x => x.Later / x.Length * p.Strength / 100);

    /// <summary>The part of all health that really is brought back, or never goes.</summary>
    private static float Use(Remedy x, Patient p, Ward ward)
    {
        var heals = Math.Min(p.Missing + p.Loss * 2, (x.Now + (HasIt(p, x) ? 0 : x.Later * 0.6f)) * p.Strength / 100);
        if (x.Barrier <= 0)
            return heals;
        // A barrier is worth what it will really take.
        var comes = p.Loss * 8 + (ward.HitForAllIn < 12 || ward.BigHitIn < 12 && (p.Id == ward.BigHitAt || p.IsTank) ? 0.3f : 0.05f);
        return heals + Math.Max(0, Math.Min(comes, x.Barrier * p.Strength / 100) - p.Shield);
    }

    private static float UseForAll(Remedy x, Ward ward) => ward.Patients.Where(p => p.IsNear).Sum(p => Use(x, p, ward));

    /// <summary>A long fight needs a lot of mana, so the cheap ones are better, and even more so with little left.</summary>
    private static float Score(IBattle b, Remedy x, float use) =>
        use * x.Worth - b.ManaFor(x.Skill) / 10000f * (b.Mana switch { < 3000 => 3, < 6000 => 2, _ => 1.5f });

    private static Help InDanger(IBattle b, Remedy[] all, Ward ward)
    {
        var patients = ward.Patients;
        var worst = patients.Where(x => x.Health < Danger || x is { Health: < 0.6f, TimeLeft: < 5 }).OrderBy(x => x.TimeLeft).ThenBy(x => x.Health).FirstOrDefault();
        if (worst is null)
            return Help.None;
        const string why = "Almost dead";
        // Whoever else is hurt counts too, but less.
        float OfOthers(Remedy x) => patients.Where(p => p.IsNear && p.Id != worst.Id && p.Health < 0.8f).Sum(p => Use(x, p, ward));
        var isLast = worst.Health < 0.2f || worst.TimeLeft < 3;
        // The skills in between come at once, even if the next spell has to wait a little for them.
        if (b.Locked <= 0.05f)
        {
            var help = all.Where(x => !x.IsSpell && x.Now > 0 && (!x.ForAll || worst.IsNear) && (isLast || !x.IsBig)).MaxBy(x => Use(x, worst, ward) + (x.ForAll ? OfOthers(x) * 0.4f : 0.05f) - (x.IsBig ? 0.2f : 0));
            if (help is not null)
                return new(new(help.Skill, why), help.ForAll ? 0 : worst.Id);
            if (isLast && all.FirstOrDefault(x => !x.IsSpell && x.Protects && !HasIt(worst, x)) is { } shield)
                return new(new(shield.Skill, why), shield.ForAll ? 0 : worst.Id);
        }

        var spell = all.Where(x => x.IsSpell && x.Now > 0 && (!x.ForAll || worst.IsNear)).MaxBy(x => Score(b, x, Use(x, worst, ward) - x.Cast * worst.Loss + (x.ForAll ? OfOthers(x) * 0.4f : 0.03f)));
        return spell is null ? Help.None : Cast(b, spell, why, worst.Id);
    }

    private static Help Cast(IBattle b, Remedy x, string why, ulong id) =>
        x.With != 0 && b.Fits() && b.IsReady(x.With) ? new(new(x.With, "Makes the next heal stronger"), id)
        : x.First != 0 ? new(new(x.First, why), 0)
        : new(new(x.Skill, why), x.ForAll ? 0 : id);

    private static Help BeforeAHit(Remedy[] known, Remedy[] all, Ward ward)
    {
        if (ward.HitForAllIn < 5)
        {
            // The big ones only if it could really hurt.
            var isWeak = ward.Patients.Count(x => x.IsNear && x.Health < 0.75f) >= 2;
            var isCovered = known.Any(x => x is { ForAll: true, Off: > 0 } && ward.Patients.All(p => HasIt(p, x)));
            if (!isCovered && all.Where(x => x is { ForAll: true, IsSpell: false, Protects: true } && (isWeak || !x.IsBig) && !ward.Patients.All(p => HasIt(p, x))).OrderBy(x => x.IsBig).FirstOrDefault() is { } forAll)
                return new(new(forAll.Skill, "A hit for everybody is coming"), 0);
        }

        if (ward.BigHitIn < 4 && (ward.Patients.FirstOrDefault(x => x.Id == ward.BigHitAt && ward.BigHitAt != 0) ?? ward.Patients.FirstOrDefault(x => x.IsTank)) is { } target
            && all.FirstOrDefault(x => x is { ForAll: false, IsSpell: false, Protects: true } && !HasIt(target, x)) is { } one)
            return new(new(one.Skill, "A big hit is coming"), target.Id);
        return Help.None;
    }

    private static Help Between(Remedy[] known, Remedy[] all, Ward ward)
    {
        var patients = ward.Patients;
        var abilities = all.Where(x => x is { IsSpell: false, IsBig: false }).ToArray();
        var scratched = Scratched + (ward.IsWeak ? Earlier : 0);
        var hurt = patients.Count(x => x.IsNear && x.Health < scratched);
        if (hurt >= 2)
        {
            var forAll = abilities.Where(x => x is { ForAll: true, Heals: true } && !patients.Where(p => p.IsNear).All(p => HasIt(p, x))).MaxBy(x => UseForAll(x, ward));
            if (forAll is not null && UseForAll(forAll, ward) >= Math.Min(hurt, 3) * 0.6f * (forAll.Now + forAll.Later * 0.6f) * patients.Min(x => x.Strength) / 100)
                return new(new(forAll.Skill, "Several are hurt"), 0);
        }

        // Who loses health fast is helped a little earlier.
        foreach (var p in patients.OrderBy(x => x.Health + x.Shield * 0.5f - x.Loss * 3))
        {
            var expected = p.Health - (p.Loss - Regrowth(known, p)) * 3;
            var isHit = p.Loss > 0.025f;
            if (expected < scratched && abilities.Where(x => x.Heals && (!x.ForAll || p.IsNear && p.Loss > 0.03f) && !HasIt(p, x)).MaxBy(x => Worth(x, p)) is { } heal
                && (heal.ForAll || Use(heal, p, ward) >= heal.Now * p.Strength / 100 * 0.85f || expected < Hurt))
                return new(new(heal.Skill, "Costs no attack"), heal.ForAll ? 0 : p.Id);
            if (isHit && abilities.FirstOrDefault(x => x is { Protects: true, Heals: false } && !HasIt(p, x) && (!x.ForAll || x.IsFree) && (p.IsTank || x.IsFree)) is { } shield)
                return new(new(shield.Skill, "Is hit hard"), shield.ForAll ? 0 : p.Id);
            // A pull that hits very hard is what the big ones are for.
            if (p.Loss > 0.06f && p.Health < 0.7f && !known.Any(x => x.IsBig && HasIt(p, x)) && all.FirstOrDefault(x => x is { IsBig: true, IsSpell: false } && (x.Protects || x.Later > 0) && !HasIt(p, x) && (!x.ForAll || p.IsNear)) is { } big)
                return new(new(big.Skill, "Is hit very hard"), big.ForAll ? 0 : p.Id);
        }

        return Help.None;

        // Smaller hits count too, and that the others get something.
        float Worth(Remedy x, Patient p) => Use(x, p, ward) * x.Worth + x.Off * p.Loss * x.Length + (x.ForAll ? 0.4f * patients.Where(o => o.IsNear && o.Id != p.Id).Sum(o => Use(x, o, ward)) : 0);
    }

    private static bool IsGuarded(Remedy[] known, IEnumerable<Patient> who, bool isForAll) =>
        who.All(p => known.Any(x => x.Barrier > 0 && (x.ForAll || !isForAll) && HasIt(p, x)));

    private static Help Spell(IBattle b, Remedy[] known, Remedy[] all, Ward ward)
    {
        var spells = all.Where(x => x.IsSpell).ToArray();
        if (spells.Length == 0)
            return Help.None;
        var patients = ward.Patients;

        float Expected(Patient p) => p.Health + p.Shield * 0.7f - (p.Loss - Regrowth(known, p)) * (b.TurnLeft + b.Turn + 1);

        // A barrier before a hit that can be seen coming is worth an attack. The one for everybody costs so much mana that it is missing later.
        if (ward.HitForAllIn < 5 && (b.Mana >= PlentyOfMana || patients.Any(x => x.Health < Hurt)) && !patients.Any(x => x.Loss > 0.02f && Expected(x) < Hurt) && !IsGuarded(known, ward.Patients.Where(x => x.IsNear), true)
            && spells.FirstOrDefault(x => x is { ForAll: true, Barrier: > 0 }) is { } wide)
            return Cast(b, wide, "A hit for everybody is coming", 0);
        if (ward.BigHitIn < 4 && patients.FirstOrDefault(x => ward.BigHitAt != 0 ? x.Id == ward.BigHitAt : x.IsTank) is { } next && !IsGuarded(known, [next], false)
            && spells.FirstOrDefault(x => x is { ForAll: false, Barrier: > 0 }) is { } single)
            return Cast(b, single, "A big hit is coming", next.Id);

        var near = patients.Where(x => x.IsNear).ToArray();
        var earlier = ward.IsWeak ? Earlier : 0;
        var isSoon = ward.HitForAllIn < 6;
        var hurt = near.Count(x => Expected(x) < (isSoon ? 0.8f : 0.7f) + earlier);
        if (hurt >= 2 || near.Length == 1 && hurt == 1)
        {
            var forAll = spells.Where(x => x is { ForAll: true, Heals: true }).MaxBy(x => Score(b, x, UseForAll(x, ward)));
            if (forAll is not null)
                return Cast(b, forAll, "Several are hurt", 0);
        }

        var worst = patients.MinBy(Expected)!;
        var left = Expected(worst);
        // Before a barrier runs out or a regrowth is needed there is no hurry: it goes on as soon as somebody is really hit.
        if (worst.Loss > 0.02f && left < 0.65f && worst.Missing > 0.15f && spells.FirstOrDefault(x => x is { ForAll: false, Later: > 0, Cast: 0 } && !HasIt(worst, x)) is { } over)
            return Cast(b, over, "Loses health all the time", worst.Id);
        var isNext = ward.BigHitIn < 6 && (worst.Id == ward.BigHitAt || worst.IsTank) || isSoon;
        if (left >= (isNext ? 0.75f : 0.55f) + earlier)
            return Help.None;
        var one = spells.Where(x => x is { ForAll: false, Heals: true }).MaxBy(x => Score(b, x, Use(x, worst, ward)));
        return one is null ? Help.None : Cast(b, one, "Needs help", worst.Id);
    }
}
