using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;
using TirelessCombat.Simulator;

namespace TirelessCombat.Core.Tests;

/// <summary>The start of a fight while the group counts down.</summary>
public class CountdownTest
{
    // The limited jobs aren't in groups that count down.
    public static TheoryData<Played> Jobs => [.. Enum.GetValues<Played>().Where(x => x is not (Played.BlueMage or Played.Beastmaster))];

    [Theory]
    [MemberData(nameof(Jobs))]
    public void The_first_hit_comes_when_the_countdown_ends(Played job)
    {
        foreach (var level in new[] { 1, 15, 30, 45, 53, 60, 70, 82, 92, 100 })
        {
            var world = Openers.Run(job, level, 5, 1, 0, () => Arena.Own(job), false, true).World;
            Assert.True(world.FirstHit is > -0.2 and < 0.2, $"{job} {level}: {world.FirstHit:0.00} s");
        }
    }

    /// <summary>At levels that weren't used to find the rules.</summary>
    [Theory]
    [MemberData(nameof(Jobs))]
    public void It_is_worth_it(Played job)
    {
        double Gain(int level, int luck) =>
            Openers.Run(job, level, 180, 1.15, luck, () => Arena.Own(job), true, true).Power / Openers.Run(job, level, 180, 1.15, luck, () => Arena.Own(job), true).Power * 100 - 100;
        var gain = new[] { 53, 62, 73, 84, 93 }.Average(level => Enumerable.Range(0, 4).Average(luck => Gain(level, luck)));
        Assert.True(gain > (job is Played.Dancer ? 1 : -0.7), $"{gain:0.00} %");
    }

    [Fact]
    public void A_cancelled_countdown_starts_nothing()
    {
        var clock = new PullClock();
        Assert.Null(clock.Look(0, null, false));
        Assert.Equal(12, clock.Look(1, 12, false));
        Assert.Equal(8, clock.Look(5, 8, false));
        Assert.Null(clock.Look(5.1, null, false));
    }

    [Fact]
    public void After_the_end_there_is_a_moment_left_for_the_first_hit()
    {
        var clock = new PullClock();
        clock.Look(0, 0.3f, false);
        Assert.Equal(0.01f, clock.Look(0.4, null, false));
        Assert.Equal(0.01f, clock.Look(2, null, false));
        Assert.Null(clock.Look(3, null, false));

        // Somebody was faster.
        clock.Look(10, 0.3f, false);
        Assert.Null(clock.Look(10.2, 0.1f, true));
        Assert.Null(clock.Look(10.4, null, false));
    }

    [Fact]
    public void Nothing_happens_without_an_enemy_or_in_a_fight()
    {
        var world = new World(Arena.RulesOf(Played.Bard), 100, 0);
        var battle = new SimBattle(world);
        var bard = Rotations.Of(23)!;
        Assert.True(Countdown.Next(bard, battle, 0.05f).IsNone);
        world.Enemies.Add(new Dummy(1000) { Distance = 2 });
        world.Target = world.Enemies[0];
        Assert.True(Countdown.Next(bard, battle, 5).IsNone);
        Assert.False(Countdown.Next(bard, battle, 0.05f).IsNone);
        world.InFight = true;
        Assert.True(Countdown.Next(bard, battle, 0.05f).IsNone);
    }
}
