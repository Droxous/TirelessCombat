namespace TirelessCombat.Core.Tests;

public class WatchTest
{
    [Fact]
    public void It_guesses_how_long_enemies_live()
    {
        var watch = new LifeWatch();
        Assert.Equal(float.PositiveInfinity, watch.FightLeft);
        for (var t = 0; t <= 10; t++)
            watch.Look(t, [(1, 1000 - t * 50), (2, 500)]);
        // 50 in a second, and 1000 are left.
        Assert.InRange(watch.FightLeft, 17, 22);
        Assert.InRange(watch.LifeOf(1), 9, 14);
        Assert.True(watch.LifeOf(2) > 50);
        Assert.Equal(float.PositiveInfinity, watch.LifeOf(3));
    }

    [Fact]
    public void It_learns_from_the_fight_before()
    {
        var watch = new LifeWatch();
        for (var t = 0; t < 10; t++)
            watch.Look(t, [(1, 1000 - t * 100)]);
        watch.Look(10, []);
        Assert.InRange(watch.Usual, 95, 120);
        Assert.Equal(float.PositiveInfinity, watch.FightLeft);
        // Nothing has happened in the new fight yet, but it knows already.
        watch.Look(20, [(2, 500)]);
        Assert.InRange(watch.FightLeft, 4, 6);
    }

    [Fact]
    public void An_enemy_that_leaves_wasnt_defeated()
    {
        var watch = new LifeWatch();
        for (var t = 0; t < 10; t++)
            watch.Look(t, [(1, 100000 - t * 10)], _ => false);
        watch.Look(10, [], _ => false);
        Assert.InRange(watch.Usual, 5, 15);
    }

    [Fact]
    public void It_measures_how_fast_health_goes_down()
    {
        var watch = new HealthWatch();
        // To begin a fight wounded isn't a loss.
        watch.Look(0, 0.5);
        Assert.Equal(0, watch.Loss);
        for (var t = 1; t <= 6; t++)
        {
            watch.Look(t, 0.45);
            watch.Look(t + 0.5, 0.5);
        }

        // Healing doesn't hide it.
        Assert.InRange(watch.Loss, 0.045f, 0.055f);
        Assert.InRange(watch.Left, 9, 11);
        watch.Look(20, 0.5);
        Assert.Equal(float.PositiveInfinity, watch.Left);
    }
}
