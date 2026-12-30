namespace TirelessCombat.Core;

/// <summary>
/// Guesses how long the enemies will live, from how fast they lose health. At the start of a fight nothing can be seen yet,
/// so it takes what the last fights have shown.
/// </summary>
public sealed class LifeWatch
{
    /// <summary>What was longer ago doesn't count, in seconds.</summary>
    private const double Memory = 8;

    /// <summary>How much a new fight changes what is usual.</summary>
    private const double Learns = 0.3;

    private readonly Dictionary<ulong, double> health = [];
    private readonly Queue<(double At, ulong Id, double Loss)> losses = new();
    private double started;
    private double now;
    private double lost;

    /// <summary>Health that all enemies together lose in a second, from the fights before. 0 if there were none.</summary>
    public double Usual { get; set; }

    /// <summary>To be called now and then with all enemies that fight, or with none when it is over.</summary>
    /// <param name="isDead">Whether one that isn't among them anymore is dead. Null if it always is.</param>
    public void Look(double at, IEnumerable<(ulong Id, double Health)> enemies, Func<ulong, bool>? isDead = null)
    {
        this.now = at;
        var seen = enemies.ToDictionary(x => x.Id, x => x.Health);
        if (seen.Count == 0)
        {
            this.End(isDead);
            return;
        }

        if (this.health.Count == 0)
        {
            this.started = at;
            this.lost = 0;
        }

        foreach (var (id, before) in this.health)
        {
            // One that is dead has lost all it had.
            var loss = seen.TryGetValue(id, out var left) ? before - left : isDead?.Invoke(id) != false ? before : 0;
            if (loss <= 0)
                continue;
            this.lost += loss;
            this.losses.Enqueue((at, id, loss));
        }

        this.health.Clear();
        foreach (var (id, still) in seen)
            this.health[id] = still;
        while (this.losses.TryPeek(out var oldest) && oldest.At < at - Memory)
            this.losses.Dequeue();
    }

    /// <summary>Until the last enemy is dead. Infinite if there is no way to tell.</summary>
    public float FightLeft => this.health.Count == 0 ? float.PositiveInfinity : Divide(this.health.Values.Sum(), this.Power());

    /// <summary>Until this enemy is dead. Infinite if there is no way to tell.</summary>
    public float LifeOf(ulong id)
    {
        if (!this.health.TryGetValue(id, out var left))
            return float.PositiveInfinity;
        // Which part of all the damage goes to this one. Without anything seen, all of them get the same.
        var all = this.losses.Sum(x => x.Loss);
        var own = this.losses.Where(x => x.Id == id).Sum(x => x.Loss);
        var start = this.Power();
        return Divide(left, start * (own + start) / (all + start * this.health.Count));
    }

    private void End(Func<ulong, bool>? isDead)
    {
        var length = this.now - this.started;
        // A fight of a moment tells nothing.
        if (this.health.Count > 0 && length > 3)
        {
            var power = (this.lost + this.health.Where(x => isDead?.Invoke(x.Key) != false).Sum(x => x.Value)) / length;
            if (power > 0)
                this.Usual = this.Usual <= 0 ? power : this.Usual + (power - this.Usual) * Learns;
        }

        this.health.Clear();
        this.losses.Clear();
    }

    /// <summary>Health lost in a second: more and more what is seen, less and less what is usual.</summary>
    private double Power()
    {
        var time = this.now - this.started;
        var seen = time > 1 ? this.losses.Sum(x => x.Loss) / Math.Min(Memory, time) : 0;
        if (this.Usual <= 0)
            return time > 3 ? seen : 0;
        var trust = Math.Min(1, time / Memory);
        return this.Usual * (1 - trust) + seen * trust;
    }

    private static float Divide(double health, double power) => power <= 0 ? float.PositiveInfinity : (float)(health / power);
}
