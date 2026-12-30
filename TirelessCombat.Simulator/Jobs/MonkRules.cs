using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Monk;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Pugilist and Monk in patch 7.58. Every positional hits, for both sides.</summary>
public sealed class MonkRules() : JobRules(Monk.Facts)
{
    private const double BeastsLast = 20;

    public int Chakra;
    public int OpoOpoFury;
    public int RaptorFury;
    public int CoeurlFury;
    public Nadi Nadi;
    public double BeastsEnd;
    private readonly List<BeastChakra> beasts = [];
    private bool hasWind;

    public override Job Job => Job.MNK;

    public override double AutoDelay => 2.56;

    /// <summary>Riddle of Wind makes them come twice as often.</summary>
    public override double AutoPotency => this.hasWind ? 180 : 90;

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Chakra => this.Chakra,
        Core.Jobs.Gauge.LunarNadi => this.Nadi.HasFlag(Nadi.Lunar) ? 1 : 0,
        Core.Jobs.Gauge.SolarNadi => this.Nadi.HasFlag(Nadi.Solar) ? 1 : 0,
        Core.Jobs.Gauge.OpoOpoFury => this.OpoOpoFury,
        Core.Jobs.Gauge.RaptorFury => this.RaptorFury,
        Core.Jobs.Gauge.CoeurlFury => this.CoeurlFury,
        Core.Jobs.Gauge.OpoOpoChakra => this.Beasts(BeastChakra.OpoOpo),
        Core.Jobs.Gauge.RaptorChakra => this.Beasts(BeastChakra.Raptor),
        Core.Jobs.Gauge.CoeurlChakra => this.Beasts(BeastChakra.Coeurl),
        Core.Jobs.Gauge.Blitz => this.beasts.Count == 0 ? 0 : Math.Max(0, this.BeastsEnd - w.Now),
        _ => 0,
    };

    public override object Gauge(World w)
    {
        BeastChakra[] all = [.. this.beasts, .. Enumerable.Repeat(BeastChakra.None, 3 - this.beasts.Count)];
        return new MNKGauge
        {
            Chakra = (byte)this.Chakra,
            BeastChakra = all,
            BeastChakra1 = all[0],
            BeastChakra2 = all[1],
            BeastChakra3 = all[2],
            Nadi = this.Nadi,
            OpoOpoFury = this.OpoOpoFury,
            RaptorFury = this.RaptorFury,
            CoeurlFury = this.CoeurlFury,
            BlitzTimeRemaining = (ushort)(this.beasts.Count == 0 ? 0 : Math.Max(0, this.BeastsEnd - w.Now) * 1000),
        };
    }

    public override double Haste(World w) => w.Level >= 76 ? 0.8 : w.Level >= 40 ? 0.85 : w.Level >= 20 ? 0.9 : 0.95;

    public override uint CooldownOf(uint skill) => skill switch
    {
        TheForbiddenChakra => SteelPeak,
        Enlightenment => HowlingFist,
        _ => skill,
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        switch (skill)
        {
            case Bootshine or LeapingOpo:
                return level >= 92 ? LeapingOpo : Bootshine;
            case TrueStrike or RisingRaptor:
                return level >= 92 ? RisingRaptor : TrueStrike;
            case SnapPunch or PouncingCoeurl:
                return level >= 92 ? PouncingCoeurl : SnapPunch;
            case ArmOfTheDestroyer or ShadowOfTheDestroyer:
                return level >= 82 ? ShadowOfTheDestroyer : ArmOfTheDestroyer;
            case SteelPeak or TheForbiddenChakra:
                return level >= 54 ? TheForbiddenChakra : SteelPeak;
            case SteeledMeditation or ForbiddenMeditation:
                return level >= 54 ? ForbiddenMeditation : SteeledMeditation;
            case HowlingFist or Enlightenment:
                return level >= 74 ? Enlightenment : HowlingFist;
            case InspiritedMeditation or EnlightenedMeditation:
                return level >= 74 ? EnlightenedMeditation : InspiritedMeditation;
            case RiddleOfEarth when w.Has(HasEarthsRumination):
                return EarthsReply;
            case MasterfulBlitz when this.beasts.Count == 3 && level >= 60:
                var kinds = this.beasts.Distinct().Count();
                if (this.Nadi == (Nadi.Lunar | Nadi.Solar))
                    return level >= 90 ? PhantomRush : TornadoKick;
                return kinds switch
                {
                    1 => level >= 92 ? ElixirBurst : ElixirField,
                    2 => CelestialRevolution,
                    _ => level >= 86 ? RisingPhoenix : FlintStrike,
                };
            default:
                return skill;
        }
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        TrueStrike or RisingRaptor or TwinSnakes or FourPointFury => this.IsIn(w, HasRaptorForm),
        SnapPunch or PouncingCoeurl or Demolish or Rockbreaker => this.IsIn(w, HasCoeurlForm),
        SteelPeak or TheForbiddenChakra or HowlingFist or Enlightenment => w.InFight && this.Chakra >= 5,
        // They hold up the weaponskills, and the weaponskills them.
        SteeledMeditation or ForbiddenMeditation or InspiritedMeditation or EnlightenedMeditation => this.Chakra < 5 && w.TurnLeft <= 0,
        PerfectBalance => w.InFight && this.beasts.Count == 0,
        MasterfulBlitz => false,
        ElixirField or ElixirBurst or FlintStrike or RisingPhoenix or CelestialRevolution or TornadoKick or PhantomRush => this.Now(w, MasterfulBlitz) == skill,
        EarthsReply => w.Has(HasEarthsRumination),
        WindsReply => w.Has(HasWindsRumination),
        FiresReply => w.Has(HasFiresRumination),
        _ => true,
    };

    public override double Buffs(World w) => (w.Has(HasRiddleOfFire) ? 1.15 : 1) * (w.Has(HasBrotherhood) ? 1.05 : 1);

    public override double Defence(World w) => w.Has(HasRiddleOfEarth) ? 0.8 : 1;

    public override void Pass(World w)
    {
        this.hasWind = w.Has(HasRiddleOfWind);
        if (this.beasts.Count > 0 && this.BeastsEnd <= w.Now)
            this.beasts.Clear();
        if (this.Chakra > 5 && !w.Has(HasBrotherhood))
            this.Chakra = 5;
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
            case SteelPeak:
                w.Hit(skill, target, 180);
                this.Chakra -= 5;
                break;
            case TheForbiddenChakra:
                w.Hit(skill, target, level >= 84 ? 400 : 310);
                this.Chakra -= 5;
                break;
            case HowlingFist:
                w.Hit(skill, target, 100);
                this.Chakra -= 5;
                break;
            case Enlightenment:
                w.Hit(skill, target, 160);
                this.Chakra -= 5;
                break;
            case SteeledMeditation or ForbiddenMeditation or InspiritedMeditation or EnlightenedMeditation:
                this.Chakra = w.InFight ? this.Chakra + 1 : 5;
                // It is an ability, but takes a short turn of its own.
                w.Woven.Clear();
                w.TurnLength = 1;
                w.TurnEnd = w.Now + 1;
                break;
            case PerfectBalance:
                w.Give(HasPerfectBalance, 20, 3);
                break;
            case RiddleOfFire:
                w.Give(HasRiddleOfFire, 20);
                if (level >= 100)
                    w.Give(HasFiresRumination, 20);
                break;
            case Brotherhood:
                w.Give(HasBrotherhood, 20);
                break;
            case RiddleOfWind:
                w.Give(HasRiddleOfWind, 15);
                if (level >= 96)
                    w.Give(HasWindsRumination, 15);
                break;
            case RiddleOfEarth:
                w.Give(HasRiddleOfEarth, 10);
                w.Give(HasEarthsRumination, 30);
                break;
            case EarthsReply:
                w.Heal(0.1);
                w.Take(HasEarthsRumination);
                break;
            case Mantra:
                w.Give(HasMantra, 15);
                break;
        }
    }

    private int Beasts(BeastChakra kind) => this.beasts.Count(x => x == kind);

    private bool IsIn(World w, uint form) => w.Has(form) || w.Has(HasPerfectBalance) || w.Has(HasFormlessFist);

    private void Attack(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        if (skill == FormShift)
        {
            w.Give(HasFormlessFist, 30);
            return;
        }

        var isMaster = level >= 84;
        var isGrand = level >= 94;
        var isOpo = this.IsIn(w, HasOpoOpoForm);
        var potency = skill switch
        {
            Bootshine => (isMaster ? 220 : 180) + Spend(ref this.OpoOpoFury, 200),
            LeapingOpo => 260 + Spend(ref this.OpoOpoFury, 200),
            DragonKick => isGrand ? 320 : isMaster ? 280 : 240,
            TrueStrike => (isMaster ? 300 : 260) + Spend(ref this.RaptorFury, 200),
            RisingRaptor => 340 + Spend(ref this.RaptorFury, 200),
            TwinSnakes => isGrand ? 420 : isMaster ? 380 : 340,
            SnapPunch => (isMaster ? 330 : 290) + Spend(ref this.CoeurlFury, 150),
            PouncingCoeurl => 370 + Spend(ref this.CoeurlFury, 150),
            Demolish => isGrand ? 420 : isMaster ? 380 : 340,
            ArmOfTheDestroyer => isOpo ? 120 : 110,
            ShadowOfTheDestroyer => 120,
            FourPointFury => 140,
            Rockbreaker => 150,
            SixSidedStar => (isGrand ? 780 : 710) + 80 * this.Chakra,
            ElixirField or FlintStrike => 800,
            ElixirBurst or RisingPhoenix => 900,
            CelestialRevolution => 600,
            TornadoKick => 1200,
            PhantomRush => isGrand ? 1500 : 1400,
            WindsReply => 1040,
            FiresReply => 1400,
            _ => throw new InvalidOperationException($"{skill}"),
        };

        var isCritical = isOpo && skill is Bootshine or LeapingOpo or ShadowOfTheDestroyer;
        var hits = w.HitBy(skill, target).Count();
        var strength = CriticalStrength(level);
        var falls = skill is ElixirField or FlintStrike or ElixirBurst or RisingPhoenix or TornadoKick or PhantomRush or WindsReply or FiresReply;
        w.Hit(skill, target, potency, falls ? 0.65 : 1, isCritical ? strength / (1 + CriticalRate(level) * (strength - 1)) : 1);

        this.Open(w, skill, hits, isCritical);
        this.Change(w, skill, isOpo);

        static int Spend(ref int fury, int more)
        {
            if (fury <= 0)
                return 0;
            fury--;
            return more;
        }
    }

    /// <summary>Critical hits open a chakra, and under Brotherhood every weaponskill does.</summary>
    private void Open(World w, uint skill, int hits, bool isCritical)
    {
        if (skill == SixSidedStar)
        {
            this.Chakra = 0;
            return;
        }

        var most = w.Has(HasBrotherhood) ? 10 : 5;
        if (w.Level >= 38 && (isCritical || w.Luck.NextDouble() < 1 - Math.Pow(1 - CriticalRate(w.Level), hits)) && (w.Level >= 74 || w.Luck.NextDouble() < 0.8))
            this.Chakra++;
        if (w.Has(HasBrotherhood) && (w.Level >= 88 || w.Luck.NextDouble() < 0.2))
            this.Chakra++;
        this.Chakra = Math.Min(most, this.Chakra);
    }

    private void Change(World w, uint skill, bool isOpo)
    {
        var (form, beast) = skill switch
        {
            Bootshine or LeapingOpo or DragonKick or ArmOfTheDestroyer or ShadowOfTheDestroyer => (HasRaptorForm, BeastChakra.OpoOpo),
            TrueStrike or RisingRaptor or TwinSnakes or FourPointFury => (HasCoeurlForm, BeastChakra.Raptor),
            SnapPunch or PouncingCoeurl or Demolish or Rockbreaker => (HasOpoOpoForm, BeastChakra.Coeurl),
            _ => (0u, BeastChakra.None),
        };

        switch (skill)
        {
            case DragonKick when isOpo:
                this.OpoOpoFury = 1;
                break;
            case TwinSnakes:
                this.RaptorFury = 1;
                break;
            case Demolish:
                this.CoeurlFury = 2;
                break;
            case FiresReply:
                w.Take(HasFiresRumination);
                w.Give(HasFormlessFist, 30);
                break;
            case WindsReply:
                w.Take(HasWindsRumination);
                break;
            case ElixirField or ElixirBurst or FlintStrike or RisingPhoenix or CelestialRevolution or TornadoKick or PhantomRush:
                this.beasts.Clear();
                this.Nadi = skill switch
                {
                    TornadoKick or PhantomRush => 0,
                    ElixirField or ElixirBurst => this.Nadi | Nadi.Lunar,
                    CelestialRevolution => this.Nadi.HasFlag(Nadi.Lunar) ? this.Nadi | Nadi.Solar : this.Nadi | Nadi.Lunar,
                    _ => this.Nadi | Nadi.Solar,
                };
                w.Give(HasFormlessFist, 30);
                break;
        }

        if (form == 0)
            return;

        if (w.Has(HasPerfectBalance))
        {
            w.TakeOne(HasPerfectBalance);
            if (w.Level >= 60 && this.beasts.Count < 3)
            {
                this.beasts.Add(beast);
                this.BeastsEnd = w.Now + BeastsLast;
            }
        }
        else
        {
            w.Take(HasFormlessFist);
        }

        foreach (var old in new[] { HasOpoOpoForm, HasRaptorForm, HasCoeurlForm })
            w.Take(old);
        w.Give(form, 30);
    }
}
