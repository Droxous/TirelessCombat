using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.WhiteMage;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>White Mage in patch 7.58.</summary>
public sealed class WhiteMageRules() : HealerRules(WhiteMage.Facts)
{
    private const double LilyTime = 20;

    private int lilies;
    private int blood;
    private double nextLily = double.NaN;

    public override Job Job => Job.WHM;

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Lilies => this.lilies,
        Core.Jobs.Gauge.BloodLilies => this.blood,
        Core.Jobs.Gauge.NextLily => double.IsNaN(this.nextLily) ? LilyTime : Math.Max(0, this.nextLily - w.Now),
        _ => 0,
    };

    public override object Gauge(World w) => new WHMGauge
    {
        Lily = (byte)this.lilies,
        BloodLily = (byte)this.blood,
        LilyTimer = (short)(1000 * (LilyTime - this.Count(w, Core.Jobs.Gauge.NextLily))),
    };

    public override double Haste(World w) => w.Has(HasPresenceOfMind) ? 0.8 : 1;

    public override int Charges(uint skill, int level) => skill switch
    {
        DivineBenison => level >= 88 ? 2 : 1,
        Tetragrammaton => level >= 98 ? 2 : 1,
        _ => base.Charges(skill, level),
    };

    public override int ManaFor(World w, uint skill) => w.Has(HasThinAir) ? 0 : skill switch
    {
        Stone or Aero or StoneII or AeroII => 200,
        StoneIII => 300,
        Cure or Regen or Holy or HolyIII or StoneIV or Dia or Glare or GlareIII => 400,
        Medica => 900,
        CureII or MedicaII or MedicaIII => 1000,
        CureIII => 1500,
        _ => 0,
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        return skill switch
        {
            Stone or StoneII or StoneIII or StoneIV or Glare or GlareIII => level switch { >= 82 => GlareIII, >= 72 => Glare, >= 64 => StoneIV, >= 54 => StoneIII, >= 18 => StoneII, _ => Stone },
            Aero or AeroII or Dia => level >= 72 ? Dia : level >= 46 ? AeroII : Aero,
            Holy or HolyIII => level >= 82 ? HolyIII : Holy,
            MedicaII or MedicaIII => level >= 96 ? MedicaIII : MedicaII,
            _ => skill,
        };
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        AfflatusSolace or AfflatusRapture => this.lilies >= 1,
        AfflatusMisery => this.blood >= 3,
        GlareIV => w.Has(HasSacredSight),
        DivineCaress => w.Has(HasDivineGrace),
        _ => true,
    };

    public override double CureBonus(World w, Friend? who) => (w.Has(HasTemperance) ? 1.2 : 1) * (w.LeftOn(who, HasAsylum) > 0 && w.Level >= 78 ? 1.1 : 1);

    public override double Warded(World w, Friend? who) =>
        (w.Has(HasTemperance) ? 0.9 : 1) * (w.LeftOn(who, HasPlenary) > 0 ? 0.9 : 1) * (w.LeftOn(who, HasAquaveil) > 0 ? 0.85 : 1);

    public override void OnWound(World w, Friend? who)
    {
        if (!w.Has(HasLiturgy) || w.Since(HasLiturgy) < 0.1 || w.Now < this.nextBell)
            return;
        this.nextBell = w.Now + 1;
        foreach (var x in w.Everybody)
            w.Cure(x, 400);
        w.TakeOne(HasLiturgy);
    }

    private double nextBell;

    public override void Pass(World w)
    {
        base.Pass(w);
        if (w.Level < 52)
            return;
        if (this.lilies >= 3)
            this.nextLily = double.NaN;
        else if (double.IsNaN(this.nextLily))
            this.nextLily = w.Now + LilyTime;
        if (!w.InFight && !double.IsNaN(this.nextLily))
            this.nextLily += World.Step;
        if (!(w.Now >= this.nextLily))
            return;
        this.lilies++;
        this.nextLily = w.Now + LilyTime;
    }

    private void Spend(World w)
    {
        this.lilies--;
        if (w.Level >= 74)
            this.blood = Math.Min(3, this.blood + 1);
    }

    protected override void ApplyJob(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var isStrong = level >= 85;
        if (this.ManaFor(w, skill) == 0 && this.FactOf(skill)!.Kind == SkillKind.Spell && skill is not (AfflatusMisery or AfflatusRapture or AfflatusSolace or GlareIV))
            w.Take(HasThinAir);
        switch (skill)
        {
            case Stone:
                w.Hit(skill, target, 140);
                break;
            case StoneII:
                w.Hit(skill, target, 190);
                break;
            case StoneIII:
                w.Hit(skill, target, 220);
                break;
            case StoneIV:
                w.Hit(skill, target, 260);
                break;
            case Glare:
                w.Hit(skill, target, 290);
                break;
            case GlareIII:
                w.Hit(skill, target, level >= 94 ? 350 : 310);
                break;
            case GlareIV:
                w.TakeOne(HasSacredSight);
                w.Hit(skill, target, 640, 0.6);
                break;
            case Aero:
                w.Hit(skill, target, 50);
                w.Burn(HasAero, target, 30, 30);
                break;
            case AeroII:
                w.Hit(skill, target, 50);
                w.Burn(HasAeroII, target, 50, 30);
                break;
            case Dia:
                w.Hit(skill, target, level >= 94 ? 85 : 65);
                w.Burn(HasDia, target, level >= 94 ? 85 : 65, 30);
                break;
            case Holy:
                w.Hit(skill, target, 140);
                break;
            case HolyIII:
                w.Hit(skill, target, 150);
                break;
            case AfflatusMisery:
                this.blood = 0;
                w.Hit(skill, target, level >= 94 ? 1400 : 1240, 0.5);
                break;
            case Assize:
                w.Hit(skill, null, 400);
                w.Mana = Math.Min(10000, w.Mana + 500);
                foreach (var x in w.Everybody)
                    w.Cure(x, 400);
                break;
            case PresenceOfMind:
                w.Give(HasPresenceOfMind, 15);
                if (level >= 92)
                    w.Give(HasSacredSight, 30, 3);
                break;
            case ThinAir:
                w.Give(HasThinAir, 12);
                break;
            case Cure:
                w.Cure(w.Patient, isStrong ? 500 : 450);
                break;
            case CureII:
                w.Cure(w.Patient, isStrong ? 800 : 700);
                break;
            case Tetragrammaton:
                w.Cure(w.Patient, 700);
                break;
            case Benediction:
                w.Restore(w.Patient, 1);
                break;
            case Regen:
                w.Regrow(w.Patient, HasRegen, isStrong ? 250 : 200, 18);
                break;
            case AfflatusSolace:
                this.Spend(w);
                w.Cure(w.Patient, isStrong ? 800 : 700);
                break;
            case AfflatusRapture:
                this.Spend(w);
                All(isStrong ? 400 : 300);
                break;
            case Medica:
                All(isStrong ? 400 : 300);
                break;
            case CureIII:
                All(isStrong ? 600 : 550);
                break;
            case MedicaII or MedicaIII:
                All(isStrong ? 250 : 200);
                foreach (var x in w.Everybody)
                    w.Regrow(x, skill == MedicaII ? HasMedicaII : HasMedicaIII, skill == MedicaIII ? 175 : isStrong ? 150 : 100, 15);
                break;
            case DivineBenison:
                w.Shield(w.Patient, HasDivineBenison, 500, 15);
                break;
            case Aquaveil:
                w.Bless(w.Patient, HasAquaveil, 8);
                break;
            case PlenaryIndulgence:
                foreach (var x in w.Everybody)
                    w.Bless(x, HasPlenary, 10);
                break;
            case Asylum:
                foreach (var x in w.Everybody)
                    w.Regrow(x, HasAsylum, 100, 24);
                break;
            case Temperance:
                w.Give(HasTemperance, 20);
                if (level >= 100)
                    w.Give(HasDivineGrace, 30);
                break;
            case LiturgyOfTheBell:
                w.Give(HasLiturgy, 20, 5);
                break;
            case DivineCaress:
                w.Take(HasDivineGrace);
                foreach (var x in w.Everybody)
                    w.Shield(x, HasDivineCaress, 400, 10);
                break;
        }

        void All(double potency)
        {
            foreach (var x in w.Everybody)
                w.Cure(x, potency + (w.LeftOn(x, HasPlenary) > 0 ? 200 : 0));
        }
    }
}
