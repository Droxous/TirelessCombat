using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Gunbreaker;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Gunbreaker in patch 7.58.</summary>
public sealed class GunbreakerRules() : TankRules(Gunbreaker.Facts)
{
    private int shells;

    /// <summary>0, or how many hits of a combo of its own were made: 1 and 2 after Gnashing Fang, 3 and 4 after Reign of Beasts.</summary>
    private int step;

    private double stepEnd;
    private double nextCure;
    private bool hadGreat;

    public override Job Job => Job.GNB;

    public override double AutoDelay => 2.8;

    public override double Count(World w, Gauge gauge) => gauge == Core.Jobs.Gauge.Cartridges ? this.shells : 0;

    public override object Gauge(World w) => new GNBGauge { Ammo = (byte)this.shells, AmmoComboStep = (byte)this.step };

    public override int Charges(uint skill, int level) => skill == Aurora ? level >= 84 ? 2 : 1 : base.Charges(skill, level);

    public override uint CooldownOf(uint skill) => skill switch
    {
        BlastingZone => DangerZone,
        GreatNebula => Nebula,
        HeartOfCorundum => HeartOfStone,
        JugularRip or AbdomenTear or EyeGouge or Hypervelocity or FatedBrand => Continuation,
        _ => skill,
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        return skill switch
        {
            GnashingFang or SavageClaw or WickedTalon => this.step switch { 1 => SavageClaw, 2 => WickedTalon, _ => GnashingFang },
            ReignOfBeasts or NobleBlood or LionHeart => this.step switch { 3 => NobleBlood, 4 => LionHeart, _ => ReignOfBeasts },
            Continuation or JugularRip or AbdomenTear or EyeGouge or Hypervelocity or FatedBrand =>
                w.Has(HasReadyToRip) ? JugularRip : w.Has(HasReadyToTear) ? AbdomenTear : w.Has(HasReadyToGouge) ? EyeGouge
                : w.Has(HasReadyToBlast) ? Hypervelocity : w.Has(HasReadyToRaze) ? FatedBrand : Continuation,
            DangerZone or BlastingZone => level >= 80 ? BlastingZone : DangerZone,
            Nebula or GreatNebula => level >= 92 ? GreatNebula : Nebula,
            HeartOfStone or HeartOfCorundum => level >= 82 ? HeartOfCorundum : HeartOfStone,
            _ => skill,
        };
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        BurstStrike or FatedCircle or GnashingFang => this.shells >= 1,
        DoubleDown => this.shells >= 2,
        SonicBreak => w.Has(HasReadyToBreak),
        ReignOfBeasts => w.Has(HasReadyToReign),
        Continuation => false,
        Bloodfest => w.InFight,
        _ => true,
    };

    public override double Buffs(World w) => w.Has(HasNoMercy) ? 1.2 : 1;

    protected override double Guarded(World w)
    {
        if (w.Has(HasSuperbolide))
            return 0;
        var part = 1.0;
        part *= w.Has(HasNebula) ? 0.7 : 1;
        part *= w.Has(HasGreatNebula) ? 0.6 / 1.2 : 1;
        // Half of the hits more are parried, and a parried hit does 15% less.
        part *= w.Has(HasCamouflage) ? 0.9 * 0.925 : 1;
        part *= w.Has(HasHeartOfLight) ? 0.925 : 1;
        part *= w.Has(HasHeartOfStone) || w.Has(HasHeartOfCorundum) ? 0.85 : 1;
        part *= w.Has(HasClarity) ? 0.85 : 1;
        return part;
    }

    public override void OnHurt(World w)
    {
        if (w.HealthShare > 0.5 || !w.Has(HasCatharsis))
            return;
        w.Take(HasCatharsis);
        w.Heal(Cured(900));
    }

    public override void Pass(World w)
    {
        if (this.stepEnd <= w.Now)
            this.step = 0;
        if (!w.Has(HasBloodfest))
            this.shells = Math.Min(this.shells, Most(w));
        if (this.hadGreat && !w.Has(HasGreatNebula))
            w.HealthShare = Math.Min(1, w.HealthShare * 1.2);
        this.hadGreat = w.Has(HasGreatNebula);
        if (w.Now < this.nextCure)
            return;
        this.nextCure = w.Now + 3;
        if (w.Has(HasAurora))
            w.Heal(Cured(300));
    }

    private static int Most(World w) => (w.Level >= 88 ? 3 : w.Level >= 30 ? 2 : 0) * (w.Has(HasBloodfest) ? 2 : 1);

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var last = w.Combo;
        var first = level >= 84;
        var second = level >= 94;
        if (this.FactOf(skill)!.Kind == SkillKind.Weaponskill)
        {
            // Every weaponskill ends what the one before made ready.
            foreach (var effect in new[] { HasReadyToRip, HasReadyToTear, HasReadyToGouge, HasReadyToBlast, HasReadyToRaze })
                w.Take(effect);
            if (skill is not (SavageClaw or WickedTalon or NobleBlood or LionHeart))
                this.step = skill is DoubleDown or SonicBreak or BurstStrike or FatedCircle or LightningShot ? this.step : 0;
        }

        switch (skill)
        {
            case KeenEdge:
                w.Hit(skill, target, second ? 300 : first ? 200 : 150);
                w.SetCombo(skill);
                break;
            case BrutalShell:
                Step(last == KeenEdge, second ? 240 : first ? 160 : 100, second ? 380 : first ? 300 : 240);
                if (last == KeenEdge)
                {
                    w.Heal(Cured(200));
                    if (level >= 52)
                    {
                        w.Guard(Cured(200), 30);
                        w.Give(HasBrutalShell, 30);
                    }
                }

                break;
            case SolidBarrel:
                Step(last == BrutalShell, second ? 240 : first ? 140 : 100, second ? 460 : first ? 360 : 320);
                if (last == BrutalShell)
                    Load(1);
                break;
            case DemonSlice:
                w.Hit(skill, target, 100);
                w.SetCombo(skill);
                break;
            case DemonSlaughter:
                Step(last == DemonSlice, 100, 160);
                if (last == DemonSlice)
                    Load(1);
                break;
            case LightningShot:
                w.Hit(skill, target, 150);
                break;
            case NoMercy:
                w.Give(HasNoMercy, 20);
                if (level >= 54)
                    w.Give(HasReadyToBreak, 30);
                break;
            case BurstStrike:
                this.shells--;
                w.Hit(skill, target, second ? 420 : 340);
                if (level >= 86)
                    w.Give(HasReadyToBlast, 10);
                break;
            case FatedCircle:
                this.shells--;
                w.Hit(skill, target, 300);
                if (level >= 96)
                    w.Give(HasReadyToRaze, 10);
                break;
            case SonicBreak:
                w.Take(HasReadyToBreak);
                w.Hit(skill, target, 340);
                w.Burn(SonicBreak, target, 120, 15);
                break;
            case GnashingFang:
                this.shells--;
                w.Hit(skill, target, second ? 440 : 330);
                Follow(1, HasReadyToRip);
                break;
            case SavageClaw:
                w.Hit(skill, target, second ? 500 : 410);
                Follow(2, HasReadyToTear);
                break;
            case WickedTalon:
                w.Hit(skill, target, second ? 560 : 490);
                Follow(0, HasReadyToGouge);
                break;
            case DoubleDown:
                this.shells -= 2;
                w.Hit(skill, target, 1000, 0.85);
                break;
            case ReignOfBeasts:
                w.Take(HasReadyToReign);
                w.Hit(skill, target, 800, 0.4);
                Follow(3, 0);
                break;
            case NobleBlood:
                w.Hit(skill, target, 900, 0.4);
                Follow(4, 0);
                break;
            case LionHeart:
                w.Hit(skill, target, 1000, 0.4);
                Follow(0, 0);
                break;
            case JugularRip:
                w.Take(HasReadyToRip);
                w.Hit(skill, target, second ? 220 : 180);
                break;
            case AbdomenTear:
                w.Take(HasReadyToTear);
                w.Hit(skill, target, second ? 260 : 220);
                break;
            case EyeGouge:
                w.Take(HasReadyToGouge);
                w.Hit(skill, target, second ? 300 : 260);
                break;
            case Hypervelocity:
                w.Take(HasReadyToBlast);
                w.Hit(skill, target, second ? 180 : 140);
                break;
            case FatedBrand:
                w.Take(HasReadyToRaze);
                w.Hit(skill, target, 120);
                break;
            case DangerZone or BlastingZone:
                w.Hit(skill, target, skill == DangerZone ? 250 : second ? 800 : 720);
                break;
            case BowShock:
                w.Hit(skill, null, 150);
                foreach (var enemy in w.HitBy(skill, null))
                    w.Burn(BowShock, enemy, 60, 15);
                break;
            case Bloodfest:
                w.Give(HasBloodfest, 30);
                Load(level >= 88 ? 3 : 2);
                if (level >= 100)
                    w.Give(HasReadyToReign, 30);
                break;
            case Camouflage:
                w.Give(HasCamouflage, 20);
                break;
            case Nebula:
                w.Give(HasNebula, 15);
                break;
            case GreatNebula:
                w.Give(HasGreatNebula, 15);
                GrowHealth(w);
                break;
            case HeartOfLight:
                w.Give(HasHeartOfLight, 15);
                break;
            case HeartOfStone:
                w.Give(HasHeartOfStone, 7);
                break;
            case HeartOfCorundum:
                w.Give(HasHeartOfCorundum, 8);
                w.Give(HasClarity, 4);
                w.Give(HasCatharsis, 20);
                break;
            case Aurora:
                w.Give(HasAurora, 18);
                break;
            case Superbolide:
                w.HealthShare = Math.Min(w.HealthShare, 0.5);
                w.Give(HasSuperbolide, 10);
                break;
            default:
                ApplyRole(w, skill);
                break;
        }

        void Load(int more) => this.shells = Math.Min(Most(w), this.shells + more);

        void Follow(int next, uint ready)
        {
            this.step = next;
            this.stepEnd = w.Now + 30;
            if (ready != 0 && level >= 70)
                w.Give(ready, 10);
        }

        void Step(bool isRight, int alone, int after)
        {
            w.Hit(skill, target, isRight ? after : alone);
            if (isRight)
                w.SetCombo(skill);
            else
                w.Combo = 0;
        }
    }
}
