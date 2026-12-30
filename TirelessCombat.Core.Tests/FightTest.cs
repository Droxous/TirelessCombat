using TirelessCombat.Core;

namespace TirelessCombat.Core.Tests;

public class ApproachTest
{
    private static readonly DateTime Start = new(2026, 1, 1);
    private static readonly ApproachInput Far = new() { IsWanted = true, Target = 1, Distance = 12, Reach = 3, InSight = true, IsSafe = true, CanWalk = true };

    private readonly Approach approach = new();

    private Walk At(double seconds, ApproachInput input) => this.approach.Update(input, Start.AddSeconds(seconds));

    [Fact]
    public void It_walks_until_it_can_attack()
    {
        Assert.Equal(Walk.None, At(0, Far));
        Assert.Equal(Walk.Walks, At(0.5, Far));
        Assert.Equal(Walk.Walks, At(0.6, Far with { IsMoving = true }));
        Assert.Equal(Walk.Walks, At(2, Far with { IsMoving = true, Distance = 2.9f }));
        Assert.Equal(Walk.None, At(2.1, Far with { IsMoving = true, Distance = 2.3f }));
        // The enemy moves a little. That is no reason to follow at once.
        Assert.Equal(Walk.None, At(2.2, Far with { Distance = 2.9f }));
    }

    [Fact]
    public void It_goes_around_a_wall()
    {
        At(0, Far with { Distance = 2, InSight = false });
        Assert.Equal(Walk.Walks, At(1, Far with { Distance = 2, InSight = false }));
    }

    [Fact]
    public void It_never_gets_in_the_way_of_others()
    {
        At(0, Far);
        Assert.Equal(Walk.LeftToOthers, At(1, Far with { BossPluginMoves = true }));
        Assert.Equal(Walk.LeftToOthers, At(1.5, Far with { BossPluginMoves = true, CanWalk = false }));
        Assert.Equal(Walk.LeftToOthers, At(2, Far with { OthersWalk = true }));
        // The player holds a key.
        Assert.Equal(Walk.LeftToOthers, At(3, Far with { IsMoving = true }));
        Assert.Equal(Walk.None, At(3.1, Far));
        Assert.Equal(Walk.Walks, At(3.6, Far));
    }

    [Fact]
    public void The_boss_plugin_may_start_first()
    {
        var input = Far with { HasBossPlugin = true };
        At(0, input);
        Assert.Equal(Walk.None, At(1, input));
        Assert.Equal(Walk.Walks, At(1.5, input));
    }

    [Fact]
    public void A_boss_plugin_that_never_moves_doesnt_stop_it()
    {
        var input = Far with { HasBossPlugin = true, BossPluginMoves = true };
        At(0, input);
        Assert.Equal(Walk.LeftToOthers, At(3.9, input));
        Assert.Equal(Walk.Walks, At(4, input));
        Assert.Equal(Walk.Walks, At(5, input with { IsMoving = true }));
    }

    [Fact]
    public void It_doesnt_walk_into_danger_and_says_when_nobody_can_walk()
    {
        At(0, Far);
        At(1, Far);
        Assert.Equal(Walk.WaitsForSafety, At(1.1, Far with { IsSafe = false }));
        Assert.Equal(Walk.Impossible, At(2, Far with { CanWalk = false }));
        Assert.Equal(Walk.None, At(3, Far with { IsWanted = false }));
    }

    [Fact]
    public void Throwing_is_only_for_the_long_way()
    {
        Assert.True(RangedFiller.IsWorthIt(false, 5, 3, 2.5f));
        Assert.False(RangedFiller.IsWorthIt(true, 8, 3, 2.5f));
        Assert.True(RangedFiller.IsWorthIt(true, 15, 3, 2.5f));
    }
}

public class FightWatchTest
{
    private static readonly DateTime Start = new(2026, 1, 1);

    private readonly FightWatch watch = new();
    private readonly HashSet<ulong> alive = [1, 2];

    private bool At(double seconds, bool inCombat, bool isDead = false, params ulong[] enemies) =>
        this.watch.Update(new() { InCombat = inCombat, IsDead = isDead, Enemies = enemies, IsAlive = this.alive.Contains }, Start.AddSeconds(seconds));

    [Fact]
    public void A_fight_is_over_when_it_stays_calm()
    {
        Assert.False(At(0, false));
        Assert.Equal(FightState.None, this.watch.State);
        Assert.False(At(1, true, false, 1, 2));
        Assert.Equal(FightState.Fighting, this.watch.State);
        this.alive.Clear();
        Assert.False(At(10, false));
        Assert.False(At(10.5, false));
        Assert.True(At(11, false));
        Assert.Equal(FightState.Won, this.watch.State);
        Assert.False(At(12, false));
        Assert.Equal(1, this.watch.Ended);
    }

    [Fact]
    public void The_next_group_belongs_to_the_same_fight()
    {
        At(0, true, false, 1);
        Assert.False(At(5, false));
        Assert.False(At(5.8, true, false, 2));
        Assert.False(At(6.5, false));
        Assert.Equal(FightState.Fighting, this.watch.State);
        Assert.Equal(0, this.watch.Ended);
    }

    [Fact]
    public void Enemies_of_allies_keep_it_going()
    {
        At(0, true, false, 1);
        Assert.False(At(5, false, false, 1));
        Assert.False(At(9, false, false, 1));
        Assert.Equal(FightState.Fighting, this.watch.State);
    }

    [Fact]
    public void Running_away_is_no_victory()
    {
        At(0, true, false, 1);
        At(5, false);
        Assert.True(At(6, false));
        Assert.Equal(FightState.BrokenOff, this.watch.State);
    }

    [Fact]
    public void Death_is_noticed()
    {
        At(0, true, false, 1);
        At(5, true, true, 1);
        Assert.True(At(6.5, false, true));
        Assert.Equal(FightState.Lost, this.watch.State);
        // Raised, and it goes on.
        At(20, true, false, 1);
        Assert.Equal(FightState.Fighting, this.watch.State);
    }

    [Fact]
    public void Leaving_ends_it()
    {
        Assert.False(this.watch.Leave());
        At(0, true, false, 1);
        Assert.True(this.watch.Leave());
        Assert.Equal(FightState.BrokenOff, this.watch.State);
    }
}
