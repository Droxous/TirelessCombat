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

    /// <summary>What has to be attacked now, whatever else is there.</summary>
    public static ulong DemandedTarget => First<ulong>("Hints.ForcedTargetID") ?? 0;

    /// <summary>Whether it moves the character all by itself.</summary>
    public static bool MovesAlone => First<bool>("AI.IsEnabled") ?? false;

    /// <summary>More is more urgent. Below 0 an enemy should be left alone.</summary>
    public static int? UrgencyOf(ulong enemy) => First<ulong, int?>("Hints.GetTargetPriority", enemy);

    /// <summary>Whether the character has to leave the place where it stands.</summary>
    public static bool IsInDanger => First<(int Level, float, float, bool, bool, float)>("Survival.GetDanger") is { Level: >= 3 };

    /// <summary>Seconds until a big hit at a tank. Infinite if none is known.</summary>
    public static float BigHitIn => First<float>("Hints.NextTankbusterDamageIn") ?? float.PositiveInfinity;

    /// <summary>Seconds until a hit at everybody. Infinite if none is known.</summary>
    public static float HitForAllIn => First<float>("Hints.NextRaidwideDamageIn") ?? float.PositiveInfinity;

    /// <summary>Seconds until the boss can't be attacked, and until it is back. Infinite if nothing is known.</summary>
    public static (float In, float BackIn) NextBreak => (First<float>("Timeline.NextDowntimeIn") ?? float.PositiveInfinity, First<float>("Timeline.NextDowntimeEndIn") ?? float.PositiveInfinity);

    /// <summary>Seconds until every hit does more to the boss. Infinite if nothing is known.</summary>
    public static float WeakIn => First<float>("Timeline.NextVulnerableIn") ?? float.PositiveInfinity;

    /// <summary>0 if the skill may be used now. It is held back when the character would be caught by something.</summary>
    public static int ShouldHold(uint skill, ulong target, float castTime) => First<uint, ulong, float, int>("Survival.ShouldHold", skill, target, castTime) ?? 0;

    /// <summary>Which side of the target the next attack wants: 0 for any, 1 for the flank, 2 for the rear.</summary>
    public static void SetSide(string owner, int side, bool isNext) => First<string, int, bool, bool>("Rotation.SetPositional", owner, side, isNext);

    private static T? First<T>(string name) where T : struct => Each(name, Svc.PluginInterface.GetIpcSubscriber<T>, x => x.HasFunction, x => (T?)x.InvokeFunc());

    private static TResult? First<T, TResult>(string name, T value) =>
        Each(name, Svc.PluginInterface.GetIpcSubscriber<T, TResult>, x => x.HasFunction, x => x.InvokeFunc(value));

    private static TResult? First<T1, T2, T3, TResult>(string name, T1 one, T2 two, T3 three) where TResult : struct =>
        Each(name, Svc.PluginInterface.GetIpcSubscriber<T1, T2, T3, TResult>, x => x.HasFunction, x => (TResult?)x.InvokeFunc(one, two, three));

    private static TResult? Each<TGate, TResult>(string name, Func<string, TGate> find, Func<TGate, bool> exists, Func<TGate, TResult?> ask)
    {
        foreach (var prefix in Prefixes)
        {
            try
            {
                var gate = find($"{prefix}.{name}");
                if (exists(gate))
                    return ask(gate);
            }
            catch (Exception e)
            {
                Failed(name, e);
            }
        }

        return default;
    }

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
