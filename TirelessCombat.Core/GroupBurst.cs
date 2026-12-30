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
    private double first = double.NaN;
    private bool wasOn;

    /// <param name="isOn">Somebody else has made the character stronger.</param>
    public void Look(double at, bool isOn)
    {
        if (isOn && !this.wasOn)
            this.last = at;
        this.wasOn = isOn;
    }

    /// <summary>The first one of a fight can't be learned, so it is only a guess when it comes. If it doesn't, nobody waits any longer.</summary>
    public void Expect(double at) => this.first = at;

    public void Forget() => (this.last, this.first, this.wasOn) = (double.NaN, double.NaN, false);

    /// <summary>Infinite if nobody knows, or if it is there already.</summary>
    public float In(double at)
    {
        if (this.wasOn)
            return float.PositiveInfinity;
        if (double.IsNaN(this.last))
            return at < this.first ? (float)(this.first - at) : float.PositiveInfinity;
        var left = this.last + Every - at;
        return left < -Late ? float.PositiveInfinity : (float)Math.Max(0.1, left);
    }
}
