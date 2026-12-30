using ECommons.ExcelServices;
using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;
using WrathCombo.Combos.PvE;
using WrathCombo.CustomComboNS;

namespace TirelessCombat.Simulator;

/// <summary>A fight in which a healer has to keep the others alive. How hard the hits are is made up, the same for both sides.</summary>
/// <param name="Members">With the healer.</param>
/// <param name="TankHit">What one hit of one enemy takes from the tank every three seconds, as a part of all health.</param>
/// <param name="HitForAll">What everybody loses from a hit that is announced five seconds before, and how often it comes.</param>
/// <param name="BigHit">The same for a hit at the tank.</param>
/// <param name="Stray">What somebody else than the tank loses now and then, and how often.</param>
public sealed record Trouble(string Name, Fight Fight, int Members, double TankHit, (double Part, double Every) HitForAll, (double Part, double Every) BigHit, (double Part, double Every) Stray)
{
    public static readonly Trouble[] All =
    [
        new("Pulls of 3", new("", 3, 25, 4, 4), 4, 0.035, (0.15, 16), (0, 0), (0.12, 7)),
        new("Pulls of 6", new("", 6, 35, 4, 4), 4, 0.03, (0.15, 16), (0, 0), (0.12, 7)),
        new("Boss of a dungeon", new("", 1, 180, 1, 4), 4, 0.05, (0.3, 25), (0.4, 32), (0.2, 14)),
        new("Boss that hits hard", new("", 1, 180, 1, 4), 4, 0.07, (0.5, 22), (0.55, 28), (0.3, 12)),
        new("Boss for eight", new("", 1, 240, 1, 9), 8, 0.04, (0.4, 25), (0.5, 30), (0.25, 9)),
    ];
}

/// <param name="Power">Own damage in a second.</param>
/// <param name="Deaths">In all tries together.</param>
/// <param name="Lowest">The lowest health of anybody, on average over all tries.</param>
/// <param name="Mana">At the end, on average.</param>
public readonly record struct Care(double Power, int Deaths, double Lowest, double Mana);

public static class Clinic
{
    public const int Tries = 16;

    public static IEnumerable<Played> Healers => Entry.All.Where(x => x.Value is { Own: IHealer, AsHealer: null }).Select(x => x.Key);

    /// <summary>A job that can only heal with another set of skills, so it isn't among <see cref="Healers"/>.</summary>
    public static IEnumerable<Played> SometimesHealers => Entry.All.Where(x => x.Value.AsHealer is not null).Select(x => x.Key);

    public static Care Run(Played job, int level, Trouble trouble, bool isOwn, int tries = Tries, bool prepares = false, bool isByHand = false)
    {
        var all = Enumerable.Range(0, tries).AsParallel().AsOrdered().Select(luck => Play(job, level, trouble, isOwn, luck, prepares, isByHand).Care).ToArray();
        return new(all.Average(x => x.Power), all.Sum(x => x.Deaths), all.Average(x => x.Lowest), all.Average(x => x.Mana));
    }

    public static (World World, Care Care) Play(Played job, int level, Trouble trouble, bool isOwn, int luck, bool prepares = false, bool isByHand = false)
    {
        var w = new World(Entry.All[job].AsHealer?.Invoke() ?? Arena.RulesOf(job), level, luck) { IsBoss = trouble.Fight.Enemies == 1, HasGroup = true };
        Job[] others = [Job.PLD, Job.DRG, Job.BRD, Job.WAR, Job.WHM, Job.SAM, Job.BLM];
        w.Friends.AddRange(others.Take(trouble.Members - 1).Select(x => new Friend(x)));
        var random = new Random(500 + luck);
        var tank = w.Friends[0];
        var (forAll, big, stray) = (trouble.HitForAll.Every * (0.5 + 0.3 * random.NextDouble()), trouble.BigHit.Every * (0.3 + 0.3 * random.NextDouble()), trouble.Stray.Every * random.NextDouble());
        w.Story = () =>
        {
            w.BigHitIn = 0;
            if (!w.InFight)
                return;
            foreach (var enemy in w.Alive)
            {
                enemy.NextHit -= World.Step;
                if (enemy.NextHit > 0)
                    continue;
                enemy.NextHit += 3;
                w.Wound(tank, trouble.TankHit * (0.8 + 0.4 * random.NextDouble()));
            }

            if ((forAll -= World.Step) <= 0)
            {
                forAll = trouble.HitForAll.Every;
                foreach (var x in w.Everybody.ToArray())
                    w.Wound(x, trouble.HitForAll.Part * (x is { IsTank: true } ? 0.7 : 1) * (0.95 + 0.1 * random.NextDouble()));
            }

            if (trouble.BigHit.Part > 0 && (big -= World.Step) <= 0)
            {
                big = trouble.BigHit.Every;
                w.Wound(tank, trouble.BigHit.Part);
            }

            if ((stray -= World.Step) <= 0)
            {
                stray = trouble.Stray.Every;
                var who = random.Next(trouble.Members - 1);
                w.Wound(who == 0 ? null : w.Friends[who], trouble.Stray.Part);
            }

            // Both can be seen five seconds before.
            var isBig = trouble.BigHit.Part > 0 && big < forAll;
            var next = isBig ? big : forAll;
            (w.BigHitIn, w.BigHitIsForAll) = next < 5 ? (next, !isBig) : (0, false);
        };

        var strength = Arena.Strength(job, level);
        var time = Arena.Play(w, isOwn ? new OwnHealer((IHealer)Entry.All[job].Own) : new OldHealer(job, prepares, isByHand ? (IHealer)Entry.All[job].Own : null), Arena.Waves(trouble.Fight, strength, luck), trouble.Fight.Friends * strength, trouble.Fight.Enemies > 1, 1200, trouble.Fight.Walks);
        return (w, new(w.Damage / time, w.Deaths, w.LowestHealth, w.Mana));
    }
}

/// <summary>What a healer can see of the group.</summary>
public sealed class SimWard
{
    private readonly Dictionary<ulong, HealthWatch> health = [];
    private double looked;

    public static ulong IdOf(World w, Friend? who) => who is null ? 1 : 10 + (ulong)w.Friends.IndexOf(who);

    public static Friend? FriendOf(World w, ulong id) => id <= 1 ? null : w.Friends[(int)(id - 10)];

    public Ward Look(World w)
    {
        if (w.Now - this.looked > 0.24)
        {
            this.looked = w.Now;
            foreach (var x in w.Everybody)
            {
                if (!this.health.TryGetValue(IdOf(w, x), out var watch))
                    this.health[IdOf(w, x)] = watch = new HealthWatch();
                watch.Look(w.Now, w.HealthOf(x));
            }
        }

        return new Ward([.. w.Everybody.Select(x => new Patient(IdOf(w, x), (float)w.HealthOf(x), this.health.GetValueOrDefault(IdOf(w, x))?.Loss ?? 0, (float)w.ShieldOf(x), (float)w.CureStrength(x), x is { IsTank: true }, x is null, true, e => (float)w.LeftOn(x, e)))])
        {
            HitForAllIn = w.BigHitIn > 0 && w.BigHitIsForAll ? (float)w.BigHitIn : float.PositiveInfinity,
            BigHitIn = w.BigHitIn > 0 && !w.BigHitIsForAll ? (float)w.BigHitIn : float.PositiveInfinity,
            BigHitAt = 10,
        };
    }
}

/// <summary>Our own rotation, with heals.</summary>
public sealed class OwnHealer(IHealer healer) : SimPlayer
{
    private readonly OwnPlayer attacks = new(healer);
    private SimWard group = new();
    private SimBattle battle = null!;

    public override void Start(World w)
    {
        this.battle = new SimBattle(w);
        this.attacks.Start(w);
        this.group = new();
    }

    public override void Play(World w)
    {
        var ward = this.group.Look(w);
        if (w.InFight)
        {
            var help = Healing.Next(this.battle, ward, healer);
            if (!help.Choice.IsNone)
            {
                var isSpell = w.Fact(help.Choice.Skill)!.Kind != SkillKind.Ability;
                if (w.Use(help.Choice.Skill, w.Target, SimWard.FriendOf(w, help.Id), true))
                    return;
                // The next turn belongs to the spell. Until then there is only room for what fits in between.
                if (isSpell)
                {
                    var choice = healer.Next(this.battle, Aimed.Single);
                    if (w.Fact(choice.Skill) is { Kind: SkillKind.Ability })
                        w.Use(choice.Skill, w.Target);
                    return;
                }
            }

            if (Healing.KeepsMana(this.battle, ward))
            {
                var choice = healer.Next(this.battle, Aimed.Single);
                if (w.ManaFor(choice.Skill) == 0)
                    w.Use(choice.Skill, w.Target);
                return;
            }
        }

        this.attacks.Play(w);
    }
}

/// <summary>What Wrath Combo does for a healer by itself, as it comes after installing: its controller around its simple modes.</summary>
/// <param name="prepares">With the two settings for announced hits turned on. They are off after installing.</param>
/// <param name="buttons">Somebody who presses the heal buttons at the same moments, but gets our choice from them.</param>
public sealed class OldHealer(Played job, bool prepares, IHealer? buttons = null) : SimPlayer
{
    private SimWard group = new();
    private SimBattle battle = null!;

    /// <summary>In the order in which its controller tries them. Those for several hits in a row don't matter here.</summary>
    private static readonly uint[] ForAll =
    [
        WHM.PlenaryIndulgence, WHM.Temperance, WHM.DivineCaress, WHM.Asylum, WHM.Medica2, WHM.Medica3, SCH.Expedient, SCH.Seraphism, SCH.Succor, SCH.Accession, SCH.Concitation,
        AST.CollectiveUnconscious, AST.SunSign, AST.CelestialOpposition, AST.AspectedHelios, AST.HeliosConjuction, SGE.Kerachole, SGE.Physis, SGE.Physis2, SGE.Holos, SGE.Eukrasia, SGE.EukrasianPrognosis, SGE.EukrasianPrognosis2,
    ];

    private static readonly uint[] ForTheTank =
    [
        WHM.Aquaveil, WHM.DivineBenison, SCH.Protraction, SCH.Adloquium, SCH.Manifestation, AST.Spire, AST.Bole, AST.CelestialIntersection, AST.Exaltation, SGE.Taurochole, SGE.Eukrasia, SGE.EukrasianDiagnosis,
    ];

    private readonly HashSet<uint> prepared = [];
    private readonly Dictionary<uint, double> usedAt = [];
    private int count;
    private readonly OldPlayer attacks = new(job);
    private (CustomCombo Single, CustomCombo Group) modes;
    private double hurtSince = double.NaN;

    public override object Gate => this.attacks.Gate;

    public override void Start(World w)
    {
        this.group = new();
        this.battle = new SimBattle(w);
        this.attacks.Start(w);
        this.modes = Entry.All[job].Heals!();
        this.prepared.Clear();
        this.usedAt.Clear();
        this.count = 0;
    }

    /// <summary>More skills the lower everybody's health is, each one once for a hit.</summary>
    private bool Prepare(World w)
    {
        if (w.BigHitIn <= 0)
        {
            this.prepared.Clear();
            this.count = 0;
            return false;
        }

        var many = !w.BigHitIsForAll ? 1 : w.Everybody.Average(w.HealthOf) switch { <= 0.3 => 3, <= 0.6 => 2, _ => 1 };
        if (this.count >= many)
            return false;
        foreach (var skill in w.BigHitIsForAll ? ForAll : ForTheTank)
        {
            if (this.prepared.Contains(skill) || w.Now - this.usedAt.GetValueOrDefault(skill, -99) < (w.BigHitIsForAll ? 10 : 5) || w.Fact(skill) is null)
                continue;
            if (!w.Use(skill, w.Target, w.BigHitIsForAll || skill == SGE.Eukrasia ? null : w.Friends[0], true))
                continue;
            this.usedAt[skill] = w.Now;
            if (skill != SGE.Eukrasia)
            {
                this.prepared.Add(skill);
                this.count++;
            }

            return true;
        }

        return false;
    }

    public override void Play(World w)
    {
        var ward = this.group.Look(w);
        if (!w.InFight)
        {
            this.attacks.Play(w);
            return;
        }

        Seam.World = w;
        if (prepares && this.Prepare(w))
            return;
        // One person below 70 %, less if something heals over time already, or two below 80 %.
        var isSingle = w.Everybody.Any(x => w.HealthOf(x) <= Limit(x));
        var isGroup = w.Everybody.Count(x => w.HealthOf(x) <= 0.8) >= 2;
        if (!isSingle && !isGroup)
            this.hurtSince = double.NaN;
        else if (double.IsNaN(this.hurtSince))
            this.hurtSince = w.Now;
        // It waits for a second.
        if (!(w.Now - this.hurtSince >= 1))
        {
            this.attacks.Play(w);
            return;
        }

        if (isGroup && Press(true) || !isSingle)
            return;
        Press(false);

        bool Press(bool isForAll) => buttons is null
            ? this.Press(w, isForAll ? this.modes.Group : this.modes.Single, HealButton(w, isForAll))
            : w.Knows(HealButton(w, isForAll)) && Healing.ByHand(this.battle, ward, buttons, isForAll ? Aimed.Group : Aimed.Single, SimWard.IdOf(w, w.Everybody.MinBy(w.HealthOf))) is { Choice.IsNone: false } help
              && w.Use(help.Choice.Skill, w.Target, SimWard.FriendOf(w, help.Id), true);

        double Limit(Friend? x) => w.LeftOn(x, WHM.Buffs.Regen) > 0 || w.LeftOn(x, AST.Buffs.AspectedBenefic) > 0 ? 0.6 : w.LeftOn(x, SCH.Buffs.Excogitation) > 0 ? 0.5 : 0.7;
    }

    private uint HealButton(World w, bool isGroup) => (w.Rules.Job, isGroup) switch
    {
        (Job.WHM, false) => WHM.Cure,
        (Job.WHM, true) => WHM.Medica1,
        (Job.SCH, false) => SCH.Physick,
        (Job.SCH, true) => SCH.WhisperingDawn,
        (Job.AST, false) => AST.Benefic,
        (Job.AST, true) => AST.Helios,
        (Job.SGE, false) => SGE.Diagnosis,
        (Job.BLU, false) => BLU.PomCure,
        (Job.BLU, true) => BLU.WhiteWind,
        _ => SGE.Prognosis,
    };

    private bool Press(World w, CustomCombo mode, uint button)
    {
        if (!w.Knows(button))
            return false;
        w.Other = null;
        var skill = mode.Play(button);
        var worst = w.Everybody.MinBy(w.HealthOf);
        var patient = w.Other is { } other && other.Skill == skill && other.Enemy is null ? other.Self ? null : other.Friend : worst;
        return w.Use(skill, w.Target, patient, true);
    }
}
