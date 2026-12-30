namespace TirelessCombat.Core;

/// <summary>
/// Learns within a fight when the others make the group stronger. Almost all of these skills come back every two minutes,
/// but whoever died or came late does it a little later than everybody else.
/// </summary>
public sealed class GroupBurst
{
    private const double Every = 120;

    /// <summary>If it isn't there after this time, it won't come together with ours.</summary>
    private const double Late = 3;

    private double last = double.NaN;
    private bool wasOn;

    /// <param name="isOn">Somebody else has made the character stronger.</param>
    public void Look(double at, bool isOn)
    {
        if (isOn && !this.wasOn)
            this.last = at;
        this.wasOn = isOn;
    }

    public void Forget() => (this.last, this.wasOn) = (double.NaN, false);

    /// <summary>Infinite if nobody knows, or if it is there already.</summary>
    public float In(double at)
    {
        if (double.IsNaN(this.last) || this.wasOn)
            return float.PositiveInfinity;
        var left = this.last + Every - at;
        return left < -Late ? float.PositiveInfinity : (float)Math.Max(0.1, left);
    }
}
