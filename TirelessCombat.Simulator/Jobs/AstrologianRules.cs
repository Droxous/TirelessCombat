using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Astrologian;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Astrologian in patch 7.58.</summary>
public sealed class AstrologianRules() : HealerRules(Astrologian.Facts)
{
    /// <summary>In the order of the buttons. 1 comes from Astral Draw, 2 from Umbral Draw.</summary>
    private readonly int[] cards = new int[4];

    private bool isUmbralNext;
    private double star = double.NaN;
    private bool isGiant;
    private double horoscopeEnd = double.NaN;
    private double cosmosEnd = double.NaN;
    private readonly Dictionary<object, double> kept = [];
    private readonly Dictionary<object, double> seen = [];
    private readonly List<(Friend? Who, double End)> exalted = [];

    public override Job Job => Job.AST;

    public override void Start(World w)
    {
        base.Start(w);
        // Whoever enters a duty has the first cards already.
        if (w.Level >= 30)
            this.Draw(w);
    }

    private void Draw(World w)
    {
        for (var i = 0; i < 4; i++)
            this.cards[i] = i == 3 && w.Level < 70 ? 0 : this.isUmbralNext ? 2 : 1;
        this.isUmbralNext = !this.isUmbralNext;
    }

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.DamageCard => this.cards[0],
        Core.Jobs.Gauge.GuardCard => this.cards[1],
        Core.Jobs.Gauge.HealCard => this.cards[2],
        Core.Jobs.Gauge.CrownCard => this.cards[3],
        _ => 0,
    };

    public override object Gauge(World w)
    {
        CardType[] drawn = [Of(0, CardType.Balance, CardType.Spear), Of(1, CardType.Arrow, CardType.Bole), Of(2, CardType.Spire, CardType.Ewer)];
        return new ASTGauge { DrawnCards = drawn, Card1 = drawn[0], Card2 = drawn[1], Card3 = drawn[2], DrawnCrownCard = Of(3, CardType.Lord, CardType.Lady) };

        CardType Of(int place, CardType astral, CardType umbral) => this.cards[place] switch { 1 => astral, 2 => umbral, _ => CardType.None };
    }

    public override double Haste(World w) => 1;

    public override double CastOf(World w, uint skill) => w.Has(HasLightspeed) ? Math.Max(0, base.CastOf(w, skill) - 2.5) : base.CastOf(w, skill);

    public override double RecastOf(World w, uint skill) => skill switch
    {
        Lightspeed when w.Level >= 68 => 60,
        _ => base.RecastOf(w, skill),
    };

    public override int Charges(uint skill, int level) => skill switch
    {
        Lightspeed => 2,
        EssentialDignity => level >= 98 ? 3 : level >= 78 ? 2 : 1,
        CelestialIntersection => level >= 88 ? 2 : 1,
        _ => base.Charges(skill, level),
    };

    public override int ManaFor(World w, uint skill) => skill switch
    {
        Malefic or MaleficII or MaleficIII or MaleficIV or FallMalefic or Combust or CombustII or CombustIII or Gravity or GravityII or Benefic or AspectedBenefic => 400,
        Macrocosmos => 600,
        Helios or BeneficII => 700,
        AspectedHelios or HeliosConjunction => 800,
        _ => 0,
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        return skill switch
        {
            Malefic or MaleficII or MaleficIII or MaleficIV or FallMalefic => level switch { >= 82 => FallMalefic, >= 72 => MaleficIV, >= 64 => MaleficIII, >= 54 => MaleficII, _ => Malefic },
            Combust or CombustII or CombustIII => level >= 72 ? CombustIII : level >= 46 ? CombustII : Combust,
            Gravity or GravityII => level >= 82 ? GravityII : Gravity,
            AspectedHelios or HeliosConjunction => level >= 96 ? HeliosConjunction : AspectedHelios,
            AstralDraw => this.isUmbralNext ? UmbralDraw : AstralDraw,
            PlayI => this.cards[0] switch { 1 => TheBalance, 2 => TheSpear, _ => PlayI },
            PlayII => this.cards[1] switch { 1 => TheArrow, 2 => TheBole, _ => PlayII },
            PlayIII => this.cards[2] switch { 1 => TheSpire, 2 => TheEwer, _ => PlayIII },
            MinorArcana => this.cards[3] switch { 1 => LordOfCrowns, 2 => LadyOfCrowns, _ => MinorArcana },
            EarthlyStar => double.IsNaN(this.star) ? EarthlyStar : StellarDetonation,
            Horoscope => double.IsNaN(this.horoscopeEnd) ? Horoscope : ReadHoroscope,
            Macrocosmos => double.IsNaN(this.cosmosEnd) ? Macrocosmos : Microcosmos,
            NeutralSect => w.Has(HasSuntouched) ? SunSign : NeutralSect,
            Divination => w.Has(HasDivining) ? Oracle : Divination,
            _ => skill,
        };
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        PlayI or PlayII or PlayIII or MinorArcana => false,
        AstralDraw => !this.isUmbralNext,
        UmbralDraw => this.isUmbralNext,
        TheBalance => this.cards[0] == 1,
        TheSpear => this.cards[0] == 2,
        TheArrow => this.cards[1] == 1,
        TheBole => this.cards[1] == 2,
        TheSpire => this.cards[2] == 1,
        TheEwer => this.cards[2] == 2,
        LordOfCrowns => this.cards[3] == 1,
        LadyOfCrowns => this.cards[3] == 2,
        StellarDetonation => !double.IsNaN(this.star),
        ReadHoroscope => !double.IsNaN(this.horoscopeEnd),
        Microcosmos => !double.IsNaN(this.cosmosEnd),
        Oracle => w.Has(HasDivining),
        SunSign => w.Has(HasSuntouched),
        _ => true,
    };

    public override double Buffs(World w) => (w.Has(HasDivination) ? 1.06 : 1) * (w.Has(HasTheBalance) ? 1.03 : 1) * (w.Has(HasTheSpear) ? 1.06 : 1);

    public override double CureBonus(World w, Friend? who) => w.LeftOn(who, HasTheArrow) > 0 ? 1.1 : 1;

    public override double Warded(World w, Friend? who) =>
        (w.LeftOn(who, HasTheBole) > 0 ? 0.9 : 1) * (w.LeftOn(who, HasExaltation) > 0 ? 0.9 : 1) * (w.LeftOn(who, HasCollectiveUnconscious) > 0 ? 0.9 : 1) * (w.LeftOn(who, SunSignBuff) > 0 ? 0.9 : 1);

    private const uint SunSignBuff = 3896;

    public override void OnWound(World w, Friend? who)
    {
        var key = who ?? (object)this;
        if (!double.IsNaN(this.cosmosEnd) && this.kept.ContainsKey(key))
            this.kept[key] += Math.Max(0, this.seen.GetValueOrDefault(key, 1) - w.HealthOf(who)) / 2;
        this.seen[key] = w.HealthOf(who);
    }

    public override void Pass(World w)
    {
        base.Pass(w);
        foreach (var x in w.Everybody)
            this.seen[x ?? (object)this] = w.HealthOf(x);
        if (!double.IsNaN(this.star))
        {
            if (!this.isGiant && w.Now >= this.star + 10)
            {
                this.isGiant = true;
                w.Give(HasGiantDominance, 10);
            }
            else if (w.Now >= this.star + 20)
                this.Explode(w);
        }

        if (w.Now >= this.horoscopeEnd)
            this.Read(w);
        if (w.Now >= this.cosmosEnd)
            this.Release(w);
        foreach (var (who, _) in this.exalted.Where(x => x.End <= w.Now).ToArray())
            w.Cure(who, 500);
        this.exalted.RemoveAll(x => x.End <= w.Now);
    }

    private void Explode(World w)
    {
        w.Hit(StellarDetonation, null, this.isGiant ? 310 : 205);
        foreach (var x in w.Everybody)
            w.Cure(x, this.isGiant ? 720 : 540);
        this.star = double.NaN;
        w.Take(HasEarthlyDominance);
        w.Take(HasGiantDominance);
    }

    private void Read(World w)
    {
        foreach (var x in w.Everybody)
            w.Cure(x, w.Has(HasHoroscopeHelios) ? 400 : 200);
        this.horoscopeEnd = double.NaN;
        w.Take(HasHoroscope);
        w.Take(HasHoroscopeHelios);
    }

    private void Release(World w)
    {
        foreach (var x in w.Everybody)
        {
            w.Cure(x, 200);
            w.Restore(x, this.kept.GetValueOrDefault(x ?? (object)this));
        }

        this.kept.Clear();
        this.cosmosEnd = double.NaN;
        w.Take(HasMacrocosmos);
    }

    protected override void ApplyJob(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var isStrong = level >= 85;
        var magic = w.Has(HasNeutralSect) ? 1.2 : 1;
        switch (skill)
        {
            case Malefic:
                w.Hit(skill, target, 150);
                break;
            case MaleficII:
                w.Hit(skill, target, 160);
                break;
            case MaleficIII:
                w.Hit(skill, target, 190);
                break;
            case MaleficIV:
                w.Hit(skill, target, 230);
                break;
            case FallMalefic:
                w.Hit(skill, target, level >= 94 ? 270 : 250);
                break;
            case Combust:
                w.Burn(HasCombust, target, 50, 30);
                break;
            case CombustII:
                w.Burn(HasCombustII, target, 60, 30);
                break;
            case CombustIII:
                w.Burn(HasCombustIII, target, level >= 94 ? 70 : 65, 30);
                break;
            case Gravity:
                w.Hit(skill, target, 120);
                break;
            case GravityII:
                w.Hit(skill, target, level >= 94 ? 140 : 130);
                break;
            case Macrocosmos:
                w.Hit(skill, target, level >= 94 ? 270 : 250, 0.6);
                this.cosmosEnd = w.Now + 15;
                w.Give(HasMacrocosmos, 15);
                foreach (var x in w.Everybody)
                    this.kept[x ?? (object)this] = 0;
                break;
            case Microcosmos:
                this.Release(w);
                break;
            case LordOfCrowns:
                this.cards[3] = 0;
                w.Hit(skill, null, 400);
                break;
            case Oracle:
                w.Take(HasDivining);
                w.Hit(skill, target, 860, 0.5);
                break;
            case Divination:
                w.Give(HasDivination, 20);
                if (level >= 92)
                    w.Give(HasDivining, 30);
                break;
            case Lightspeed:
                w.Give(HasLightspeed, 15);
                break;
            case AstralDraw or UmbralDraw:
                this.Draw(w);
                w.StartRecast(skill == AstralDraw ? UmbralDraw : AstralDraw);
                w.Mana = Math.Min(10000, w.Mana + 2000);
                break;
            case TheBalance or TheSpear:
                this.cards[0] = 0;
                w.Bless(w.Patient, skill == TheBalance ? HasTheBalance : HasTheSpear, 15);
                break;
            case TheArrow or TheBole:
                this.cards[1] = 0;
                w.Bless(w.Patient, skill == TheArrow ? HasTheArrow : HasTheBole, 15);
                break;
            case TheSpire:
                this.cards[2] = 0;
                w.Shield(w.Patient, HasTheSpire, 400, 30);
                break;
            case TheEwer:
                this.cards[2] = 0;
                w.Regrow(w.Patient, HasTheEwer, 200, 15);
                break;
            case LadyOfCrowns:
                this.cards[3] = 0;
                All(400);
                break;
            case EarthlyStar:
                this.star = w.Now;
                this.isGiant = false;
                w.Give(HasEarthlyDominance, 10);
                break;
            case StellarDetonation:
                this.Explode(w);
                break;
            case Horoscope:
                this.horoscopeEnd = w.Now + 10;
                w.Give(HasHoroscope, 10);
                break;
            case ReadHoroscope:
                this.Read(w);
                break;
            case NeutralSect:
                w.Give(HasNeutralSect, 20);
                if (level >= 100)
                    w.Give(HasSuntouched, 30);
                break;
            case SunSign:
                w.Take(HasSuntouched);
                foreach (var x in w.Everybody)
                    w.Bless(x, SunSignBuff, 15);
                break;
            case EssentialDignity:
                w.Cure(w.Patient, 400 + 500 * Math.Clamp((1 - w.HealthOf(w.Patient)) / 0.7, 0, 1));
                break;
            case CelestialIntersection:
                w.Cure(w.Patient, 200);
                w.Shield(w.Patient, HasIntersection, 400, 30);
                break;
            case Exaltation:
                w.Bless(w.Patient, HasExaltation, 8);
                this.exalted.Add((w.Patient, w.Now + 8));
                break;
            case CelestialOpposition:
                All(200);
                Grow(HasOpposition, 100, 15);
                break;
            case CollectiveUnconscious:
                Grow(HasWheelOfFortune, 100, 15);
                foreach (var x in w.Everybody)
                    w.Bless(x, HasCollectiveUnconscious, 10);
                break;
            case Benefic:
                w.Cure(w.Patient, (isStrong ? 500 : 450) * magic);
                break;
            case BeneficII:
                w.Cure(w.Patient, (isStrong ? 800 : 700) * magic);
                break;
            case AspectedBenefic:
                w.Cure(w.Patient, (isStrong ? 250 : 200) * magic);
                w.Regrow(w.Patient, HasAspectedBenefic, (isStrong ? 250 : 200) * magic, 15);
                if (magic > 1)
                    w.Shield(w.Patient, HasNeutralBarrier, (isStrong ? 250 : 200) * magic * 2.5, 30);
                break;
            case Helios:
                All((isStrong ? 400 : 300) * magic);
                Upgrade();
                break;
            case AspectedHelios or HeliosConjunction:
                All((isStrong ? 250 : 200) * magic);
                Grow(skill == HeliosConjunction ? HasHeliosConjunction : HasAspectedHelios, (skill == HeliosConjunction ? 175 : isStrong ? 150 : 100) * magic, 15);
                if (magic > 1)
                {
                    foreach (var x in w.Everybody)
                        w.Shield(x, HasNeutralBarrier, (isStrong ? 250 : 200) * magic * 1.25, 30);
                }

                Upgrade();
                break;
        }

        void Upgrade()
        {
            if (!w.Has(HasHoroscope))
                return;
            w.Take(HasHoroscope);
            w.Give(HasHoroscopeHelios, 30);
            this.horoscopeEnd = w.Now + 30;
        }

        void All(double potency)
        {
            foreach (var x in w.Everybody)
                w.Cure(x, potency);
        }

        void Grow(uint effect, double potency, double length)
        {
            foreach (var x in w.Everybody)
                w.Regrow(x, effect, potency, length);
        }
    }
}
