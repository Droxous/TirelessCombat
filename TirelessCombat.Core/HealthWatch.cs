namespace TirelessCombat.Core;

/// <summary>Measures how fast somebody loses health. Healing in between doesn't hide it.</summary>
public sealed class HealthWatch
{
    /// <summary>What was longer ago doesn't count, in seconds. Enemies hit about every three seconds.</summary>
    private const double Memory = 6;

    private readonly Queue<(double At, double Loss)> losses = new();
    private double started = double.NaN;
    private double now;
    private double health;

    /// <param name="share">Health that is left, 0 to 1.</param>
    public void Look(double at, double share)
    {
        if (double.IsNaN(this.started) || at < this.now)
            this.Forget(at, share);
        if (share < this.health)
            this.losses.Enqueue((at, this.health - share));
        this.health = share;
        this.now = at;
        while (this.losses.TryPeek(out var oldest) && oldest.At < at - Memory)
            this.losses.Dequeue();
    }

    /// <summary>Part of all health that goes in a second.</summary>
    public float Loss => (float)(this.losses.Sum(x => x.Loss) / Math.Clamp(this.now - this.started, 3, Memory));

    /// <summary>Seconds until it is over if nobody helps. Infinite if nothing is lost.</summary>
    public float Left => this.Loss <= 0 ? float.PositiveInfinity : (float)(this.health / this.Loss);

    private void Forget(double at, double share)
    {
        this.losses.Clear();
        this.started = at;
        this.health = share;
    }
}
