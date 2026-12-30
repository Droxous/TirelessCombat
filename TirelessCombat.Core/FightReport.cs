using TirelessCombat.Core.Jobs;

namespace TirelessCombat.Core;

/// <summary>What the player could do at one moment of the fight.</summary>
public readonly record struct Moment
{
    /// <summary>In seconds, from any clock that only goes forward.</summary>
    public required double At { get; init; }

    public bool IsAlive { get; init; }

    /// <summary>There is somebody to attack, in reach or not.</summary>
    public bool HasEnemy { get; init; }

    public bool InReach { get; init; }

    /// <summary>A weaponskill or spell is running, or the next one can't come yet.</summary>
    public bool IsBusy { get; init; }

    /// <summary>The boss plugin holds the skills back, because the character has to leave a place.</summary>
    public bool IsHeld { get; init; }

    /// <summary>0 to 1.</summary>
    public float Health { get; init; }

    /// <summary>How long the fight will still last, a guess.</summary>
    public float FightLeft { get; init; }

    /// <summary>The weaponskill or spell that would be right now. 0 if nobody knows.</summary>
    public uint Wanted { get; init; }

    /// <summary>Parts of the gauge that are full, so that more of it is lost.</summary>
    public IReadOnlyCollection<Gauge>? Full { get; init; }

    /// <summary>Skills of the burst that could be used, but aren't.</summary>
    public IReadOnlyCollection<uint>? Unused { get; init; }
}

/// <param name="Name">Null for the character. Stays on this computer, and only until the plugin is closed.</param>
/// <param name="Falls">How long it took from good health until death. A short time can't be helped by healing.</param>
/// <param name="HadGuard">A defensive skill was used shortly before. Only known for the character.</param>
public sealed record Death(string? Name, double At, double Falls, bool HadGuard);

public enum TipKind
{
    TooFar,
    Idle,
    Wrong,
    Burst,
    Full,
    Death,
}

/// <param name="Cost">About how many weaponskills it was worth, to put the most important one first.</param>
/// <param name="Skill">That was used, or should have been.</param>
/// <param name="Instead">What would have been right.</param>
public sealed record Tip(TipKind Kind, double Cost, double Seconds = 0, int Times = 0, uint Skill = 0, uint Instead = 0, Gauge? Gauge = null, Death? Death = null);

/// <summary>What a fight was like.</summary>
public sealed record FightReport(FightState End, double Length, double Active)
{
    /// <summary>When it was over.</summary>
    public DateTime When { get; init; }

    public string Place { get; init; } = "";

    public string Job { get; init; } = "";

    /// <summary>The player pressed the buttons.</summary>
    public bool ByHand { get; init; }

    public double TooFar { get; init; }

    public double Held { get; init; }

    public double Idle { get; init; }

    public float LowestHealth { get; init; } = 1;

    public int Turns { get; init; }

    /// <summary>Turns in which something else would have been better.</summary>
    public int Wrong { get; init; }

    public IReadOnlyDictionary<Gauge, double> Full { get; init; } = new Dictionary<Gauge, double>();

    public IReadOnlyDictionary<uint, double> Unused { get; init; } = new Dictionary<uint, double>();

    public IReadOnlyList<Death> Deaths { get; init; } = [];

    public IReadOnlyList<Tip> Tips { get; init; } = [];

    /// <summary>The part of the time in which something was done, 0 to 1.</summary>
    public double Busy => this.Active <= 0 ? 1 : Math.Clamp(1 - (this.TooFar + this.Held + this.Idle) / this.Active, 0, 1);
}

/// <summary>Writes down a fight, and says afterwards what to improve.</summary>
public sealed class FightRecorder
{
    /// <summary>A short break between two skills is normal.</summary>
    private const double Break = 0.35;

    /// <summary>A bigger step means that nobody has looked, for example while a new place was loaded.</summary>
    private const double LongestStep = 1;

    /// <summary>So long before a press the wanted skill still counts. Nobody reacts at once.</summary>
    private const double Reaction = 0.6;

    private readonly Dictionary<Gauge, double> full = [];
    private readonly Dictionary<uint, double> unused = [];
    private readonly Dictionary<(uint Used, uint Wanted), int> wrong = [];
    private readonly List<Death> deaths = [];
    private readonly Queue<(double At, uint Skill)> wanted = new();
    private readonly Dictionary<string, double> goodAt = [];
    private readonly HashSet<string> dead = [];
    private double active, tooFar, held, idle, freeSince, guardAt;
    private double? last;
    private float lowest;
    private int turns;

    public FightRecorder() => this.Begin();

    public void Begin()
    {
        this.full.Clear();
        this.unused.Clear();
        this.wrong.Clear();
        this.deaths.Clear();
        this.wanted.Clear();
        this.goodAt.Clear();
        this.dead.Clear();
        this.active = this.tooFar = this.held = this.idle = 0;
        this.freeSince = double.NaN;
        this.guardAt = double.NegativeInfinity;
        this.last = null;
        this.lowest = 1;
        this.turns = 0;
    }

    public void Look(Moment now)
    {
        var step = this.last is { } before ? now.At - before : 0;
        this.last = now.At;
        this.Watch(null, now.Health, now.IsAlive, now.At);
        if (now.IsAlive)
            this.lowest = Math.Min(this.lowest, now.Health);
        if (now.Wanted != 0)
            this.wanted.Enqueue((now.At, now.Wanted));
        while (this.wanted.TryPeek(out var oldest) && oldest.At < now.At - Reaction)
            this.wanted.Dequeue();
        if (step is <= 0 or > LongestStep || !now.IsAlive || !now.HasEnemy)
        {
            this.freeSince = double.NaN;
            return;
        }

        this.active += step;
        foreach (var gauge in now.Full ?? [])
            this.full[gauge] = this.full.GetValueOrDefault(gauge) + step;
        // On enemies that are nearly dead a burst would be wasted.
        if (now.InReach && now.FightLeft > 15)
        {
            foreach (var skill in now.Unused ?? [])
                this.unused[skill] = this.unused.GetValueOrDefault(skill) + step;
        }

        if (now.IsBusy)
        {
            this.freeSince = double.NaN;
            return;
        }

        if (double.IsNaN(this.freeSince))
            this.freeSince = now.At - step;
        if (now.At - this.freeSince < Break)
            return;
        if (now.IsHeld)
            this.held += step;
        else if (!now.InReach)
            this.tooFar += step;
        else
            this.idle += step;
    }

    /// <summary>The character has used a skill.</summary>
    /// <param name="isTurn">A weaponskill or a spell.</param>
    /// <param name="isGuard">It defends the character.</param>
    public void Used(uint skill, bool isTurn, bool isGuard)
    {
        if (isGuard && this.last is { } at)
            this.guardAt = at;
        if (!isTurn)
            return;
        this.turns++;
        if (this.wanted.Count == 0 || this.wanted.Any(x => x.Skill == skill))
            return;
        var key = (skill, this.wanted.Last().Skill);
        this.wrong[key] = this.wrong.GetValueOrDefault(key) + 1;
    }

    /// <summary>Somebody of the group.</summary>
    public void LookAt(string name, float health, bool isAlive) => this.Watch(name, health, isAlive, this.last ?? 0);

    public FightReport End(FightState end, double length)
    {
        var tips = new List<Tip>();
        foreach (var death in this.deaths)
            tips.Add(new(TipKind.Death, death.Name is null ? 20 : 8, Death: death));
        // Below that it is only noise.
        if (this.tooFar > Math.Max(2, this.active * 0.03))
            tips.Add(new(TipKind.TooFar, this.tooFar / 2.5, this.tooFar));
        if (this.idle > Math.Max(2, this.active * 0.03))
            tips.Add(new(TipKind.Idle, this.idle / 2.5, this.idle));
        foreach (var ((used, instead), times) in this.wrong.Where(x => x.Value >= 2))
            tips.Add(new(TipKind.Wrong, times * 0.4, Times: times, Skill: used, Instead: instead));
        foreach (var (skill, seconds) in this.unused.Where(x => x.Value > 10))
            tips.Add(new(TipKind.Burst, seconds / 12, seconds, Skill: skill));
        foreach (var (gauge, seconds) in this.full.Where(x => x.Value > 6))
            tips.Add(new(TipKind.Full, seconds / 10, seconds, Gauge: gauge));
        return new FightReport(end, length, this.active)
        {
            TooFar = this.tooFar,
            Held = this.held,
            Idle = this.idle,
            LowestHealth = this.lowest,
            Turns = this.turns,
            Wrong = this.wrong.Values.Sum(),
            Full = this.full.ToDictionary(),
            Unused = this.unused.ToDictionary(),
            Deaths = [.. this.deaths],
            Tips = [.. tips.OrderByDescending(x => x.Cost).Take(3)],
        };
    }

    private void Watch(string? name, float health, bool isAlive, double at)
    {
        var key = name ?? "";
        if (isAlive && (health > 0.7f || !this.goodAt.ContainsKey(key)))
            this.goodAt[key] = at;
        if (isAlive)
            this.dead.Remove(key);
        if (isAlive || !this.dead.Add(key))
            return;
        this.deaths.Add(new(name, at, at - this.goodAt.GetValueOrDefault(key, at), name is null && at - this.guardAt < 12));
    }
}

/// <summary>Where a gauge ends. More than that is lost.</summary>
public static class GaugeLimits
{
    private static readonly Dictionary<string, (Gauge Gauge, Func<int, float> Max)[]> Known = new()
    {
        [nameof(Dragoon)] = [(Gauge.Focus, _ => 2)],
        [nameof(Warrior)] = [(Gauge.Beast, _ => 100)],
        [nameof(DarkKnight)] = [(Gauge.Blood, _ => 100)],
        [nameof(Gunbreaker)] = [(Gauge.Cartridges, x => x >= 88 ? 3 : 2)],
        [nameof(WhiteMage)] = [(Gauge.Lilies, _ => 3)],
        [nameof(Sage)] = [(Gauge.Addersgall, _ => 3)],
        [nameof(Reaper)] = [(Gauge.Soul, _ => 100), (Gauge.Shroud, _ => 100)],
        [nameof(Viper)] = [(Gauge.Coils, x => x >= 88 ? 3 : 2), (Gauge.Offerings, _ => 100)],
        [nameof(BlackMage)] = [(Gauge.Polyglot, x => x >= 98 ? 3 : x >= 80 ? 2 : 1)],
        [nameof(Pictomancer)] = [(Gauge.Palette, _ => 100)],
        [nameof(Monk)] = [(Gauge.Chakra, _ => 5)],
        [nameof(Samurai)] = [(Gauge.Kenki, _ => 100), (Gauge.Meditation, _ => 3)],
        [nameof(Ninja)] = [(Gauge.Ninki, _ => 100)],
        [nameof(Bard)] = [(Gauge.SoulVoice, _ => 100)],
        [nameof(Machinist)] = [(Gauge.Heat, _ => 100), (Gauge.Battery, _ => 100)],
        [nameof(Dancer)] = [(Gauge.Feathers, _ => 4), (Gauge.Esprit, _ => 100)],
        [nameof(Beastmaster)] = [(Gauge.PlayerPower, _ => 250), (Gauge.BeastPower, _ => 250)],
    };

    /// <summary>The parts of the gauge that are full now.</summary>
    public static IReadOnlyCollection<Gauge> Full(IRotation rotation, IBattle b) =>
        Known.TryGetValue(rotation.GetType().Name, out var all) ? [.. all.Where(x => b.Count(x.Gauge) >= x.Max(b.Level)).Select(x => x.Gauge)] : [];

    /// <summary>For the player.</summary>
    public static string NameOf(Gauge gauge) => gauge switch
    {
        Gauge.Focus => "Firstminds' Focus",
        Gauge.Beast => "Beast Gauge",
        Gauge.Blood => "Blood Gauge",
        Gauge.SoulVoice => "Soul Voice",
        Gauge.Soul => "Soul Gauge",
        Gauge.Shroud => "Shroud Gauge",
        Gauge.Coils => "Rattling Coils",
        Gauge.Offerings => "Serpent Offerings",
        Gauge.PlayerPower => "your TP",
        Gauge.BeastPower => "TP of your beast",
        _ => gauge.ToString(),
    };
}
