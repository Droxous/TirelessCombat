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
}
