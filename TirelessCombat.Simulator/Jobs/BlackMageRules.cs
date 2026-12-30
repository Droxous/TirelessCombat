using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.BlackMage;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Thaumaturge and Black Mage in patch 7.58.</summary>
public sealed class BlackMageRules() : JobRules(BlackMage.Facts)
{
    /// <summary>These effects stay until they are used.</summary>
    private const double Forever = 100000;

    private static readonly uint[] Thunders = [HasThunder, HasThunder2, HasThunder3, HasThunder4, HasHighThunder, HasHighThunder2];

    /// <summary>More than 0 is Astral Fire, less is Umbral Ice.</summary>
    public int Element;
    public int Hearts;
    public int Souls;
    public int Polyglot;
    public double NextPolyglot = 30;
    public bool HasParadox;

    public override Job Job => Job.BLM;

    public override double AutoDelay => 3;

    /// <summary>Hardly anything, and only next to the enemy.</summary>
    public override double AutoPotency => 0;

    public override double AutoRange => 25;

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Element => this.Element,
        Core.Jobs.Gauge.Hearts => this.Hearts,
        Core.Jobs.Gauge.Souls => this.Souls,
        Core.Jobs.Gauge.Polyglot => this.Polyglot,
        Core.Jobs.Gauge.NextPolyglot => this.NextPolyglot,
        Core.Jobs.Gauge.Paradox => this.HasParadox ? 1 : 0,
        _ => 0,
    };

    public override object Gauge(World w) => new BLMGauge
    {
        EnochianTimer = (short)(this.Element == 0 ? 0 : this.NextPolyglot * 1000),
        PolyglotStacks = (byte)this.Polyglot,
        UmbralHearts = (byte)this.Hearts,
        UmbralIceStacks = (byte)Math.Max(0, -this.Element),
        AstralFireStacks = (byte)Math.Max(0, this.Element),
        AstralSoulStacks = this.Souls,
        InUmbralIce = this.Element < 0,
        InAstralFire = this.Element > 0,
        IsEnochianActive = this.Element != 0 && w.Level >= 56,
        IsParadoxActive = this.HasParadox,
    };

    public override double RecastOf(World w, uint skill) => skill == Manafont && w.Level >= 84 ? 100 : base.RecastOf(w, skill);

    public override double Haste(World w) => w.Has(HasLeyLines) ? 0.85 : 1;

    /// <summary>After a long cast it takes a moment until the next spell can begin.</summary>
    public override double TurnOf(World w, uint skill) => Math.Max(2.5 * this.Haste(w), this.CastOf(w, skill) + 0.1);

    public override double CastOf(World w, uint skill) => w.Has(HasTriplecast) || w.Has(Role.HasSwiftcast) ? 0 : this.SlowCast(w, skill);

    private double SlowCast(World w, uint skill)
    {
        if (skill == Fire3 && w.Has(HasFirestarter) || skill == Foul && w.Level >= 80 || skill == Despair && w.Level >= 100)
            return 0;
        var isQuick = this.Element == 3 && IsIce(skill) || this.Element == -3 && IsFire(skill);
        return this.FactOf(skill)!.Cast * this.Haste(w) * (isQuick ? 0.5 : 1);
    }

    private static bool IsFire(uint skill) => skill is Fire or Fire2 or HighFire2 or Fire3 or Fire4 or Flare or Despair or FlareStar;

    private static bool IsIce(uint skill) => skill is Blizzard or Blizzard2 or HighBlizzard2 or Blizzard3 or Blizzard4 or Freeze;

    /// <summary>Astral Fire keeps mana from coming back.</summary>
    public override int ManaBack(World w) => this.Element > 0 ? 0 : 200;

    public override int ManaFor(World w, uint skill)
    {
        switch (skill)
        {
            case Fire or Fire4:
                return FireCost(800);
            case Fire2 or HighFire2:
                return FireCost(1500);
            case Fire3:
                return w.Has(HasFirestarter) ? 0 : FireCost(2000);
            case Flare:
                return Math.Max(800, this.Hearts > 0 ? w.Mana * 2 / 3 : w.Mana);
            case Despair:
                return Math.Max(800, w.Mana);
            case Paradox:
                return this.Element < 0 ? 0 : 1600;
            case Scathe:
                return 800;
            case Blizzard:
                return this.Element < 0 ? 0 : 400;
            case Blizzard2 or HighBlizzard2 or Blizzard3 or Blizzard4:
                return this.Element != 0 ? 0 : 800;
            case Freeze:
                return this.Element != 0 ? 0 : 1000;
            default:
                return 0;
        }

        int FireCost(int cost) => this.Element < 0 ? 0 : this.Element > 0 && this.Hearts == 0 ? 2 * cost : cost;
    }

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        return skill switch
        {
            Fire or Blizzard when this.HasParadox => Paradox,
            Fire2 or HighFire2 => level >= 82 ? HighFire2 : Fire2,
            Blizzard2 or HighBlizzard2 => level >= 82 ? HighBlizzard2 : Blizzard2,
            Thunder or Thunder3 or HighThunder => level >= 92 ? HighThunder : level >= 45 ? Thunder3 : Thunder,
            Thunder2 or Thunder4 or HighThunder2 => level >= 92 ? HighThunder2 : level >= 64 ? Thunder4 : Thunder2,
            _ => skill,
        };
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        Thunder or Thunder2 or Thunder3 or Thunder4 or HighThunder or HighThunder2 => w.Has(HasThunderhead),
        Fire4 or Flare or Despair or Manafont => this.Element > 0,
        FlareStar => this.Element > 0 && this.Souls >= 6,
        Blizzard4 or Freeze or UmbralSoul => this.Element < 0,
        Transpose or Amplifier => this.Element != 0,
        Paradox => this.HasParadox,
        Foul or Xenoglossy => this.Polyglot > 0,
        LeyLines => !w.Has(HasLeyLines),
        _ => true,
    };

    /// <summary>Enochian.</summary>
    public override double Buffs(World w) => this.Element == 0 ? 1 : w.Level switch
    {
        >= 96 => 1.27,
        >= 86 => 1.22,
        >= 78 => 1.15,
        >= 70 => 1.1,
        >= 56 => 1.05,
        _ => 1,
    };

    public override void Pass(World w)
    {
        if (w.Level < 70 || this.Element == 0)
        {
            this.NextPolyglot = 30;
            return;
        }

        this.NextPolyglot -= World.Step;
        if (this.NextPolyglot > 0)
            return;
        this.NextPolyglot = 30;
        this.AddPolyglot(w);
    }

    private void AddPolyglot(World w) => this.Polyglot = Math.Min(w.Level >= 98 ? 3 : w.Level >= 80 ? 2 : 1, this.Polyglot + 1);

    private static int MaxStacks(World w) => w.Level >= 35 ? 3 : w.Level >= 20 ? 2 : 1;

    private void Shift(World w, int to)
    {
        var from = this.Element;
        to = Math.Clamp(to, -MaxStacks(w), MaxStacks(w));
        this.Element = to;
        if (to == 0)
        {
            this.HasParadox = false;
            this.Souls = 0;
            this.Hearts = 0;
            return;
        }

        if (Math.Sign(from) == Math.Sign(to))
            return;
        if (w.Level >= 6)
            w.Give(HasThunderhead, Forever);
        if (w.Level >= 90 && (from == 3 || from == -3 && this.Hearts == 3))
            this.HasParadox = true;
        this.Souls = 0;
    }

    private void AddSouls(World w, int count) => this.Souls = w.Level >= 100 ? Math.Min(6, this.Souls + count) : 0;

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        if (this.FactOf(skill)!.Kind == SkillKind.Spell && this.SlowCast(w, skill) > 0)
        {
            if (w.Has(Role.HasSwiftcast))
                w.Take(Role.HasSwiftcast);
            else if (w.Has(HasTriplecast))
                w.TakeOne(HasTriplecast);
        }

        var stacks = Math.Abs(this.Element);
        var factor = 1.0;
        if (this.Element > 0 && IsFire(skill))
            factor = 1 + 0.2 + 0.2 * stacks;
        else if (this.Element > 0 && IsIce(skill) || this.Element < 0 && IsFire(skill))
            factor = 1 - 0.1 * stacks;

        // Ice gives the mana back, but only if there was some before.
        if (IsIce(skill) && this.Element < 0)
            w.Mana = Math.Min(10000, w.Mana + stacks switch { 1 => 2500, 2 => 5000, _ => 10000 });

        switch (skill)
        {
            case Role.Swiftcast:
                w.Give(Role.HasSwiftcast, 10);
                break;
            case Role.LucidDreaming:
                break;
            case Triplecast:
                w.Give(HasTriplecast, 15, 3);
                break;
            case LeyLines:
                w.Give(HasLeyLines, 20);
                break;
            case Amplifier:
                this.AddPolyglot(w);
                break;
            case Manaward:
                w.Guard(0.3, 20);
                break;
            case Transpose:
                this.Shift(w, this.Element > 0 ? -1 : 1);
                break;
            case Manafont:
                w.Mana = 10000;
                this.Shift(w, 3);
                w.Give(HasThunderhead, Forever);
                this.Hearts = level >= 58 ? 3 : 0;
                this.HasParadox = level >= 90;
                break;
            case UmbralSoul:
                w.Mana = Math.Min(10000, w.Mana + (!w.InFight ? 10000 : stacks switch { 1 => 2500, 2 => 5000, _ => 10000 }));
                this.Shift(w, w.InFight ? this.Element - 1 : -3);
                if (level >= 58)
                    this.Hearts = w.InFight ? Math.Min(3, this.Hearts + 1) : 3;
                break;
            case Blizzard:
                w.Hit(skill, target, 180, factor: factor);
                this.Shift(w, this.Element > 0 ? 0 : this.Element - 1);
                break;
            case Fire:
                w.Hit(skill, target, 180, factor: factor);
                this.SpendHeart();
                this.Shift(w, this.Element < 0 ? 0 : this.Element + 1);
                if (level >= 42 && w.Luck.NextDouble() < 0.4)
                    w.Give(HasFirestarter, Forever);
                break;
            case Blizzard2 or HighBlizzard2:
                w.Hit(skill, target, skill == Blizzard2 ? 80 : 100, factor: factor);
                this.Shift(w, level >= 35 ? -3 : this.Element > 0 ? 0 : this.Element - 1);
                break;
            case Fire2 or HighFire2:
                w.Hit(skill, target, skill == Fire2 ? 80 : 100, factor: factor);
                this.SpendHeart();
                this.Shift(w, level >= 35 ? 3 : this.Element < 0 ? 0 : this.Element + 1);
                break;
            case Blizzard3:
                w.Hit(skill, target, 290, factor: factor);
                this.Shift(w, -3);
                break;
            case Fire3:
                w.Hit(skill, target, 290, factor: factor);
                if (w.Has(HasFirestarter))
                    w.Take(HasFirestarter);
                else
                    this.SpendHeart();
                this.Shift(w, 3);
                break;
            case Blizzard4:
                w.Hit(skill, target, 300);
                this.Hearts = 3;
                break;
            case Freeze:
                w.Hit(skill, target, 120);
                this.Hearts = level >= 58 ? 3 : 0;
                break;
            case Fire4:
                w.Hit(skill, target, 300, factor: factor);
                this.SpendHeart();
                this.AddSouls(w, 1);
                break;
            case Flare:
                w.Hit(skill, target, 240, 0.7, factor);
                this.Hearts = 0;
                this.Shift(w, 3);
                this.AddSouls(w, 3);
                break;
            case Despair:
                w.Hit(skill, target, 350, factor: factor);
                this.Shift(w, 3);
                break;
            case FlareStar:
                w.Hit(skill, target, 500, 0.35, factor);
                this.Souls = 0;
                break;
            case Paradox:
                w.Hit(skill, target, 540);
                this.HasParadox = false;
                if (this.Element > 0)
                    w.Give(HasFirestarter, Forever);
                break;
            case Foul:
                w.Hit(skill, target, 600, 0.75);
                this.Polyglot--;
                break;
            case Xenoglossy:
                w.Hit(skill, target, 890);
                this.Polyglot--;
                break;
            case Scathe:
                w.Hit(skill, target, 120);
                break;
            case Thunder:
                Shock(100, 45, 24, HasThunder);
                break;
            case Thunder2:
                Shock(60, 30, 18, HasThunder2);
                break;
            case Thunder3:
                Shock(120, 50, 27, HasThunder3);
                break;
            case Thunder4:
                Shock(80, 35, 21, HasThunder4);
                break;
            case HighThunder:
                Shock(150, 60, 30, HasHighThunder);
                break;
            case HighThunder2:
                Shock(100, 40, 24, HasHighThunder2);
                break;
            default:
                throw new InvalidOperationException($"{skill}");
        }

        void Shock(double potency, double burning, double length, uint effect)
        {
            w.Hit(skill, target, potency);
            w.Take(HasThunderhead);
            foreach (var enemy in w.HitBy(skill, target).ToArray())
            {
                // Only one of them can be on an enemy.
                foreach (var other in Thunders)
                {
                    enemy.Effects.Remove(other);
                    enemy.Burning.Remove(other);
                }

                w.Burn(effect, enemy, burning, length);
            }
        }
    }

    private void SpendHeart()
    {
        if (this.Element > 0 && this.Hearts > 0)
            this.Hearts--;
    }
}
