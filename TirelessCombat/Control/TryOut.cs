extern alias practice;

using ECommons.DalamudServices;
using ECommons.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using practice::TirelessCombat.Simulator;
using TirelessCombat.Core.Jobs;

namespace TirelessCombat.Control;

/// <summary>Plays fights in numbers while the game goes on. One after the other, on a thread of its own.</summary>
internal static class TryOut
{
    private static CancellationTokenSource? stop;

    // The value of missing skills: which ones were measured, and what came out.
    private static string measured = "";
    private static Dictionary<uint, (double One, double Three)> worth = [];

    /// <summary>Damage compared with the first setup: 1.1 is 10 % more. Null if nothing was played yet, or it isn't done.</summary>
    public static double[]? Result { get; private set; }

    public static bool IsBusy { get; private set; }

    /// <summary>The highest level that the job can have.</summary>
    public static int MaxLevelOf(IRotation rotation) => Roster.Rules[rotation.GetType()]().MaxLevel;

    /// <param name="setups">The first one is what the others are compared with.</param>
    public static void Play(IRotation rotation, Setup[] setups)
    {
        Stop();
        Result = null;
        IsBusy = true;
        var mine = stop = new CancellationTokenSource();
        Start(() => Trial.Run(rotation, setups, mine.Token), all =>
        {
            if (stop != mine)
                return;
            Result = [.. all.Select(x => all[0] > 0 ? x / all[0] : 0)];
            IsBusy = false;
        });
    }

    public static void Stop()
    {
        stop?.Cancel();
        stop = null;
        IsBusy = false;
    }

    /// <summary>What each of these skills alone would bring now, against one enemy and against three.</summary>
    public static void Measure(IReadOnlyList<MissingSkill> missing)
    {
        if (OwnRotation.Current is not { } rotation)
            return;
        var level = Svc.PlayerState.Level;
        var key = $"{rotation.About.Job}/{level}/{string.Join(",", missing.Select(x => x.Id))}";
        if (measured == key)
            return;
        measured = key;
        worth = [];
        uint[] none = [.. missing.Select(x => x.Id)];
        // The same quest often gives several skills that belong together.
        var quests = missing.GroupBy(x => x.Quest.Length > 0 ? x.Quest : x.Id.ToString()).Select(x => x.Select(y => y.Id).ToArray()).ToArray();
        Start(() =>
        {
            double[] Try(int enemies)
            {
                var now = new Setup(level, enemies, 45) { Without = none };
                var all = Trial.Run(rotation, [now, .. quests.Select(x => now with { Without = [.. none.Except(x)] })]);
                return [.. all.Skip(1).Select(x => all[0] > 0 ? (x / all[0]) - 1 : 0)];
            }

            var (one, three) = (Try(1), Try(3));
            return quests.SelectMany((x, i) => x.Select(y => (Id: y, One: one[i], Three: three[i]))).ToDictionary(x => x.Id, x => (x.One, x.Three));
        }, all =>
        {
            if (measured == key)
                worth = all;
        });
    }

    /// <summary>For the player. Empty as long as nobody knows.</summary>
    public static string WorthOf(uint skill)
    {
        if (!worth.TryGetValue(skill, out var x))
            return "";
        // Below that it is only luck.
        return (x.One >= 0.005, x.Three >= 0.005) switch
        {
            (true, true) => $": {x.One:P0} more damage against one enemy, {x.Three:P0} against three",
            (true, false) => $": {x.One:P0} more damage against one enemy",
            (false, true) => $": {x.Three:P0} more damage against three enemies",
            _ => ": no more damage, or it needs others",
        };
    }

    private static void Start<T>(Func<T> work, Action<T> done) => _ = Task.Factory.StartNew(() =>
    {
        // The game comes first.
        Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;
        try
        {
            var result = work();
            _ = Svc.Framework.RunOnFrameworkThread(() => done(result));
        }
        catch (OperationCanceledException)
        {
            // Something else is tried out now.
        }
        catch (Exception e)
        {
            PluginLog.Warning($"Trying it out failed: {e}");
            _ = Svc.Framework.RunOnFrameworkThread(() => IsBusy = false);
        }
    }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
}
