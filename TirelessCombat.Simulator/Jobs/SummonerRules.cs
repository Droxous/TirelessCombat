using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Summoner;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Arcanist and Summoner in patch 7.58. Carbuncle is always there.</summary>
public sealed class SummonerRules() : JobRules(Summoner.Facts)
{
    private enum Kind
    {
        None,
        Fire,
        Earth,
        Wind,
    }

    private enum Demi
    {
        Bahamut,
        Phoenix,
        Solar,
    }

    /// <summary>The storm that Slipstream leaves behind.</summary>
    private const uint Storm = 2706;

    /// <summary>A little more than in the text, as in the game: six spells fit in.</summary>
    private const double TranceLength = 15.2;

    private double tranceEnd;
    private double attunementEnd;
    private Kind attunement;
    private int stacks;
    private int flow;
    private int cycle;
    private bool wasInTrance;
    private bool hasRuby;
    private bool hasTopaz;
    private bool hasEmerald;
    private double nextWave;
    private Dummy? attacked;

    public override Job Job => Job.SMN;

    public override bool HasPet => true;

    public override double AutoDelay => 3;

    /// <summary>Hardly anything, and only next to the enemy.</summary>
    public override double AutoPotency => 0;

    public override double AutoRange => 25;

    private double Trance(World w) => Math.Max(0, this.tranceEnd - w.Now);

    private bool IsInTrance(World w) => this.tranceEnd > w.Now;

    /// <summary>The one that is there, or else the next one.</summary>
    private Demi Current(World w) => w.Level >= 100
        ? (this.cycle % 4) switch { 1 => Demi.Bahamut, 3 => Demi.Phoenix, _ => Demi.Solar }
        : w.Level >= 80 && this.cycle % 2 == 1 ? Demi.Phoenix : Demi.Bahamut;

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Helper => 1,
        Core.Jobs.Gauge.Trance => this.Trance(w),
        Core.Jobs.Gauge.Aetherflow => this.flow,
        Core.Jobs.Gauge.Attunement => this.stacks,
        Core.Jobs.Gauge.Ruby => this.hasRuby ? 1 : 0,
        Core.Jobs.Gauge.Topaz => this.hasTopaz ? 1 : 0,
        Core.Jobs.Gauge.Emerald => this.hasEmerald ? 1 : 0,
        _ => 0,
    };

    public override object Gauge(World w)
    {
        var attuned = (ushort)(this.stacks > 0 ? Math.Max(0, this.attunementEnd - w.Now) * 1000 : 0);
        var demi = this.Current(w);
        return new SMNGauge
        {
            SummonTimerRemaining = (ushort)(this.IsInTrance(w) ? this.Trance(w) * 1000 : attuned),
            AttunementTimerRemaining = attuned,
            AttunmentTimerRemaining = attuned,
            ReturnSummon = SummonPet.Carbuncle,
            Attunement = (byte)this.stacks,
            AttunementCount = (byte)this.stacks,
            AttunementType = (SummonAttunement)(int)this.attunement,
            AetherFlags = (AetherFlags)(this.flow + (demi == Demi.Phoenix ? 4 : demi == Demi.Solar ? this.cycle % 4 == 0 ? 8 : 12 : 0)),
            IsBahamutReady = demi == Demi.Bahamut,
            IsPhoenixReady = demi == Demi.Phoenix,
            IsIfritReady = this.hasRuby,
            IsTitanReady = this.hasTopaz,
            IsGarudaReady = this.hasEmerald,
            IsIfritAttuned = this.attunement == Kind.Fire,
            IsTitanAttuned = this.attunement == Kind.Earth,
            IsGarudaAttuned = this.attunement == Kind.Wind,
            HasAetherflowStacks = this.flow > 0,
            AetherflowStacks = (byte)this.flow,
        };
    }

    public override int Charges(uint skill, int level) => skill == RadiantAegis && level >= 88 ? 2 : 1;

    public override uint CooldownOf(uint skill) => skill switch
    {
        DreadwyrmTrance or SummonBahamut or SummonPhoenix or SummonSolarBahamut => Aethercharge,
        EnkindlePhoenix or EnkindleSolarBahamut => EnkindleBahamut,
        Rekindle or Sunflare => Deathflare,
        EnergySiphon => EnergyDrain,
        Necrotize => Fester,
        _ => skill,
    };

    public override double TurnOf(World w, uint skill) => Math.Max(base.TurnOf(w, skill), this.CastOf(w, skill) + 0.1);

    public override double CastOf(World w, uint skill) => w.Has(Role.HasSwiftcast) ? 0 : base.CastOf(w, skill);

    public override int ManaFor(World w, uint skill) => skill switch
    {
        Ruin or Ruin2 or Ruin3 or Outburst or Tridisaster or AstralImpulse or AstralFlare or FountainOfFire or BrandOfPurgatory or UmbralImpulse or UmbralFlare => 300,
        Ruin4 or SummonCarbuncle => 400,
        _ => 0,
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        var demi = this.Current(w);
        var hasDemi = this.IsInTrance(w) && level >= 58;
        switch (skill)
        {
            case Ruin or Ruin2 or Ruin3:
                if (hasDemi)
                    return demi switch { Demi.Bahamut => AstralImpulse, Demi.Phoenix => FountainOfFire, _ => UmbralImpulse };
                return level >= 54 ? Ruin3 : level >= 30 ? Ruin2 : Ruin;
            case Outburst or Tridisaster:
                if (hasDemi)
                    return demi switch { Demi.Bahamut => AstralFlare, Demi.Phoenix => BrandOfPurgatory, _ => UmbralFlare };
                return level >= 74 ? Tridisaster : Outburst;
            case Aethercharge or DreadwyrmTrance or SummonBahamut or SummonPhoenix or SummonSolarBahamut:
                if (level < 70)
                    return level >= 58 ? DreadwyrmTrance : Aethercharge;
                return demi switch { Demi.Bahamut => SummonBahamut, Demi.Phoenix => SummonPhoenix, _ => SummonSolarBahamut };
            case EnkindleBahamut or EnkindlePhoenix or EnkindleSolarBahamut:
                return !hasDemi ? EnkindleBahamut : demi switch { Demi.Bahamut => EnkindleBahamut, Demi.Phoenix => EnkindlePhoenix, _ => EnkindleSolarBahamut };
            case Fester or Necrotize:
                return level >= 92 ? Necrotize : Fester;
            case SummonRuby or SummonIfrit or SummonIfrit2:
                return level >= 90 ? SummonIfrit2 : level >= 30 ? SummonIfrit : SummonRuby;
            case SummonTopaz or SummonTitan or SummonTitan2:
                return level >= 90 ? SummonTitan2 : level >= 35 ? SummonTitan : SummonTopaz;
            case SummonEmerald or SummonGaruda or SummonGaruda2:
                return level >= 90 ? SummonGaruda2 : level >= 45 ? SummonGaruda : SummonEmerald;
            case AstralFlow:
                if (hasDemi && level >= 60)
                    return demi switch { Demi.Bahamut => Deathflare, Demi.Phoenix => Rekindle, _ => Sunflare };
                return w.Has(HasTitansFavor) ? MountainBuster : w.Has(HasGarudasFavor) ? Slipstream : w.Has(HasIfritsFavor) ? CrimsonCyclone : w.Has(HasCrimsonStrikeReady) ? CrimsonStrike : AstralFlow;
            case Gemshine:
                return this.attunement switch
                {
                    Kind.Fire => level >= 72 ? RubyRite : level >= 54 ? RubyRuin3 : level >= 30 ? RubyRuin2 : RubyRuin,
                    Kind.Earth => level >= 72 ? TopazRite : level >= 54 ? TopazRuin3 : level >= 30 ? TopazRuin2 : TopazRuin,
                    Kind.Wind => level >= 72 ? EmeraldRite : level >= 54 ? EmeraldRuin3 : level >= 30 ? EmeraldRuin2 : EmeraldRuin,
                    _ => Gemshine,
                };
            case PreciousBrilliance:
                return this.attunement switch
                {
                    Kind.Fire => level >= 82 ? RubyCatastrophe : level >= 74 ? RubyDisaster : RubyOutburst,
                    Kind.Earth => level >= 82 ? TopazCatastrophe : level >= 74 ? TopazDisaster : TopazOutburst,
                    Kind.Wind => level >= 82 ? EmeraldCatastrophe : level >= 74 ? EmeraldDisaster : EmeraldOutburst,
                    _ => PreciousBrilliance,
                };
            default:
                return skill;
        }
    }

    private static Kind KindOf(uint skill) => skill switch
    {
        RubyRuin or RubyRuin2 or RubyRuin3 or RubyRite or RubyOutburst or RubyDisaster or RubyCatastrophe => Kind.Fire,
        TopazRuin or TopazRuin2 or TopazRuin3 or TopazRite or TopazOutburst or TopazDisaster or TopazCatastrophe => Kind.Earth,
        EmeraldRuin or EmeraldRuin2 or EmeraldRuin3 or EmeraldRite or EmeraldOutburst or EmeraldDisaster or EmeraldCatastrophe => Kind.Wind,
        _ => Kind.None,
    };

    public override bool IsAllowed(World w, uint skill)
    {
        if (KindOf(skill) is var kind and not Kind.None)
            return this.stacks > 0 && this.attunement == kind && (skill == this.Now(w, Gemshine) || skill == this.Now(w, PreciousBrilliance));
        var isIn = this.IsInTrance(w);
        return skill switch
        {
            Aethercharge or DreadwyrmTrance => w.InFight,
            SummonRuby or SummonIfrit or SummonIfrit2 => this.hasRuby && !isIn,
            SummonTopaz or SummonTitan or SummonTitan2 => this.hasTopaz && !isIn,
            SummonEmerald or SummonGaruda or SummonGaruda2 => this.hasEmerald && !isIn,
            EnkindleBahamut or EnkindlePhoenix or EnkindleSolarBahamut => isIn,
            Deathflare or Sunflare or Rekindle => isIn && this.Now(w, AstralFlow) == skill,
            Fester or Necrotize or Painflare => this.flow > 0,
            Ruin4 => w.Has(HasFurtherRuin),
            CrimsonCyclone => w.Has(HasIfritsFavor),
            CrimsonStrike => w.Has(HasCrimsonStrikeReady),
            MountainBuster => w.Has(HasTitansFavor),
            Slipstream => w.Has(HasGarudasFavor),
            SearingFlash => w.Has(HasRubysGlimmer),
            LuxSolaris => w.Has(HasRefulgentLux),
            _ => true,
        };
    }

    public override double Buffs(World w) => w.Has(HasSearingLight) ? 1.05 : 1;

    public override void Pass(World w)
    {
        if (this.wasInTrance && !this.IsInTrance(w))
        {
            this.wasInTrance = false;
            this.cycle++;
        }

        if (this.attunementEnd <= w.Now)
            this.EndAttunement();
        if (w.Level >= 70 && this.IsInTrance(w) && w.Now >= this.nextWave && this.attacked is { IsAlive: true } enemy)
        {
            this.nextWave = w.Now + 3;
            this.Order(w, enemy, this.Current(w) == Demi.Solar ? 160 : 150);
        }
    }

    private void EndAttunement()
    {
        this.stacks = 0;
        this.attunement = Kind.None;
    }

    /// <summary>The helpers hit as strongly as the character, also with Searing Light.</summary>
    private void Order(World w, Dummy? target, double potency, double others = 0)
    {
        if (target is null)
            return;
        var near = others > 0 ? w.Alive.Where(x => x != target && Math.Abs(x.Distance - target.Distance) <= 5).ToArray() : [];
        w.Strike(target, potency * this.Buffs(w));
        foreach (var enemy in near)
            w.Strike(enemy, potency * others * this.Buffs(w));
    }

    private void StartTrance(World w)
    {
        this.tranceEnd = w.Now + TranceLength;
        this.wasInTrance = true;
        this.nextWave = w.Now + 1;
        this.attacked = null;
        this.hasRuby = true;
        this.hasTopaz = w.Level >= 15;
        this.hasEmerald = w.Level >= 22;
        this.EndAttunement();
        this.TakeFavors(w);
        if (this.Current(w) == Demi.Solar)
            w.Give(HasRefulgentLux, 30);
    }

    private void TakeFavors(World w)
    {
        w.Take(HasIfritsFavor);
        w.Take(HasTitansFavor);
        w.Take(HasGarudasFavor);
        w.Take(HasCrimsonStrikeReady);
    }

    private void Summon(World w, Dummy? target, Kind kind)
    {
        var level = w.Level;
        this.TakeFavors(w);
        this.attunement = kind;
        this.attunementEnd = w.Now + 30;
        this.stacks = kind == Kind.Fire ? 2 : 4;
        var isGrown = level >= kind switch { Kind.Fire => 30, Kind.Earth => 35, _ => 45 };
        this.Order(w, target, !isGrown ? 400 : level >= 94 ? 800 : level >= 90 ? 750 : level >= 50 ? 600 : 500, isGrown && level >= 50 ? 0.5 : 0);
        if (level >= 86 && kind == Kind.Fire)
            w.Give(HasIfritsFavor, 60);
        if (level >= 86 && kind == Kind.Wind)
            w.Give(HasGarudasFavor, 60);
    }

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var isMaster = level >= 94;
        if (this.FactOf(skill)!.Cast > 0)
            w.Take(Role.HasSwiftcast);
        // Aethercharge itself makes the plain ones stronger.
        var isCharged = this.IsInTrance(w);
        if (KindOf(skill) is not Kind.None)
        {
            w.Hit(skill, target, skill switch
            {
                RubyRuin => 340,
                RubyRuin2 => 380,
                RubyRuin3 => 410,
                RubyRite => isMaster ? 620 : level >= 84 ? 510 : 480,
                TopazRuin => 240,
                TopazRuin2 => 270,
                TopazRuin3 => 300,
                TopazRite => isMaster ? 340 : level >= 84 ? 330 : 320,
                EmeraldRuin => 160,
                EmeraldRuin2 => 170,
                EmeraldRuin3 => 180,
                EmeraldRite => isMaster ? 280 : level >= 84 ? 230 : 220,
                RubyOutburst => 160,
                RubyDisaster => 190,
                RubyCatastrophe => 210,
                TopazOutburst => 110,
                TopazDisaster => 130,
                TopazCatastrophe => 140,
                EmeraldOutburst => 70,
                EmeraldDisaster => 90,
                _ => 100,
            });
            if (level >= 86 && this.attunement == Kind.Earth)
                w.Give(HasTitansFavor, 60);
            if (--this.stacks <= 0)
                this.EndAttunement();
            return;
        }

        switch (skill)
        {
            case Role.Swiftcast:
                w.Give(Role.HasSwiftcast, 10);
                break;
            case Role.LucidDreaming:
                w.Give(Role.HasLucidDreaming, 21);
                break;
            case SummonCarbuncle or Rekindle:
                break;
            case LuxSolaris:
                w.Take(HasRefulgentLux);
                break;
            case RadiantAegis:
                w.Guard(0.2, 30);
                break;
            case Aethercharge or DreadwyrmTrance or SummonBahamut or SummonPhoenix or SummonSolarBahamut:
                this.StartTrance(w);
                break;
            case SummonRuby or SummonIfrit or SummonIfrit2:
                this.hasRuby = false;
                this.Summon(w, target, Kind.Fire);
                break;
            case SummonTopaz or SummonTitan or SummonTitan2:
                this.hasTopaz = false;
                this.Summon(w, target, Kind.Earth);
                break;
            case SummonEmerald or SummonGaruda or SummonGaruda2:
                this.hasEmerald = false;
                this.Summon(w, target, Kind.Wind);
                break;
            case Ruin or Ruin2 or Ruin3:
                w.Hit(skill, target, (skill switch { Ruin => 240, Ruin2 => 270, _ => isMaster ? 400 : level >= 84 ? 310 : 300 }) + (isCharged ? 50 : 0));
                break;
            case Outburst or Tridisaster:
                w.Hit(skill, target, (skill == Outburst ? 100 : 120) + (isCharged ? 20 : 0));
                break;
            case AstralImpulse:
                w.Hit(skill, target, isMaster ? 500 : 440);
                this.attacked = target;
                break;
            case FountainOfFire:
                w.Hit(skill, target, isMaster ? 580 : 540);
                this.attacked = target;
                break;
            case UmbralImpulse:
                w.Hit(skill, target, 640);
                this.attacked = target;
                break;
            case AstralFlare:
                w.Hit(skill, target, 180);
                this.attacked = target;
                break;
            case BrandOfPurgatory:
                w.Hit(skill, target, 240);
                this.attacked = target;
                break;
            case UmbralFlare:
                w.Hit(skill, target, 300);
                this.attacked = target;
                break;
            case Ruin4:
                w.Hit(skill, target, isMaster ? 520 : 430, 0.4);
                w.Take(HasFurtherRuin);
                break;
            case EnkindleBahamut or EnkindlePhoenix:
                this.Order(w, target, 1300, 0.5);
                break;
            case EnkindleSolarBahamut:
                this.Order(w, target, 1500, 0.5);
                break;
            case Deathflare:
                w.Hit(skill, target, 500, 0.5);
                break;
            case Sunflare:
                w.Hit(skill, target, 1000, 0.5);
                break;
            case EnergyDrain or EnergySiphon:
                w.Hit(skill, target, skill == EnergyDrain ? 200 : 100);
                this.flow = 2;
                if (level >= 62)
                    w.Give(HasFurtherRuin, 60);
                break;
            case Fester:
                w.Hit(skill, target, 340);
                this.flow--;
                break;
            case Necrotize:
                w.Hit(skill, target, 500);
                this.flow--;
                break;
            case Painflare:
                w.Hit(skill, target, 220);
                this.flow--;
                break;
            case SearingLight:
                w.Give(HasSearingLight, 20);
                if (level >= 96)
                    w.Give(HasRubysGlimmer, 30);
                break;
            case SearingFlash:
                w.Hit(skill, target, 700);
                w.Take(HasRubysGlimmer);
                break;
            case CrimsonCyclone:
                w.Hit(skill, target, isMaster ? 560 : 430, 0.4);
                w.Take(HasIfritsFavor);
                w.Give(HasCrimsonStrikeReady, 30);
                break;
            case CrimsonStrike:
                w.Hit(skill, target, isMaster ? 560 : 430, 0.4);
                w.Take(HasCrimsonStrikeReady);
                break;
            case MountainBuster:
                w.Hit(skill, target, isMaster ? 160 : 150, 0.4);
                w.Take(HasTitansFavor);
                break;
            case Slipstream:
                w.Hit(skill, target, isMaster ? 520 : 430, 0.4);
                w.Take(HasGarudasFavor);
                foreach (var enemy in w.HitBy(skill, target).ToArray())
                    w.Burn(Storm, enemy, 30, 15);
                break;
            default:
                throw new InvalidOperationException($"{skill}");
        }
    }
}
