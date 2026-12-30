using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Pictomancer;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Pictomancer in patch 7.58. The character never leaves its landscape.</summary>
public sealed class PictomancerRules() : JobRules(Pictomancer.Facts)
{
    /// <summary>Pom, wings, claw and maw, one after the other.</summary>
    private int creature;
    private bool isCreaturePainted;
    private bool isWeaponPainted;
    private bool isLandscapePainted;
    private bool hasMoogle;
    private bool hasMadeen;
    private int palette;
    private int paint;
    private int hammer;

    public override Job Job => Job.PCT;

    public override double AutoDelay => 3;

    /// <summary>Hardly anything, and only next to the enemy.</summary>
    public override double AutoPotency => 0;

    public override double AutoRange => 25;

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Palette => this.palette,
        Core.Jobs.Gauge.Paint => this.paint,
        Core.Jobs.Gauge.Creature => this.isCreaturePainted ? 1 : 0,
        Core.Jobs.Gauge.Weapon => this.isWeaponPainted ? 1 : 0,
        Core.Jobs.Gauge.Landscape => this.isLandscapePainted ? 1 : 0,
        Core.Jobs.Gauge.Portrait => this.hasMoogle || this.hasMadeen ? 1 : 0,
        _ => 0,
    };

    public override object Gauge(World w) => new PCTGauge
    {
        PalleteGauge = (byte)this.palette,
        Paint = (byte)this.paint,
        CreatureMotifDrawn = this.isCreaturePainted,
        WeaponMotifDrawn = this.isWeaponPainted,
        LandscapeMotifDrawn = this.isLandscapePainted,
        MooglePortraitReady = this.hasMoogle,
        MadeenPortraitReady = this.hasMadeen,
        CreatureFlags = (CreatureFlags)((1 << this.creature) - 1 + (this.hasMoogle ? 16 : 0) + (this.hasMadeen ? 32 : 0)),
        CanvasFlags = (CanvasFlags)((this.isCreaturePainted ? 1 << this.creature : 0) + (this.isWeaponPainted ? 16 : 0) + (this.isLandscapePainted ? 32 : 0)),
    };

    public override int Charges(uint skill, int level) => skill switch
    {
        LivingMuse or PomMuse or WingedMuse or ClawedMuse or FangedMuse => level >= 96 ? 3 : 2,
        SteelMuse or StrikingMuse => level >= 86 ? 2 : 1,
        _ => 1,
    };

    public override uint CooldownOf(uint skill) => skill switch
    {
        PomMuse or WingedMuse or ClawedMuse or FangedMuse => LivingMuse,
        StrikingMuse => SteelMuse,
        StarryMuse => ScenicMuse,
        RetributionOfTheMadeen => MogOfTheAges,
        _ => skill,
    };

    private static bool IsMotif(uint skill) => skill is PomMotif or WingMotif or ClawMotif or MawMotif or HammerMotif or StarrySkyMotif or CreatureMotif or WeaponMotif or LandscapeMotif;

    /// <summary>What Hyperphantasia makes faster and is used up by.</summary>
    private static bool IsInspired(uint skill) => skill is FireInRed or AeroInGreen or WaterInBlue or FireInRed2 or AeroInGreen2 or WaterInBlue2
        or BlizzardInCyan or StoneInYellow or ThunderInMagenta or BlizzardInCyan2 or StoneInYellow2 or ThunderInMagenta2 or HolyInWhite or CometInBlack or StarPrism;

    private static double Inspired(World w, uint skill) => IsInspired(skill) && w.Has(HasInspiration) ? 0.75 : 1;

    public override double TurnOf(World w, uint skill)
    {
        if (IsMotif(skill))
            return w.InFight ? 4 : 1.5;
        if (skill == RainbowDrip && w.Has(HasRainbowBright))
            return 2.5;
        return base.TurnOf(w, skill) * Inspired(w, skill);
    }

    public override double CastOf(World w, uint skill) =>
        w.Has(Role.HasSwiftcast) || IsMotif(skill) && !w.InFight || skill == RainbowDrip && w.Has(HasRainbowBright) ? 0 : base.CastOf(w, skill) * Inspired(w, skill);

    public override int ManaFor(World w, uint skill) => skill switch
    {
        FireInRed or AeroInGreen or WaterInBlue or FireInRed2 or AeroInGreen2 or WaterInBlue2 or HolyInWhite => 300,
        BlizzardInCyan or StoneInYellow or ThunderInMagenta or BlizzardInCyan2 or StoneInYellow2 or ThunderInMagenta2 or CometInBlack => 400,
        _ => 0,
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        var hues = w.Has(HasAetherhues) ? 1 : w.Has(HasAetherhues2) ? 2 : 0;
        switch (skill)
        {
            case FireInRed:
                return hues == 1 && level >= 5 ? AeroInGreen : hues == 2 && level >= 15 ? WaterInBlue : FireInRed;
            case FireInRed2:
                return hues == 1 && level >= 35 ? AeroInGreen2 : hues == 2 && level >= 45 ? WaterInBlue2 : FireInRed2;
            case BlizzardInCyan:
                return hues == 1 ? StoneInYellow : hues == 2 ? ThunderInMagenta : BlizzardInCyan;
            case BlizzardInCyan2:
                return hues == 1 ? StoneInYellow2 : hues == 2 ? ThunderInMagenta2 : BlizzardInCyan2;
            case CreatureMotif:
                return this.isCreaturePainted ? CreatureMotif : this.creature switch { 0 => PomMotif, 1 => WingMotif, 2 => ClawMotif, _ => MawMotif };
            case WeaponMotif:
                return this.isWeaponPainted ? WeaponMotif : HammerMotif;
            case LandscapeMotif:
                return this.isLandscapePainted ? LandscapeMotif : StarrySkyMotif;
            case LivingMuse:
                return !this.isCreaturePainted ? LivingMuse : this.creature switch { 0 => PomMuse, 1 => WingedMuse, 2 => ClawedMuse, _ => FangedMuse };
            case SteelMuse:
                return this.isWeaponPainted ? StrikingMuse : SteelMuse;
            case ScenicMuse:
                return this.isLandscapePainted ? StarryMuse : ScenicMuse;
            case MogOfTheAges:
                return this.hasMadeen ? RetributionOfTheMadeen : MogOfTheAges;
            case HammerStamp:
                return level < 86 || !w.Has(HasHammerTime) ? HammerStamp : this.hammer switch { 1 => HammerBrush, 2 => PolishingHammer, _ => HammerStamp };
            default:
                return skill;
        }
    }

    public override bool IsAllowed(World w, uint skill)
    {
        var isSubtractive = w.Has(HasSubtractivePalette);
        return skill switch
        {
            FireInRed or FireInRed2 => !isSubtractive,
            AeroInGreen or AeroInGreen2 => !isSubtractive && w.Has(HasAetherhues),
            WaterInBlue or WaterInBlue2 => !isSubtractive && w.Has(HasAetherhues2),
            BlizzardInCyan or BlizzardInCyan2 => isSubtractive,
            StoneInYellow or StoneInYellow2 => isSubtractive && w.Has(HasAetherhues),
            ThunderInMagenta or ThunderInMagenta2 => isSubtractive && w.Has(HasAetherhues2),
            PomMotif or WingMotif or ClawMotif or MawMotif => this.Now(w, CreatureMotif) == skill,
            HammerMotif => !this.isWeaponPainted && !w.Has(HasHammerTime),
            StarrySkyMotif => !this.isLandscapePainted && !w.Has(HasStarryMuse),
            PomMuse or WingedMuse or ClawedMuse or FangedMuse => this.Now(w, LivingMuse) == skill,
            StrikingMuse => w.InFight && this.isWeaponPainted,
            StarryMuse => w.InFight && this.isLandscapePainted,
            MogOfTheAges => this.hasMoogle,
            RetributionOfTheMadeen => this.hasMadeen,
            HammerStamp or HammerBrush or PolishingHammer => w.Has(HasHammerTime) && this.Now(w, HammerStamp) == skill,
            SubtractivePalette => !isSubtractive && (this.palette >= 50 || w.Has(HasSubtractiveSpectrum)),
            HolyInWhite => this.paint > 0 && !w.Has(HasMonochromeTones),
            CometInBlack => this.paint > 0 && w.Has(HasMonochromeTones),
            StarPrism => w.Has(HasStarstruck),
            TemperaGrassa => w.Has(HasTemperaCoat),
            CreatureMotif or WeaponMotif or LandscapeMotif or LivingMuse or SteelMuse or ScenicMuse => false,
            _ => true,
        };
    }

    public override double Buffs(World w) => w.Has(HasStarryMuse) ? 1.05 : 1;

    public override void OnBroken(World w)
    {
        if (!w.Has(HasTemperaCoat))
            return;
        w.Take(HasTemperaCoat);
        w.Shorten(TemperaCoat, 60);
    }

    private static double At(int level, double first, double from54, double from74, double from84, double from94) =>
        level >= 94 ? from94 : level >= 84 ? from84 : level >= 74 ? from74 : level >= 54 ? from54 : first;

    private static double PotencyOf(uint skill, int level) => skill switch
    {
        FireInRed => At(level, 250, 310, 380, 420, 490),
        AeroInGreen => At(level, 280, 350, 420, 460, 530),
        WaterInBlue => At(level, 320, 390, 460, 500, 570),
        FireInRed2 => At(level, 120, 120, 150, 150, 180),
        AeroInGreen2 => At(level, 140, 140, 170, 170, 200),
        WaterInBlue2 => At(level, 170, 170, 190, 190, 220),
        BlizzardInCyan => At(level, 560, 560, 680, 750, 860),
        StoneInYellow => At(level, 600, 600, 720, 790, 900),
        ThunderInMagenta => At(level, 640, 640, 760, 830, 940),
        BlizzardInCyan2 => At(level, 270, 270, 330, 330, 360),
        StoneInYellow2 => At(level, 290, 290, 350, 350, 380),
        ThunderInMagenta2 => At(level, 310, 310, 370, 370, 400),
        HammerStamp => At(level, 300, 420, 500, 540, 560),
        HammerBrush => level >= 94 ? 580 : 560,
        PolishingHammer => level >= 94 ? 600 : 580,
        PomMuse or WingedMuse or ClawedMuse or FangedMuse => At(level, 400, 700, 700, 800, 800),
        MogOfTheAges => At(level, 500, 800, 800, 1000, 1000),
        RetributionOfTheMadeen => 1100,
        HolyInWhite => At(level, 460, 460, 460, 500, 570),
        CometInBlack => level >= 94 ? 940 : 830,
        RainbowDrip => 1000,
        StarPrism => 1100,
        _ => 0,
    };

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var isWarm = skill is FireInRed or AeroInGreen or WaterInBlue or FireInRed2 or AeroInGreen2 or WaterInBlue2;
        var isCold = skill is BlizzardInCyan or StoneInYellow or ThunderInMagenta or BlizzardInCyan2 or StoneInYellow2 or ThunderInMagenta2;
        var isHammer = skill is HammerStamp or HammerBrush or PolishingHammer;
        if (PotencyOf(skill, level) is > 0 and var potency)
        {
            var others = isHammer || skill is PomMuse or WingedMuse or ClawedMuse or FangedMuse or MogOfTheAges or RetributionOfTheMadeen or StarPrism ? 0.3
                : skill is HolyInWhite or CometInBlack ? 0.35
                : skill == RainbowDrip ? 0.15 : 1;
            w.Hit(skill, target, potency, others, isHammer ? this.Certain(w) : 1);
        }

        if (this.FactOf(skill)!.Cast > 0 && !(skill == RainbowDrip && w.Has(HasRainbowBright)) && !(IsMotif(skill) && !w.InFight))
            w.Take(Role.HasSwiftcast);
        if (IsInspired(skill) && w.Has(HasHyperphantasia))
        {
            w.TakeOne(HasHyperphantasia);
            if (!w.Has(HasHyperphantasia))
            {
                w.Take(HasInspiration);
                if (level >= 92)
                    w.Give(HasRainbowBright, 30);
            }
        }

        if (isWarm || isCold)
        {
            if (isCold)
                w.TakeOne(HasSubtractivePalette);
            var isFirst = skill is FireInRed or FireInRed2 or BlizzardInCyan or BlizzardInCyan2;
            var isSecond = skill is AeroInGreen or AeroInGreen2 or StoneInYellow or StoneInYellow2;
            w.Take(HasAetherhues);
            w.Take(HasAetherhues2);
            if (isFirst)
                w.Give(HasAetherhues, 30);
            else if (isSecond)
                w.Give(HasAetherhues2, 30);
            else if (level >= 80)
                this.paint = Math.Min(5, this.paint + 1);
            if (isWarm && !isFirst && !isSecond && level >= 60)
                this.palette = Math.Min(100, this.palette + 25);
            return;
        }

        if (isHammer)
        {
            this.hammer++;
            w.TakeOne(HasHammerTime);
            return;
        }

        switch (skill)
        {
            case Role.Swiftcast:
                w.Give(Role.HasSwiftcast, 10);
                break;
            case Role.LucidDreaming:
                w.Give(Role.HasLucidDreaming, 21);
                break;
            case Smudge or MogOfTheAges or RetributionOfTheMadeen:
                this.hasMoogle &= skill != MogOfTheAges;
                this.hasMadeen &= skill != RetributionOfTheMadeen;
                break;
            case TemperaCoat:
                w.Give(HasTemperaCoat, 10);
                w.Guard(0.2, 10);
                break;
            case TemperaGrassa:
                w.Take(HasTemperaCoat);
                w.Guard(0.1, 10);
                break;
            case PomMotif or WingMotif or ClawMotif or MawMotif:
                this.isCreaturePainted = true;
                break;
            case HammerMotif:
                this.isWeaponPainted = true;
                break;
            case StarrySkyMotif:
                this.isLandscapePainted = true;
                break;
            case PomMuse or WingedMuse or ClawedMuse or FangedMuse:
                this.isCreaturePainted = false;
                this.hasMoogle |= skill == WingedMuse;
                this.hasMadeen |= skill == FangedMuse;
                this.creature = (this.creature + 1) % (level >= 96 ? 4 : 2);
                break;
            case StrikingMuse:
                this.isWeaponPainted = false;
                this.hammer = 0;
                w.Give(HasHammerTime, 30, 3);
                break;
            case StarryMuse:
                this.isLandscapePainted = false;
                w.Give(HasStarryMuse, 20);
                w.Give(HasSubtractiveSpectrum, 30);
                if (level >= 82)
                {
                    w.Give(HasHyperphantasia, 30, 5);
                    w.Give(HasInspiration, 30);
                }

                if (level >= 100)
                    w.Give(HasStarstruck, 20);
                break;
            case SubtractivePalette:
                if (w.Has(HasSubtractiveSpectrum))
                    w.Take(HasSubtractiveSpectrum);
                else
                    this.palette -= 50;
                w.Give(HasSubtractivePalette, 3600, 3);
                if (level >= 90)
                    w.Give(HasMonochromeTones, 3600);
                break;
            case HolyInWhite:
                this.paint--;
                break;
            case CometInBlack:
                this.paint--;
                w.Take(HasMonochromeTones);
                break;
            case RainbowDrip:
                w.Take(HasRainbowBright);
                this.paint = Math.Min(5, this.paint + 1);
                break;
            case StarPrism:
                w.Take(HasStarstruck);
                break;
            default:
                throw new InvalidOperationException($"{skill}");
        }
    }
}
