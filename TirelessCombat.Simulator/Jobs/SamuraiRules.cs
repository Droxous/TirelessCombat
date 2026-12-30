using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Samurai;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Samurai in patch 7.58. Every positional hits, for both sides.</summary>
public sealed class SamuraiRules() : JobRules(Samurai.Facts)
{
    public int Kenki;
    public int Meditation;
    public Sen Sen;

    /// <summary>Until then Ogi Namikiri can be repeated.</summary>
    public double NamikiriEnd;

    public override Job Job => Job.SAM;

    public override double AutoDelay => 2.64;

    private int SenCount => (this.Sen.HasFlag(Sen.Setsu) ? 1 : 0) + (this.Sen.HasFlag(Sen.Getsu) ? 1 : 0) + (this.Sen.HasFlag(Sen.Ka) ? 1 : 0);

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Kenki => this.Kenki,
        Core.Jobs.Gauge.Meditation => this.Meditation,
        Core.Jobs.Gauge.Setsu => this.Sen.HasFlag(Sen.Setsu) ? 1 : 0,
        Core.Jobs.Gauge.Getsu => this.Sen.HasFlag(Sen.Getsu) ? 1 : 0,
        Core.Jobs.Gauge.Ka => this.Sen.HasFlag(Sen.Ka) ? 1 : 0,
        _ => 0,
    };

    public override object Gauge(World w) => new SAMGauge
    {
        Kaeshi = this.NamikiriEnd > w.Now ? Kaeshi.Namikiri : w.Has(HasKaeshiSetsugekka) || w.Has(HasTendoKaeshiSetsugekka) ? Kaeshi.Setsugekka
            : w.Has(HasKaeshiGoken) || w.Has(HasTendoKaeshiGoken) ? Kaeshi.Goken : 0,
        Kenki = (byte)this.Kenki,
        MeditationStacks = (byte)this.Meditation,
        Sen = this.Sen,
        HasSetsu = this.Sen.HasFlag(Sen.Setsu),
        HasGetsu = this.Sen.HasFlag(Sen.Getsu),
        HasKa = this.Sen.HasFlag(Sen.Ka),
    };

    public override double Haste(World w) => !w.Has(HasFuka) ? 1 : w.Level >= 78 ? 0.87 : 0.9;

    public override double CastOf(World w, uint skill) => FactOf(skill)!.Cast > 0 ? (w.Level >= 74 ? 1.3 : 1.8) * this.Haste(w) : 0;

    public override int Charges(uint skill, int level) => skill == MeikyoShisui && level >= 76 ? 2 : 1;

    public override double RecastOf(World w, uint skill) => skill is Guren or Senei && w.Level >= 94 ? 60 : base.RecastOf(w, skill);

    public override uint CooldownOf(uint skill) => skill switch
    {
        Senei => Guren,
        Tengentsu => ThirdEye,
        _ => skill,
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        switch (skill)
        {
            case Hakaze or Gyofu:
                return level >= 92 ? Gyofu : Hakaze;
            case Fuga or Fuko:
                return level >= 86 ? Fuko : Fuga;
            case ThirdEye or Tengentsu:
                return level >= 82 ? Tengentsu : ThirdEye;
            case Iaijutsu:
                return this.SenCount switch
                {
                    1 => Higanbana,
                    2 when level >= 40 => w.Has(HasTendo) ? TendoGoken : TenkaGoken,
                    3 when level >= 50 => w.Has(HasTendo) ? TendoSetsugekka : MidareSetsugekka,
                    _ => Iaijutsu,
                };
            case TsubameGaeshi:
                return w.Has(HasTendoKaeshiSetsugekka) ? TendoKaeshiSetsugekka : w.Has(HasTendoKaeshiGoken) ? TendoKaeshiGoken
                    : w.Has(HasKaeshiSetsugekka) ? KaeshiSetsugekka : w.Has(HasKaeshiGoken) ? KaeshiGoken : TsubameGaeshi;
            case OgiNamikiri when this.NamikiriEnd > w.Now:
                return KaeshiNamikiri;
            default:
                return skill;
        }
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        Iaijutsu or TsubameGaeshi => false,
        Higanbana or TenkaGoken or TendoGoken or MidareSetsugekka or TendoSetsugekka => this.Now(w, Iaijutsu) == skill,
        KaeshiGoken or KaeshiSetsugekka or TendoKaeshiGoken or TendoKaeshiSetsugekka => this.Now(w, TsubameGaeshi) == skill,
        OgiNamikiri => w.Has(HasOgiNamikiri),
        KaeshiNamikiri => this.NamikiriEnd > w.Now,
        Shinten or Kyuten or Guren or Senei => this.Kenki >= 25,
        Zanshin => this.Kenki >= 50 && w.Has(HasZanshin),
        Shoha => this.Meditation >= 3,
        Ikishoten => w.InFight,
        _ => true,
    };

    public override double Buffs(World w) => w.Has(HasFugetsu) ? w.Level >= 78 ? 1.13 : 1.1 : 1;

    public override double Defence(World w) => w.Has(HasTengentsu) ? 0.9 : 1;

    public override void OnHurt(World w)
    {
        if (!w.Has(HasTengentsu))
            return;
        w.Take(HasTengentsu);
        if (w.Level >= 52)
            this.Give(10);
    }

    public override void Apply(World w, uint skill, Dummy? target)
    {
        if (FactOf(skill)!.Kind != SkillKind.Ability)
        {
            this.Attack(w, skill, target);
            return;
        }

        switch (skill)
        {
            case ThirdEye or Tengentsu:
                w.Give(HasTengentsu, 4);
                break;
            case MeikyoShisui:
                w.Give(HasMeikyoShisui, 20, 3);
                if (w.Level >= 100)
                    w.Give(HasTendo, 30);
                break;
            case Ikishoten:
                this.Give(50);
                if (w.Level >= 90)
                    w.Give(HasOgiNamikiri, 30);
                if (w.Level >= 96)
                    w.Give(HasZanshin, 30);
                break;
            case Shinten:
                w.Hit(skill, target, 250);
                this.Kenki -= 25;
                break;
            case Kyuten:
                w.Hit(skill, target, 100);
                this.Kenki -= 25;
                break;
            case Guren:
                w.Hit(skill, target, 400);
                this.Kenki -= 25;
                break;
            case Senei:
                w.Hit(skill, target, 800);
                this.Kenki -= 25;
                break;
            case Zanshin:
                w.Hit(skill, target, 940, 0.6);
                this.Kenki -= 50;
                w.Take(HasZanshin);
                break;
            case Shoha:
                w.Hit(skill, target, w.Level >= 94 ? 640 : 560, 0.6);
                this.Meditation = 0;
                break;
        }
    }

    private void Give(int kenki) => this.Kenki = Math.Min(100, this.Kenki + kenki);

    private void Attack(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var strength = CriticalStrength(level);
        var critical = strength / (1 + CriticalRate(level) * (strength - 1));
        var isLast = level >= 94;
        switch (skill)
        {
            case Higanbana:
                w.Hit(skill, target, 200);
                w.Burn(HasHiganbana, target, isLast ? 50 : 45, 60);
                this.Drew(w, 0);
                return;
            case TenkaGoken:
                w.Hit(skill, target, 300);
                this.Drew(w, HasKaeshiGoken);
                return;
            case TendoGoken:
                w.Hit(skill, target, 410);
                this.Drew(w, HasTendoKaeshiGoken);
                return;
            case MidareSetsugekka:
                w.Hit(skill, target, isLast ? 680 : 620, factor: critical);
                this.Drew(w, HasKaeshiSetsugekka);
                return;
            case TendoSetsugekka:
                w.Hit(skill, target, 1100, factor: critical);
                this.Drew(w, HasTendoKaeshiSetsugekka);
                return;
            case KaeshiGoken:
                w.Hit(skill, target, 300);
                w.Take(HasKaeshiGoken);
                return;
            case TendoKaeshiGoken:
                w.Hit(skill, target, 410);
                w.Take(HasTendoKaeshiGoken);
                return;
            case KaeshiSetsugekka:
                w.Hit(skill, target, isLast ? 680 : 620, factor: critical);
                w.Take(HasKaeshiSetsugekka);
                return;
            case TendoKaeshiSetsugekka:
                w.Hit(skill, target, 1100, factor: critical);
                w.Take(HasTendoKaeshiSetsugekka);
                return;
            case OgiNamikiri:
                w.Hit(skill, target, isLast ? 1000 : 860, 0.6, critical);
                w.Take(HasOgiNamikiri);
                this.NamikiriEnd = w.Now + 30;
                this.Meditate(w);
                return;
            case KaeshiNamikiri:
                w.Hit(skill, target, isLast ? 1000 : 860, 0.6, critical);
                this.NamikiriEnd = 0;
                return;
            case Enpi:
                w.Hit(skill, target, 100);
                if (level >= 52)
                    this.Give(10);
                return;
        }

        this.NamikiriEnd = 0;
        var isFree = w.Has(HasMeikyoShisui);
        var isStep = level >= 66;
        var isMaster = level >= 84;
        var last = w.Combo;
        var (potency, comboed) = skill switch
        {
            Hakaze => (isStep ? 200 : 180, true),
            Gyofu => (240, true),
            Jinpu or Shifu => Combo(isLast ? 140 : isStep ? 120 : 100, isLast ? 300 : isStep ? 280 : 260, last is Hakaze or Gyofu),
            Gekko => Combo(isLast ? 210 : isMaster ? 160 : 150, isLast ? 420 : isMaster ? 370 : 360, last == Jinpu),
            Kasha => Combo(isLast ? 210 : isMaster ? 160 : 150, isLast ? 420 : isMaster ? 370 : 360, last == Shifu),
            Yukikaze => Combo(isLast ? 160 : isMaster ? 110 : 100, isLast ? 340 : isMaster ? 290 : 280, last is Hakaze or Gyofu),
            Fuga => (90, true),
            Fuko => (100, true),
            Mangetsu or Oka => Combo(100, 120, last is Fuga or Fuko),
            _ => throw new InvalidOperationException($"{skill}"),
        };
        w.Hit(skill, target, potency);
        if (isFree && skill is not (Hakaze or Gyofu or Fuga or Fuko))
            w.TakeOne(HasMeikyoShisui);

        if (!comboed)
        {
            w.Combo = 0;
            return;
        }

        if (skill is Jinpu or Mangetsu || skill == Gekko && isFree)
            w.Give(HasFugetsu, 40);
        if (skill is Shifu or Oka || skill == Kasha && isFree)
            w.Give(HasFuka, 40);
        this.Sen |= level < 30 ? 0 : skill switch
        {
            Yukikaze => Sen.Setsu,
            Gekko or Mangetsu => Sen.Getsu,
            Kasha or Oka => Sen.Ka,
            _ => 0,
        };
        if (level >= 52)
        {
            this.Give(skill switch
            {
                Yukikaze => 15,
                Gekko or Kasha or Mangetsu or Oka => 10,
                _ when level < 62 => 0,
                Fuko => 10,
                _ => 5,
            });
        }

        // After the last hit there is no combo that could go on.
        if (skill is Hakaze or Gyofu or Fuga or Fuko || skill == Jinpu && level >= 30 || skill == Shifu && level >= 40)
            w.SetCombo(skill);
        else
            w.Combo = 0;

        (int, bool) Combo(int alone, int after, bool isRight) => isRight || isFree ? (after, true) : (alone, false);
    }

    /// <summary>What every Iaijutsu does.</summary>
    /// <param name="again">The effect that lets it be repeated, 0 if there is none.</param>
    private void Drew(World w, uint again)
    {
        this.Sen = Sen.None;
        this.Meditate(w);
        if (again == 0)
            return;
        w.Take(HasTendo);
        if (w.Level < 74)
            return;
        foreach (var old in new[] { HasKaeshiGoken, HasKaeshiSetsugekka, HasTendoKaeshiGoken, HasTendoKaeshiSetsugekka })
            w.Take(old);
        w.Give(again, 30);
    }

    private void Meditate(World w)
    {
        if (w.Level >= 80)
            this.Meditation = Math.Min(3, this.Meditation + 1);
    }
}
