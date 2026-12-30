using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Viper;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Viper in patch 7.58. Every positional hits, for both sides.</summary>
public sealed class ViperRules() : JobRules(Viper.Facts)
{
    private int coils;
    private int offerings;
    private int tribute;
    private DreadCombo blade;
    private SerpentCombo tail;

    /// <summary>The weaponskill that Twinfang and Twinblood can follow, and which of them were not used yet.</summary>
    private uint twins;

    private bool hasFang;
    private bool hasBlood;

    /// <summary>The last hit after Reawaken.</summary>
    private uint generation;

    public override Job Job => Job.VPR;

    public override double AutoDelay => 2.64;

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Coils => this.coils,
        Core.Jobs.Gauge.Offerings => this.offerings,
        Core.Jobs.Gauge.Tribute => this.tribute,
        Core.Jobs.Gauge.DoubleBlade => (int)this.blade,
        _ => 0,
    };

    public override object Gauge(World w) => new VPRGauge
    {
        RattlingCoilStacks = (byte)this.coils,
        SerpentOffering = (byte)this.offerings,
        AnguineTribute = (byte)this.tribute,
        DreadCombo = this.blade,
        SerpentCombo = this.tail,
    };

    public override uint CooldownOf(uint skill) => skill switch
    {
        Vicepit => Vicewinder,
        TwinfangBite or TwinfangThresh or UncoiledTwinfang => Twinfang,
        TwinbloodBite or TwinbloodThresh or UncoiledTwinblood => Twinblood,
        DeathRattle or LastLash or FirstLegacy or SecondLegacy or ThirdLegacy or FourthLegacy => SerpentsTail,
        _ => skill,
    };

    public override double Haste(World w) => w.Has(HasSwiftscaled) ? 0.85 : 1;

    public override double TurnOf(World w, uint skill) => skill is Vicewinder or Vicepit ? 3 * this.Haste(w) : base.TurnOf(w, skill);

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        var isAwake = w.Has(HasReawakened) && this.tribute > 0;
        switch (skill)
        {
            case SteelFangs or SteelMaw when isAwake:
                return FirstGeneration;
            case ReavingFangs or ReavingMaw when isAwake:
                return SecondGeneration;
            case HuntersCoil or HuntersDen when isAwake:
                return ThirdGeneration;
            case SwiftskinsCoil or SwiftskinsDen when isAwake:
                return FourthGeneration;
            case Reawaken when isAwake && level >= 96:
                return Ouroboros;
            case SteelFangs when w.Combo is SteelFangs or ReavingFangs && level >= 5:
                return HuntersSting;
            case ReavingFangs when w.Combo is SteelFangs or ReavingFangs && level >= 20:
                return SwiftskinsSting;
            case SteelFangs or ReavingFangs when w.Combo is HuntersSting && level >= 30:
                return skill == SteelFangs ? FlankstingStrike : FlanksbaneFang;
            case SteelFangs or ReavingFangs when w.Combo is SwiftskinsSting && level >= 30:
                return skill == SteelFangs ? HindstingStrike : HindsbaneFang;
            case SteelMaw when w.Combo is SteelMaw or ReavingMaw && level >= 40:
                return HuntersBite;
            case ReavingMaw when w.Combo is SteelMaw or ReavingMaw && level >= 45:
                return SwiftskinsBite;
            case SteelMaw or ReavingMaw when w.Combo is HuntersBite or SwiftskinsBite && level >= 50:
                return skill == SteelMaw ? JaggedMaw : BloodiedMaw;
            case SerpentsTail:
                return this.tail switch
                {
                    SerpentCombo.DeathRattle => DeathRattle,
                    SerpentCombo.LastLash => LastLash,
                    SerpentCombo.FirstLegacy => FirstLegacy,
                    SerpentCombo.SecondLegacy => SecondLegacy,
                    SerpentCombo.ThirdLegacy => ThirdLegacy,
                    SerpentCombo.FourthLegacy => FourthLegacy,
                    _ => SerpentsTail,
                };
            case Twinfang when this.hasFang:
                return this.twins switch { UncoiledFury => UncoiledTwinfang, HuntersCoil or SwiftskinsCoil => TwinfangBite, _ => TwinfangThresh };
            case Twinblood when this.hasBlood:
                return this.twins switch { UncoiledFury => UncoiledTwinblood, HuntersCoil or SwiftskinsCoil => TwinbloodBite, _ => TwinbloodThresh };
            default:
                return skill;
        }
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        SerpentsTail or Twinfang or Twinblood => false,
        HuntersSting or SwiftskinsSting => w.Combo is SteelFangs or ReavingFangs,
        FlankstingStrike or FlanksbaneFang => w.Combo is HuntersSting,
        HindstingStrike or HindsbaneFang => w.Combo is SwiftskinsSting,
        HuntersBite or SwiftskinsBite => w.Combo is SteelMaw or ReavingMaw,
        JaggedMaw or BloodiedMaw => w.Combo is HuntersBite or SwiftskinsBite,
        HuntersCoil => this.blade is DreadCombo.Dreadwinder or DreadCombo.SwiftskinsCoil,
        SwiftskinsCoil => this.blade is DreadCombo.Dreadwinder or DreadCombo.HuntersCoil,
        HuntersDen => this.blade is DreadCombo.PitOfDread or DreadCombo.SwiftskinsDen,
        SwiftskinsDen => this.blade is DreadCombo.PitOfDread or DreadCombo.HuntersDen,
        UncoiledFury => this.coils > 0,
        SerpentsIre => w.InFight,
        Reawaken => this.offerings >= 50 || w.Has(HasReadyToReawaken),
        FirstGeneration or SecondGeneration or ThirdGeneration or FourthGeneration or Ouroboros => w.Has(HasReawakened) && this.tribute > 0,
        DeathRattle or LastLash or FirstLegacy or SecondLegacy or ThirdLegacy or FourthLegacy => this.Now(w, SerpentsTail) == skill,
        TwinfangBite or TwinfangThresh or UncoiledTwinfang => this.Now(w, Twinfang) == skill,
        TwinbloodBite or TwinbloodThresh or UncoiledTwinblood => this.Now(w, Twinblood) == skill,
        _ => true,
    };

    public override double Buffs(World w) => w.Has(HasHuntersInstinct) ? 1.1 : 1;

    public override void Pass(World w)
    {
        if (!w.Has(HasReawakened))
            this.tribute = 0;
    }

    public override void Apply(World w, uint skill, Dummy? target)
    {
        if (FactOf(skill)!.Kind == SkillKind.Ability)
            this.Between(w, skill, target);
        else
            this.Attack(w, skill, target);
    }

    private void Between(World w, uint skill, Dummy? target)
    {
        switch (skill)
        {
            case SerpentsIre:
                this.AddCoil(w);
                if (w.Level >= 90)
                    w.Give(HasReadyToReawaken, 30);
                break;
            case DeathRattle:
                w.Hit(skill, target, 280);
                this.tail = 0;
                break;
            case LastLash:
                w.Hit(skill, target, 120);
                this.tail = 0;
                break;
            case FirstLegacy or SecondLegacy or ThirdLegacy or FourthLegacy:
                w.Hit(skill, target, 320, 0.25);
                this.tail = 0;
                break;
            case TwinfangBite:
                w.Hit(skill, target, 120 + this.Use(w, HasHuntersVenom, 50));
                this.hasFang = false;
                if (this.twins == HuntersCoil && this.hasBlood)
                    w.Give(HasSwiftskinsVenom, 30);
                break;
            case TwinbloodBite:
                w.Hit(skill, target, 120 + this.Use(w, HasSwiftskinsVenom, 50));
                this.hasBlood = false;
                if (this.twins == SwiftskinsCoil && this.hasFang)
                    w.Give(HasHuntersVenom, 30);
                break;
            case TwinfangThresh:
                w.Hit(skill, target, 50 + this.Use(w, HasFellhuntersVenom, 30));
                this.hasFang = false;
                if (this.twins == HuntersDen && this.hasBlood)
                    w.Give(HasFellskinsVenom, 30);
                break;
            case TwinbloodThresh:
                w.Hit(skill, target, 50 + this.Use(w, HasFellskinsVenom, 30));
                this.hasBlood = false;
                if (this.twins == SwiftskinsDen && this.hasFang)
                    w.Give(HasFellhuntersVenom, 30);
                break;
            case UncoiledTwinfang:
                w.Hit(skill, target, 120 + this.Use(w, HasPoisedForTwinfang, 50), 0.25);
                this.hasFang = false;
                if (this.hasBlood)
                    w.Give(HasPoisedForTwinblood, 60);
                break;
            case UncoiledTwinblood:
                w.Hit(skill, target, 120 + this.Use(w, HasPoisedForTwinblood, 50), 0.25);
                this.hasBlood = false;
                break;
        }
    }

    /// <summary>What an effect adds to the hit that uses it up.</summary>
    private int Use(World w, uint effect, int potency)
    {
        if (!w.Has(effect))
            return 0;
        w.Take(effect);
        return potency;
    }

    private void AddCoil(World w) => this.coils = Math.Min(w.Level >= 88 ? 3 : 2, this.coils + 1);

    private void Attack(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var isTrained = level >= 74;
        (this.tail, this.hasFang, this.hasBlood) = (0, false, false);
        // Only these two leave the double blade as it is.
        if (skill is not (UncoiledFury or WrithingSnap or HuntersCoil or SwiftskinsCoil or HuntersDen or SwiftskinsDen))
            this.blade = 0;

        switch (skill)
        {
            case SteelFangs or ReavingFangs or SteelMaw or ReavingMaw:
                var isSteel = skill is SteelFangs or SteelMaw;
                var isMaw = skill is SteelMaw or ReavingMaw;
                var honed = this.Use(w, isSteel ? HasHonedSteel : HasHonedReavers, isMaw ? 20 : 100);
                w.Hit(skill, target, (isMaw ? 120 : isTrained ? 200 : 180) + honed);
                w.Take(isSteel ? HasHonedSteel : HasHonedReavers);
                w.Give(isSteel ? HasHonedReavers : HasHonedSteel, 60);
                w.SetCombo(skill);
                break;
            case HuntersSting or SwiftskinsSting:
                w.Hit(skill, target, isTrained ? 300 : 280);
                this.Effect(w, skill == HuntersSting);
                w.SetCombo(skill);
                break;
            case HuntersBite or SwiftskinsBite:
                w.Hit(skill, target, 180);
                this.Effect(w, skill == HuntersBite);
                w.SetCombo(skill);
                break;
            case FlankstingStrike or FlanksbaneFang or HindstingStrike or HindsbaneFang:
                var (wants, gives) = skill switch
                {
                    FlankstingStrike => (HasFlankstungVenom, HasHindstungVenom),
                    HindstingStrike => (HasHindstungVenom, HasFlanksbaneVenom),
                    FlanksbaneFang => (HasFlanksbaneVenom, HasHindsbaneVenom),
                    _ => (HasHindsbaneVenom, HasFlankstungVenom),
                };
                w.Hit(skill, target, (level >= 84 ? 400 : 380) + this.Use(w, wants, 100));
                Venom(w, gives);
                this.AddOfferings(w, 10);
                if (level >= 55)
                    this.tail = SerpentCombo.DeathRattle;
                w.SetCombo(skill);
                break;
            case JaggedMaw or BloodiedMaw:
                w.Hit(skill, target, 180 + this.Use(w, skill == JaggedMaw ? HasGrimhuntersVenom : HasGrimskinsVenom, 40));
                Venom(w, skill == JaggedMaw ? HasGrimskinsVenom : HasGrimhuntersVenom);
                this.AddOfferings(w, 10);
                if (level >= 60)
                    this.tail = SerpentCombo.LastLash;
                w.SetCombo(skill);
                break;
            case Vicewinder or Vicepit:
                w.Hit(skill, target, skill == Vicewinder ? 540 : 250);
                this.blade = skill == Vicewinder ? DreadCombo.Dreadwinder : DreadCombo.PitOfDread;
                if (level >= 82)
                    this.AddCoil(w);
                break;
            case HuntersCoil or SwiftskinsCoil:
                w.Hit(skill, target, 680);
                this.Effect(w, skill == HuntersCoil);
                this.AddOfferings(w, 5);
                if (level >= 75)
                    w.Give(skill == HuntersCoil ? HasHuntersVenom : HasSwiftskinsVenom, 30);
                this.blade = this.blade != DreadCombo.Dreadwinder ? 0 : skill == HuntersCoil ? DreadCombo.HuntersCoil : DreadCombo.SwiftskinsCoil;
                this.Follow(level >= 75, skill);
                break;
            case HuntersDen or SwiftskinsDen:
                w.Hit(skill, target, 300);
                this.Effect(w, skill == HuntersDen);
                this.AddOfferings(w, 5);
                if (level >= 80)
                    w.Give(skill == HuntersDen ? HasFellhuntersVenom : HasFellskinsVenom, 30);
                this.blade = this.blade != DreadCombo.PitOfDread ? 0 : skill == HuntersDen ? DreadCombo.HuntersDen : DreadCombo.SwiftskinsDen;
                this.Follow(level >= 80, skill);
                break;
            case WrithingSnap:
                w.Hit(skill, target, 200);
                break;
            case UncoiledFury:
                w.Hit(skill, target, 680, 0.25);
                this.coils--;
                if (level >= 92)
                    w.Give(HasPoisedForTwinfang, 60);
                this.Follow(level >= 92, skill);
                break;
            case Reawaken:
                w.Hit(skill, target, 750, 0.25);
                if (w.Has(HasReadyToReawaken))
                    w.Take(HasReadyToReawaken);
                else
                    this.offerings -= 50;
                w.Give(HasReawakened, 30);
                this.tribute = level >= 96 ? 5 : 4;
                this.generation = skill;
                break;
            case FirstGeneration or SecondGeneration or ThirdGeneration or FourthGeneration:
                // They have to come one after the other.
                w.Hit(skill, target, this.generation + 1 == skill ? 680 : 480, 0.25);
                this.generation = skill;
                if (level >= 100)
                    this.tail = (SerpentCombo)((int)SerpentCombo.FirstLegacy + (int)(skill - FirstGeneration));
                if (--this.tribute == 0)
                    w.Take(HasReawakened);
                break;
            case Ouroboros:
                w.Hit(skill, target, 1150, 0.25);
                this.tribute = 0;
                w.Take(HasReawakened);
                break;
        }
    }

    private void Follow(bool isLearned, uint skill) => (this.twins, this.hasFang, this.hasBlood) = (skill, isLearned, isLearned);

    private void AddOfferings(World w, int count)
    {
        if (w.Level >= 90)
            this.offerings = Math.Min(100, this.offerings + count);
    }

    private void Effect(World w, bool isHunter) => w.Give(isHunter ? HasHuntersInstinct : HasSwiftscaled, 40);

    /// <summary>Only one of them at a time.</summary>
    private static void Venom(World w, uint gives)
    {
        foreach (var x in (uint[])[HasFlankstungVenom, HasFlanksbaneVenom, HasHindstungVenom, HasHindsbaneVenom, HasGrimhuntersVenom, HasGrimskinsVenom])
            w.Take(x);
        w.Give(gives, 60);
    }
}
