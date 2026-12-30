namespace TirelessCombat.Core;

/// <summary>The calls of the plugin that knows the mechanics and moves the character.</summary>
public interface IBossCalls
{
    /// <summary>False when it says no, null when the call doesn't exist.</summary>
    bool? TakeOver(string owner);

    void GiveBack(string owner);
}

public enum Partnership
{
    /// <summary>There is nobody to ask, or it doesn't know the call.</summary>
    None,

    /// <summary>It keeps its own rotations off.</summary>
    Agreed,

    /// <summary>Somebody else fights already.</summary>
    Refused,
}

/// <summary>Agrees with Tireless Boss that only one of the two presses buttons.</summary>
public sealed class BossPartner(IBossCalls calls)
{
    public const string Owner = "Tireless Combat";

    /// <summary>It forgets about the agreement after three seconds, so it is told again well before that.</summary>
    public static readonly TimeSpan Every = TimeSpan.FromSeconds(1);

    private DateTime? asked;

    public Partnership State { get; private set; }

    /// <summary>To be called all the time.</summary>
    public void Update(bool wantsToFight, DateTime now)
    {
        if (!wantsToFight)
        {
            this.Stop();
            return;
        }

        if (this.asked is { } last && now - last < Every && now >= last)
            return;
        this.asked = now;
        this.State = calls.TakeOver(Owner) switch
        {
            true => Partnership.Agreed,
            false => Partnership.Refused,
            null => Partnership.None,
        };
    }

    public void Stop()
    {
        if (this.State == Partnership.Agreed)
            calls.GiveBack(Owner);
        this.State = Partnership.None;
        this.asked = null;
    }
}
