using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Dancer;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Dancer in patch 7.58, without what it does for its partner and what the partner does for it.</summary>
public sealed class DancerRules() : JobRules(Dancer.Facts)
{
    /// <summary>What the enemies behind the first one get.</summary>
    private const double Others = 0.4;

    private int feathers;
    private int esprit;
    private int danced;
    private uint[] steps = [];

    public override Job Job => Job.DNC;

    public override double AutoDelay => 3.12;

    public override double AutoPotency => 80;

    public override double AutoRange => 25;

    private uint NextStep => this.danced < this.steps.Length ? this.steps[this.danced] : 0;

    private static bool IsDancing(World w) => w.Has(DancesStandard) || w.Has(DancesTechnical);

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Feathers => this.feathers,
        Core.Jobs.Gauge.Esprit => this.esprit,
        Core.Jobs.Gauge.DanceSteps => IsDancing(w) ? this.danced : 0,
        Core.Jobs.Gauge.NextStep => IsDancing(w) ? this.NextStep : 0,
        _ => 0,
    };

    public override object Gauge(World w) => new DNCGauge
    {
        Feathers = (byte)this.feathers,
        Esprit = (byte)this.esprit,
        CompletedSteps = (byte)(IsDancing(w) ? this.danced : 0),
        Steps = this.steps,
        NextStep = this.NextStep,
        IsDancing = IsDancing(w),
    };

    public override uint CooldownOf(uint skill) => skill == FinishingMove ? StandardStep : skill;

    public override double RecastOf(World w, uint skill) => skill == ShieldSamba && w.Level >= 88 ? 90 : base.RecastOf(w, skill);

    public override double TurnOf(World w, uint skill) => skill switch
    {
        Emboite or Entrechat or Jete or Pirouette => 1,
        StandardStep or TechnicalStep or (>= StandardFinish and <= TechnicalFinish) or (>= SingleStandardFinish and <= QuadrupleTechnicalFinish) => 1.5,
        _ => base.TurnOf(w, skill),
    };

    public override uint Now(World w, uint skill) => skill switch
    {
        StandardStep or StandardFinish or SingleStandardFinish or DoubleStandardFinish when w.Has(DancesStandard) => this.danced switch { 0 => StandardFinish, 1 => SingleStandardFinish, _ => DoubleStandardFinish },
        StandardStep when w.Has(HasFinishingMoveReady) => FinishingMove,
        TechnicalStep or TechnicalFinish or (>= SingleTechnicalFinish and <= QuadrupleTechnicalFinish) when w.Has(DancesTechnical) =>
            this.danced == 0 ? TechnicalFinish : SingleTechnicalFinish + (uint)this.danced - 1,
        TechnicalFinish when w.Has(HasFlourishingFinish) => Tillana,
        SaberDance when w.Has(HasDawnReady) && this.esprit >= 50 => DanceOfTheDawn,
        _ => skill,
    };

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        Emboite or Entrechat or Jete or Pirouette => IsDancing(w) && skill == this.NextStep,
        StandardFinish or SingleStandardFinish or DoubleStandardFinish => w.Has(DancesStandard),
        TechnicalFinish or (>= SingleTechnicalFinish and <= QuadrupleTechnicalFinish) => w.Has(DancesTechnical),
        CuringWaltz or ShieldSamba => true,
        _ when IsDancing(w) => false,
        ReverseCascade or RisingWindmill => w.Has(HasSilkenSymmetry) || w.Has(HasFlourishingSymmetry),
        Fountainfall or Bloodshower => w.Has(HasSilkenFlow) || w.Has(HasFlourishingFlow),
        FanDance or FanDance2 => this.feathers > 0,
        FanDance3 => w.Has(HasThreefoldFan),
        FanDance4 => w.Has(HasFourfoldFan),
        Flourish => w.InFight,
        SaberDance => this.esprit >= 50,
        DanceOfTheDawn => this.esprit >= 50 && w.Has(HasDawnReady),
        Tillana => w.Has(HasFlourishingFinish),
        StarfallDance => w.Has(HasFlourishingStarfall),
        LastDance => w.Has(HasLastDanceReady),
        FinishingMove => w.Has(HasFinishingMoveReady),
        _ => true,
    };

    // Devilment also gives 20 % more direct hits, and each of them does a quarter more.
    public override double Buffs(World w) => (w.Has(HasStandardFinish) ? 1.05 : 1) * (w.Has(HasTechnicalFinish) ? 1.05 : 1) * (w.Has(HasDevilment) ? 1.05 : 1);

    public override double CriticalBonus(World w) => w.Has(HasDevilment) ? 0.2 : 0;

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        // Trait at level 94.
        var isStrong = level >= 94;
        switch (skill)
        {
            case Cascade or Windmill:
                w.Hit(skill, target, skill == Windmill ? 120 : isStrong ? 220 : 200);
                this.Fill(w, 5);
                if (w.Luck.NextDouble() < 0.5)
                    w.Give(HasSilkenSymmetry, 30);
                w.SetCombo(skill);
                break;
            case Fountain or Bladeshower:
                var isCombo = w.Combo == (skill == Fountain ? Cascade : Windmill);
                w.Hit(skill, target, skill == Fountain ? isCombo ? isStrong ? 280 : 260 : isStrong ? 120 : 100 : isCombo ? 160 : 100);
                this.Fill(w, 5);
                if (isCombo && w.Luck.NextDouble() < 0.5)
                    w.Give(HasSilkenFlow, 30);
                w.Combo = 0;
                break;
            case ReverseCascade or RisingWindmill:
                w.Hit(skill, target, skill == RisingWindmill ? 160 : isStrong ? 280 : 260);
                this.Unlocked(w, HasSilkenSymmetry, HasFlourishingSymmetry);
                break;
            case Fountainfall or Bloodshower:
                w.Hit(skill, target, skill == Bloodshower ? 200 : isStrong ? 340 : 320);
                this.Unlocked(w, HasSilkenFlow, HasFlourishingFlow);
                break;

            case StandardStep:
                this.Begin(w, DancesStandard, 2);
                break;
            case TechnicalStep:
                this.Begin(w, DancesTechnical, 4);
                break;
            case Emboite or Entrechat or Jete or Pirouette:
                this.danced++;
                break;
            case StandardFinish or SingleStandardFinish or DoubleStandardFinish:
                w.Take(DancesStandard);
                w.Hit(skill, target, skill switch { StandardFinish => 360, SingleStandardFinish => 540, _ => isStrong ? 850 : 800 }, Others);
                if (skill == DoubleStandardFinish)
                    w.Give(HasStandardFinish, 60);
                if (level >= 92)
                    w.Give(HasLastDanceReady, 30);
                break;
            case FinishingMove:
                w.Take(HasFinishingMoveReady);
                w.Hit(skill, target, 850, Others);
                w.Give(HasStandardFinish, 60);
                w.Give(HasLastDanceReady, 30);
                break;
            case TechnicalFinish or (>= SingleTechnicalFinish and <= QuadrupleTechnicalFinish):
                w.Take(DancesTechnical);
                w.Hit(skill, target, skill switch { TechnicalFinish => 350, SingleTechnicalFinish => 540, DoubleTechnicalFinish => 720, TripleTechnicalFinish => 900, _ => isStrong ? 1300 : 1200 }, Others);
                if (skill == QuadrupleTechnicalFinish)
                    w.Give(HasTechnicalFinish, 20);
                if (level >= 82)
                    w.Give(HasFlourishingFinish, 30);
                if (level >= 100)
                    w.Give(HasDawnReady, 30);
                break;

            case Tillana:
                w.Take(HasFlourishingFinish);
                w.Hit(skill, target, 600, Others);
                this.esprit = Math.Min(100, this.esprit + 50);
                break;
            case SaberDance:
                this.esprit -= 50;
                w.Hit(skill, target, isStrong ? 540 : 500, Others);
                break;
            case DanceOfTheDawn:
                this.esprit -= 50;
                w.Take(HasDawnReady);
                w.Hit(skill, target, 1000, Others);
                break;
            case LastDance:
                w.Take(HasLastDanceReady);
                w.Hit(skill, target, 540, Others);
                break;
            case StarfallDance:
                w.Take(HasFlourishingStarfall);
                // It can't be more critical than always, so Devilment makes it stronger instead.
                w.Hit(skill, target, 600, 0.25, this.Certain(w) * (1 + this.CriticalBonus(w) * (CriticalStrength(level) - 1)));
                break;

            case FanDance or FanDance2:
                this.feathers--;
                w.Hit(skill, target, skill == FanDance2 ? 100 : isStrong ? 180 : 150);
                if (level >= 66 && w.Luck.NextDouble() < 0.5)
                    w.Give(HasThreefoldFan, 30);
                break;
            case FanDance3:
                w.Take(HasThreefoldFan);
                w.Hit(skill, target, isStrong ? 220 : 200, Others);
                break;
            case FanDance4:
                w.Take(HasFourfoldFan);
                w.Hit(skill, target, isStrong ? 460 : 300, Others);
                break;
            case Devilment:
                w.Give(HasDevilment, 20);
                if (level >= 90)
                    w.Give(HasFlourishingStarfall, 20);
                break;
            case Flourish:
                w.Give(HasFlourishingSymmetry, 30);
                w.Give(HasFlourishingFlow, 30);
                w.Give(HasThreefoldFan, 30);
                if (level >= 86)
                    w.Give(HasFourfoldFan, 30);
                if (level >= 96)
                    w.Give(HasFinishingMoveReady, 30);
                break;
            case ShieldSamba:
                w.Give(HasShieldSamba, 15);
                break;
            case CuringWaltz:
                w.Heal(0.1);
                break;
        }
    }

    private void Begin(World w, uint dance, int count)
    {
        uint[] all = [Emboite, Entrechat, Jete, Pirouette];
        w.Luck.Shuffle(all);
        this.steps = all[..count];
        this.danced = 0;
        w.Give(dance, 15);
    }

    /// <summary>The effect of the combo goes before the one of Flourish.</summary>
    private void Unlocked(World w, uint silken, uint flourishing)
    {
        w.Take(w.Has(silken) ? silken : flourishing);
        this.Fill(w, w.Level >= 84 ? 10 : 5);
        if (w.Level >= 30 && w.Luck.NextDouble() < 0.5)
            this.feathers = Math.Min(4, this.feathers + 1);
    }

    private void Fill(World w, int amount)
    {
        // Esprit comes with both finishes.
        if (w.Level >= 76 && (w.Has(HasStandardFinish) || w.Has(HasTechnicalFinish)))
            this.esprit = Math.Min(100, this.esprit + amount);
    }
}
