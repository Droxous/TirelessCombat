using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Reaper;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Reaper in patch 7.58. Every positional hits, for both sides.</summary>
public sealed class ReaperRules() : JobRules(Reaper.Facts)
{
    /// <summary>How many of the group help with Plentiful Harvest.</summary>
    private const int Helpers = 4;

    private int soul;
    private int shroud;
    private int lemure;
    private int voids;
    private readonly HashSet<Dummy> dead = [];

    public override Job Job => Job.RPR;

    public override double AutoDelay => 3.2;

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Soul => this.soul,
        Core.Jobs.Gauge.Shroud => this.shroud,
        Core.Jobs.Gauge.Lemure => this.lemure,
        Core.Jobs.Gauge.Void => this.voids,
        _ => 0,
    };

    public override object Gauge(World w) => new RPRGauge
    {
        Soul = (byte)this.soul,
        Shroud = (byte)this.shroud,
        EnshroudedTimeRemaining = (ushort)(w.Left(HasEnshrouded) * 1000),
        LemureShroud = (byte)this.lemure,
        VoidShroud = (byte)this.voids,
    };

    public override int Charges(uint skill, int level) => skill is SoulSlice or SoulScythe && level >= 78 ? 2 : 1;

    public override uint CooldownOf(uint skill) => skill switch
    {
        SoulScythe => SoulSlice,
        UnveiledGibbet or UnveiledGallows or GrimSwathe or LemuresSlice or LemuresScythe => BloodStalk,
        _ => skill,
    };

    public override double TurnOf(World w, uint skill) => skill is VoidReaping or CrossReaping or GrimReaping ? 1.5 : base.TurnOf(w, skill);

    public override double CastOf(World w, uint skill) => skill switch
    {
        Soulsow when !w.InFight => 0,
        Harpe when w.Has(HasEnhancedHarpe) => 0,
        _ => base.CastOf(w, skill),
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        var isAvatar = w.Has(HasEnshrouded);
        var isExecutioner = level >= 96 && w.Has(HasExecutioner);
        return skill switch
        {
            Gibbet => isAvatar ? VoidReaping : isExecutioner ? ExecutionersGibbet : Gibbet,
            Gallows => isAvatar ? CrossReaping : isExecutioner ? ExecutionersGallows : Gallows,
            Guillotine => isAvatar ? GrimReaping : isExecutioner ? ExecutionersGuillotine : Guillotine,
            BloodStalk when isAvatar => level >= 86 ? LemuresSlice : BloodStalk,
            BloodStalk when level >= 70 && w.Has(HasEnhancedGibbet) => UnveiledGibbet,
            BloodStalk when level >= 70 && w.Has(HasEnhancedGallows) => UnveiledGallows,
            GrimSwathe when isAvatar && level >= 86 => LemuresScythe,
            Gluttony when isAvatar && w.Has(HasOblatio) => Sacrificium,
            Communio when w.Has(HasPerfectioParata) => Perfectio,
            Soulsow when w.Has(HasSoulsow) => HarvestMoon,
            _ => skill,
        };
    }

    public override bool IsAllowed(World w, uint skill)
    {
        var isAvatar = w.Has(HasEnshrouded);
        return skill switch
        {
            Gibbet or Gallows or Guillotine => !isAvatar && w.Has(HasSoulReaver),
            ExecutionersGibbet or ExecutionersGallows or ExecutionersGuillotine => w.Has(HasExecutioner),
            VoidReaping or CrossReaping or GrimReaping or Communio => isAvatar && this.lemure > 0,
            LemuresSlice or LemuresScythe => isAvatar && this.voids >= 2,
            Sacrificium => isAvatar && w.Has(HasOblatio),
            BloodStalk or UnveiledGibbet or UnveiledGallows or GrimSwathe or Gluttony => !isAvatar && this.soul >= 50,
            Enshroud => !isAvatar && (this.shroud >= 50 || w.Has(HasIdealHost)),
            HarvestMoon => w.Has(HasSoulsow),
            Perfectio => w.Has(HasPerfectioParata),
            PlentifulHarvest => !isAvatar && w.Has(HasImmortalSacrifice) && !w.Has(HasBloodsownCircle),
            ShadowOfDeath or WhorlOfDeath or Harpe or Soulsow or ArcaneCircle or ArcaneCrest => true,
            _ => !isAvatar,
        };
    }

    /// <summary>For the weapon alone, which hits the target.</summary>
    public override double Buffs(World w) => Everywhere(w) * On(w, w.Target);

    private static double Everywhere(World w) => w.Has(HasArcaneCircle) ? 1.03 : 1;

    private static double On(World w, Dummy? enemy) => enemy is not null && enemy.Effects.GetValueOrDefault(HasDeathsDesign) > w.Now ? 1.1 : 1;

    public override void Pass(World w)
    {
        if (!w.Has(HasEnshrouded))
            (this.lemure, this.voids) = (0, 0);
        foreach (var enemy in w.Enemies.Where(x => !x.IsAlive))
        {
            if (this.dead.Add(enemy) && On(w, enemy) > 1)
                this.AddSoul(w, 10);
        }
    }

    public override void OnBroken(World w) => w.Take(HasCrest);

    private void AddSoul(World w, int count)
    {
        if (w.Level >= 50)
            this.soul = Math.Min(100, this.soul + count);
    }

    /// <summary>Death's Design is on each enemy alone.</summary>
    private void Hit(World w, uint skill, Dummy? target, double potency, double others = 1)
    {
        foreach (var enemy in w.HitBy(skill, target).ToArray())
            w.Strike(enemy, (enemy == target ? potency : potency * others) * Everywhere(w) * On(w, enemy));
    }

    public override void Apply(World w, uint skill, Dummy? target)
    {
        if (w.Has(HasBloodsownCircle) && w.Level >= 88 && !w.Has(HasImmortalSacrifice) && skill != ArcaneCircle)
            w.Give(HasImmortalSacrifice, 30, Helpers);
        if (FactOf(skill)!.Kind == SkillKind.Ability)
            this.Between(w, skill, target);
        else
            this.Attack(w, skill, target);
    }

    private void Between(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        switch (skill)
        {
            case ArcaneCrest:
                w.Guard(0.1, 5);
                w.Give(HasCrest, 5);
                break;
            case ArcaneCircle:
                w.Give(HasArcaneCircle, 20);
                if (level >= 88)
                    w.Give(HasBloodsownCircle, 6);
                break;
            case Enshroud:
                if (w.Has(HasIdealHost))
                    w.Take(HasIdealHost);
                else
                    this.shroud -= 50;
                w.Take(HasPerfectioParata);
                w.Take(HasEnhancedVoidReaping);
                w.Take(HasEnhancedCrossReaping);
                w.Give(HasEnshrouded, 30);
                (this.lemure, this.voids) = (5, 0);
                if (level >= 92)
                    w.Give(HasOblatio, 30);
                break;
            case BloodStalk:
                this.Hit(w, skill, target, 340);
                this.Reaver(w, 1);
                break;
            case UnveiledGibbet or UnveiledGallows:
                this.Hit(w, skill, target, level >= 94 ? 440 : 400);
                this.Reaver(w, 1);
                break;
            case GrimSwathe:
                this.Hit(w, skill, target, 140);
                this.Reaver(w, 1);
                break;
            case Gluttony:
                this.Hit(w, skill, target, 560, 0.75);
                this.Reaver(w, 2);
                break;
            case LemuresSlice:
                this.Hit(w, skill, target, level >= 94 ? 280 : 240);
                this.voids -= 2;
                break;
            case LemuresScythe:
                this.Hit(w, skill, target, 100);
                this.voids -= 2;
                break;
            case Sacrificium:
                this.Hit(w, skill, target, 700, 0.8);
                w.Take(HasOblatio);
                break;
        }
    }

    private void Reaver(World w, int count)
    {
        this.soul -= 50;
        if (w.Level < 70)
            return;
        w.Take(HasSoulReaver);
        w.Take(HasExecutioner);
        w.Give(count == 2 && w.Level >= 96 ? HasExecutioner : HasSoulReaver, 30, count);
    }

    private void Attack(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var isMaster = level >= 94;
        var isTrained = level >= 60;
        var last = w.Combo;

        switch (skill)
        {
            case Slice:
                this.Hit(w, skill, target, isMaster ? 420 : level >= 84 ? 320 : isTrained ? 300 : 140);
                break;
            case WaxingSlice:
                this.Hit(w, skill, target, (isMaster ? 260 : level >= 84 ? 160 : isTrained ? 140 : 100) + (last == Slice ? 240 : 0));
                break;
            case InfernalSlice:
                this.Hit(w, skill, target, (isMaster ? 280 : level >= 84 ? 180 : isTrained ? 140 : 100) + (last == WaxingSlice ? 320 : 0));
                break;
            case SpinningScythe:
                this.Hit(w, skill, target, isTrained ? 140 : 120);
                break;
            case NightmareScythe:
                this.Hit(w, skill, target, (isTrained ? 120 : 100) + (last == SpinningScythe ? 60 : 0));
                break;
            case ShadowOfDeath:
                this.Design(w, skill, target, isTrained ? 300 : 240);
                break;
            case WhorlOfDeath:
                this.Design(w, skill, target, isTrained ? 100 : 80);
                break;
            case SoulSlice:
                this.Hit(w, skill, target, isMaster ? 520 : 460);
                break;
            case SoulScythe:
                this.Hit(w, skill, target, 180);
                break;
            case Harpe:
                this.Hit(w, skill, target, isTrained ? 300 : 200);
                w.Take(HasEnhancedHarpe);
                break;
            case Soulsow:
                w.Give(HasSoulsow, 100000);
                break;
            case HarvestMoon:
                this.Hit(w, skill, target, isMaster ? 800 : 600, 0.6);
                w.Take(HasSoulsow);
                break;
            case Gibbet or Gallows or ExecutionersGibbet or ExecutionersGallows:
                var isGibbet = skill is Gibbet or ExecutionersGibbet;
                var potency = skill is ExecutionersGibbet or ExecutionersGallows ? 760 : isMaster ? 560 : 460;
                this.Hit(w, skill, target, potency + (w.Has(isGibbet ? HasEnhancedGibbet : HasEnhancedGallows) ? 60 : 0));
                w.Take(isGibbet ? HasEnhancedGibbet : HasEnhancedGallows);
                w.Give(isGibbet ? HasEnhancedGallows : HasEnhancedGibbet, 60);
                break;
            case Guillotine:
                this.Hit(w, skill, target, 200);
                break;
            case ExecutionersGuillotine:
                this.Hit(w, skill, target, 260);
                break;
            case VoidReaping or CrossReaping:
                var isVoid = skill == VoidReaping;
                this.Hit(w, skill, target, (isMaster ? 580 : 460) + (w.Has(isVoid ? HasEnhancedVoidReaping : HasEnhancedCrossReaping) ? 60 : 0));
                w.Take(isVoid ? HasEnhancedVoidReaping : HasEnhancedCrossReaping);
                w.Give(isVoid ? HasEnhancedCrossReaping : HasEnhancedVoidReaping, 30);
                break;
            case GrimReaping:
                this.Hit(w, skill, target, 220);
                break;
            case Communio:
                this.Hit(w, skill, target, 1100, 0.8);
                w.Take(HasEnshrouded);
                w.Take(HasOblatio);
                if (w.Has(HasPerfectioOcculta))
                {
                    w.Take(HasPerfectioOcculta);
                    w.Give(HasPerfectioParata, 30);
                }

                break;
            case PlentifulHarvest:
                this.Hit(w, skill, target, 720 + 40 * (w.Stacks(HasImmortalSacrifice) - 1), 0.8);
                w.Take(HasImmortalSacrifice);
                w.Give(HasIdealHost, 30);
                if (level >= 100)
                    w.Give(HasPerfectioOcculta, 30);
                break;
            case Perfectio:
                this.Hit(w, skill, target, 1300, 0.8);
                w.Take(HasPerfectioParata);
                break;
        }

        if (skill is Slice or WaxingSlice or InfernalSlice or SpinningScythe or NightmareScythe or Harpe or HarvestMoon)
            this.AddSoul(w, 10);
        if (skill is SoulSlice or SoulScythe)
            this.AddSoul(w, 50);

        if (skill is VoidReaping or CrossReaping or GrimReaping)
        {
            if (level >= 86)
                this.voids++;
            if (--this.lemure == 0)
            {
                w.Take(HasEnshrouded);
                w.Take(HasOblatio);
            }
        }

        // The right ones use up one of it, all others lose it.
        if (skill is Gibbet or Gallows or Guillotine or ExecutionersGibbet or ExecutionersGallows or ExecutionersGuillotine)
        {
            w.TakeOne(skill is Gibbet or Gallows or Guillotine ? HasSoulReaver : HasExecutioner);
            if (level >= 80)
                this.shroud = Math.Min(100, this.shroud + 10);
        }
        else
        {
            w.Take(HasSoulReaver);
            w.Take(HasExecutioner);
        }

        if (skill is Slice or SpinningScythe || skill == WaxingSlice && last == Slice)
            w.SetCombo(skill);
        else if (skill is WaxingSlice or InfernalSlice or NightmareScythe)
            w.Combo = 0;
    }

    private void Design(World w, uint skill, Dummy? target, double potency)
    {
        var hit = w.HitBy(skill, target).ToArray();
        // The first hit doesn't get anything from it yet.
        this.Hit(w, skill, target, potency);
        foreach (var enemy in hit)
            enemy.Effects[HasDeathsDesign] = Math.Min(w.Now + 60, Math.Max(w.Now, enemy.Effects.GetValueOrDefault(HasDeathsDesign)) + 30);
    }
}
