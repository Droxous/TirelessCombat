using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Dragoon;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Lancer and Dragoon in patch 7.58. Every positional hits, for both sides.</summary>
public sealed class DragoonRules() : JobRules(Dragoon.Facts)
{
    public double DragonEnd;
    public int Focus;

    public override Job Job => Job.DRG;

    public override double AutoDelay => 2.8;

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Focus => this.Focus,
        Core.Jobs.Gauge.Dragon => Math.Max(0, this.DragonEnd - w.Now),
        _ => 0,
    };

    public override object Gauge(World w) => new DRGGauge
    {
        IsLOTDActive = this.DragonEnd > w.Now,
        LOTDTimer = (short)(Math.Max(0, this.DragonEnd - w.Now) * 1000),
        FirstmindsFocusCount = (byte)this.Focus,
    };

    public override int Charges(uint skill, int level) => skill == LifeSurge && level >= 88 ? 2 : 1;

    public override uint CooldownOf(uint skill) => skill == HighJump ? Jump : skill;

    public override double LockOf(uint skill) => skill switch
    {
        Stardiver => 1.5,
        Jump or HighJump or DragonfireDive => 0.8,
        _ => 0.6,
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        switch (skill)
        {
            case TrueThrust or RaidenThrust:
                return level >= 76 && w.Has(HasDraconianFire) ? RaidenThrust : TrueThrust;
            case DoomSpike or DraconianFury:
                return level >= 82 && w.Has(HasDraconianFire) ? DraconianFury : DoomSpike;
            case VorpalThrust or LanceBarrage:
                return level >= 96 ? LanceBarrage : VorpalThrust;
            case Disembowel or SpiralBlow:
                return level >= 96 ? SpiralBlow : Disembowel;
            case FullThrust or HeavensThrust:
                return level >= 86 ? HeavensThrust : FullThrust;
            case ChaosThrust or ChaoticSpring:
                return level >= 86 ? ChaoticSpring : ChaosThrust;
            case Jump when level >= 68 && w.Has(HasDiveReady):
                return MirageDive;
            case Jump or HighJump:
                return level >= 74 ? HighJump : Jump;
            case FangAndClaw or WheelingThrust when level >= 64 && w.Combo is FangAndClaw or WheelingThrust:
                return Drakesbane;
            default:
                return skill;
        }
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        Nastrond => w.Has(HasNastrondReady),
        Stardiver => this.DragonEnd > w.Now,
        Starcross => w.Has(HasStarcrossReady),
        RiseOfTheDragon => w.Has(HasDragonsFlight),
        MirageDive => w.Has(HasDiveReady),
        WyrmwindThrust => this.Focus >= 2,
        Drakesbane => w.Combo is FangAndClaw or WheelingThrust,
        _ => true,
    };

    public override double Buffs(World w) =>
        (w.Has(HasPowerSurge) ? 1.1 : 1) * (w.Has(HasLanceCharge) ? 1.1 : 1) * (this.DragonEnd > w.Now ? w.Level >= 70 ? 1.15 : 1.1 : 1);

    public override double CriticalBonus(World w) => w.Has(HasBattleLitany) ? 0.1 : 0;

    public override void Pass(World w)
    {
        if (this.DragonEnd > 0 && this.DragonEnd <= w.Now)
        {
            this.DragonEnd = 0;
            w.Take(HasStarcrossReady);
        }
    }

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        if (FactOf(skill)!.Kind != SkillKind.Ability)
        {
            this.Attack(w, skill, target);
            return;
        }

        switch (skill)
        {
            case LifeSurge:
                w.Give(HasLifeSurge, 5);
                break;
            case LanceCharge:
                w.Give(HasLanceCharge, 20);
                break;
            case BattleLitany:
                w.Give(HasBattleLitany, 20);
                break;
            case Jump:
                w.Hit(skill, target, level >= 54 ? 320 : 250);
                if (level >= 68)
                    w.Give(HasDiveReady, 15);
                break;
            case HighJump:
                w.Hit(skill, target, 400);
                w.Give(HasDiveReady, 15);
                break;
            case MirageDive:
                w.Hit(skill, target, 380);
                w.Take(HasDiveReady);
                break;
            case DragonfireDive:
                w.Hit(skill, target, 500, 0.5);
                if (level >= 92)
                    w.Give(HasDragonsFlight, 30);
                break;
            case RiseOfTheDragon:
                w.Hit(skill, target, 550, 0.5);
                w.Take(HasDragonsFlight);
                break;
            case Geirskogul:
                w.Hit(skill, target, level >= 90 ? 280 : 200, 0.5);
                this.DragonEnd = w.Now + 20;
                if (level >= 70)
                    w.Give(HasNastrondReady, 20);
                break;
            case Nastrond:
                w.Hit(skill, target, level >= 90 ? 720 : 600, 0.5);
                w.Take(HasNastrondReady);
                break;
            case Stardiver:
                w.Hit(skill, target, level >= 94 ? 840 : 720, 0.6);
                if (level >= 100)
                    w.Give(HasStarcrossReady, 20);
                break;
            case Starcross:
                w.Hit(skill, target, 1000, 0.6);
                w.Take(HasStarcrossReady);
                break;
            case WyrmwindThrust:
                w.Hit(skill, target, level >= 94 ? 440 : 420, 0.5);
                this.Focus = 0;
                break;
        }
    }

    private void Attack(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var last = w.Combo;
        var isMaster = level >= 94;
        var (potency, comboed) = skill switch
        {
            TrueThrust => (level >= 76 ? 230 : 170, true),
            RaidenThrust => (isMaster ? 320 : 280, true),
            VorpalThrust => Combo(level >= 76 ? 130 : 100, level >= 76 ? 280 : 250, last is TrueThrust or RaidenThrust),
            LanceBarrage => Combo(130, 340, last is TrueThrust or RaidenThrust),
            Disembowel => Combo(level >= 76 ? 140 : 100, level >= 76 ? 250 : 210, last is TrueThrust or RaidenThrust),
            SpiralBlow => Combo(140, 300, last is TrueThrust or RaidenThrust),
            FullThrust => Combo(100, 380, last is VorpalThrust),
            HeavensThrust => Combo(isMaster ? 160 : 100, isMaster ? 460 : 400, last is VorpalThrust or LanceBarrage),
            ChaosThrust => Combo(140, 260, last is Disembowel),
            ChaoticSpring => Combo(isMaster ? 180 : 140, isMaster ? 340 : 300, last is Disembowel or SpiralBlow),
            FangAndClaw => Combo(isMaster ? 180 : 140, isMaster ? 340 : 300, last is FullThrust or HeavensThrust),
            WheelingThrust => Combo(isMaster ? 180 : 140, isMaster ? 340 : 300, last is ChaosThrust or ChaoticSpring),
            Drakesbane => (isMaster ? 460 : level >= 86 ? 400 : 380, true),
            PiercingTalon => (level >= 76 ? 200 : 150, false),
            DoomSpike => (110, true),
            DraconianFury => (130, true),
            SonicThrust => Combo(100, 120, last is DoomSpike or DraconianFury),
            CoerthanTorment => Combo(100, 150, last is SonicThrust),
            _ => throw new InvalidOperationException($"{skill}"),
        };

        var critical = 1.0;
        if (w.Has(HasLifeSurge))
        {
            var rate = CriticalRate(level) + this.CriticalBonus(w);
            var strength = CriticalStrength(level);
            critical = strength * (1 + this.CriticalBonus(w) * (strength - 1)) / (1 + rate * (strength - 1));
            w.Take(HasLifeSurge);
        }

        w.Hit(skill, target, potency, factor: critical);
        if (skill == PiercingTalon)
            return;

        if (comboed && skill is Disembowel or SpiralBlow or SonicThrust)
            w.Give(HasPowerSurge, 30);
        if (comboed && skill == ChaosThrust)
            w.Burn(HasChaosThrust, target, 40, 24);
        if (comboed && skill == ChaoticSpring)
            w.Burn(HasChaoticSpring, target, 45, 24);
        if (skill is RaidenThrust or DraconianFury && level >= 90)
            this.Focus = Math.Min(2, this.Focus + 1);
        w.Take(HasDraconianFire);
        if (skill == Drakesbane && level >= 76 || comboed && skill == CoerthanTorment && level >= 82)
            w.Give(HasDraconianFire, 30);

        if (comboed)
            w.SetCombo(skill);
        else
            w.Combo = 0;

        static (int, bool) Combo(int alone, int after, bool isRight) => isRight ? (after, true) : (alone, false);
    }
}
