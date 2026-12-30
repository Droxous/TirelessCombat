using System.Text.Json;

namespace TirelessCombat.Core;

/// <summary>What is known about one kind of enemy.</summary>
public sealed class EnemyNote
{
    /// <summary>Health that one of them takes from whoever stands in front, in a second, after all defence.</summary>
    public double Hits { get; set; }

    /// <summary>The health it starts with.</summary>
    public double Health { get; set; }

    public int Seen { get; set; }

    public DateTime Last { get; set; }
}

/// <summary>How the group does in one place.</summary>
public sealed class PlaceNote
{
    /// <summary>Health that comes back to whoever stands in front, in a second, while it is needed.</summary>
    public double Heals { get; set; }

    /// <summary>0 if everything is easy, 1 if somebody dies all the time.</summary>
    public double Strain { get; set; }

    public int Fights { get; set; }

    public int Deaths { get; set; }

    public DateTime Last { get; set; }
}

/// <summary>When a boss goes away, in one fight or as an average.</summary>
public sealed class AwayNote
{
    /// <summary>Seconds after the pull.</summary>
    public double At { get; set; }

    /// <summary>The health it had, 0 to 1.</summary>
    public double Health { get; set; }

    public double Length { get; set; }

    public int Seen { get; set; }
}

/// <summary>What the plugin has learned from the fights of this character. It stays on this computer, without any names of players.</summary>
public sealed class Learned
{
    /// <summary>How much a new fight changes what is known.</summary>
    private const double Learns = 0.3;

    /// <summary>More than enough for a whole expansion. The oldest are forgotten first.</summary>
    private const int Most = 3000;

    /// <summary>With more strain than this the group needs help.</summary>
    private const double Weak = 0.4;

    /// <summary>The key is made of the kind of enemy and of who stands in front.</summary>
    public Dictionary<string, EnemyNote> Enemies { get; set; } = [];

    /// <summary>The key is made of the place and the kind of group.</summary>
    public Dictionary<string, PlaceNote> Places { get; set; } = [];

    /// <summary>For each kind of boss, one after the other.</summary>
    public Dictionary<uint, List<AwayNote>> Bosses { get; set; } = [];

    public string Save() => JsonSerializer.Serialize(this);

    /// <summary>An empty one if the text can't be read.</summary>
    public static Learned Load(string? text)
    {
        try
        {
            return text is null or "" ? new() : JsonSerializer.Deserialize<Learned>(text) ?? new();
        }
        catch (JsonException)
        {
            return new();
        }
    }

    public static string KeyOf(uint kind, string front) => $"{kind}/{front}";

    public void Note(uint kind, string front, double hits, double health, DateTime now)
    {
        var key = KeyOf(kind, front);
        if (!this.Enemies.TryGetValue(key, out var note))
        {
            this.Enemies[key] = note = new EnemyNote { Hits = hits, Health = health };
            if (this.Enemies.Count > Most)
                this.Enemies.Remove(this.Enemies.Where(x => x.Key != key).MinBy(x => x.Value.Last).Key);
        }

        note.Hits += (hits - note.Hits) * Learns;
        note.Health = health;
        note.Seen++;
        note.Last = now;
    }

    /// <summary>A fight is over.</summary>
    /// <param name="heals">Health that came back in a second. Null if none was needed.</param>
    /// <param name="lowest">The least health that anybody in front had, 0 to 1.</param>
    public PlaceNote NotePlace(string place, double? heals, float lowest, int deaths, DateTime now)
    {
        if (!this.Places.TryGetValue(place, out var note))
            this.Places[place] = note = new PlaceNote();
        if (heals is { } value)
            note.Heals = note.Heals <= 0 ? value : note.Heals + (value - note.Heals) * Learns;
        var strain = deaths > 0 ? 1 : lowest < 0.2f ? 0.7 : lowest < 0.35f ? 0.4 : 0;
        note.Strain += (strain - note.Strain) * 0.4;
        note.Fights++;
        note.Deaths += deaths;
        note.Last = now;
        return note;
    }

    /// <summary>The group had a hard time here lately.</summary>
    public bool IsWeak(string place) => this.Places.TryGetValue(place, out var note) && note.Strain >= Weak;

    /// <summary>A boss went away and came back.</summary>
    /// <param name="number">How often it did that before in this fight.</param>
    public void NoteAway(uint boss, int number, double at, double health, double length)
    {
        if (!this.Bosses.TryGetValue(boss, out var all))
            this.Bosses[boss] = all = [];
        if (all.Count <= number)
        {
            if (all.Count == number)
                all.Add(new AwayNote { At = at, Health = health, Length = length, Seen = 1 });
            return;
        }

        var note = all[number];
        // Some leave at a time, others at a certain health. Where neither fits, it starts from the beginning.
        var sameTime = Math.Abs(note.At - at) < 4;
        var sameHealth = Math.Abs(note.Health - health) < 0.04;
        note.Seen = sameTime || sameHealth ? note.Seen + 1 : 1;
        note.At = sameTime ? (note.At + at) / 2 : at;
        note.Health = sameHealth ? (note.Health + health) / 2 : health;
        note.Length = sameTime || sameHealth ? (note.Length + length) / 2 : length;
    }

    /// <summary>When this boss will go away next, and for how long. Null if nobody knows.</summary>
    /// <param name="number">How often it did that before in this fight.</param>
    /// <param name="loss">Part of its health that goes in a second.</param>
    public (float In, float Length)? NextAway(uint boss, int number, double at, double health, double loss)
    {
        // Once can be chance.
        if (!this.Bosses.TryGetValue(boss, out var all) || all.Count <= number || all[number] is not { Seen: >= 2 } note)
            return null;
        var byTime = note.At - at;
        var byHealth = loss > 0 ? (health - note.Health) / loss : double.PositiveInfinity;
        // Whatever comes first. A time that has gone by without anything was not the reason.
        var next = Math.Min(byTime > -1 ? Math.Max(0, byTime) : double.PositiveInfinity, Math.Max(0, byHealth));
        return double.IsInfinity(next) ? null : ((float)next, (float)note.Length);
    }
}

/// <summary>Measures how hard each kind of enemy hits, while a fight goes on.</summary>
public sealed class HitWatch
{
    private readonly Dictionary<uint, (double Damage, double Seconds, double Health)> kinds = [];
    private double healed;
    private double needed;
    private double? health;
    private double at;

    public float Lowest { get; private set; } = 1;

    public void Begin()
    {
        this.kinds.Clear();
        this.healed = this.needed = 0;
        this.health = null;
        this.Lowest = 1;
    }

    /// <param name="health">Of whoever stands in front.</param>
    /// <param name="attackers">The kind of each enemy that hits this one, and its health at the start.</param>
    public void Look(double at, double health, double maxHealth, IReadOnlyCollection<(uint Kind, double Health)> attackers)
    {
        var step = this.health is null ? 0 : at - this.at;
        var change = health - (this.health ?? health);
        (this.at, this.health) = (at, health);
        // Somebody else stands in front now, or nobody has looked for a while.
        if (step is <= 0 or > 1 || maxHealth <= 0)
            return;
        this.Lowest = Math.Min(this.Lowest, (float)(health / maxHealth));
        if (health < maxHealth * 0.95 && attackers.Count > 0)
        {
            this.needed += step;
            this.healed += Math.Max(0, change);
        }

        foreach (var (kind, full) in attackers)
        {
            var known = this.kinds.GetValueOrDefault(kind);
            this.kinds[kind] = (known.Damage + Math.Max(0, -change) / attackers.Count, known.Seconds + step, full);
        }
    }

    /// <summary>Another one stands in front: what is lost or won in between means nothing.</summary>
    public void Change() => this.health = null;

    /// <summary>What was healed in a second. Null if it can't be said.</summary>
    public double? Heals => this.needed > 5 ? this.healed / this.needed : null;

    public void Teach(Learned learned, string front, DateTime now)
    {
        foreach (var (kind, (damage, seconds, full)) in this.kinds.Where(x => x.Value.Seconds >= 5))
            learned.Note(kind, front, damage / seconds, full, now);
    }
}

public enum PullVerdict
{
    /// <summary>These enemies haven't been fought yet.</summary>
    Unknown = 0,
    Safe = 1,

    /// <summary>It works out, but nothing may go wrong.</summary>
    Tight = 2,
    Dangerous = 3,
}

/// <param name="Lowest">Health that is left at the worst moment, 0 to 1.</param>
/// <param name="Seconds">Until all of them are dead.</param>
/// <param name="Most">How many enemies of this kind would still work out. 0 if nobody knows.</param>
public readonly record struct PullEstimate(PullVerdict Verdict, float Lowest, float Seconds, int Most);

/// <summary>Says before a pull whether the group can survive it.</summary>
public static class PullCheck
{
    /// <summary>More than that nobody pulls, and the guess gets worse and worse.</summary>
    private const int Limit = 15;

    /// <param name="enemies">The kind and the health of each.</param>
    /// <param name="health">Of whoever stands in front.</param>
    /// <param name="power">Health that all enemies together lose in a second.</param>
    /// <param name="heals">Health that comes back in a second.</param>
    public static PullEstimate Look(Learned learned, string front, IReadOnlyList<(uint Kind, double Health)> enemies, double health, double maxHealth, double power, double heals)
    {
        if (enemies.Count == 0 || maxHealth <= 0 || power <= 0)
            return default;
        var known = enemies.Where(x => learned.Enemies.ContainsKey(Learned.KeyOf(x.Kind, front))).ToArray();
        // One new kind among several known ones is taken for one like them.
        if (known.Length * 2 < enemies.Count)
            return default;
        var usual = known.Average(x => learned.Enemies[Learned.KeyOf(x.Kind, front)].Hits);
        var all = enemies.Select(x => (Hits: learned.Enemies.GetValueOrDefault(Learned.KeyOf(x.Kind, front))?.Hits ?? usual, x.Health)).ToArray();
        var (lowest, seconds) = Play(all, health, maxHealth, power, heals);
        var most = 0;
        var one = (Hits: usual, Health: all.Average(x => x.Health));
        while (most < Limit && Verdict(Play([.. Enumerable.Repeat(one, most + 1)], maxHealth, maxHealth, power, heals).Lowest) != PullVerdict.Dangerous)
            most++;
        return new(Verdict(lowest), (float)Math.Max(0, lowest), (float)seconds, most);
    }

    private static PullVerdict Verdict(double lowest) => lowest switch { >= 0.4 => PullVerdict.Safe, >= 0.15 => PullVerdict.Tight, _ => PullVerdict.Dangerous };

    /// <summary>Two or fewer die one after the other. More are hit all at once and die at the end.</summary>
    private static (double Lowest, double Seconds) Play((double Hits, double Health)[] all, double health, double maxHealth, double power, double heals)
    {
        var seconds = all.Sum(x => x.Health) / power;
        var left = health;
        var lowest = health;
        var isGroup = all.Length >= 3;
        for (var i = 0; i < all.Length; i++)
        {
            var time = isGroup ? seconds / all.Length : all[i].Health / power;
            // The last fifth of a group fight has fewer and fewer enemies.
            var hits = isGroup ? all.Sum(x => x.Hits) * (i >= all.Length * 0.8 ? 0.6 : 1) : all.Skip(i).Sum(x => x.Hits);
            left = Math.Min(maxHealth, left + (heals - hits) * time);
            lowest = Math.Min(lowest, left);
        }

        return (lowest / maxHealth, seconds);
    }
}
