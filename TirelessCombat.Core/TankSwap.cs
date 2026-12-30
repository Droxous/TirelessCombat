namespace TirelessCombat.Core;

public enum SwapStep
{
    None,

    /// <summary>The enemy should attack the character.</summary>
    Provoke,

    /// <summary>The enemy should stay with the other tank.</summary>
    Shirk,
}

public readonly record struct SwapInput
{
    /// <summary>The character is a tank with the stance on.</summary>
    public bool IsReady { get; init; }

    /// <summary>The player lets it change places on its own. A boss that nobody holds is taken in any case.</summary>
    public bool MaySwap { get; init; }

    public bool IsBoss { get; init; }

    /// <summary>There is another tank, and that one is alive.</summary>
    public bool HasOther { get; init; }

    public Aim Aim { get; init; }

    /// <summary>How often the hits have made each of them weaker.</summary>
    public int MyStacks { get; init; }

    public int OtherStacks { get; init; }

    /// <summary>The other one has just taken the enemy.</summary>
    public bool OtherTookIt { get; init; }

    /// <summary>The player has asked for it.</summary>
    public bool IsWanted { get; init; }

    /// <summary>Another tank has the stance on.</summary>
    public bool OtherHasStance { get; init; }
}

/// <summary>Decides when two tanks change places.</summary>
public static class TankSwap
{
    /// <summary>With so many the next hit can be too much.</summary>
    private const int TooMany = 2;

    public static (SwapStep Step, string Why) Next(SwapInput x)
    {
        if (!x.IsReady || x.Aim == Aim.Nobody)
            return default;
        if (x.IsWanted && x.HasOther)
            return x.Aim == Aim.Me ? (SwapStep.Shirk, "You wanted to change places") : (SwapStep.Provoke, "You wanted to change places");
        // The tank of another group keeps what it has.
        if (x.IsBoss && x.Aim == Aim.Friend && (!x.HasOther || !x.OtherHasStance))
            return (SwapStep.Provoke, "The boss attacks somebody who isn't a tank");
        if (!x.IsBoss || !x.HasOther || !x.MaySwap)
            return default;
        if (x.Aim == Aim.Tank && x.OtherStacks >= TooMany && x.OtherStacks > x.MyStacks)
            return (SwapStep.Provoke, "The other tank can't take more hits");
        if (x.Aim == Aim.Tank && x.OtherTookIt && x.MyStacks >= TooMany)
            return (SwapStep.Shirk, "The other tank has it now");
        return default;
    }
}
