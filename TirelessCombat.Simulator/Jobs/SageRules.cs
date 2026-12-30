using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Sage;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Sage in patch 7.58.</summary>
public sealed class SageRules() : HealerRules(Sage.Facts)
{
    private const double GallTime = 20;

    private int gall;
    private int sting;
    private double nextGall = double.NaN;

    /// <summary>Who has Kardia. The character itself is null, so it needs to be said whether anybody has it.</summary>
    private (bool Is, Friend? Who) kardia;

    /// <summary>How often the barriers that come again still do so.</summary>
    private readonly Dictionary<(object Who, uint Effect), int> again = [];

    public override Job Job => Job.SGE;

    public override void Start(World w)
    {
        base.Start(w);
        if (w.Level >= 45)
            this.gall = 3;
    }

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Addersgall => this.gall,
        Core.Jobs.Gauge.Addersting => this.sting,
        Core.Jobs.Gauge.NextAddersgall => double.IsNaN(this.nextGall) ? GallTime : Math.Max(0, this.nextGall - w.Now),
        _ => 0,
    };

    public override object Gauge(World w) => new SGEGauge
    {
        Addersgall = (byte)this.gall,
        Addersting = (byte)this.sting,
        AddersgallTimer = (short)(1000 * (GallTime - this.Count(w, Core.Jobs.Gauge.NextAddersgall))),
        Eukrasia = w.Has(HasEukrasia),
    };

    public override double TurnOf(World w, uint skill) => skill == Eukrasia ? 1 : base.TurnOf(w, skill);

    public override double RecastOf(World w, uint skill) => skill switch
    {
        Soteria when w.Level >= 94 => 60,
        Zoe when w.Level >= 88 => 90,
        _ => base.RecastOf(w, skill),
    };

    public override uint CooldownOf(uint skill) => skill is PhlegmaII or PhlegmaIII ? Phlegma : skill;

    public override int ManaFor(World w, uint skill) => skill switch
    {
        Dosis => 300,
        Diagnosis or Phlegma or PhlegmaII or PhlegmaIII or DosisII or DosisIII or Dyskrasia or DyskrasiaII => 400,
        EukrasianDosis or EukrasianDosisII or EukrasianDosisIII or EukrasianDyskrasia => 400,
        Prognosis or Pneuma => 700,
        EukrasianDiagnosis or EukrasianPrognosis or EukrasianPrognosisII => 800,
        _ => 0,
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        var isPrepared = w.Has(HasEukrasia);
        return skill switch
        {
            Dosis or DosisII or DosisIII => (level, isPrepared) switch
            {
                (>= 82, true) => EukrasianDosisIII,
                (>= 72, true) => EukrasianDosisII,
                (_, true) => EukrasianDosis,
                (>= 82, _) => DosisIII,
                (>= 72, _) => DosisII,
                _ => Dosis,
            },
            Dyskrasia or DyskrasiaII => level >= 82 ? isPrepared ? EukrasianDyskrasia : DyskrasiaII : Dyskrasia,
            Phlegma or PhlegmaII or PhlegmaIII => level >= 82 ? PhlegmaIII : level >= 72 ? PhlegmaII : Phlegma,
            Toxikon or ToxikonII => level >= 82 ? ToxikonII : Toxikon,
            Physis or PhysisII => level >= 60 ? PhysisII : Physis,
            Diagnosis => isPrepared ? EukrasianDiagnosis : Diagnosis,
            Prognosis => isPrepared ? level >= 96 ? EukrasianPrognosisII : EukrasianPrognosis : Prognosis,
            EukrasianPrognosis => level >= 96 ? EukrasianPrognosisII : EukrasianPrognosis,
            _ => skill,
        };
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        EukrasianDosis or EukrasianDosisII or EukrasianDosisIII or EukrasianDyskrasia or EukrasianDiagnosis or EukrasianPrognosis or EukrasianPrognosisII => w.Has(HasEukrasia),
        Druochole or Kerachole or Ixochole or Taurochole => this.gall >= 1,
        Toxikon or ToxikonII => this.sting >= 1,
        _ => true,
    };

    public override double CureBonus(World w, Friend? who) =>
        (w.LeftOn(who, HasPhysisII) > (w.Level >= 98 ? 0 : 5) ? 1.1 : 1) * (w.LeftOn(who, HasKrasis) > 0 ? 1.2 : 1) * (w.Has(HasPhilosophia) ? 1.2 : 1);

    public override double Warded(World w, Friend? who) =>
        (w.LeftOn(who, HasKerachole) > 0 || w.LeftOn(who, HasTaurochole) > 0 ? 0.9 : 1) * (w.LeftOn(who, HasHolos) > 0 ? 0.9 : 1);

    public override void OnShieldGone(World w, Friend? who, uint effect)
    {
        switch (effect)
        {
            case HasEukrasianDiagnosis when w.Level >= 66:
            case HasEukrasianPrognosis when w.Level >= 66 && who is null:
                this.sting = Math.Min(3, this.sting + 1);
                break;
            case HasHaima or HasPanhaima when this.again.GetValueOrDefault((who ?? (object)this, effect)) is > 0 and var left && this.endsAt.GetValueOrDefault((who ?? (object)this, effect)) > w.Now:
                this.again[(who ?? (object)this, effect)] = left - 1;
                w.Shield(who, effect, effect == HasHaima ? 300 : 200, this.endsAt[(who ?? (object)this, effect)] - w.Now);
                break;
        }
    }

    private readonly Dictionary<(object Who, uint Effect), double> endsAt = [];

    public override void Pass(World w)
    {
        base.Pass(w);
        // Everybody gives it before the pull.
        if (!w.InFight && !this.kardia.Is && w.Level >= 4)
        {
            this.kardia = (true, w.Friends.FirstOrDefault(x => x.IsTank));
            w.Give(HasKardia, 9999);
            w.Bless(this.kardia.Who, HasKardion, 9999);
        }

        // What is left of the barriers heals at the end.
        foreach (var ((who, effect), end) in this.endsAt.Where(x => x.Value <= w.Now).ToArray())
        {
            this.endsAt.Remove((who, effect));
            w.Cure(who as Friend, this.again[(who, effect)] * (effect == HasHaima ? 150 : 100));
        }

        if (w.Level < 45)
            return;
        if (this.gall >= 3)
            this.nextGall = double.NaN;
        else if (double.IsNaN(this.nextGall))
            this.nextGall = w.Now + GallTime;
        if (!(w.Now >= this.nextGall))
            return;
        this.gall++;
        this.nextGall = w.Now + GallTime;
    }

    private void Haimatinon(World w, Friend? who, uint effect)
    {
        this.again[(who ?? (object)this, effect)] = 5;
        this.endsAt[(who ?? (object)this, effect)] = w.Now + 15;
        w.Shield(who, effect, effect == HasHaima ? 300 : 200, 15);
    }

    protected override void ApplyJob(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var isStrong = level >= 85;
        var isSpell = this.FactOf(skill)!.Kind == SkillKind.Spell;
        // The opener of The Balance holds it through Pneuma.
        if (isSpell && skill != Eukrasia && skill != Pneuma)
            w.Take(HasEukrasia);
        if (skill is Druochole or Kerachole or Ixochole or Taurochole)
        {
            this.gall--;
            w.Mana = Math.Min(10000, w.Mana + 700);
        }

        var isAttack = false;
        switch (skill)
        {
            case Dosis:
                Attack(level >= 64 ? 300 : level >= 54 ? 250 : 180);
                break;
            case DosisII:
                Attack(320);
                break;
            case DosisIII:
                Attack(level >= 94 ? 380 : 330);
                break;
            case EukrasianDosis:
                isAttack = true;
                w.Burn(HasEukrasianDosis, target, level >= 64 ? 40 : level >= 54 ? 35 : 30, 30);
                break;
            case EukrasianDosisII:
                isAttack = true;
                w.Burn(HasEukrasianDosisII, target, 60, 30);
                break;
            case EukrasianDosisIII:
                isAttack = true;
                target?.Burning.Remove(HasEukrasianDyskrasia);
                target?.Effects.Remove(HasEukrasianDyskrasia);
                w.Burn(HasEukrasianDosisIII, target, level >= 94 ? 90 : 75, 30);
                break;
            case EukrasianDyskrasia:
                isAttack = true;
                foreach (var x in w.HitBy(skill, target).ToArray())
                {
                    x.Burning.Remove(HasEukrasianDosisIII);
                    x.Effects.Remove(HasEukrasianDosisIII);
                    w.Burn(HasEukrasianDyskrasia, x, 40, 30);
                }

                break;
            case Phlegma:
                Attack(level >= 64 ? 400 : level >= 54 ? 330 : 230, 0.7);
                break;
            case PhlegmaII:
                Attack(490, 0.5);
                break;
            case PhlegmaIII:
                Attack(690, 0.5);
                break;
            case Dyskrasia:
                Attack(160);
                break;
            case DyskrasiaII:
                Attack(170);
                break;
            case Toxikon:
                this.sting--;
                Attack(level >= 72 ? 300 : 240, 0.5);
                break;
            case ToxikonII:
                this.sting--;
                Attack(level >= 94 ? 380 : 330, 0.5);
                break;
            case Pneuma:
                Attack(level >= 94 ? 380 : 330, 0.6);
                All(600 * Zoes());
                break;
            case Psyche:
                w.Hit(skill, target, 690, 0.5);
                break;
            case Eukrasia:
                w.Give(HasEukrasia, 9999);
                break;
            case Kardia:
                if (this.kardia.Is)
                    w.Bless(this.kardia.Who, HasKardion, 0);
                this.kardia = (true, w.Patient);
                w.Give(HasKardia, 9999);
                w.Bless(w.Patient, HasKardion, 9999);
                break;
            case Soteria:
                w.Give(HasSoteria, 15, 4);
                break;
            case Zoe:
                w.Give(HasZoe, 30);
                break;
            case Rhizomata:
                this.gall = Math.Min(3, this.gall + 1);
                break;
            case Druochole:
                w.Cure(w.Patient, 600);
                break;
            case Taurochole:
                w.Cure(w.Patient, 700);
                w.Bless(w.Patient, HasTaurochole, 15);
                break;
            case Krasis:
                w.Bless(w.Patient, HasKrasis, 10);
                break;
            case Haima:
                this.Haimatinon(w, w.Patient, HasHaima);
                break;
            case Panhaima:
                foreach (var x in w.Everybody)
                    this.Haimatinon(w, x, HasPanhaima);
                break;
            case Ixochole:
                All(400);
                break;
            case Kerachole:
                foreach (var x in w.Everybody)
                {
                    w.Bless(x, HasKerachole, 15);
                    if (level >= 78)
                        w.Regrow(x, HasKerachole, 100, 15);
                }

                break;
            case Physis or PhysisII:
                foreach (var x in w.Everybody)
                    w.Regrow(x, skill == Physis ? HasPhysis : HasPhysisII, skill == Physis ? 100 : 130, 15);
                break;
            case Holos:
                All(300);
                foreach (var x in w.Everybody)
                {
                    w.Bless(x, HasHolos, 20);
                    w.Shield(x, 3365, 300, 30);
                }

                break;
            case Philosophia:
                w.Give(HasPhilosophia, 20);
                foreach (var x in w.Everybody)
                    w.Bless(x, HasEudaimonia, 20);
                break;
            case Pepsis:
                foreach (var x in w.Everybody)
                {
                    foreach (var (effect, potency) in new[] { (HasEukrasianDiagnosis, 450), (HasEukrasianPrognosis, 350) })
                    {
                        if (w.LeftOn(x, effect) <= 0)
                            continue;
                        (x ?? w.Me).Shields.Remove(effect);
                        w.Bless(x, effect, 0);
                        w.Cure(x, potency);
                    }
                }

                break;
            case Diagnosis:
                w.Cure(w.Patient, (isStrong ? 450 : 400) * Zoes());
                break;
            case Prognosis:
                All(300 * Zoes());
                break;
            case EukrasianDiagnosis:
                var one = Zoes();
                w.Cure(w.Patient, 300 * one);
                Cover(w.Patient, HasEukrasianDiagnosis, 300 * (isStrong ? 1.8 : 1.25) * one);
                break;
            case EukrasianPrognosis or EukrasianPrognosisII:
                var all = Zoes();
                All(100 * all);
                foreach (var x in w.Everybody)
                    Cover(x, HasEukrasianPrognosis, 100 * (skill == EukrasianPrognosisII ? 3.6 : isStrong ? 3.2 : 2.3) * all);
                break;
        }

        if (isAttack && this.kardia.Is)
        {
            w.Cure(this.kardia.Who, (isStrong ? 170 : 130) * (w.Has(HasSoteria) ? 1.7 : 1));
            w.TakeOne(HasSoteria);
        }

        if (isSpell && skill != Eukrasia && w.Has(HasPhilosophia))
            All(150);

        void Attack(double potency, double others = 1)
        {
            isAttack = true;
            w.Hit(skill, target, potency, others);
        }

        double Zoes()
        {
            var factor = w.Has(HasZoe) ? 1.5 : 1;
            w.Take(HasZoe);
            return factor;
        }

        // Only one of the two at a time. The stronger one stays.
        void Cover(Friend? who, uint effect, double potency)
        {
            var other = effect == HasEukrasianDiagnosis ? HasEukrasianPrognosis : HasEukrasianDiagnosis;
            (who ?? w.Me).Shields.Remove(other);
            w.Bless(who, other, 0);
            w.Shield(who, effect, potency, 30, w.Rules.CureBonus(w, who));
        }

        void All(double potency)
        {
            foreach (var x in w.Everybody)
                w.Cure(x, potency);
        }
    }
}
