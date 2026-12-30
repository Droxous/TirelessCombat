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
                {
                    if (level <= Arena.RulesOf(job).MaxLevel)
                        all.Add(job, level);
                }
            }

            return all;
        }
    }

    public static TheoryData<Played, int> Pulls
    {
        get
        {
            var all = new TheoryData<Played, int>();
            foreach (var job in Arena.Tanks)
            {
                for (var i = 0; i < Pull.All.Length; i++)
                    all.Add(job, i);
            }

            return all;
        }
    }

    [Fact]
    public void Every_rotation_can_be_simulated() =>
        Assert.Equal(Rotations.All.Select(x => x.Numbers.Job).Order(), Entry.All.Values.Select(x => x.Own.Numbers.Job).Order());

    [Theory]
    [MemberData(nameof(All))]
    public void It_never_stands_still_and_never_presses_what_isnt_there(Played job, int level)
    {
        foreach (var fight in new[] { Fight.All[0], Fight.All[2], Fight.All[4], Fight.All[6] })
        {
            var player = (OwnPlayer)Arena.Own(job);
            var (world, time) = Arena.Watch(job, level, fight, player);
            Assert.True(time < 3000, $"{fight.Name} never ends");
            // An ability after a long cast delays the next spell. That can be worth it, but not all the time.
            Assert.True(world.Late < time * 0.07, $"{fight.Name}: abilities delayed it for {world.Late:0.0} of {time:0} s");
            // Without Lucid Dreaming nobody has enough mana for a long fight, and it is a matter of luck when it is gone.
            var limit = time * 0.03 + 1 + (level < 14 ? Arena.Watch(job, level, fight, new OldPlayer(job)).World.Idle * 1.2 : 0);
            Assert.True(world.Idle - world.Late <= limit, $"{fight.Name}: idle for {world.Idle - world.Late:0.0} of {time:0} s");
            Assert.Empty(player.Refused);
        }
    }

    [Theory]
    [MemberData(nameof(All))]
    public void It_does_at_least_as_much_damage_as_the_old_one(Played job, int level)
    {
        var better = Fight.All.Select(fight =>
        {
            var old = Arena.Run(job, level, fight, () => new OldPlayer(job), tries: 8).Power;
            return Arena.Run(job, level, fight, () => Arena.Own(job), tries: 8).Power / old - 1;
        }).ToArray();
        Assert.True(better.Average() > -0.002, $"On average {better.Average():P2}");
        // A single kind of fight may be a little worse. How much is written in docs/ROTATIONS.md.
        Assert.All(better, x => Assert.True(x > -0.04, $"{x:P2}"));
    }

    [Theory]
    [MemberData(nameof(Pulls))]
    public void A_tank_is_safer_than_with_the_old_one(Played job, int pull)
    {
        foreach (var level in new[] { 15, 30, 45, 53, 74, 100 })
        {
            var (old, own) = (Arena.Defend(job, level, Pull.All[pull], false), Arena.Defend(job, level, Pull.All[pull], true));
            // Where hardly anybody survives, one death more or less is luck. The lost health tells more then.
            if (old.Deaths >= 12)
                Assert.True(own.Suffered <= old.Suffered * 1.02, $"Level {level}: lost {own.Suffered:0.00}, not {old.Suffered:0.00}");
            else
                Assert.True(own.Deaths <= old.Deaths + 1, $"Level {level}: died {own.Deaths} times, not {old.Deaths}");
            // One close call in 24 runs may be bad luck. Many runs tell whether it isn't. How low it goes is written in docs/ROTATIONS.md.
            if (old.Deaths == 0 && own.Deaths <= 1 && own.Lowest < Math.Min(old.Lowest, 0.1))
            {
                var (oldMany, ownMany) = (Arena.Defend(job, level, Pull.All[pull], false, 200), Arena.Defend(job, level, Pull.All[pull], true, 200));
                Assert.True(ownMany.Deaths <= oldMany.Deaths + 2, $"Level {level}: died {ownMany.Deaths} times in 200 runs, not {oldMany.Deaths}");
            }
        }
    }

    [Fact]
    public void Old_code_that_remembers_a_fight_plays_alone()
    {
        // Otherwise fights that run at the same time get mixed up, and the comparison is worth nothing.
        Assert.Equal(["AST", "BLU", "BST", "DNC", "DRK", "MCH"], Arena.Remembering().Order());
        Assert.Empty(Arena.Remembering().Except(Arena.PlaysAlone()));
    }

    [Fact]
    public void Every_skill_has_one_fact_and_every_job_has_sources()
    {
        foreach (var rotation in Rotations.All)
        {
            var (facts, sources) = (rotation.Skills, rotation.About);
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
