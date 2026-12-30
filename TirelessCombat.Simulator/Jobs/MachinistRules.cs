using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Machinist;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Machinist in patch 7.58. The game begins it at level 30, but knows its skills from level 1 on.</summary>
public sealed class MachinistRules() : JobRules(Machinist.Facts)
{
    /// <summary>What a pet really does of the strength in its text.</summary>
    private const double Pet = 0.92;

    private int heat;
    private int battery;
    private int summonedWith;

    /// <summary>The hits of the turret or the Queen that are still to come.</summary>
    private readonly List<(double At, double Potency, bool IsLast)> robot = [];

    private double robotEnd;
    private Dummy? burning;
    private int burningHits;
    private double nextFlame;
    private int flames;

    public override Job Job => Job.MCH;

    public override double AutoDelay => 2.64;

    // The flames hold back the gun.
    public override double AutoPotency => this.nextFlame > 0 ? 0 : 80;

    public override double AutoRange => 25;

    public override bool HasPet => this.robot.Count > 0;

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Heat => this.heat,
        Core.Jobs.Gauge.Battery => this.battery,
        Core.Jobs.Gauge.Robot => this.robot.Count > 0 ? this.robotEnd - w.Now : 0,
        _ => 0,
    };

    public override object Gauge(World w) => new MCHGauge
    {
        Heat = (byte)this.heat,
        Battery = (byte)this.battery,
        IsOverheated = w.Has(HasOverheated),
        OverheatTimeRemaining = (short)(w.Left(HasOverheated) * 1000),
        IsRobotActive = this.robot.Count > 0,
        SummonTimeRemaining = (short)(this.robot.Count > 0 ? (this.robotEnd - w.Now) * 1000 : 0),
        LastSummonBatteryPower = (byte)this.summonedWith,
    };

    public override int Charges(uint skill, int level) => skill switch
    {
        Reassemble => level >= 84 ? 2 : 1,
        GaussRound or Ricochet => level >= 74 ? 3 : 2,
        Drill or Bioblaster => level >= 94 ? 2 : 1,
        _ => base.Charges(skill, level),
    };

    public override uint CooldownOf(uint skill) => skill switch
    {
        Bioblaster => Drill,
        AirAnchor => HotShot,
        AutomatonQueen => RookAutoturret,
        QueenOverdrive => RookOverdrive,
        DoubleCheck => GaussRound,
        Checkmate => Ricochet,
        _ => skill,
    };

    public override double RecastOf(World w, uint skill) => skill == Tactician && w.Level >= 88 ? 90 : base.RecastOf(w, skill);

    public override double TurnOf(World w, uint skill) => skill is HeatBlast or BlazingShot or AutoCrossbow ? 1.5 : base.TurnOf(w, skill);

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        return skill switch
        {
            SplitShot or HeatedSplitShot => level >= 54 ? HeatedSplitShot : SplitShot,
            SlugShot or HeatedSlugShot => level >= 60 ? HeatedSlugShot : SlugShot,
            CleanShot or HeatedCleanShot => level >= 64 ? HeatedCleanShot : CleanShot,
            HotShot or AirAnchor => level >= 76 ? AirAnchor : HotShot,
            HeatBlast or BlazingShot => level >= 68 ? BlazingShot : HeatBlast,
            SpreadShot or Scattergun => level >= 82 ? Scattergun : SpreadShot,
            GaussRound or DoubleCheck => level >= 92 ? DoubleCheck : GaussRound,
            Ricochet or Checkmate => level >= 92 ? Checkmate : Ricochet,
            RookAutoturret or AutomatonQueen => level >= 80 ? AutomatonQueen : RookAutoturret,
            RookOverdrive or QueenOverdrive => level >= 80 ? QueenOverdrive : RookOverdrive,
            Wildfire when w.Has(HasWildfire) => Detonator,
            ChainSaw when w.Has(HasExcavatorReady) => Excavator,
            BarrelStabilizer when w.Has(HasFullMetalMachinist) => FullMetalField,
            _ => skill,
        };
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        Hypercharge => this.heat >= 50 || w.Has(HasHypercharged),
        HeatBlast or BlazingShot or AutoCrossbow => w.Has(HasOverheated),
        RookAutoturret or AutomatonQueen => this.battery >= 50 && this.robot.Count == 0,
        RookOverdrive or QueenOverdrive => this.robot.Count > 0,
        Detonator => w.Has(HasWildfire),
        BarrelStabilizer => w.InFight,
        // It takes the place of a weaponskill, and nobody can walk with it.
        Flamethrower => w.TurnLeft <= 0 && !w.IsMoving,
        Excavator => w.Has(HasExcavatorReady),
        FullMetalField => w.Has(HasFullMetalMachinist),
        _ => true,
    };

    public override double Buffs(World w) => 1;

    public override void Pass(World w)
    {
        foreach (var hit in this.robot.Where(x => x.At <= w.Now).ToArray())
        {
            this.robot.Remove(hit);
            if ((w.Target is { IsAlive: true } target ? target : w.Alive.FirstOrDefault()) is { } enemy)
                w.Strike(enemy, hit.Potency * Pet);
        }

        if (this.burning is not null && !w.Has(HasWildfire))
            this.Detonate(w);

        if (this.nextFlame <= 0)
            return;
        if (w.IsMoving || this.flames <= 0 || !w.Alive.Any(x => x.Distance <= 12))
        {
            this.StopFlames(w);
            w.TurnEnd = w.Now;
            return;
        }

        if (w.Now >= this.nextFlame)
        {
            this.nextFlame += 1;
            this.flames--;
            this.Burn(w);
        }
    }

    private void Burn(World w)
    {
        foreach (var enemy in w.Alive.Where(x => x.Distance <= 12).ToArray())
            w.Strike(enemy, 120);
    }

    private void StopFlames(World w)
    {
        this.nextFlame = 0;
        w.Take(HasFlamethrower);
    }

    private void Detonate(World w)
    {
        // It is never critical, so what Strike adds for luck is taken away again.
        var luck = 1 + CriticalRate(w.Level) * (CriticalStrength(w.Level) - 1);
        if (this.burning is { IsAlive: true } enemy)
            w.Strike(enemy, (w.Level >= 78 ? 240 : 100) * Math.Min(6, this.burningHits) / luck);
        this.burning?.Effects.Remove(HasWildfireOn);
        this.burning = null;
        w.Take(HasWildfire);
    }

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        if (skill != Flamethrower && this.nextFlame > 0)
            this.StopFlames(w);
        if (FactOf(skill)!.Kind != SkillKind.Ability)
        {
            this.Attack(w, skill, target);
            if (this.burning is not null && w.HitBy(skill, target).Contains(this.burning) || target == this.burning)
                this.burningHits++;
            return;
        }

        switch (skill)
        {
            case Reassemble:
                w.Give(HasReassembled, 5);
                break;
            case GaussRound:
                w.Hit(skill, target, 130);
                break;
            case Ricochet:
                w.Hit(skill, target, 130, 0.7);
                break;
            case DoubleCheck or Checkmate:
                w.Hit(skill, target, 180, 0.7);
                break;
            case Hypercharge:
                if (w.Has(HasHypercharged))
                    w.Take(HasHypercharged);
                else
                    this.heat -= 50;
                w.Give(HasOverheated, 10, 5);
                break;
            case Wildfire:
                w.Give(HasWildfire, 10);
                target!.Effects[HasWildfireOn] = w.Now + 10;
                this.burning = target;
                this.burningHits = 0;
                break;
            case Detonator:
                this.Detonate(w);
                break;
            case BarrelStabilizer:
                w.Give(HasHypercharged, 30);
                if (level >= 100)
                    w.Give(HasFullMetalMachinist, 30);
                break;
            case RookAutoturret or AutomatonQueen:
                this.Deploy(w, skill == AutomatonQueen);
                break;
            case RookOverdrive or QueenOverdrive:
                var last = this.robot.Where(x => x.IsLast).ToArray();
                this.robot.Clear();
                foreach (var (at, potency, _) in last)
                    this.robot.Add((w.Now + 0.7 + at - last[0].At, potency, true));
                this.robotEnd = this.robot[^1].At;
                break;
            case Flamethrower:
                // In the game a weaponskill could end it early. That is never worth it, so here nobody can.
                w.TurnEnd = w.Now + 10;
                w.Give(HasFlamethrower, 10);
                this.nextFlame = w.Now + 1;
                this.flames = 10;
                this.Burn(w);
                break;
            case Tactician:
                w.Give(HasTactician, 15);
                break;
            case Dismantle:
                target!.Effects[HasDismantled] = w.Now + 10;
                break;
        }
    }

    public override double Weakened(World w, Dummy enemy) => enemy.Effects.GetValueOrDefault(HasDismantled) > w.Now ? 0.9 : 1;

    /// <summary>It is twice as strong with a full battery as with half of it.</summary>
    private void Deploy(World w, bool isQueen)
    {
        var part = this.battery / 100.0;
        this.summonedWith = this.battery;
        this.battery = 0;
        if (isQueen)
        {
            this.robot.Add((w.Now + 5.5, 480 * part, false));
            for (var i = 0; i < 4; i++)
                this.robot.Add((w.Now + 7 + 1.5 * i, 240 * part, false));
            this.robot.Add((w.Now + 13.5, 680 * part, true));
            if (w.Level >= 86)
                this.robot.Add((w.Now + 15.5, 780 * part, true));
        }
        else
        {
            for (var i = 1; i <= 4; i++)
                this.robot.Add((w.Now + 2 * i, 70 * part, false));
            this.robot.Add((w.Now + 9, 320 * part, true));
        }

        this.robotEnd = this.robot[^1].At;
    }

    private void Attack(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var last = w.Combo;
        var (isFirst, isSecond) = (level >= 84, level >= 94);
        var potency = skill switch
        {
            SplitShot => 140,
            HeatedSplitShot => isSecond ? 220 : isFirst ? 200 : 180,
            SlugShot => last is SplitShot or HeatedSplitShot ? 210 : 100,
            HeatedSlugShot => last is SplitShot or HeatedSplitShot ? isSecond ? 320 : isFirst ? 300 : 280 : isSecond ? 140 : isFirst ? 120 : 100,
            CleanShot => last is SlugShot or HeatedSlugShot ? 270 : 100,
            HeatedCleanShot => last is SlugShot or HeatedSlugShot ? isSecond ? 420 : isFirst ? 380 : 360 : isSecond ? 160 : isFirst ? 120 : 100,
            HotShot => 240,
            HeatBlast => 200,
            BlazingShot => isSecond ? 240 : 220,
            Drill or AirAnchor or ChainSaw => isSecond ? 660 : 620,
            Excavator => 660,
            FullMetalField => 900,
            SpreadShot => 110,
            Scattergun => 130,
            AutoCrossbow => isSecond ? 180 : 140,
            Bioblaster => 50,
            _ => throw new InvalidOperationException($"{skill}"),
        };

        if (w.Has(HasOverheated))
        {
            if (FactOf(skill)!.Shape == SkillShape.One)
                potency += 20;
            if (skill is HeatBlast or BlazingShot or AutoCrossbow)
                w.TakeOne(HasOverheated);
        }

        var factor = 1.0;
        if (skill == FullMetalField)
            factor = this.Certain(w);
        else if (w.Has(HasReassembled))
        {
            factor = this.Certain(w);
            w.Take(HasReassembled);
        }

        w.Hit(skill, target, potency, skill is ChainSaw or Excavator or FullMetalField ? 0.75 : 1, factor);

        switch (skill)
        {
            case HeatBlast or BlazingShot:
                w.Shorten(GaussRound, 15);
                w.Shorten(Ricochet, 15);
                break;
            case Bioblaster:
                foreach (var enemy in w.HitBy(skill, target).ToArray())
                    w.Burn(HasBioblaster, enemy, 50, 15);
                break;
            case ChainSaw when level >= 96:
                w.Give(HasExcavatorReady, 30);
                break;
            case Excavator:
                w.Take(HasExcavatorReady);
                break;
            case FullMetalField:
                w.Take(HasFullMetalMachinist);
                break;
        }

        // The combo only counts if it was the right one.
        var isCombo = skill switch
        {
            SplitShot or HeatedSplitShot => true,
            SlugShot or HeatedSlugShot => last is SplitShot or HeatedSplitShot,
            CleanShot or HeatedCleanShot => last is SlugShot or HeatedSlugShot,
            _ => false,
        };
        if (level >= 30 && (isCombo || skill is SpreadShot or Scattergun))
            this.heat = Math.Min(100, this.heat + (skill == Scattergun ? 10 : 5));
        if (level >= 40)
            this.battery = Math.Min(100, this.battery + (skill is HotShot or AirAnchor or ChainSaw or Excavator ? 20 : isCombo && skill is CleanShot or HeatedCleanShot ? 10 : 0));

        if (skill is SplitShot or HeatedSplitShot or SlugShot or HeatedSlugShot && isCombo)
            w.SetCombo(skill is SplitShot or HeatedSplitShot ? SplitShot : SlugShot);
        else if (skill is SlugShot or HeatedSlugShot or CleanShot or HeatedCleanShot or SpreadShot or Scattergun)
            w.Combo = 0;
    }
}
