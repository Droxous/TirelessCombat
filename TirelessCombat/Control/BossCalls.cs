using Dalamud.Plugin.Ipc.Exceptions;
using ECommons.DalamudServices;
using ECommons.Logging;
using System;
using System.Linq;
using TirelessCombat.Core;

namespace TirelessCombat.Control;

/// <summary>The calls of Tireless Boss. BossMod Reborn answers the same ones under its own name, as far as it has them.</summary>
internal sealed class BossCalls : IBossCalls
{
    private static readonly string[] Prefixes = ["BossMod", "BossModReborn"];

    /// <summary>The prefix that agreed.</summary>
    private string? partner;

    public bool? TakeOver(string owner)
    {
        bool? answer = null;
        foreach (var prefix in Prefixes)
        {
            if (Ask($"{prefix}.Rotation.TakeOver", owner) is not { } said)
                continue;
            if (said)
                this.partner = prefix;
            answer = said;
            break;
        }

        return answer;
    }

    public void GiveBack(string owner)
    {
        if (this.partner is { } prefix)
            Ask($"{prefix}.Rotation.GiveBack", owner);
        this.partner = null;
    }

    /// <summary>Whether its own rotations press buttons right now.</summary>
    public static bool IsFighting() => Prefixes.Any(x => Ask($"{x}.Rotation.IsAutorotationActive") == true);

    private static bool? Ask(string name, string owner)
    {
        try
        {
            var gate = Svc.PluginInterface.GetIpcSubscriber<string, bool>(name);
            return gate.HasFunction ? gate.InvokeFunc(owner) : null;
        }
        catch (Exception e)
        {
            return Failed(name, e);
        }
    }

    private static bool? Ask(string name)
    {
        try
        {
            var gate = Svc.PluginInterface.GetIpcSubscriber<bool>(name);
            return gate.HasFunction ? gate.InvokeFunc() : null;
        }
        catch (Exception e)
        {
            return Failed(name, e);
        }
    }

    private static bool? Failed(string name, Exception e)
    {
        if (e is not IpcNotReadyError)
            PluginLog.Verbose($"{name}: {e.Message}");
        return null;
    }
}
