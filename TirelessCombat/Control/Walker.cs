using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Ipc.Exceptions;
using ECommons.DalamudServices;
using ECommons.Logging;
using System;
using System.Threading.Tasks;
using MeshStatus = (uint TerritoryId, bool GroundReady, bool FlightReady, bool JumpsReady, bool IsBuilding, float Progress);

namespace TirelessCombat.Control;

/// <summary>Lets Tireless Navigation walk up to an enemy.</summary>
internal static class Walker
{
    private const string Prefix = "MappingTheRealm.";

    /// <summary>The options of Tireless Navigation that matter here. They are matched by name.</summary>
    private sealed record Options
    {
        /// <summary>The way of another plugin or of the player is never replaced.</summary>
        public bool? ReplaceOwnRoute { get; init; } = true;

        public bool? StayInZone { get; init; } = true;

        public bool? UseMount { get; init; } = false;

        public bool? UseFlight { get; init; } = false;

        public bool? UseJumps { get; init; } = false;
    }

    private static readonly ICallGateSubscriber<bool> Ready = Svc.PluginInterface.GetIpcSubscriber<bool>(Prefix + "IsReady");
    private static readonly ICallGateSubscriber<bool> Own = Svc.PluginInterface.GetIpcSubscriber<bool>(Prefix + "IsPathingForCaller");
    private static readonly ICallGateSubscriber<bool> Pathing = Svc.PluginInterface.GetIpcSubscriber<bool>(Prefix + "IsPathing");
    private static readonly ICallGateSubscriber<MeshStatus> Mesh = Svc.PluginInterface.GetIpcSubscriber<MeshStatus>(Prefix + "GetMeshStatus");
    private static readonly ICallGateSubscriber<object> StopRoute = Svc.PluginInterface.GetIpcSubscriber<object>(Prefix + "Stop");
    private static readonly ICallGateSubscriber<ulong, float, float, bool, Options?, Task> FollowObject =
        Svc.PluginInterface.GetIpcSubscriber<ulong, float, float, bool, Options?, Task>(Prefix + "FollowObject");

    private static Task? route;
    private static ulong followed;
    private static DateTime again;

    /// <summary>It is there and knows this place.</summary>
    public static bool CanWalk => Ask(Ready.InvokeFunc, false) && Ask(Mesh.InvokeFunc, default).GroundReady;

    public static bool IsInstalled => Ready.HasFunction;

    public static bool IsUsedByOthers => Ask(Pathing.InvokeFunc, false) && !Ask(Own.InvokeFunc, false);

    /// <param name="distance">From the middle of one to the middle of the other.</param>
    public static void WalkTo(ulong id, float distance)
    {
        if (route is { IsCompleted: false } && followed == id || DateTime.UtcNow < again)
            return;
        // When it ends by itself something is wrong, and it isn't asked for again on every frame.
        again = DateTime.UtcNow.AddSeconds(1);
        route = Ask<Task?>(() => FollowObject.InvokeFunc(id, Math.Max(0, distance - 1), distance, false, new Options()), null);
        // Someone has to look at the exception of a route that nobody asks about any more.
        route?.ContinueWith(x => _ = x.Exception, TaskContinuationOptions.OnlyOnFaulted);
        followed = id;
    }

    /// <summary>Only ever stops what was started from here.</summary>
    public static void Stop()
    {
        if (route is null)
            return;
        if (!route.IsCompleted && Ask(Own.InvokeFunc, false))
        {
            Ask(() =>
            {
                StopRoute.InvokeAction();
                return true;
            }, false);
        }

        route = null;
        again = default;
    }

    private static T Ask<T>(Func<T> call, T otherwise)
    {
        try
        {
            return call();
        }
        catch (Exception e)
        {
            if (e is not IpcNotReadyError)
                PluginLog.Verbose($"Tireless Navigation: {e.Message}");
            return otherwise;
        }
    }
}
