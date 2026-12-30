using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Scholar;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Scholar in patch 7.58.</summary>
public sealed class ScholarRules() : HealerRules(Scholar.Facts)
{
    /// <summary>What the faerie does is a little weaker than what the text says, for all pets.</summary>
    private const double Pet = 0.92;

    private int flow;
    private int power;
    private double seraphEnd;
    private double nextEmbrace;
    private (bool Is, Friend? Who) union;
    private double nextUnion;
    private readonly Dictionary<object, bool> isCritical = [];

    public override Job Job => Job.SCH;

    /// <summary>She was there before the fight.</summary>
    public override bool HasPet => this.world is null || this.IsHere;

    private World world = null!;

    private bool IsHere => !this.world.Has(HasDissipation);

    public override void Start(World w)
    {
        base.Start(w);
        this.world = w;
        if (w.Level >= 45)
            this.flow = 3;
    }

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Flow => this.flow,
        Core.Jobs.Gauge.Faerie => this.IsHere && w.Level >= 4 ? 1 : 0,
        Core.Jobs.Gauge.FaeriePower => this.power,
        Core.Jobs.Gauge.Seraph => Math.Max(0, this.seraphEnd - w.Now),
        _ => 0,
    };

    public override object Gauge(World w) => new SCHGauge
    {
        Aetherflow = (byte)this.flow,
        FairyGauge = (byte)this.power,
        SeraphTimer = (short)(1000 * Math.Max(0, this.seraphEnd - w.Now)),
        DismissedFairy = this.IsHere ? 0 : Dalamud.Game.ClientState.JobGauge.Enums.DismissedFairy.Eos,
    };

    public override double RecastOf(World w, uint skill) => skill switch
    {
        Recitation when w.Level >= 98 => 60,
        EmergencyTactics when w.Has(HasSeraphism) => 1,
        _ => base.RecastOf(w, skill),
    };

    public override int ManaFor(World w, uint skill) => skill switch
    {
        SummonEos => 200,
        Ruin or Bio or BioII => 300,
        Broil or BroilII or BroilIII or BroilIV or RuinII or ArtOfWar or ArtOfWarII or Physick or Biolysis => 400,
        Adloquium or Succor or Concitation or Manifestation or Accession => w.Has(HasRecitation) ? 0 : 900,
        _ => 0,
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        return skill switch
        {
            Ruin or Broil or BroilII or BroilIII or BroilIV => level switch { >= 82 => BroilIV, >= 72 => BroilIII, >= 64 => BroilII, >= 54 => Broil, _ => Ruin },
            Bio or BioII or Biolysis => level >= 72 ? Biolysis : level >= 26 ? BioII : Bio,
            ArtOfWar or ArtOfWarII => level >= 82 ? ArtOfWarII : ArtOfWar,
            Adloquium => w.Has(HasSeraphism) ? Manifestation : Adloquium,
            Succor or Concitation => w.Has(HasSeraphism) ? Accession : level >= 96 ? Concitation : Succor,
            SummonSeraph => this.seraphEnd > w.Now ? Consolation : SummonSeraph,
            _ => skill,
        };
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        EnergyDrain or Lustrate or SacredSoil => this.flow >= 1,
        Indomitability or Excogitation => this.flow >= 1 || w.Has(HasRecitation),
        Aetherflow => w.InFight,
        BanefulImpaction => w.Has(HasImpactImminent),
        Dissipation => w.InFight && this.IsHere && this.seraphEnd <= w.Now && !w.Has(HasSeraphism),
        Seraphism => w.InFight && this.IsHere,
        Consolation => this.seraphEnd > w.Now,
        WhisperingDawn or FeyIllumination => this.IsHere,
        FeyBlessing or SummonSeraph => this.IsHere && this.seraphEnd <= w.Now,
        Aetherpact => this.IsHere && this.seraphEnd <= w.Now && this.power >= 10 && !this.union.Is,
        SummonEos => this.IsHere,
        _ => true,
    };

    public override double CriticalBonus(World w) => w.Target?.Effects.GetValueOrDefault(HasChainStratagem) > w.Now ? 0.1 : 0;

    public override double CureBonus(World w, Friend? who) => w.LeftOn(who, HasProtraction) > 0 ? 1.1 : 1;

    /// <summary>For spells only.</summary>
    private static double Magic(World w, Friend? who) => (w.Has(HasDissipation) ? 1.2 : 1) * (w.LeftOn(who, HasFeyIllumination) > 0 ? 1.1 : 1);

    public override double Warded(World w, Friend? who) =>
        (w.LeftOn(who, HasSacredSoil) > 0 ? 0.9 : 1) * (w.LeftOn(who, HasDesperateMeasures) > 0 ? 0.9 : 1) * (w.LeftOn(who, HasFeyIllumination) > 0 ? 0.95 : 1);

    public override void OnWound(World w, Friend? who)
    {
        if (w.LeftOn(who, HasExcogitation) > 0 && w.HealthOf(who) <= 0.5)
            this.Release(w, who);
    }

    private readonly List<(Friend? Who, double End)> excogitations = [];

    private void Release(World w, Friend? who)
    {
        w.Bless(who, HasExcogitation, 0);
        this.excogitations.RemoveAll(x => x.Who == who);
        w.Cure(who, 800 * (this.isCritical.GetValueOrDefault(who ?? (object)this) ? CriticalStrength(w.Level) : 1));
    }

    public override void Pass(World w)
    {
        base.Pass(w);
        foreach (var (who, _) in this.excogitations.Where(x => x.End <= w.Now).ToArray())
            this.Release(w, who);
        if (this.union.Is && w.Now >= this.nextUnion)
        {
            this.nextUnion = w.Now + 3;
            this.power -= 10;
            w.Cure(this.union.Who, 300 * Pet);
            if (this.power < 10)
                this.EndUnion(w);
        }

        if (!this.IsHere || w.Level < 4 || this.union.Is || w.Now < this.nextEmbrace)
            return;
        var worst = w.Everybody.MinBy(w.HealthOf);
        if (w.HealthOf(worst) >= 0.95)
            return;
        this.nextEmbrace = w.Now + 3;
        var strength = w.Level >= 85 ? 180 : 150;
        w.Cure(worst, strength * Pet);
        if (this.seraphEnd > w.Now)
            w.Shield(worst, HasSeraphicVeil, strength * Pet, 30);
    }

    private void EndUnion(World w)
    {
        if (this.union.Is)
            w.Bless(this.union.Who, HasFeyUnion, 0);
        this.union = default;
    }

    private void Spend(World w, bool canBeFree)
    {
        if (canBeFree && w.Has(HasRecitation))
        {
            w.Take(HasRecitation);
            return;
        }

        this.flow--;
        if (w.Level >= 70 && this.IsHere)
            this.power = Math.Min(100, this.power + 10);
    }

    protected override void ApplyJob(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var isStrong = level >= 85;
        var critical = w.Has(HasRecitation) ? CriticalStrength(level) : 1;
        switch (skill)
        {
            case Ruin:
                w.Hit(skill, target, 150);
                break;
            case Broil:
                w.Hit(skill, target, 220);
                break;
            case BroilII:
                w.Hit(skill, target, 240);
                break;
            case BroilIII:
                w.Hit(skill, target, 255);
                break;
            case BroilIV:
                w.Hit(skill, target, level >= 94 ? 320 : 295);
                break;
            case RuinII:
                w.Hit(skill, target, level switch { >= 82 => 220, >= 72 => 200, >= 64 => 180, >= 54 => 160, _ => 150 });
                break;
            case Bio:
                w.Burn(HasBio, target, 20, 30);
                break;
            case BioII:
                w.Burn(HasBioII, target, 40, 30);
                break;
            case Biolysis:
                w.Burn(HasBiolysis, target, level >= 94 ? 85 : 70, 30);
                break;
            case ArtOfWar:
                w.Hit(skill, target, level >= 54 ? 165 : 150);
                break;
            case ArtOfWarII:
                w.Hit(skill, target, 180);
                break;
            case BanefulImpaction:
                w.Take(HasImpactImminent);
                foreach (var x in w.HitBy(skill, target).ToArray())
                    w.Burn(HasBanefulImpaction, x, 140, 15);
                break;
            case EnergyDrain:
                this.Spend(w, false);
                w.Hit(skill, target, 100);
                break;
            case ChainStratagem:
                if (target is not null)
                    target.Effects[HasChainStratagem] = w.Now + 20;
                if (level >= 92)
                    w.Give(HasImpactImminent, 30);
                break;
            case Aetherflow:
                this.flow = 3;
                w.Mana = Math.Min(10000, w.Mana + 2000);
                break;
            case Dissipation:
                this.EndUnion(w);
                this.flow = 3;
                w.Give(HasDissipation, 30);
                break;
            case Recitation:
                w.Give(HasRecitation, 15);
                break;
            case EmergencyTactics:
                w.Give(HasEmergencyTactics, 15);
                break;
            case Lustrate:
                this.Spend(w, false);
                w.Cure(w.Patient, 600);
                break;
            case Excogitation:
                this.isCritical[w.Patient ?? (object)this] = w.Has(HasRecitation);
                this.Spend(w, true);
                w.Bless(w.Patient, HasExcogitation, 45);
                this.excogitations.RemoveAll(x => x.Who == w.Patient);
                this.excogitations.Add((w.Patient, w.Now + 45));
                this.OnWound(w, w.Patient);
                break;
            case Indomitability:
                this.Spend(w, true);
                All(400 * critical);
                break;
            case SacredSoil:
                this.Spend(w, false);
                foreach (var x in w.Everybody)
                {
                    w.Bless(x, HasSacredSoil, 15);
                    if (level >= 78)
                        w.Regrow(x, HasSacredSoil, 100, 15);
                }

                break;
            case Aetherpact:
                this.union = (true, w.Patient);
                this.nextUnion = w.Now + 3;
                w.Bless(w.Patient, HasFeyUnion, 9999);
                break;
            case WhisperingDawn:
                this.EndUnion(w);
                foreach (var x in w.Everybody)
                    w.Regrow(x, HasWhisperingDawn, 80 * Pet, 21);
                break;
            case FeyIllumination:
                this.EndUnion(w);
                foreach (var x in w.Everybody)
                    w.Bless(x, HasFeyIllumination, 20);
                break;
            case FeyBlessing:
                this.EndUnion(w);
                All(320 * Pet);
                break;
            case SummonSeraph:
                this.EndUnion(w);
                this.seraphEnd = w.Now + 22;
                break;
            case Consolation:
                All(250 * Pet);
                foreach (var x in w.Everybody)
                    w.Shield(x, HasSeraphicVeil, 250 * Pet, 30);
                break;
            case Protraction:
                w.Bless(w.Patient, HasProtraction, 10);
                w.Restore(w.Patient, 0.1);
                break;
            case Expedient:
                foreach (var x in w.Everybody)
                    w.Bless(x, HasDesperateMeasures, 20);
                break;
            case Seraphism:
                w.Give(HasSeraphism, 20);
                foreach (var x in w.Everybody)
                    w.Regrow(x, 3885, 100, 20);
                break;
            case Physick:
                w.Cure(w.Patient, (isStrong ? 450 : 400) * Magic(w, w.Patient));
                break;
            case Adloquium or Manifestation:
                Cover(w.Patient, skill == Manifestation ? 360 : 300, isStrong ? 1.8 : 1.25);
                w.Take(HasEmergencyTactics);
                w.Take(HasRecitation);
                break;
            case Succor or Concitation or Accession:
                foreach (var x in w.Everybody)
                    Cover(x, skill == Accession ? 240 : 200, level >= 96 ? 1.8 : isStrong ? 1.6 : 1.15);
                w.Take(HasEmergencyTactics);
                w.Take(HasRecitation);
                break;
        }

        void Cover(Friend? who, double potency, double holds)
        {
            var strength = potency * Magic(w, who) * critical;
            w.Cure(who, strength);
            if (w.Has(HasEmergencyTactics))
                w.Cure(who, strength * holds);
            else
                w.Shield(who, HasGalvanize, strength * holds, 30, w.Rules.CureBonus(w, who));
        }

        void All(double potency)
        {
            foreach (var x in w.Everybody)
                w.Cure(x, potency);
        }
    }
}
