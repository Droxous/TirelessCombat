using TirelessCombat.Core.Jobs;

namespace TirelessCombat.Core;

/// <summary>One key for the moment when everything goes wrong. For some seconds the rotations believe that the worst is about to happen, so they use what they would otherwise save.</summary>
public sealed class Emergency
{
    /// <summary>Enough for the skills in between two or three attacks.</summary>
    public const double Length = 8;

    private double end = double.NegativeInfinity;

    public void Call(double at) => this.end = at + Length;

    public void Stop() => this.end = double.NegativeInfinity;

    public bool IsOn(double at) => at < this.end;

    /// <summary>What a tank or a damage dealer has to believe. Health and hits like these use everything besides the very last way out, which still waits until it is needed.</summary>
    public static Threat Worst(Threat real) => real with
    {
        Health = Math.Min(real.Health, 0.45f),
        Loss = Math.Max(real.Loss, 0.055f),
        Attackers = Math.Max(real.Attackers, 1),
        HitForAllIn = Math.Min(real.HitForAllIn, 2),
        IsWeak = true,
    };

    public static Ward Worst(Ward real) => real with { HitForAllIn = Math.Min(real.HitForAllIn, 2), BigHitIn = Math.Min(real.BigHitIn, 2), IsWeak = true };
}
