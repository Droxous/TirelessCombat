using TirelessCombat.Core.Jobs;
using TirelessCombat.Simulator;

namespace TirelessCombat.Core.Tests;

/// <summary>Plays the rotations in the simulator, against the old ones.</summary>
public class RotationTest
{
    private static readonly int[] Levels = [1, 6, 15, 18, 26, 30, 40, 45, 50, 53, 56, 60, 64, 70, 76, 80, 90, 100];

    public static TheoryData<Played, int> All
    {
        get
        {
            var all = new TheoryData<Played, int>();
            foreach (var job in Enum.GetValues<Played>())
            {
                foreach (var level in Levels)
                    all.Add(job, level);
            }

            return all;
        }
    }

    [Theory]
    [MemberData(nameof(All))]
    public void It_never_stands_still_and_never_presses_what_isnt_there(Played job, int level)
    {
        foreach (var fight in new[] { Fight.All[0], Fight.All[2], Fight.All[4], Fight.All[6] })
        {
            var player = (OwnPlayer)Arena.Own(job);
            var (world, time) = Arena.Watch(job, level, fight, player);
            Assert.True(time < 3000, $"{fight.Name} never ends");
            Assert.True(world.Idle < time * 0.03 + 1, $"{fight.Name}: idle for {world.Idle:0.0} of {time:0} s");
            Assert.Empty(player.Refused);
        }
    }

    [Theory]
    [MemberData(nameof(All))]
    public void It_does_at_least_as_much_damage_as_the_old_one(Played job, int level)
    {
        var better = Fight.All.Select(fight =>
        {
            var old = Arena.Run(job, level, fight, () => new OldPlayer(job)).Power;
            return Arena.Run(job, level, fight, () => Arena.Own(job)).Power / old - 1;
        }).ToArray();
        Assert.True(better.Average() > -0.0005, $"On average {better.Average():P2}");
        // A single kind of fight may be a little worse. How much is written in docs/ROTATIONS.md.
        Assert.All(better, x => Assert.True(x > -0.02, $"{x:P2}"));
    }

    [Theory]
    [InlineData(1, 0.12, 0.02)]
    [InlineData(4, 0.075, 0.03)]
    [InlineData(5, 0.06, 0.04)]
    [InlineData(6, 0.045, 0.05)]
    public void A_tank_is_safer_than_with_the_old_one(int fight, double hit, double healing)
    {
        foreach (var level in new[] { 15, 30, 45, 53, 74, 100 })
        {
            Result Of(Func<SimPlayer> player) => Arena.Run(Played.Paladin, level, Fight.All[fight], player, w => (w.EnemyHit, w.Healing) = (hit, healing));
            var (old, own) = (Of(() => new OldPlayer(Played.Paladin)), Of(() => Arena.Own(Played.Paladin)));
            Assert.True(own.Deaths <= old.Deaths, $"Level {level}: died {own.Deaths} times, not {old.Deaths}");
            if (old.Deaths == 0)
                Assert.True(own.Lowest >= old.Lowest - 0.001, $"Level {level}: health went down to {own.Lowest:P0}, not {old.Lowest:P0}");
        }
    }

    [Fact]
    public void Every_skill_has_one_fact_and_every_job_has_sources()
    {
        foreach (var (facts, sources) in new[] { (Dragoon.Facts, Dragoon.Sources), (Paladin.Facts, Paladin.Sources) })
        {
            Assert.Equal(facts.Length, facts.Select(x => x.Id).Distinct().Count());
            Assert.NotEmpty(sources.From);
            Assert.NotEmpty(sources.Patch);
            Assert.All(facts, x => Assert.InRange(x.Level, 1, 100));
        }
    }

    [Fact]
    public void A_patch_that_changes_a_skill_is_noticed()
    {
        var known = Paladin.Facts.First(x => x.Id == Paladin.FightOrFlight);
        Assert.Empty(known.Changes(known with { Name = "Verwegenheit" }));
        Assert.Single(known.Changes(null));
        Assert.Single(known.Changes(known with { Level = 4 }));
        Assert.Equal(3, known.Changes(known with { Recast = 90, Cast = 1.5f, Range = 25 }).Count());
    }
}
