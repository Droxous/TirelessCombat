extern alias practice;

using practice::TirelessCombat.Simulator;
using TirelessCombat.Core.Jobs;

namespace TirelessCombat.Core.Tests;

/// <summary>The simulator that the plugin has inside.</summary>
public class TrialTest
{
    [Fact]
    public void It_knows_every_job() => Assert.All(Rotations.All, x => Assert.True(Roster.Rules.ContainsKey(x.GetType()), x.GetType().Name));

    [Fact]
    public void A_missing_skill_costs_damage()
    {
        var all = new Setup(53);
        var result = Trial.Run(new Paladin(), [all, all, all with { Without = [Paladin.RageOfHalone] }, all with { Without = [Paladin.FightOrFlight] }, all with { Without = [Paladin.Sentinel] }]);
        // The same setup has the same luck.
        Assert.Equal(result[0], result[1]);
        Assert.InRange(result[2] / result[0], 0.5, 0.97);
        Assert.InRange(result[3] / result[0], 0.8, 0.95);
        Assert.Equal(1, result[4] / result[0], 2);
    }

    [Fact]
    public void A_group_is_better_hit_all_at_once()
    {
        var group = new Setup(53, 4, 30);
        var result = Trial.Run(new Paladin(), [group with { GroupFrom = 99 }, group with { GroupFrom = 1 }]);
        Assert.True(result[1] > result[0] * 1.2);
    }

    [Fact]
    public void It_can_be_stopped()
    {
        using var stop = new CancellationTokenSource();
        stop.Cancel();
        Assert.Throws<OperationCanceledException>(() => Trial.Run(new Paladin(), [new Setup(53)], stop.Token));
    }
}
