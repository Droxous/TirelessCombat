using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.BlueMage;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>
/// Blue Mage in patch 7.58. All spells are level 1 for the game, so here the level only tells what can have been learned:
/// a spell counts from the lowest level of an enemy or a duty that teaches it (Consolegameswiki, Blue Magic Spellbook).
/// The spells that are given for progress (totems) have no level. Those get a guess.
/// Of all these the first 24 of a list are in the active set, which is full from level 50 on.
/// </summary>
/// <param name="kind">Whose abilities are mirrored: <see cref="HasDamageMimicry"/>, <see cref="HasTankMimicry"/> or <see cref="HasHealerMimicry"/>.</param>
public sealed class BlueMageRules(uint kind = HasDamageMimicry) : JobRules(BlueMage.Facts)
{
    private const int SetSize = 24;

    /// <summary>Aetheric Mimicry has to be learned too.</summary>
    private const int MimicryFrom = 60;

    private static readonly Dictionary<uint, int> LearnedAt = new()
    {
        [WaterCannon] = 1, [Bristle] = 5, [BloodDrain] = 5, [BombToss] = 5, [IceSpikes] = 9, [StickyTongue] = 14, [MindBlast] = 16, [Eruption] = 20, [BasicInstinct] = 24,
        [Plaincracker] = 28, [FlyingSardine] = 30, [BadBreath] = 31, [MightyGuard] = 35, [WhiteWind] = 35, [TheRamsVoice] = 38, [TheLook] = 45, [DrillCannons] = 46,
        [SongOfTorment] = 50, [SharpenedKnife] = 50, [FeatherRain] = 50, [MountainBuster] = 50, [ShockStrike] = 50, [GlassDance] = 50, [SonicBoom] = 50, [MoonFlute] = 50,
        [Electrogenesis] = 50, [Devour] = 50, [OffGuard] = 50, [HighVoltage] = 50, [AquaBreath] = 50, [Glower] = 50, [PomCure] = 50, [Exuviation] = 50, [Surpanakha] = 53, [Whistle] = 56, [WhiteKnightsTour] = 57, [FrogLegs] = 59,
        [JKick] = 60, [MagicHammer] = 60, [Gobskin] = 60, [ForceField] = 60, [TripleTrident] = 64, [Tingle] = 64, [Stotram] = 67, [AetherialSpark] = 69,
        [TheRoseOfDestruction] = 70, [Nightbloom] = 70, [PhantomFlurry] = 70, [MatraMagic] = 70, [AngelsSnack] = 70, [DragonForce] = 70, [ChelonianGate] = 70, [HydroPull] = 70,
        [MustardBomb] = 70, [PeripheralSynthesis] = 70, [GoblinPunch] = 70, [Rehydration] = 70, [BeingMortal] = 73, [CandyCane] = 73, [RightRound] = 77, [Schiltron] = 77,
        [WingedReprobation] = 79, [ConvictionMarcato] = 79, [SeaShanty] = 80, [Apokalypsis] = 80, [BreathOfMagic] = 80, [MortalFlame] = 80,
    };

    /// <summary>At level 80 it is exactly what the rotation of Wrath Combo asks for, so nobody has an advantage from the set.</summary>
    private static readonly uint[] ForDamage =
    [
        SonicBoom, Electrogenesis, MoonFlute, Bristle, Whistle, Tingle, TripleTrident, Nightbloom, MatraMagic, SongOfTorment, BreathOfMagic, MortalFlame, BeingMortal, SeaShanty,
        Surpanakha, PhantomFlurry, WingedReprobation, ConvictionMarcato, TheRoseOfDestruction, JKick, ShockStrike, FeatherRain, GlassDance, SharpenedKnife,
        MagicHammer, AetherialSpark, Eruption, Devour, Plaincracker, MindBlast, BombToss, BloodDrain, AquaBreath, HighVoltage, Glower, TheRamsVoice, DrillCannons, OffGuard, WhiteKnightsTour, FlyingSardine, BasicInstinct, WaterCannon,
    ];

    private static readonly uint[] ForTanks =
    [
        MightyGuard, Devour, WhiteWind, BadBreath, ChelonianGate, DragonForce, ForceField, Schiltron, GoblinPunch, Electrogenesis, SonicBoom, Bristle, SongOfTorment, Nightbloom,
        FeatherRain, ShockStrike, JKick, SeaShanty, BeingMortal, GlassDance, RightRound, FrogLegs, StickyTongue, SharpenedKnife,
        IceSpikes, TheLook, Plaincracker, MindBlast, BombToss, BloodDrain, Eruption, OffGuard, WaterCannon,
    ];

    private static readonly uint[] ForHealers =
    [
        PomCure, WhiteWind, Stotram, Exuviation, Gobskin, AngelsSnack, Rehydration, BloodDrain, SonicBoom, Electrogenesis, SharpenedKnife, SongOfTorment, Bristle, BreathOfMagic, Nightbloom,
        FeatherRain, ShockStrike, JKick, SeaShanty, BeingMortal, MagicHammer, WingedReprobation, ConvictionMarcato, GlassDance,
        Eruption, Plaincracker, MindBlast, BombToss, FlyingSardine, WaterCannon,
    ];

    private readonly Dictionary<int, HashSet<uint>> sets = [];
    private (uint Status, uint Skill, double Potency, double Others, int Left, double Next)? channel;
    private double gate;

    public override Job Job => Job.BLU;

    public override int MaxLevel => 80;

    public override double AutoDelay => 3;

    /// <summary>A mage hardly has any strength.</summary>
    public override double AutoPotency => 3;

    /// <summary>What another spell turns into comes with it.</summary>
    public override bool IsLearned(SkillFact skill, int level) => skill.Id switch
    {
        Role.LucidDreaming or Role.Swiftcast => level >= skill.Level,
        DivineCataract => this.IsLearned(this.FactOf(ChelonianGate)!, level),
        PhantomFlurryEnd => this.IsLearned(this.FactOf(PhantomFlurry)!, level),
        StotramHeal => this.IsLearned(this.FactOf(Stotram)!, level),
        WhiteDeath => this.IsLearned(this.FactOf(ColdFog)!, level),
        _ => this.SetOf(level).Contains(skill.Id),
    };

    private HashSet<uint> SetOf(int level)
    {
        if (!this.sets.TryGetValue(level, out var set))
            this.sets[level] = set = [.. (kind switch { HasTankMimicry => ForTanks, HasHealerMimicry => ForHealers, _ => ForDamage }).Where(x => LearnedAt[x] <= level).Take(SetSize)];
        return set;
    }

    public override void Start(World w)
    {
        if (w.Level >= MimicryFrom || kind != HasDamageMimicry)
            w.Give(kind, 1e9);
    }

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        // Whoever fights alone is attacked, even where the simulator doesn't count the hits.
        Core.Jobs.Gauge.Attackers => w.EnemyHit > 0 || w is { IsAlone: true, InFight: true } ? w.Alive.Count(x => x.Distance <= 3) : 0,
        Core.Jobs.Gauge.OwnHealth => w.HealthShare,
        _ => 0,
    };

    /// <summary>Mighty Guard takes from the damage, except together with Basic Instinct.</summary>
    public override double Buffs(World w) =>
        (w.Has(HasWaxingNocturne) ? 1.5 : 1) * (w.Has(HasBasicInstinct) ? 2 : w.Has(HasMightyGuard) ? 0.6 : 1) * (w.Has(HasDamageMimicry) ? 1.05 : 1)
        * (w.Target is { } target && target.Effects.GetValueOrDefault(HasOffGuard) > w.Now ? 1.05 : 1);

    public override double CriticalBonus(World w) => w.Has(HasDamageMimicry) ? 0.2 : 0;

    public override int ManaFor(World w, uint skill) => skill switch
    {
        WaterCannon or BloodDrain or OffGuard => 100,
        SongOfTorment or MagicHammer or CandyCane or MountainBuster or ShockStrike or AetherialSpark or MatraMagic or InkJet or SaintlyBeam or AngelsSnack => 400,
        BadBreath or IceSpikes or MoonFlute or GlassDance or MortalFlame or BasicInstinct => 500,
        FeatherRain or Eruption or StickyTongue or WhiteKnightsTour or BlackKnightsTour or PerpetualRay or Devour or Quasar or JKick or TripleTrident or ColdFog or Stotram or StotramHeal or ChelonianGate
            or TheRoseOfDestruction or MustardBomb or DragonForce or HydroPull or MaledictionOfWater or BothEnds or PhantomFlurry or Nightbloom or BreathOfMagic or RubyDynamics or ForceField
            or SeaShanty or Apokalypsis or BeingMortal => 300,
        MightyGuard => 700,
        WhiteWind => 1500,
        DivineCataract or PhantomFlurryEnd or Role.LucidDreaming or Role.Swiftcast => 0,
        _ => 200,
    };

    public override double CastOf(World w, uint skill) => w.Has(Role.HasSwiftcast) ? 0 : base.CastOf(w, skill);

    public override uint CooldownOf(uint skill) => skill switch
    {
        Eruption => FeatherRain,
        MountainBuster => ShockStrike,
        Quasar => JKick,
        BothEnds => Nightbloom,
        Apokalypsis => BeingMortal,
        CandyCane => MagicHammer,
        ChelonianGate or RubyDynamics => TheRoseOfDestruction,
        AngelsSnack or DragonForce => MatraMagic,
        _ => skill,
    };

    public override uint Now(World w, uint skill) => skill switch
    {
        PhantomFlurry when w.Has(HasPhantomFlurry) => PhantomFlurryEnd,
        ChelonianGate when w.Has(HasAuspiciousTrance) => DivineCataract,
        ColdFog when w.Has(HasTouchOfFrost) => WhiteDeath,
        Stotram when kind == HasHealerMimicry => StotramHeal,
        _ => skill,
    };

    public override bool IsAllowed(World w, uint skill) => !w.Has(HasWaningNocturne) && skill switch
    {
        PhantomFlurryEnd => w.Has(HasPhantomFlurry),
        DivineCataract => w.Has(HasAuspiciousTrance),
        WhiteDeath => w.Has(HasTouchOfFrost),
        StotramHeal => kind == HasHealerMimicry,
        // Only for whoever is alone in a duty for several.
        BasicInstinct => false,
        MortalFlame => w.InFight,
        PhantomFlurry or Apokalypsis => !w.IsWalking,
        _ => true,
    };

    /// <summary>The last hit of Phantom Flurry shares its recast time with the spells.</summary>
    public override bool TakesTurn(uint skill) => skill == PhantomFlurryEnd;

    public override double Defence(World w) =>
        (w.Has(HasMightyGuard) ? 0.6 : 1) * (w.Has(HasDragonForce) ? kind == HasTankMimicry ? 0.6 : 0.8 : 1) * (w.Has(HasChelonianGate) ? 0.8 : 1) * (w.Has(HasPhysicalGuard) ? 0.5 : 1);

    /// <summary>Bad Breath: a tenth less damage, and a fifth more time between two hits. A boss can't be slowed.</summary>
    public override double Weakened(World w, Dummy enemy) => enemy.Effects.GetValueOrDefault(HasMalodorous) > w.Now ? w.IsBoss ? 0.9 : 0.9 / 1.2 : 1;

    public override double CureBonus(World w, Friend? who) => kind == HasHealerMimicry ? 1.2 : 1;

    private void Stop(World w)
    {
        w.Take(HasPhantomFlurry);
        w.Take(HasApokalypsis);
        w.Take(HasChelonianGate);
        w.Take(HasAuspiciousTrance);
        this.channel = null;
    }

    private bool waxes;

    public override void Pass(World w)
    {
        if (this.waxes && !w.Has(HasWaxingNocturne))
            w.Give(HasWaningNocturne, 15);
        this.waxes = w.Has(HasWaxingNocturne);
        if (w.IsWalking && (this.channel is not null || w.Has(HasChelonianGate)))
            this.Stop(w);
        if (this.channel is { } running && w.Now >= running.Next)
        {
            this.Tick(w, running.Skill, running.Potency, running.Others);
            this.channel = running.Left > 1 ? running with { Left = running.Left - 1, Next = running.Next + 1 } : null;
        }

        // Neither is standing around: nothing else works, or something else goes on and would end. The last hit of Phantom Flurry is free in time.
        if (w.Has(HasWaningNocturne) || w.Left(HasPhantomFlurry) > 0.6 || w.Has(HasApokalypsis) || w.Has(HasChelonianGate) && !w.Has(HasAuspiciousTrance))
            w.TurnEnd = Math.Max(w.TurnEnd, w.Now + 0.04);
    }

    /// <param name="potency">With what made the character stronger when it began. That is how the wiki describes it for Apokalypsis.</param>
    private void Tick(World w, uint skill, double potency, double others)
    {
        // The game calls Apokalypsis a spell for one, but its text says all in a line.
        var hit = w.HitBy(skill == Apokalypsis ? ConvictionMarcato : skill, w.Target).ToArray();
        foreach (var enemy in hit)
            w.Harm(enemy, enemy == w.Target ? potency : others);
    }

    public override void OnWound(World w, Friend? who)
    {
        if (who is null)
            this.OnHurt(w);
    }

    /// <summary>Whoever hits the character is hit back.</summary>
    public override void OnStruck(World w, Dummy enemy, double part)
    {
        var potency = w.Has(HasSchiltron) ? kind == HasTankMimicry ? 100 : 50 : w.Has(HasIceSpikes) ? 40 : 0;
        if (potency > 0)
            w.Harm(enemy, potency * this.Power(w));
        if (w.Has(HasColdFog))
        {
            w.Take(HasColdFog);
            w.Give(HasTouchOfFrost, 15);
        }

        if (!w.Has(HasChelonianGate) || w.Has(HasAuspiciousTrance))
            return;
        this.gate += part;
        if (this.gate >= 0.3)
            w.Give(HasAuspiciousTrance, w.Left(HasChelonianGate));
    }

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var strength = 1.0;
        var fact = this.FactOf(skill)!;
        if (skill != Surpanakha)
            w.Take(HasSurpanakhasFury);
        this.Stop(w);
        if (fact.Kind == SkillKind.Spell)
        {
            if (fact.Cast > 0)
                w.Take(Role.HasSwiftcast);
            if (DoesDamage(skill))
            {
                strength = w.Has(HasBoost) ? 1.5 : 1;
                w.Take(HasBoost);
                if (IsPhysical(skill) && w.Has(HasHarmonized))
                {
                    strength = 1.8;
                    w.Take(HasHarmonized);
                }
            }
        }

        var extra = 0;
        if (IsPhysical(skill) && w.Has(HasTingling))
        {
            extra = 100;
            w.Take(HasTingling);
        }

        // The first enemy gets all, each other one the half.
        void Hit(double potency, double others = 0.5) => w.Hit(skill, target, (potency + extra) * strength, others);
        void Burn(uint effect, double potency, double length)
        {
            foreach (var enemy in w.HitBy(skill, target).ToArray())
                w.Burn(effect, enemy, potency * strength, length);
        }

        switch (skill)
        {
            case Role.LucidDreaming:
                w.Give(Role.HasLucidDreaming, 21);
                break;
            case Role.Swiftcast:
                w.Give(Role.HasSwiftcast, 10);
                break;
            case Bristle:
                w.Take(HasHarmonized);
                w.Give(HasBoost, 30);
                break;
            case Whistle:
                w.Take(HasBoost);
                w.Give(HasHarmonized, 30);
                break;
            case MoonFlute:
                w.Give(HasWaxingNocturne, 15);
                this.waxes = true;
                break;
            case MightyGuard when w.Has(HasMightyGuard):
                w.Take(HasMightyGuard);
                break;
            case MightyGuard:
                w.Give(HasMightyGuard, 1e9);
                break;
            case OffGuard when target is not null:
                target.Effects[HasOffGuard] = w.Now + 15;
                break;
            case BadBreath:
                Burn(18, 20, 15);
                foreach (var enemy in w.HitBy(skill, target))
                    enemy.Effects[HasMalodorous] = w.Now + 15;
                break;
            case IceSpikes or Schiltron:
                w.Take(HasIceSpikes);
                w.Take(HasSchiltron);
                w.Give(skill == Schiltron ? HasSchiltron : HasIceSpikes, 15);
                break;
            case DragonForce:
                w.Give(HasDragonForce, 15);
                break;
            case ForceField:
                // One of two at random. Half of the hits are of the other kind.
                if (w.Luck.NextDouble() < 0.5)
                    w.Give(HasPhysicalGuard, 10);
                else
                    w.Give(HasMagicGuard, 10);
                break;
            case ChelonianGate:
                this.gate = 0;
                w.Give(HasChelonianGate, 10);
                break;
            case ColdFog:
                w.Give(HasColdFog, 5);
                break;
            case Devour:
                Hit(250);
                w.HealthShare = kind == HasTankMimicry ? Math.Min(1, (w.HealthShare + 0.2) / 1.2 + 0.05) : Math.Min(1, w.HealthShare + 0.05);
                break;
            case SongOfTorment:
                Hit(50);
                Burn(HasSongOfTorment, 50, 30);
                break;
            case AetherialSpark:
                Hit(50, 1);
                Burn(HasSongOfTorment, 50, 15);
                break;
            case BreathOfMagic:
                Burn(HasBreathOfMagic, 120, 60);
                break;
            case MortalFlame:
                Burn(HasMortalFlame, 40, 1e9);
                break;
            case AquaBreath:
                Hit(140);
                Burn(HasDropsy, 20, 12);
                break;
            case Nightbloom:
                Hit(400);
                Burn(HasSongOfTorment, 75, 60);
                break;
            case FeatherRain:
                Hit(220, 1);
                Burn(HasWindburn, 40, 6);
                break;
            case Eruption:
                Hit(300, 1);
                break;
            case PeripheralSynthesis:
                this.Dizzy(w, target, Hit);
                break;
            case MustardBomb:
                Hit(220);
                foreach (var enemy in w.HitBy(skill, target).Where(x => x.Effects.GetValueOrDefault(HasLightheaded) > w.Now).ToArray())
                    w.Burn(250, enemy, 50 * strength, 15);
                break;
            case HighVoltage:
                Hit(target?.Effects.GetValueOrDefault(HasDropsy) > w.Now ? 220 : 180);
                break;
            case BloodDrain:
                Hit(50);
                w.Mana = Math.Min(10000, w.Mana + 500);
                break;
            case MagicHammer or CandyCane:
                Hit(250);
                w.Mana = Math.Min(10000, w.Mana + 1000);
                break;
            case TripleTrident:
                w.Hit(skill, target, 3 * (150 + extra) * strength);
                break;
            case MatraMagic:
                Hit(kind == HasDamageMimicry && w.Has(HasDamageMimicry) ? 800 : 400);
                break;
            case WingedReprobation:
                var stacks = w.Stacks(HasWingedReprobation);
                Hit(stacks == 3 ? 400 : 300);
                if (stacks == 3)
                {
                    w.Take(HasWingedReprobation);
                    w.Give(HasWingedRedemption, 10);
                }
                else
                {
                    w.Give(HasWingedReprobation, 30, stacks + 1);
                    w.Shorten(WingedReprobation, 1000);
                }

                break;
            case ConvictionMarcato:
                Hit(w.Has(HasWingedRedemption) ? 440 : 220);
                w.Take(HasWingedRedemption);
                break;
            case Surpanakha:
                var fury = w.Stacks(HasSurpanakhasFury);
                Hit(200 * (1 + 0.5 * fury));
                w.Give(HasSurpanakhasFury, 3, Math.Min(3, fury + 1));
                break;
            case PhantomFlurry:
                w.Give(HasPhantomFlurry, 6);
                this.channel = (HasPhantomFlurry, PhantomFlurry, 200 * this.Power(w), 200 * this.Power(w), 6, w.Now + 1);
                break;
            case PhantomFlurryEnd:
                Hit(600);
                w.TurnEnd = w.Now + 2.5;
                break;
            case Apokalypsis:
                w.Give(HasApokalypsis, 10);
                this.channel = (HasApokalypsis, Apokalypsis, 140 * this.Power(w), 140 * this.Power(w), 11, w.Now + 0.01);
                break;
            case SeaShanty:
                Hit(500, 1);
                break;
            case BeingMortal:
                Hit(800);
                break;
            case DivineCataract:
                Hit(kind == HasTankMimicry ? 1000 : 500);
                break;
            case Tingle:
                Hit(100);
                w.Give(HasTingling, 15);
                break;
            case Stotram:
                Hit(140, 1);
                break;
            case RightRound:
                Hit(110, 1);
                break;
            case GoblinPunch:
                // Whoever is attacked stands in front of the enemy.
                Hit((w.Has(HasMightyGuard) ? 220 : 120) + (this.Count(w, Core.Jobs.Gauge.Attackers) > 0 ? 100 : 0));
                break;
            case WhiteWind:
                foreach (var who in w.Everybody.ToArray())
                    w.Restore(who, w.HealthShare);
                break;
            case PomCure:
                w.Cure(w.Patient, kind == HasHealerMimicry ? 500 : 100);
                break;
            case Rehydration:
                w.Cure(null, 600);
                break;
            case Exuviation or StotramHeal:
                foreach (var who in w.Everybody.ToArray())
                    w.Cure(who, kind != HasHealerMimicry ? 50 : 300);
                break;
            case AngelsSnack:
                foreach (var who in w.Everybody.ToArray())
                {
                    w.Cure(who, 400);
                    if (kind == HasHealerMimicry)
                        w.Regrow(who, HasAngelsSnack, 200, 15);
                }

                break;
            case Gobskin:
                foreach (var who in w.Everybody.ToArray())
                    w.Shield(who, HasGobskin, kind == HasHealerMimicry ? 250 : 100, 30, this.CureBonus(w, who));
                break;
            case StickyTongue or FrogLegs or BasicInstinct:
                break;
            default:
                Hit(Plain[skill]);
                break;
        }
    }

    private static readonly Dictionary<uint, double> Plain = new()
    {
        [WaterCannon] = 200, [SonicBoom] = 210, [SharpenedKnife] = 220, [Electrogenesis] = 220, [Plaincracker] = 220, [MindBlast] = 200, [BombToss] = 200, [Glower] = 220, [TheRamsVoice] = 220,
        [TheLook] = 220, [DrillCannons] = 200, [FlyingSardine] = 10, [WhiteKnightsTour] = 200, [HydroPull] = 220, [TheRoseOfDestruction] = 400, [MountainBuster] = 400, [ShockStrike] = 400, [GlassDance] = 350,
        [JKick] = 300, [WhiteDeath] = 400, [FlameThrower] = 220, [AlpineDraft] = 220, [Northerlies] = 220, [Kaltstrahl] = 220, [Blaze] = 220, [DeepClean] = 220, [Quasar] = 300,
    };

    /// <summary>Works on each enemy three times, shorter each time. A boss can't be made dizzy.</summary>
    private void Dizzy(World w, Dummy? target, Action<double, double> hit)
    {
        var isNew = !w.IsBoss && target is not null && target.Effects.GetValueOrDefault(HasLightheaded) <= w.Now && this.dizzy.GetValueOrDefault(target) < 3;
        hit(isNew ? 400 : 220, 0.5);
        if (w.IsBoss)
            return;
        foreach (var enemy in w.HitBy(PeripheralSynthesis, target))
        {
            var times = this.dizzy.GetValueOrDefault(enemy);
            if (times < 3)
                enemy.Effects[HasLightheaded] = w.Now + 5 / Math.Pow(2, times);
            this.dizzy[enemy] = times + 1;
        }
    }

    private readonly Dictionary<Dummy, int> dizzy = [];

    private static bool DoesDamage(uint skill) => skill is not (Bristle or Whistle or MoonFlute or MightyGuard or OffGuard or IceSpikes or Schiltron or DragonForce or ForceField or ChelonianGate or ColdFog
        or WhiteWind or PomCure or Rehydration or Exuviation or StotramHeal or AngelsSnack or Gobskin or BasicInstinct or FrogLegs or StickyTongue);

    private static bool IsPhysical(uint skill) => skill is FlyingFrenzy or DrillCannons or SharpenedKnife or FourTonzeWeight or FireAngon or Kaltstrahl or AbyssalTransfixion or TripleTrident
        or PeripheralSynthesis or GoblinPunch or RightRound or RubyDynamics or WingedReprobation or DeepClean or FlyingSardine or RevengeBlast;
}
