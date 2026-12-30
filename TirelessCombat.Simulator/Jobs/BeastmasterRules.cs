using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using WrathCombo.Data;
using static TirelessCombat.Core.Jobs.Beastmaster;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Beastmaster in patch 7.58, up to level 50. What no source tells is a plain guess, and marked as one. It is the same for both sides.</summary>
public sealed class BeastmasterRules() : JobRules(Beastmaster.Facts)
{
    /// <param name="Number">In the book of beasts.</param>
    /// <param name="Affinity">1 Volant, 2 Rampant, 3 Durant, 4 Eldritch.</param>
    /// <param name="Trick">Its strength with 100 TP and with 250.</param>
    /// <param name="Kin">What it lends. 1 Beast, 2 Vile, 3 Cloud, 4 Seed, 5 Wave, 6 Scale.</param>
    /// <param name="Release">What Tempered Release does. Only the damage counts, not what it does to resistances.</param>
    private sealed record Animal(int Number, int Affinity, int Kin, (double Low, double High) Trick, bool TrickHitsAll, double Release, bool ReleaseHitsAll);

    /// <summary>Two ordinary ones for each affinity.</summary>
    private static readonly Animal
        CuSith = new(1, 2, 1, (500, 1250), true, 900, false),
        Opoopo = new(5, 2, 1, (500, 1250), true, 750, false),
        Megalocrab = new(9, 3, 5, (500, 1250), true, 450, true),
        Mantis = new(16, 3, 2, (500, 1250), false, 450, true),
        Vulture = new(11, 1, 3, (500, 1250), true, 450, true),
        FlyingTrap = new(20, 1, 4, (500, 1250), true, 550, true),
        Gigantoad = new(31, 4, 5, (500, 1250), true, 750, false),
        Adamantoise = new(25, 4, 6, (450, 1500), true, 0, false);

    /// <summary>Which beast each horn calls. Each fight takes one of these by luck, the same one for both sides.</summary>
    private static readonly Animal[][] Parties =
    [
        [CuSith, Megalocrab, Vulture],
        [Gigantoad, Vulture, Opoopo],
        [Mantis, Gigantoad, FlyingTrap],
        [Vulture, CuSith, Adamantoise],
    ];

    private static readonly uint[] Horns = [FirstBattlehorn, SecondBattlehorn, ThirdBattlehorn];

    private static readonly uint[] States = [0, HasVolantHeart, HasRampantHeart, HasDurantHeart, HasEldritchHeart, HasSunstrider, HasMoonstalker];

    private const int MaxPower = 250;

    /// <summary>A guess: the beast bites as hard and as often as the character does with its weapon.</summary>
    private const double BiteDelay = 3, BitePotency = 90;

    /// <summary>A guess. The texts only say that its hits fill the gauge.</summary>
    private const int BitePower = 10;

    /// <summary>A guess: so long it takes the beast to leave after Parting Blow. It does nothing else then.</summary>
    private const double Leaving = 1.5;

    private Animal[] party = Parties[0];
    private int horn;
    private double leavesAt = double.PositiveInfinity;
    private double nextBite;
    private int power;
    private int beastPower;
    private int lastBeastPower;
    private int mastered;
    private int natural;
    private int chain;

    /// <summary>What was borrowed last.</summary>
    private int kin;
    private double kinEnd;

    /// <summary>The affinity of the last instinctual skill, or of the combo it has completed.</summary>
    private int state;

    public override Job Job => Job.BST;

    public override int MaxLevel => 50;

    public override bool HasPet => this.horn > 0;

    /// <summary>A guess for an axe in one hand.</summary>
    public override double AutoDelay => 2.6;

    /// <summary>The number of the beast that is there, 0 if there is none.</summary>
    public int Beast => this.Current?.Number ?? 0;

    private Animal? Current => this.horn > 0 ? this.party[this.horn - 1] : null;

    private bool Obeys => this.horn > 0 && double.IsPositiveInfinity(this.leavesAt);

    /// <summary>The number of the skill that Trick is for this beast.</summary>
    public static uint TrickOf(int beast) => (uint)(44935 + 2 * (beast - 1));

    /// <summary>The first beast is called before the fight.</summary>
    public override void Start(World w)
    {
        this.party = Parties[w.Luck.Next(Parties.Length)];
        this.Call(w, 1);
    }

    private void Call(World w, int number)
    {
        if (this.horn > 0)
            this.Leave(w);
        this.horn = number;
        this.leavesAt = double.PositiveInfinity;
        this.nextBite = w.Now + 1;
        w.Shorten(Horns[number - 1], w.WaitForAll(Horns[number - 1]));
        if (w.Level >= 18)
            w.Give(HasOneWithNature, 9999);
        if (w.Level >= 30)
            w.Shorten(TemperedRelease, w.WaitForAll(TemperedRelease));
        if (w.Level >= 34)
            w.Shorten(Borrow, w.WaitForAll(Borrow));
    }

    /// <summary>In a fight the horn needs 90 seconds from now on.</summary>
    private void Leave(World w)
    {
        if (w.InFight)
            w.StartRecast(Horns[this.horn - 1]);
        this.horn = 0;
        w.Take(HasOneWithNature);
    }

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.PlayerPower => this.power,
        Core.Jobs.Gauge.BeastPower => this.beastPower,
        Core.Jobs.Gauge.MasterInstinct => this.mastered,
        Core.Jobs.Gauge.PetInstinct => this.natural,
        Core.Jobs.Gauge.ComboChain => this.chain,
        Core.Jobs.Gauge.HasBeast => this.horn > 0 ? 1 : 0,
        Core.Jobs.Gauge.Horn => this.horn,
        Core.Jobs.Gauge.BeastAffinity => this.Current?.Affinity ?? 0,
        Core.Jobs.Gauge.Beasts => 7,
        _ => 0,
    };

    public override object Gauge(World w) => new TmpBSTGauge
    {
        PlayerTP = (byte)this.power,
        BeastTP = (byte)this.beastPower,
        LastBeastTPSpent = (byte)this.lastBeastPower,
        BattleHorn = (byte)this.horn,
        AffinityStatus = (InstinctualAffinity)this.state,
        ActiveAffinity = (InstinctualAffinity)this.state,
        Chain = (byte)this.chain,
        Instinct = (byte)(this.natural | this.mastered << 2),
    };

    public override int Charges(uint skill, int level) => skill == ShieldCharge && level >= 36 ? 3 : 1;

    public override double RecastOf(World w, uint skill) => skill switch
    {
        FirstBattlehorn or SecondBattlehorn or ThirdBattlehorn => 90,
        Rally when w.Level >= 42 => 90,
        RallyingCheer when w.Level >= 48 => 90,
        _ => base.RecastOf(w, skill),
    };

    public override uint CooldownOf(uint skill) => skill switch
    {
        MistralAxe or SpinningAxe or GaleAxe or BrutalRage or HawkishTalons or RisenFall or Calamity => AvalancheAxe,
        BorrowBeast or BorrowVile or BorrowSeed or BorrowScale => Borrow,
        _ => skill,
    };

    public override bool IsFree(uint skill) => this.CooldownOf(skill) == AvalancheAxe;

    /// <summary>The game takes the name of the button for these, whatever is on it.</summary>
    public override uint Pressed(World w, uint skill) => this.IsFree(skill) ? this.Now(w, skill) : skill;

    public override double LockOf(uint skill) => skill switch
    {
        ShieldCharge => 1.1,
        BrutalRage or HawkishTalons or RisenFall or Calamity => 0.9,
        _ => 0.6,
    };

    public override uint Now(World w, uint skill)
    {
        var isFull = w.Level >= 50 && this.power >= MaxPower;
        return skill switch
        {
            AvalancheAxe when isFull => BrutalRage,
            MistralAxe when isFull => HawkishTalons,
            SpinningAxe when isFull => RisenFall,
            GaleAxe when isFull => Calamity,
            Borrow => this.Current?.Kin switch { 1 => BorrowBeast, 2 => BorrowVile, 4 => BorrowSeed, 6 => BorrowScale, _ => Borrow },
            BeastMode when this.kinEnd > w.Now => this.kin switch { 1 => Beastskin, 2 => Vileskin, 4 => Seedsower, _ => Scaleskin },
            _ => skill,
        };
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        FirstBattlehorn => this.horn != 1,
        SecondBattlehorn => this.horn != 2,
        ThirdBattlehorn => this.horn != 3,
        AvalancheAxe or MistralAxe or SpinningAxe or GaleAxe => this.power >= 100,
        BrutalRage or HawkishTalons or RisenFall or Calamity => this.power >= MaxPower,
        Trick => this.Obeys && this.beastPower >= 100,
        PartingBlow => this.Obeys && w.InFight,
        TemperedRelease => this.Obeys && w.InFight && w.Has(HasOneWithNature),
        Rally => w.InFight,
        RallyingCheer => w.InFight && this.Obeys,
        BorrowBeast or BorrowVile or BorrowSeed or BorrowScale => this.Obeys && w.Has(HasOneWithNature),
        Beastskin or Vileskin or Seedsower or Scaleskin => this.Now(w, BeastMode) == skill,
        // Only what protects the character is played.
        Borrow or BeastMode or QuellingWave => false,
        _ => true,
    };

    public override double Buffs(World w) => 1;

    public override double CriticalBonus(World w) => w.Has(HasBeastskin) ? 0.05 : 0;

    /// <summary>All hits count as physical, and a block as a fifth less, which is a guess.</summary>
    public override double Defence(World w) => (w.Has(HasBeastskin) ? 0.75 : 1) * (w.Has(HasVileskin) ? 0.8 : 1);

    public override double Weakened(World w, Dummy enemy) => enemy.Effects.GetValueOrDefault(HasSeedsSown) > w.Now ? 0.9 : 1;

    public override void OnHurt(World w)
    {
        if (w.Has(HasVileskin))
            this.power = Math.Min(MaxPower, this.power + 12);
    }

    public override void OnBroken(World w) => this.power = Math.Min(MaxPower, this.power + 85);

    public override void Pass(World w)
    {
        if (this.state != 0 && !w.Has(States[this.state]))
        {
            this.state = 0;
            this.chain = 0;
        }

        if (this.horn == 0)
            return;
        if (w.Now >= this.leavesAt)
        {
            this.Leave(w);
            return;
        }

        if (!this.Obeys || !w.InFight || w.Target is not { IsAlive: true } target || w.Now < this.nextBite)
            return;
        this.nextBite = w.Now + BiteDelay;
        w.Strike(target, BitePotency);
        if (w.Level >= 8)
            this.beastPower = Math.Min(MaxPower, this.beastPower + BitePower);
    }

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        switch (skill)
        {
            case SmashAxe:
                // A guess below level 38.
                w.Hit(skill, target, level >= 38 ? 160 : 120);
                w.SetCombo(skill);
                break;
            case AxebladeBite:
                w.Hit(skill, target, w.Combo == SmashAxe ? 500 : 260);
                if (w.Combo == SmashAxe && level >= 4)
                    this.power = Math.Min(MaxPower, this.power + 13);
                this.Continue(w, SmashAxe, skill);
                break;
            case Shieldsplitter:
                w.Hit(skill, target, w.Combo == AxebladeBite ? 600 : 280);
                if (w.Combo == AxebladeBite)
                    this.power = Math.Min(MaxPower, this.power + 15);
                w.Combo = 0;
                break;
            case FirstBattlehorn:
                this.Call(w, 1);
                break;
            case SecondBattlehorn:
                this.Call(w, 2);
                break;
            case ThirdBattlehorn:
                this.Call(w, 3);
                break;
            case AvalancheAxe or MistralAxe or SpinningAxe or GaleAxe:
                var strength = 400 + 600 * (this.power - 100) / 150.0;
                this.power = 0;
                w.Hit(skill, target, strength);
                this.Instinct(w, target, strength, skill switch { GaleAxe => 1, AvalancheAxe => 2, MistralAxe => 3, _ => 4 }, false);
                break;
            case BrutalRage or HawkishTalons or RisenFall or Calamity:
                this.power = 0;
                w.Hit(skill, target, 1200);
                this.Instinct(w, target, 1200, skill is BrutalRage or RisenFall ? 5 : 6, false);
                break;
            case Trick:
                var beast = this.Current!;
                strength = beast.Trick.Low + (beast.Trick.High - beast.Trick.Low) * (this.beastPower - 100) / 150.0;
                this.lastBeastPower = this.beastPower;
                this.beastPower = 0;
                this.Order(w, target, strength, beast.TrickHitsAll);
                this.Instinct(w, target, strength, beast.Affinity, true);
                break;
            case TemperedRelease:
                w.Take(HasOneWithNature);
                this.Order(w, target ?? w.Target, this.Current!.Release, this.Current.ReleaseHitsAll);
                if (level >= 44)
                    w.Give(HasLingeringVantage, 60);
                break;
            case PartingBlow:
                this.Order(w, target, w.Has(HasLingeringVantage) ? 1500 : 1000, true);
                w.Take(HasLingeringVantage);
                if (level >= 8)
                    this.beastPower = Math.Min(MaxPower, this.beastPower + 24);
                this.leavesAt = w.Now + Leaving;
                break;
            case ShieldCharge:
                // A guess below level 38.
                w.Hit(skill, target, level >= 38 ? 300 : 200);
                break;
            case BorrowBeast or BorrowVile or BorrowSeed or BorrowScale:
                w.Take(HasOneWithNature);
                (this.kin, this.kinEnd) = (this.Current!.Kin, w.Now + 90);
                if (level >= 46)
                    w.Give(HasLingeringVantage, 60);
                break;
            case Beastskin:
                w.Give(HasBeastskin, 30);
                break;
            case Vileskin:
                w.Give(HasVileskin, 15);
                break;
            case Scaleskin:
                w.Give(HasScaleskin, 15);
                w.Guard(0.08, 15);
                break;
            case Seedsower:
                foreach (var enemy in w.HitBy(skill, target).ToArray())
                    w.Burn(HasSeedsSown, enemy, 25, 60);
                break;
            case Rally:
                this.power = Math.Min(MaxPower, this.power + 40 + 70 * this.mastered);
                this.mastered = 0;
                break;
            case RallyingCheer:
                this.beastPower = Math.Min(MaxPower, this.beastPower + 30 + 70 * this.natural);
                this.natural = 0;
                break;
        }
    }

    private void Continue(World w, uint before, uint skill)
    {
        if (w.Combo == before)
            w.SetCombo(skill);
        else
            w.Combo = 0;
    }

    /// <summary>The beast hits.</summary>
    private void Order(World w, Dummy? target, double potency, bool hitsAll)
    {
        foreach (var enemy in w.Alive.Where(x => x == target || hitsAll && target is not null).ToArray())
            w.Strike(enemy, potency);
    }

    /// <summary>
    /// Any two of these skills within seven seconds are a combo. The texts say that the skill which completes it decides how strong it is,
    /// so what comes on top is taken as a part of the potency of that skill. It can't be critical.
    /// </summary>
    private void Instinct(World w, Dummy? target, double potency, int affinity, bool isBeast)
    {
        var before = this.state;
        if (before != 0)
            w.Take(States[before]);
        this.state = affinity;
        if (before == 0)
        {
            this.chain = 0;
        }
        else
        {
            this.chain++;
            // Volant, Rampant, Durant, Eldritch, and Volant again. The first and the third step are Sunstrider, the others Moonstalker.
            var (isUniversal, isIntentional) = affinity > 4
                ? (before > 4 && before != affinity, before != affinity)
                : (false, before <= 4 && affinity == before % 4 + 1);
            if (isIntentional && affinity <= 4)
                this.state = affinity is 2 or 4 ? 5 : 6;
            var factor = (isUniversal ? 2.0 : isIntentional ? 1.5 : 1.2) * Math.Min(3, 0.5 + 0.5 * this.chain);
            if (target is { IsAlive: true })
                w.Strike(target, potency * factor / (1 + CriticalRate(w.Level) * (CriticalStrength(w.Level) - 1)));
            if (isBeast && w.Level >= 40)
                this.natural = Math.Min(3, this.natural + 1);
            if (!isBeast && w.Level >= 28)
                this.mastered = Math.Min(3, this.mastered + 1);
            if (isUniversal)
            {
                this.state = 0;
                this.chain = 0;
                return;
            }
        }

        w.Give(States[this.state], 7);
    }
}
