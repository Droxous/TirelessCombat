namespace TirelessCombat.Core;

/// <summary>Follows the countdown of the group. A cancelled one must not start a fight.</summary>
public sealed class PullClock
{
    /// <summary>Two looks are never further apart than this, so the last one before the end is close to it.</summary>
    private const float Last = 1;

    /// <summary>If the first hit didn't come at once, there is still this much time for it.</summary>
    private const double Grace = 2;

    private float seen;
    private double endedAt = double.NaN;

    /// <summary>Seconds until the first hit should land. Null if nobody counts.</summary>
    /// <param name="left">What the game shows. Null if there is no countdown.</param>
    public float? Look(double at, float? left, bool inFight)
    {
        if (inFight)
        {
            this.Forget();
            return null;
        }

        if (left is > 0 and var now)
        {
            (this.seen, this.endedAt) = (now, double.NaN);
            return now;
        }

        if (this.seen is > 0 and < Last)
            this.endedAt = at;
        this.seen = 0;
        return at - this.endedAt <= Grace ? 0.01f : null;
    }

    public void Forget() => (this.seen, this.endedAt) = (0, double.NaN);
}
