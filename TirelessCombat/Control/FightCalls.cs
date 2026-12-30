using ECommons.EzIpcManager;
using System;
using TirelessCombat.Core;
using WrathCombo.Services;

namespace TirelessCombat.Control;

/// <summary>What other plugins can ask about the fight, only under the own name.</summary>
internal static class FightCalls
{
    /// <summary>True from the first hit until the fight is really over.</summary>
    [EzIPC]
    public static bool IsFighting() => Fight.State == FightState.Fighting;

    /// <summary>0 no fight yet, 1 fighting, 2 won, 3 the player died, 4 broken off.</summary>
    [EzIPC]
    public static int GetFightState() => (int)Fight.State;

    /// <summary>Goes up by one with every fight that ends.</summary>
    [EzIPC]
    public static int GetFightsEnded() => Fight.FightsEnded;

    /// <summary>The enemy that is attacked, or 0.</summary>
    [EzIPC]
    public static ulong GetTarget() => Fight.Choice.Id ?? 0;

    /// <summary>Whether it walks up to an enemy by itself right now.</summary>
    [EzIPC]
    public static bool IsWalking() => Fight.Walk == Walk.Walks;

    /// <summary>Why nothing is pressed: 0 it fights, 1 it is off, 2 other players, 3 another plugin fights, 4 the boss plugin fights.</summary>
    [EzIPC]
    public static int GetHoldReason() => (int)Guard.Check(P.IPC.GetAutoRotationState());

    /// <summary>In one line why nothing happens. Empty if everything is as it should be.</summary>
    [EzIPC]
    public static string GetTrouble() => Fight.Trouble ?? "";

    /// <summary>Whether the group can survive the enemies that are close, together with those that fight already: 0 nobody knows, 1 safe, 2 tight, 3 dangerous.</summary>
    [EzIPC]
    public static int CheckPull() => (int)Fight.NextPull.Verdict;

    /// <summary>How many enemies like those around the group can survive at once, as far as it has learned. 0 if nobody knows.</summary>
    [EzIPC]
    public static int GetMaxPull() => Fight.NextPull.Most;

    /// <summary>The group had a hard time in this place lately.</summary>
    [EzIPC]
    public static bool IsGroupWeak() => Notes.IsWeak;

    /// <summary>Everything that keeps the character and the group alive, for some seconds.</summary>
    [EzIPC]
    public static void CallEmergency() => Extras.CallEmergency();

    /// <summary>This kind of enemy (its base id) should only be weakened. It is left alone from this percent of its health on, until it is set to 0 or the game is closed.</summary>
    [EzIPC]
    public static void SetSpared(uint kind, int percent)
    {
        if (percent is > 0 and < 100)
            Fight.SparedByOthers[kind] = percent;
        else
            Fight.SparedByOthers.Remove(kind);
    }
}
