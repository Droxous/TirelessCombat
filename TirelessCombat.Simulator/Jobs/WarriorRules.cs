using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Warrior;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Marauder and Warrior in patch 7.58.</summary>
public sealed class WarriorRules() : TankRules(Warrior.Facts)
{
    public int Beast;

    public override Job Job => Job.WAR;

    public override double AutoDelay => 3.36;

    public override double Count(World w, Gauge gauge) => gauge == Core.Jobs.Gauge.Beast ? this.Beast : 0;

    public override object Gauge(World w) => new WARGauge { BeastGauge = (byte)this.Beast };

    public override int Charges(uint skill, int level) => skill == Onslaught ? level >= 88 ? 3 : 2 : base.Charges(skill, level);

    public override uint CooldownOf(uint skill) => skill switch
    {
        InnerRelease => Berserk,
        Orogeny => Upheaval,
        Damnation => Vengeance,
        Bloodwhetting or NascentFlash => RawIntuition,
        _ => skill,
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        var isChaos = w.Has(HasNascentChaos) && this.Beast >= 50;
        return skill switch
        {
            InnerBeast or FellCleave or InnerChaos => isChaos && level >= 80 ? InnerChaos : level >= 54 ? FellCleave : InnerBeast,
            SteelCyclone or Decimate or ChaoticCyclone => isChaos && level >= 72 ? ChaoticCyclone : level >= 60 ? Decimate : SteelCyclone,
            Berserk or InnerRelease or PrimalWrath => w.Has(HasWrathful) ? PrimalWrath : level >= 70 ? InnerRelease : Berserk,
            PrimalRend or PrimalRuination => w.Has(HasPrimalRuinationReady) ? PrimalRuination : PrimalRend,
            Vengeance or Damnation => level >= 92 ? Damnation : Vengeance,
            RawIntuition or Bloodwhetting => level >= 82 ? Bloodwhetting : RawIntuition,
            _ => skill,
        };
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        InnerBeast or SteelCyclone or FellCleave or Decimate => this.Beast >= 50 || w.Has(HasInnerRelease),
        InnerChaos or ChaoticCyclone => this.Beast >= 50 && w.Has(HasNascentChaos),
        PrimalRend => w.Has(HasPrimalRendReady),
        PrimalRuination => w.Has(HasPrimalRuinationReady),
        PrimalWrath => w.Has(HasWrathful),
        Infuriate => w.InFight,
        _ => true,
    };

    public override double LockOf(uint skill) => skill == PrimalRend ? 1.2 : 0.6;

    public override double Buffs(World w) => w.Has(HasSurgingTempest) ? 1.1 : 1;

    protected override double Guarded(World w)
    {
        var part = 1.0;
        part *= w.Has(HasVengeance) ? 0.7 : 1;
        part *= w.Has(HasDamnation) ? 0.6 : 1;
        part *= w.Has(HasRawIntuition) || w.Has(HasBloodwhetting) ? 0.9 : 1;
        part *= w.Has(HasStemTheFlow) ? 0.9 : 1;
        part *= w.Has(HasThrillOfBattle) ? 1 / 1.2 : 1;
        return part;
    }

    public override bool CannotDie(World w) => w.Has(HasHolmgang);

    private bool hadThrill;
    private double nextCure;

    public override void Pass(World w)
    {
        if (this.hadThrill && !w.Has(HasThrillOfBattle))
            w.HealthShare = Math.Min(1, w.HealthShare * 1.2);
        this.hadThrill = w.Has(HasThrillOfBattle);
        if (w.Now < this.nextCure)
            return;
        this.nextCure = w.Now + 3;
        if (w.Has(HasEquilibrium))
            w.Heal(Cured(200));
    }

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var last = w.Combo;
        var isWeaponskill = this.FactOf(skill)!.Kind == SkillKind.Weaponskill;
        var first = level >= 84;
        var second = level >= 94;
        var factor = 1.0;
        var hit = isWeaponskill ? w.HitBy(skill, target).Count() : 0;
        if (skill is InnerChaos or ChaoticCyclone or PrimalRend or PrimalRuination)
        {
            factor = this.Certain(w);
        }
        else if (isWeaponskill && w.Has(HasBerserk))
        {
            factor = this.Certain(w);
            w.TakeOne(HasBerserk);
        }

        switch (skill)
        {
            case HeavySwing:
                w.Hit(skill, target, second ? 240 : first ? 200 : 150, 1, factor);
                w.SetCombo(skill);
                break;
            case Maim:
                Step(last == HeavySwing, second ? 190 : first ? 150 : 100, second ? 340 : first ? 300 : 250, 10);
                break;
            case StormsPath:
                Step(last == Maim, second ? 220 : first ? 160 : 100, second ? 500 : first ? 440 : 380, 20);
                if (last == Maim)
                    w.Heal(Cured(250));
                break;
            case StormsEye:
                Step(last == Maim, second ? 220 : first ? 160 : 100, second ? 500 : first ? 440 : 380, 10);
                if (last == Maim)
                    Tempest(30);
                break;
            case Overpower:
                w.Hit(skill, target, 110, 1, factor);
                w.SetCombo(skill);
                break;
            case MythrilTempest:
                Step(last == Overpower, 100, 140, level >= 74 ? 20 : 0);
                if (last == Overpower)
                    Tempest(30);
                break;
            case Tomahawk:
                w.Hit(skill, target, 150, 1, factor);
                break;
            case InnerBeast or FellCleave:
                Spend(skill == InnerBeast ? 330 : second ? 580 : 520);
                break;
            case SteelCyclone or Decimate:
                Spend(skill == SteelCyclone ? 160 : 180);
                break;
            case InnerChaos or ChaoticCyclone:
                this.Beast -= 50;
                w.Take(HasNascentChaos);
                w.Hit(skill, target, skill == InnerChaos ? 700 : 200, 1, factor);
                w.Shorten(Infuriate, 5);
                break;
            case PrimalRend:
                w.Take(HasPrimalRendReady);
                w.Hit(skill, target, 720, 0.5, factor);
                if (level >= 100)
                    w.Give(HasPrimalRuinationReady, 20);
                break;
            case PrimalRuination:
                w.Take(HasPrimalRuinationReady);
                w.Hit(skill, target, 800, 0.5, factor);
                break;
            case PrimalWrath:
                w.Take(HasWrathful);
                w.Hit(skill, null, 700, 0.5);
                break;
            case Berserk:
                w.Give(HasBerserk, 15, 3);
                Longer(10);
                break;
            case InnerRelease:
                w.Give(HasInnerRelease, 15, 3);
                Longer(10);
                if (level >= 90)
                    w.Give(HasPrimalRendReady, 30);
                break;
            case Infuriate:
                this.Beast = Math.Min(100, this.Beast + 50);
                if (level >= 72)
                    w.Give(HasNascentChaos, 30);
                break;
            case Upheaval:
                w.Hit(skill, target, second ? 420 : 400);
                break;
            case Orogeny:
                w.Hit(skill, null, 150);
                break;
            case Onslaught:
                w.Hit(skill, target, 150);
                break;
            case Vengeance:
                w.Give(HasVengeance, 15);
                break;
            case Damnation:
                w.Give(HasDamnation, 15);
                break;
            case ThrillOfBattle:
                w.Give(HasThrillOfBattle, 10);
                GrowHealth(w);
                break;
            case RawIntuition:
                w.Give(HasRawIntuition, 6);
                break;
            case Bloodwhetting:
                w.Give(HasBloodwhetting, 8);
                w.Give(HasStemTheFlow, 4);
                w.Guard(Cured(400), 20);
                break;
            case NascentFlash:
                w.Give(HasNascentFlash, level >= 82 ? 8 : 6);
                break;
            case Holmgang:
                w.Give(HasHolmgang, 10);
                break;
            case Equilibrium:
                w.Heal(Cured(1200));
                if (level >= 84)
                    w.Give(HasEquilibrium, 15);
                break;
            case ShakeItOff:
                w.Guard(0.15, 30);
                if (level >= 76)
                    w.Heal(Cured(300));
                w.Give(HasShakeItOff, 30);
                w.Take(HasThrillOfBattle);
                w.Take(HasVengeance);
                w.Take(HasDamnation);
                w.Take(HasRawIntuition);
                w.Take(HasBloodwhetting);
                break;
            default:
                ApplyRole(w, skill);
                break;
        }

        if (isWeaponskill && (w.Has(HasRawIntuition) || w.Has(HasBloodwhetting) || w.Has(HasNascentFlash)))
            w.Heal(Cured(400) * hit * (factor > 1 ? CriticalStrength(level) : 1));

        void Step(bool isRight, int alone, int after, int gauge)
        {
            w.Hit(skill, target, isRight ? after : alone, 1, factor);
            if (isRight)
            {
                w.SetCombo(skill);
                if (level >= 35)
                    this.Beast = Math.Min(100, this.Beast + gauge);
            }
            else
            {
                w.Combo = 0;
            }
        }

        void Spend(int potency)
        {
            if (w.Has(HasInnerRelease))
            {
                factor = this.Certain(w);
                w.TakeOne(HasInnerRelease);
                if (level >= 96)
                {
                    w.Give(HasBurgeoningFury, 30, w.Stacks(HasBurgeoningFury) + 1);
                    if (w.Stacks(HasBurgeoningFury) >= 3)
                    {
                        w.Take(HasBurgeoningFury);
                        w.Give(HasWrathful, 30);
                    }
                }
            }
            else
            {
                this.Beast -= 50;
            }

            w.Hit(skill, target, potency, 1, factor);
            if (level >= 66)
                w.Shorten(Infuriate, 5);
        }

        void Tempest(double length) => w.Give(HasSurgingTempest, Math.Min(60, w.Left(HasSurgingTempest) + length));

        void Longer(double length)
        {
            if (w.Has(HasSurgingTempest))
                Tempest(length);
        }
    }
}
