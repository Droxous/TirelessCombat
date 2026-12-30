using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Ninja;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Rogue and Ninja in patch 7.58. Every positional hits, for both sides.</summary>
public sealed class NinjaRules() : JobRules(Ninja.Facts)
{
    /// <summary>The shadow does less than its texts say.</summary>
    private const double Shadow = 0.9;

    /// <summary>What a wrong row of hand signs leaves behind.</summary>
    private const int Rabbit = 255;

    public int Ninki;
    public int Kazematoi;

    /// <summary>The next hit of the corrupted earth. It stays behind when the fight moves on.</summary>
    private double nextDoton = double.PositiveInfinity;

    private double dotonEnd;

    public override Job Job => Job.NIN;

    public override double AutoDelay => 2.56;

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Ninki => this.Ninki,
        Core.Jobs.Gauge.Kazematoi => this.Kazematoi,
        _ => 0,
    };

    public override object Gauge(World w) => new NINGauge { Ninki = (byte)this.Ninki, Kazematoi = (byte)this.Kazematoi };

    public override double Haste(World w) => w.Level >= 45 ? 0.85 : 1;

    /// <summary>1 is Ten, 2 is Chi, 3 is Jin, 0 is no hand sign.</summary>
    private static int SignOf(uint skill) => skill switch
    {
        Ten or TenAgain => 1,
        Chi or ChiAgain => 2,
        Jin or JinAgain => 3,
        _ => 0,
    };

    /// <summary>The same for the ninjutsu of Ten Chi Jin, and which step they are.</summary>
    private static (int Sign, int Step) StepOf(uint skill) => skill switch
    {
        FreeFumaTen => (1, 1),
        FreeFumaChi => (2, 1),
        FreeFumaJin => (3, 1),
        FreeKaton => (1, 2),
        FreeRaiton => (2, 2),
        FreeHyoton => (3, 2),
        FreeHuton => (1, 3),
        FreeDoton => (2, 3),
        FreeSuiton => (3, 3),
        _ => (0, 0),
    };

    private static bool IsNinjutsu(uint skill) => skill is FumaShuriken or Katon or Raiton or Hyoton or Huton or Doton or Suiton or GokaMekkyaku or HyoshoRanryu or RabbitMedium;

    public override bool TakesTurn(uint skill) => SignOf(skill) > 0 || StepOf(skill).Step > 0 || IsNinjutsu(skill);

    public override double LockOf(uint skill) => SignOf(skill) > 0 ? 0.4 : base.LockOf(skill);

    /// <summary>The game counts the signs in two bits each, the first one lowest.</summary>
    private static int CountOf(int signs) => signs >= 16 ? 3 : signs >= 4 ? 2 : signs > 0 ? 1 : 0;

    private static bool Contains(int signs, int sign) => (signs & 3) == sign || (signs >> 2 & 3) == sign || (signs >> 4 & 3) == sign;

    private static int Add(int signs, int sign) => signs == Rabbit || CountOf(signs) > 2 || Contains(signs, sign) ? Rabbit : signs | sign << 2 * CountOf(signs);

    /// <summary>What the signs so far would do.</summary>
    private static uint NinjutsuOf(World w)
    {
        var signs = w.Stacks(HasMudra);
        var isStrong = w.Has(HasKassatsu) && w.Level >= 76;
        return signs == Rabbit ? RabbitMedium : CountOf(signs) switch
        {
            1 => FumaShuriken,
            2 => (signs >> 2) switch
            {
                1 => isStrong ? GokaMekkyaku : Katon,
                2 => Raiton,
                _ => isStrong ? HyoshoRanryu : Hyoton,
            },
            3 => (signs >> 4) switch
            {
                1 => Huton,
                2 => Doton,
                _ => Suiton,
            },
            _ => 0,
        };
    }

    public override int Charges(uint skill, int level) => FactOf(skill)!.Charges;

    public override uint CooldownOf(uint skill) => skill switch
    {
        Chi or Jin => Ten,
        Dokumori => Mug,
        KunaisBane => TrickAttack,
        DreamWithinADream => Assassinate,
        Bhavacakra or HellfrogMedium or DeathfrogMedium or ZeshoMeppo => HellfrogMedium,
        _ => skill,
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        switch (skill)
        {
            case Ninjutsu:
                return NinjutsuOf(w) is > 0 and var ready ? ready : Ninjutsu;
            case Ten or Chi or Jin or TenAgain or ChiAgain or JinAgain when w.Has(HasTenChiJin):
                return (CountOf(w.Stacks(HasTenChiJin)), SignOf(skill)) switch
                {
                    (0, 1) => FreeFumaTen,
                    (0, 2) => FreeFumaChi,
                    (0, _) => FreeFumaJin,
                    (1, 1) => FreeKaton,
                    (1, 2) => FreeRaiton,
                    (1, _) => FreeHyoton,
                    (_, 1) => FreeHuton,
                    (_, 2) => FreeDoton,
                    _ => FreeSuiton,
                };
            case Ten when w.Has(HasMudra) || w.Has(HasKassatsu):
                return TenAgain;
            case Chi when w.Has(HasMudra) || w.Has(HasKassatsu):
                return ChiAgain;
            case Jin when w.Has(HasMudra) || w.Has(HasKassatsu):
                return JinAgain;
            case Mug or Dokumori:
                return level >= 66 ? Dokumori : Mug;
            case TrickAttack or KunaisBane:
                return level >= 92 ? KunaisBane : TrickAttack;
            case Assassinate or DreamWithinADream:
                return level >= 56 ? DreamWithinADream : Assassinate;
            case Bhavacakra or ZeshoMeppo:
                return level >= 96 && w.Has(HasHigi) ? ZeshoMeppo : Bhavacakra;
            case HellfrogMedium or DeathfrogMedium:
                return level >= 96 && w.Has(HasHigi) ? DeathfrogMedium : HellfrogMedium;
            // In the game Ten Chi Jin also becomes Tenri Jindo. The old rotation counts on that and presses the first one,
            // which this world wouldn't take. Without it, it presses the second one at the same moment.
            default:
                return skill;
        }
    }

    public override bool IsAllowed(World w, uint skill)
    {
        if (w.Has(HasTenChiJin))
            return StepOf(skill) is { Step: > 0 } x && x.Step == CountOf(w.Stacks(HasTenChiJin)) + 1 && !Contains(w.Stacks(HasTenChiJin), x.Sign);
        return skill switch
        {
            Ninjutsu => false,
            TenAgain or ChiAgain or JinAgain => w.Has(HasMudra) || w.Has(HasKassatsu),
            _ when IsNinjutsu(skill) => w.Has(HasMudra) && NinjutsuOf(w) == skill,
            _ when StepOf(skill).Step > 0 => false,
            TrickAttack or KunaisBane => w.Has(HasShadowWalker),
            Meisui => w.InFight && w.Has(HasShadowWalker),
            HellfrogMedium or DeathfrogMedium or Bhavacakra or ZeshoMeppo or Bunshin => this.Ninki >= 50,
            TenChiJin => !w.Has(HasKassatsu) && !w.Has(HasMudra),
            TenriJindo => w.Has(HasTenriJindo),
            PhantomKamaitachi => w.Has(HasPhantomReady),
            FleetingRaiju => w.Has(HasRaijuReady),
            _ => true,
        };
    }

    public override double Buffs(World w) => On(w, w.Target);

    /// <summary>What helps against this one enemy.</summary>
    private static double On(World w, Dummy? enemy) => enemy is null ? 1 : OfAll(w, enemy) * (Hurts(w, enemy, HasTrickAttack) || Hurts(w, enemy, HasKunaisBane) ? 1.1 : 1);

    private static double OfAll(World w, Dummy enemy) => Hurts(w, enemy, HasMug) || Hurts(w, enemy, HasDokumori) ? 1.05 : 1;

    private static bool Hurts(World w, Dummy enemy, uint effect) => enemy.Effects.GetValueOrDefault(effect) > w.Now;

    /// <summary>Trick Attack helps only against the enemy that got it, so each of them is counted alone.</summary>
    private static void Hit(World w, uint skill, Dummy? target, double potency)
    {
        foreach (var enemy in w.HitBy(skill, target).ToArray())
            w.Strike(enemy, potency * On(w, enemy));
    }

    private static void Mark(World w, uint skill, Dummy? target, uint effect, double length)
    {
        foreach (var enemy in w.HitBy(skill, target))
            enemy.Effects[effect] = w.Now + length;
    }

    public override void Pass(World w)
    {
        if (!w.InFight)
            this.nextDoton = double.PositiveInfinity;
        if (w.Now < this.nextDoton)
            return;
        this.nextDoton = w.Now + 3 <= this.dotonEnd ? w.Now + 3 : double.PositiveInfinity;
        Hit(w, Doton, null, 80);
    }

    /// <summary>The corrupted earth hits once more.</summary>
    private void Shake(World w)
    {
        if (w.Level >= 86 && w.Has(HasDoton) && !double.IsPositiveInfinity(this.nextDoton))
            Hit(w, Doton, null, 70);
    }

    private void Give(World w, int ninki)
    {
        if (w.Level >= 62)
            this.Ninki = Math.Min(100, this.Ninki + ninki);
    }

    private static void Hold(World w, double turn)
    {
        w.Woven.Clear();
        w.TurnLength = turn;
        w.TurnEnd = w.Now + turn;
    }

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        if (SignOf(skill) is > 0 and var sign)
        {
            w.Give(HasMudra, 6, Add(w.Stacks(HasMudra), sign));
            Hold(w, 0.5);
            return;
        }

        if (IsNinjutsu(skill))
        {
            this.Cast(w, skill, target, w.Has(HasKassatsu) ? 1.3 : 1);
            w.Take(HasMudra);
            w.Take(HasKassatsu);
            Hold(w, 1.5);
            return;
        }

        if (StepOf(skill) is { Step: > 0 } step)
        {
            var signs = Add(w.Stacks(HasTenChiJin), step.Sign);
            this.Cast(w, step switch
            {
                (_, 1) => FumaShuriken,
                (1, 2) => Katon,
                (2, 2) => Raiton,
                (3, 2) => Hyoton,
                (1, _) => Huton,
                (2, _) => Doton,
                _ => Suiton,
            }, target, 1);
            if (step.Step == 3)
                w.Take(HasTenChiJin);
            else
                w.Give(HasTenChiJin, w.Left(HasTenChiJin), signs);
            Hold(w, step.Step == 3 ? 1.5 : 1);
            return;
        }

        // Anything else spoils the signs that have been made.
        w.Take(HasMudra);
        if (FactOf(skill)!.Kind != SkillKind.Ability)
        {
            this.Attack(w, skill, target);
            return;
        }

        switch (skill)
        {
            case ShadeShift:
                w.Guard(0.2, 20);
                break;
            case Mug:
                Hit(w, skill, target, 150);
                Mark(w, skill, target, HasMug, 20);
                break;
            case Dokumori:
                Hit(w, skill, target, 400);
                Mark(w, skill, target, HasDokumori, 20);
                this.Give(w, 40);
                if (level >= 96)
                    w.Give(HasHigi, 30);
                break;
            case TrickAttack:
                Hit(w, skill, target, 400);
                Mark(w, skill, target, HasTrickAttack, 15);
                w.Take(HasShadowWalker);
                break;
            case KunaisBane:
                Hit(w, skill, target, 700);
                Mark(w, skill, target, HasKunaisBane, 15);
                w.Take(HasShadowWalker);
                break;
            case Assassinate:
                Hit(w, skill, target, 200);
                break;
            case DreamWithinADream:
                Hit(w, skill, target, 540);
                break;
            case Kassatsu:
                w.Give(HasKassatsu, 15);
                break;
            case TenChiJin:
                w.Give(HasTenChiJin, 6, 0);
                if (level >= 100)
                    w.Give(HasTenriJindo, 30);
                break;
            case TenriJindo:
                Hit(w, skill, target, 1100);
                w.Take(HasTenriJindo);
                break;
            case Meisui:
                w.Take(HasShadowWalker);
                this.Give(w, 50);
                if (level >= 88)
                    w.Give(HasMeisui, 30);
                break;
            case Bunshin:
                this.Ninki -= 50;
                w.Give(HasBunshin, 30, 5);
                if (level >= 82)
                    w.Give(HasPhantomReady, 45);
                break;
            case HellfrogMedium:
                this.Ninki -= 50;
                Hit(w, skill, target, 250);
                break;
            case DeathfrogMedium:
                this.Ninki -= 50;
                Hit(w, skill, target, 400);
                w.Take(HasHigi);
                break;
            case Bhavacakra or ZeshoMeppo:
                this.Ninki -= 50;
                Hit(w, skill, target, (skill == ZeshoMeppo ? 700 : level >= 94 ? 400 : 350) + (w.Has(HasMeisui) ? 150 : 0));
                w.Take(HasMeisui);
                if (skill == ZeshoMeppo)
                    w.Take(HasHigi);
                break;
        }
    }

    private void Cast(World w, uint skill, Dummy? target, double factor)
    {
        var level = w.Level;
        var isLast = level >= 94;
        switch (skill)
        {
            case FumaShuriken:
                Hit(w, skill, target, (isLast ? 500 : 450) * factor);
                break;
            case Katon:
                Hit(w, skill, target, 350 * factor);
                this.Shake(w);
                break;
            case GokaMekkyaku:
                Hit(w, skill, target, 850 * factor);
                this.Shake(w);
                break;
            case Raiton:
                Hit(w, skill, target, (isLast ? 740 : 650) * factor);
                if (level >= 90)
                    w.Give(HasRaijuReady, 30, Math.Min(3, w.Stacks(HasRaijuReady) + 1));
                break;
            case Hyoton:
                Hit(w, skill, target, 350 * factor);
                break;
            case HyoshoRanryu:
                Hit(w, skill, target, 1300 * factor);
                break;
            case Huton:
                Hit(w, skill, target, 240 * factor);
                w.Give(HasShadowWalker, 20);
                break;
            case Suiton:
                Hit(w, skill, target, (isLast ? 580 : 500) * factor);
                w.Give(HasShadowWalker, 20);
                break;
            case Doton:
                // A few more points for Kassatsu are left out, nobody uses it for that.
                w.Give(HasDoton, 18);
                this.dotonEnd = w.Now + 18.1;
                this.nextDoton = w.Now;
                break;
        }
    }

    private void Attack(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var (isSecond, isThird, isFourth) = (level >= 74, level >= 84, level >= 94);
        var isArea = skill is DeathBlossom or HakkeMujinsatsu;

        if (w.Has(HasBunshin) && skill != PhantomKamaitachi)
        {
            foreach (var enemy in w.HitBy(skill, target).ToArray())
                w.Strike(enemy, (isArea ? 80 : 160) * Shadow * OfAll(w, enemy));
            this.Give(w, 5);
            w.TakeOne(HasBunshin);
        }

        switch (skill)
        {
            case PhantomKamaitachi:
                // It also hits everything around the target.
                foreach (var enemy in w.HitBy(Katon, target).ToArray())
                    w.Strike(enemy, 700 * Shadow * OfAll(w, enemy));
                this.Shake(w);
                this.Give(w, 10);
                w.Take(HasPhantomReady);
                return;
            case FleetingRaiju:
                Hit(w, skill, target, isFourth ? 700 : 560);
                this.Give(w, 5);
                w.TakeOne(HasRaijuReady);
                return;
            case ThrowingDagger:
                Hit(w, skill, target, isThird ? 200 : 120);
                this.Give(w, 5);
                return;
        }

        w.Take(HasRaijuReady);
        var last = w.Combo;
        var isStronger = skill == AeolianEdge && this.Kazematoi > 0;
        var (potency, comboed) = skill switch
        {
            SpinningEdge => (isFourth ? 300 : isThird ? 220 : 180, true),
            GustSlash => Combo(isFourth ? 240 : isThird ? 160 : isSecond ? 120 : 100, 160, last == SpinningEdge),
            AeolianEdge => Combo(isFourth ? 280 : isSecond ? 200 : 160, 180, last == GustSlash),
            ArmorCrush => Combo(isFourth ? 300 : isSecond ? 200 : 160, 200, last == GustSlash),
            DeathBlossom => (100, true),
            HakkeMujinsatsu => Combo(100, 20, last == DeathBlossom),
            _ => throw new InvalidOperationException($"{skill}"),
        };
        Hit(w, skill, target, potency + (isStronger ? 100 : 0));
        if (isStronger)
            this.Kazematoi--;
        if (comboed)
        {
            this.Give(w, skill is AeolianEdge or ArmorCrush ? level >= 84 ? 15 : level >= 78 ? 10 : 5 : 5);
            if (skill == ArmorCrush)
                this.Kazematoi = Math.Min(5, this.Kazematoi + 2);
            if (skill == HakkeMujinsatsu)
                this.Shake(w);
        }

        // After the last hit there is no combo that could go on.
        if (skill == SpinningEdge || comboed && skill == GustSlash || skill == DeathBlossom && level >= 52)
            w.SetCombo(skill);
        else
            w.Combo = 0;

        static (int, bool) Combo(int alone, int more, bool isRight) => (isRight ? alone + more : alone, isRight);
    }
}
