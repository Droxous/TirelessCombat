using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Paladin;
using static TirelessCombat.Core.Jobs.Role;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Gladiator and Paladin in patch 7.58, their attacks and what they need for defending.</summary>
public sealed class PaladinRules() : JobRules(Paladin.Facts)
{
    public int Oath = 50;

    public override Job Job => Job.PLD;

    public override double AutoDelay => 2.24;

    public override double Count(World w, Gauge gauge) => gauge == Core.Jobs.Gauge.Oath ? this.Oath : 0;

    public override object Gauge(World w) => new PLDGauge { OathGauge = (byte)this.Oath };

    public override int Charges(uint skill, int level) => skill == Intervene ? 2 : 1;

    public override uint CooldownOf(uint skill) => skill switch
    {
        Expiacion => SpiritsWithin,
        Imperator => Requiescat,
        Guardian => Sentinel,
        HolySheltron => Sheltron,
        _ => skill,
    };

    public override int ManaFor(World w, uint skill) => FactOf(skill)!.Kind == SkillKind.Spell ? skill == Clemency ? 2000 : 1000 : 0;

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        switch (skill)
        {
            case RageOfHalone or RoyalAuthority:
                return level >= 60 ? RoyalAuthority : RageOfHalone;
            case SpiritsWithin or Expiacion:
                return level >= 86 ? Expiacion : SpiritsWithin;
            case Sentinel or Guardian:
                return level >= 92 ? Guardian : Sentinel;
            case Sheltron or HolySheltron:
                return level >= 82 ? HolySheltron : Sheltron;
            case Requiescat or Imperator or BladeOfHonor:
                return w.Has(HasHonorReady) ? BladeOfHonor : level >= 96 ? Imperator : Requiescat;
            case Atonement or Supplication or Sepulchre:
                return w.Has(HasSepulchreReady) ? Sepulchre : w.Has(HasSupplicationReady) ? Supplication : Atonement;
            case Confiteor or BladeOfFaith or BladeOfTruth or BladeOfValor:
                return this.blade;
            default:
                return skill;
        }
    }

    /// <summary>What Confiteor has turned into.</summary>
    private uint blade = Confiteor;

    private double bladeEnd;

    public override void Pass(World w)
    {
        if (this.bladeEnd <= w.Now)
            this.blade = Confiteor;
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        GoringBlade => w.Has(HasGoringBladeReady),
        Atonement => w.Has(HasAtonementReady),
        Supplication => w.Has(HasSupplicationReady),
        Sepulchre => w.Has(HasSepulchreReady),
        Confiteor => w.Has(HasConfiteorReady),
        BladeOfHonor => w.Has(HasHonorReady),
        Sheltron or HolySheltron or Cover or Intervention => this.Oath >= 50,
        _ => true,
    };

    public override double CastOf(World w, uint skill) =>
        skill is HolySpirit or HolyCircle or Clemency && (w.Has(HasRequiescat) || skill != Clemency && w.Has(HasDivineMight)) ? 0 : base.CastOf(w, skill);

    public override double Buffs(World w) => w.Has(HasFightOrFlight) ? 1.25 : 1;

    public override double Defence(World w)
    {
        if (w.Has(HasHallowedGround))
            return 0;
        var part = 1.0;
        part *= w.Has(HasRampart) ? 0.8 : 1;
        part *= w.Has(HasSentinel) ? 0.7 : 1;
        part *= w.Has(HasGuardian) ? 0.6 : 1;
        part *= w.Has(HasBulwark) ? 0.8 : 1;
        part *= w.Has(HasSheltron) ? 0.85 : 1;
        // Holy Sheltron is stronger for its first four seconds.
        part *= w.Left(HasHolySheltron) > 4 ? 0.85 * 0.85 : w.Has(HasHolySheltron) ? 0.85 : 1;
        return part;
    }

    public override double Weakened(World w, Dummy enemy) => enemy.Effects.GetValueOrDefault(HasReprisal) > w.Now ? 0.9 : 1;

    public override bool Slows(World w) => w.Has(HasArmsLength);

    public override void OnAuto(World w)
    {
        if (w.Level >= 35)
            this.Oath = Math.Min(100, this.Oath + 5);
    }

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var last = w.Combo;
        var first = level >= 84;
        var second = level >= 94;
        switch (skill)
        {
            case FightOrFlight:
                w.Give(HasFightOrFlight, 20);
                if (level >= 54)
                    w.Give(HasGoringBladeReady, 30);
                break;
            case FastBlade:
                w.Hit(skill, target, second ? 220 : first ? 200 : 150);
                w.SetCombo(skill);
                break;
            case RiotBlade:
                Step(last == FastBlade, second ? 170 : first ? 140 : 100, second ? 330 : first ? 300 : 260);
                if (last == FastBlade && level >= 58)
                    AddMana(1000);
                break;
            case RageOfHalone:
                Step(last == RiotBlade, 100, 330);
                break;
            case RoyalAuthority:
                Step(last == RiotBlade, second ? 200 : first ? 140 : 100, second ? 460 : first ? 400 : 360);
                if (last == RiotBlade)
                {
                    if (level >= 64)
                        w.Give(HasDivineMight, 30);
                    if (level >= 76)
                    {
                        w.Take(HasSupplicationReady);
                        w.Take(HasSepulchreReady);
                        w.Give(HasAtonementReady, 30);
                    }
                }

                break;
            case TotalEclipse:
                w.Hit(skill, target, 120);
                w.SetCombo(skill);
                break;
            case Prominence:
                Step(last == TotalEclipse, 100, 220);
                if (last == TotalEclipse && level >= 72)
                {
                    AddMana(500);
                    w.Give(HasDivineMight, 30);
                }

                break;
            case ShieldBash or ShieldLob:
                w.Hit(skill, target, 100);
                if (skill == ShieldBash)
                    w.Combo = 0;
                break;
            case GoringBlade:
                w.Hit(skill, target, 700);
                w.Take(HasGoringBladeReady);
                break;
            case Atonement:
                w.Hit(skill, target, second ? 460 : first ? 400 : 360);
                w.Take(HasAtonementReady);
                w.Give(HasSupplicationReady, 30);
                AddMana(400);
                break;
            case Supplication:
                w.Hit(skill, target, second ? 500 : first ? 420 : 380);
                w.Take(HasSupplicationReady);
                w.Give(HasSepulchreReady, 30);
                AddMana(400);
                break;
            case Sepulchre:
                w.Hit(skill, target, second ? 540 : first ? 440 : 400);
                w.Take(HasSepulchreReady);
                AddMana(400);
                break;
            case HolySpirit:
                Holy(second ? 400 : first ? 350 : 300, second ? 500 : first ? 450 : 400, second ? 700 : first ? 650 : 600);
                break;
            case HolyCircle:
                Holy(100, 250, 350);
                break;
            case Confiteor or BladeOfFaith or BladeOfTruth or BladeOfValor:
                Blade();
                break;
            case BladeOfHonor:
                w.Hit(skill, target, 1000, 0.4);
                w.Take(HasHonorReady);
                break;
            case Requiescat or Imperator:
                w.Hit(skill, target, skill == Imperator ? 580 : 320, 0.4);
                w.Give(HasRequiescat, 30, 4);
                if (level >= 80)
                    w.Give(HasConfiteorReady, 30);
                break;
            case CircleOfScorn:
                w.Hit(skill, null, 140);
                foreach (var enemy in w.HitBy(skill, null))
                    w.Burn(CircleOfScorn, enemy, 30, 15);
                break;
            case SpiritsWithin or Expiacion:
                w.Hit(skill, target, skill == Expiacion ? 450 : 270, 0.4);
                if (level >= 58)
                    AddMana(400);
                break;
            case Intervene:
                w.Hit(skill, target, 150);
                break;
            case Sheltron or HolySheltron or Cover or Intervention:
                this.Oath -= 50;
                TankSkills.Apply(w, skill);
                break;
            default:
                TankSkills.Apply(w, skill);
                break;
        }

        void AddMana(int mana) => w.Mana = Math.Min(10000, w.Mana + mana);

        void Step(bool isRight, int alone, int after)
        {
            w.Hit(skill, target, isRight ? after : alone);
            if (isRight)
                w.SetCombo(skill);
            else
                w.Combo = 0;
        }

        void Holy(int plain, int might, int requiescat)
        {
            if (w.Has(HasDivineMight))
            {
                w.Hit(skill, target, might);
                w.Take(HasDivineMight);
            }
            else if (w.Has(HasRequiescat))
            {
                w.Hit(skill, target, requiescat);
                w.TakeOne(HasRequiescat);
            }
            else
            {
                w.Hit(skill, target, plain);
            }
        }

        void Blade()
        {
            var potency = skill switch
            {
                BladeOfFaith => second ? 260 : 220,
                BladeOfTruth => second ? 380 : 320,
                _ => second ? 500 : 420,
            };
            var isStrong = w.Has(HasRequiescat);
            w.Hit(skill, target, potency + (isStrong ? 500 : 0), 0.4);
            if (isStrong)
                w.TakeOne(HasRequiescat);
            w.Take(HasConfiteorReady);
            this.blade = level < 90 ? Confiteor : skill switch
            {
                Confiteor => BladeOfFaith,
                BladeOfFaith => BladeOfTruth,
                BladeOfTruth => BladeOfValor,
                _ => Confiteor,
            };
            this.bladeEnd = w.Now + 30;
            if (skill == BladeOfValor && level >= 100)
                w.Give(HasHonorReady, 30);
        }
    }
}

/// <summary>Skills that all tanks have, and what those of the Paladin do for the defence.</summary>
public static class TankSkills
{
    public static void Apply(World w, uint skill)
    {
        switch (skill)
        {
            case Rampart:
                w.Give(HasRampart, 20);
                break;
            case ArmsLength:
                w.Give(HasArmsLength, 15);
                break;
            case Reprisal:
                foreach (var enemy in w.HitBy(skill, null))
                    enemy.Effects[HasReprisal] = w.Now + (w.Level >= 98 ? 15 : 10);
                break;
            case Sentinel:
                w.Give(HasSentinel, 15);
                break;
            case Guardian:
                w.Give(HasGuardian, 15);
                break;
            case Bulwark:
                w.Give(HasBulwark, 10);
                break;
            case HallowedGround:
                w.Give(HasHallowedGround, 10);
                break;
            case Sheltron:
                w.Give(HasSheltron, w.Level >= 74 ? 6 : 4);
                break;
            case HolySheltron:
                w.Give(HasHolySheltron, 8);
                break;
        }
    }
}
