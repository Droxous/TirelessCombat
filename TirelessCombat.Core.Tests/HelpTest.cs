using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;
using TirelessCombat.Simulator;

namespace TirelessCombat.Core.Tests;

/// <summary>Everything around the rotations: the plan, the report, what is learned, and why nothing happens.</summary>
public class HelpTest
{
    private static readonly DateTime Now = new(2026, 12, 30);

    [Fact]
    public void The_burst_waits_for_an_enemy_that_goes_away_or_gets_weak()
    {
        var unknown = Outlook.Unknown;
        Assert.Equal(0, FightPlan.Hold(unknown, 60, 200).Wait);
        // Gone in 5 s for 15 s: wait until it is back.
        Assert.Equal(20, FightPlan.Hold(unknown with { GoneIn = 5, GoneFor = 15 }, 60, 115).Wait);
        // There is enough time for the whole burst.
        Assert.Equal(0, FightPlan.Hold(unknown with { GoneIn = 20, GoneFor = 15 }, 60, 115).Wait);
        // It is ready again anyway before the enemy is back.
        Assert.Equal(0, FightPlan.Hold(unknown with { GoneIn = 5, GoneFor = 80 }, 60, 200).Wait);
        // The enemy dies before that.
        Assert.Equal(0, FightPlan.Hold(unknown with { GoneIn = 5, GoneFor = 15 }, 60, 4).Wait);
        // It would be used once less.
        Assert.Equal(0, FightPlan.Hold(unknown with { GoneIn = 5, GoneFor = 15 }, 60, 125).Wait);
        Assert.Equal(8, FightPlan.Hold(unknown with { WeakIn = 8 }, 60, 100).Wait);
        Assert.Equal(0, FightPlan.Hold(unknown with { WeakIn = 30 }, 60, 100).Wait);
        Assert.Equal(6, FightPlan.Hold(unknown with { GroupIn = 6 }, 120, 100).Wait);
        Assert.Equal(0, FightPlan.Hold(unknown with { GroupIn = 40 }, 120, 100).Wait);
    }

    [Theory]
    [InlineData(60)]
    [InlineData(80)]
    [InlineData(100)]
    public void Knowing_what_the_boss_does_never_makes_it_worse(int level)
    {
        var jobs = Enum.GetValues<Played>();
        var gains = jobs.SelectMany(job => Phase.All.Select(x => (Job: job, x.Name, Gain: Arena.Plan(job, Math.Min(level, Arena.RulesOf(job).MaxLevel), x, true).Power / Arena.Plan(job, Math.Min(level, Arena.RulesOf(job).MaxLevel), x, false).Power - 1))).ToArray();
        Assert.True(gains.Average(x => x.Gain) > 0, $"{gains.Average(x => x.Gain):0.0%} on average");
        Assert.All(gains, x => Assert.True(x.Gain > -0.02, $"{x.Job}, {x.Name}: {x.Gain:0.0%}"));
    }

    [Fact]
    public void Every_burst_skill_exists()
    {
        foreach (var rotation in Rotations.All)
            Assert.All(Bursts.Of(rotation), x => Assert.Contains(rotation.Skills, y => y.Id == x));
        Assert.Contains(Rotations.All, x => Bursts.Of(x).Length > 0);
    }

    [Fact]
    public void The_others_burst_every_two_minutes()
    {
        var group = new GroupBurst();
        Assert.Equal(float.PositiveInfinity, group.In(5));
        group.Look(8, true);
        Assert.Equal(float.PositiveInfinity, group.In(10));
        group.Look(28, false);
        Assert.Equal(10, group.In(118), 0.01);
        // They are late, but not for ever.
        Assert.Equal(0.1, group.In(130), 0.01);
        Assert.Equal(float.PositiveInfinity, group.In(132));
    }

    [Fact]
    public void The_first_burst_of_the_others_is_a_guess()
    {
        var group = new GroupBurst();
        group.Expect(107);
        Assert.Equal(5, group.In(102), 0.01);
        // Nobody did it, so there is nothing to wait for.
        Assert.Equal(float.PositiveInfinity, group.In(107.1));
        // They were earlier than expected.
        group.Expect(207);
        group.Look(204, true);
        Assert.Equal(float.PositiveInfinity, group.In(205));
        group.Forget();
        Assert.Equal(float.PositiveInfinity, group.In(300));
    }

    [Fact]
    public void Only_some_jobs_help_the_whole_group()
    {
        Assert.True(Bursts.HelpsGroup(22, 52));
        Assert.False(Bursts.HelpsGroup(22, 51));
        // Paladin, and a crafter.
        Assert.False(Bursts.HelpsGroup(19, 100));
        Assert.False(Bursts.HelpsGroup(8, 100));
    }

    /// <summary>At levels that weren't used to find the rule. Once with a group that bursts together, and once with one that never does.</summary>
    [Theory]
    [InlineData(1.15, 0.2)]
    [InlineData(1, -0.1)]
    public void To_wait_for_the_others_is_worth_it(double buff, double least)
    {
        var gains = Enum.GetValues<Played>().Where(x => Bursts.LeadOf(Arena.RotationOf(x)) is not null).ToDictionary(x => x, job => new[] { 56, 75, 96 }.Average(level =>
            Enumerable.Range(0, 4).Average(luck => Openers.Run(job, level, 180, buff, luck, () => Arena.Own(job), true).Power / Openers.Run(job, level, 180, buff, luck, () => Arena.Own(job)).Power - 1) * 100));
        Assert.True(gains.Values.Average() > least, $"{gains.Values.Average():0.00} %");
        Assert.All(gains, x => Assert.True(x.Value > -0.7, $"{x.Key} {x.Value:0.00} %"));
    }

    private static FightReport Play(Action<FightRecorder, double> at, Func<double, Moment> look, double length = 60)
    {
        var recorder = new FightRecorder();
        for (var t = 0.0; t < length; t += 0.1)
        {
            recorder.Look(look(t) with { At = t });
            at(recorder, Math.Round(t, 1));
        }

        return recorder.End(FightState.Won, length);
    }

    private static Moment Good => new() { At = 0, IsAlive = true, HasEnemy = true, InReach = true, IsBusy = true, Health = 1, FightLeft = 100 };

    [Fact]
    public void A_good_fight_needs_no_advice()
    {
        var report = Play((_, _) => { }, _ => Good);
        Assert.Empty(report.Tips);
        Assert.Equal(1, report.Busy);
        Assert.Equal(60, report.Active, 0.5);
    }

    [Fact]
    public void The_report_knows_why_nothing_was_done()
    {
        // 10 s too far away, 6 s held back, 5 s just nothing, and many short breaks that don't count.
        var report = Play((_, _) => { }, t => t switch
        {
            < 10 => Good with { IsBusy = false, InReach = false },
            > 20 and < 26 => Good with { IsBusy = false, IsHeld = true },
            > 30 and < 35 => Good with { IsBusy = false },
            _ => Good with { IsBusy = t % 2.5 > 0.2 },
        });
        Assert.Equal(10, report.TooFar, 0.6);
        Assert.Equal(6, report.Held, 0.6);
        Assert.Equal(5, report.Idle, 0.6);
        Assert.Equal([TipKind.TooFar, TipKind.Idle], report.Tips.Select(x => x.Kind));
    }

    [Fact]
    public void Nobody_to_attack_is_no_mistake()
    {
        var report = Play((_, _) => { }, t => t < 30 ? Good : Good with { HasEnemy = false, IsBusy = false });
        Assert.Equal(0, report.Idle);
        Assert.Equal(30, report.Active, 0.5);
    }

    [Fact]
    public void The_report_finds_wasted_and_wrong_skills()
    {
        var report = Play((x, t) =>
        {
            if (t % 2.5 < 0.05)
                x.Used(t is > 20 and < 30 ? 1u : 2u, true, false);
        }, _ => Good with { Wanted = 2, Full = [Gauge.Beast], Unused = [77] });
        Assert.Equal(3, report.Wrong, 1.0);
        Assert.Equal(60, report.Full[Gauge.Beast], 1.0);
        Assert.Equal(60, report.Unused[77], 1.0);
        Assert.Contains(report.Tips, x => x is { Kind: TipKind.Burst, Skill: 77 });
        Assert.Contains(report.Tips, x => x is { Kind: TipKind.Full, Gauge: Gauge.Beast });
        Assert.Contains(report.Tips, x => x is { Kind: TipKind.Wrong, Skill: 1, Instead: 2 });
        // An enemy that is almost dead isn't worth the burst.
        Assert.Empty(Play((_, _) => { }, _ => Good with { Unused = [77], FightLeft = 5 }).Unused);
    }

    [Fact]
    public void A_skill_that_was_right_a_moment_ago_is_right()
    {
        var report = Play((x, t) =>
        {
            if (t % 2.5 < 0.05)
                x.Used(t % 5 < 0.05 ? 1u : 2u, true, false);
        }, t => Good with { Wanted = (t + 0.3) % 5 is < 0.6 ? 1u : 2u });
        Assert.Equal(0, report.Wrong);
    }

    [Fact]
    public void Everybody_dies_only_once()
    {
        var report = Play((x, t) => x.LookAt("Somebody", t < 20 ? 1 : t < 24 ? 0.4f : 0, t < 24), t => t < 40 ? Good with { Health = t < 30 ? 1 : 0.3f } : Good with { IsAlive = false, Health = 0 });
        Assert.Equal(2, report.Deaths.Count);
        var (friend, me) = (report.Deaths[0], report.Deaths[1]);
        Assert.Equal("Somebody", friend.Name);
        Assert.Equal(4, friend.Falls, 0.3);
        Assert.Null(me.Name);
        Assert.Equal(10, me.Falls, 0.3);
        Assert.Equal(TipKind.Death, report.Tips[0].Kind);
    }

    /// <summary>Three enemies that each take 100 of 1000 health in a second.</summary>
    private static Learned Taught(double heals = 0)
    {
        var (learned, watch) = (new Learned(), new HitWatch());
        for (var fight = 0; fight < 6; fight++)
        {
            watch.Begin();
            for (var t = 0; t < 40; t++)
                watch.Look(t * 0.25, 10000 - t * 75 + t * heals * 0.25, 10000, [(5, 900), (5, 900), (5, 900)]);
            watch.Teach(learned, "WAR", Now);
        }

        return learned;
    }

    [Fact]
    public void It_learns_how_hard_enemies_hit() => Assert.Equal(100, Taught().Enemies[Learned.KeyOf(5, "WAR")].Hits, 1.0);

    [Fact]
    public void The_pull_check_uses_what_was_learned()
    {
        var learned = Taught();
        PullEstimate Ask(int count, double heals = 0, string front = "WAR") =>
            PullCheck.Look(learned, front, [.. Enumerable.Repeat((5u, 1000.0), count)], 10000, 10000, 200, heals);
        Assert.Equal(PullVerdict.Safe, Ask(1).Verdict);
        Assert.Equal(PullVerdict.Tight, Ask(4).Verdict);
        Assert.Equal(PullVerdict.Dangerous, Ask(8).Verdict);
        Assert.Equal(PullVerdict.Safe, Ask(4, 200).Verdict);
        Assert.InRange(Ask(4).Most, 4, 5);
        Assert.Equal(40, Ask(8).Seconds, 0.1);
        // Somebody else in front is another story.
        Assert.Equal(PullVerdict.Unknown, Ask(3, 0, "other").Verdict);
        Assert.Equal(PullVerdict.Unknown, PullCheck.Look(learned, "WAR", [(5, 1000), (6, 1000), (7, 1000)], 1, 1, 1, 0).Verdict);
    }

    [Fact]
    public void What_was_learned_survives_a_restart()
    {
        var learned = Taught();
        learned.NotePlace("1/4", 50, 0.1f, 1, Now);
        learned.NoteAway(9, 0, 60, 0.7, 10);
        var again = Learned.Load(learned.Save());
        Assert.Equal(learned.Enemies.Single().Value.Hits, again.Enemies.Single().Value.Hits);
        Assert.Equal(1, again.Places["1/4"].Deaths);
        Assert.Single(again.Bosses[9]);
        Assert.Empty(Learned.Load("{broken").Enemies);
        Assert.Empty(Learned.Load(null).Enemies);
    }

    [Fact]
    public void A_group_is_weak_after_deaths_and_strong_again_after_good_fights()
    {
        var learned = new Learned();
        Assert.False(learned.IsWeak("a"));
        learned.NotePlace("a", null, 0.9f, 1, Now);
        Assert.True(learned.IsWeak("a"));
        Assert.False(learned.IsWeak("b"));
        for (var i = 0; i < 2; i++)
            learned.NotePlace("a", null, 0.9f, 0, Now);
        Assert.False(learned.IsWeak("a"));
    }

    [Fact]
    public void It_remembers_when_a_boss_goes_away()
    {
        var learned = new Learned();
        learned.NoteAway(9, 0, 60, 0.70, 10);
        Assert.Null(learned.NextAway(9, 0, 50, 0.8, 0.01));
        // The time differs, but not the health.
        learned.NoteAway(9, 0, 80, 0.71, 12);
        var next = learned.NextAway(9, 0, 50, 0.805, 0.01);
        Assert.Equal(10, next!.Value.In, 0.1);
        Assert.Equal(11, next.Value.Length, 0.1);
        Assert.Null(learned.NextAway(9, 1, 50, 0.8, 0.01));
        Assert.Null(learned.NextAway(8, 0, 50, 0.8, 0.01));
    }

    private static CheckInput Fine => new() { HasFeatures = true, HasTarget = true, InCombat = true, InReach = true, HasSkill = true };

    [Fact]
    public void It_says_why_nothing_happens()
    {
        Assert.Null(SelfCheck.Explain(Fine));
        Assert.Null(SelfCheck.Explain(Fine with { InReach = false, Quiet = 1 }));
        Assert.Contains("too far", SelfCheck.Explain(Fine with { InReach = false, Quiet = 5 }));
        Assert.Contains("RSR", SelfCheck.Explain(Fine with { Hold = HoldReason.OtherPlugin, Rival = "RSR" }));
        Assert.Contains("No skill is switched on", SelfCheck.Explain(Fine with { HasFeatures = false }));
        Assert.Contains("Select an enemy", SelfCheck.Explain(Fine with { HasTarget = false, NeedsSelection = true }));
        Assert.Contains("weak enough", SelfCheck.Explain(Fine with { HasTarget = false, Spared = 1 }));
        Assert.Contains("until the fight begins", SelfCheck.Explain(Fine with { InCombat = false, WaitsForFight = true }));
        // Nobody around is no problem.
        Assert.Null(SelfCheck.Explain(Fine with { HasTarget = false, InCombat = false, NotFighting = 3 }));
        Assert.Null(SelfCheck.Explain(Fine with { Hold = HoldReason.Off }));
    }

    [Fact]
    public void Tanks_change_places_when_it_is_needed()
    {
        var boss = new SwapInput { IsReady = true, MaySwap = true, IsBoss = true, HasOther = true, OtherHasStance = true, Aim = Aim.Tank };
        Assert.Equal(SwapStep.None, TankSwap.Next(boss).Step);
        Assert.Equal(SwapStep.Provoke, TankSwap.Next(boss with { OtherStacks = 2 }).Step);
        Assert.Equal(SwapStep.None, TankSwap.Next(boss with { OtherStacks = 2, MyStacks = 2 }).Step);
        Assert.Equal(SwapStep.None, TankSwap.Next(boss with { Aim = Aim.Me, MyStacks = 4 }).Step);
        Assert.Equal(SwapStep.Shirk, TankSwap.Next(boss with { MyStacks = 3, OtherTookIt = true }).Step);
        Assert.Equal(SwapStep.Provoke, TankSwap.Next(boss with { HasOther = false, Aim = Aim.Friend }).Step);
        Assert.Equal(SwapStep.Provoke, TankSwap.Next(boss with { HasOther = false, Aim = Aim.Friend, MaySwap = false }).Step);
        // It belongs to the tank of another group.
        Assert.Equal(SwapStep.None, TankSwap.Next(boss with { HasOther = false, Aim = Aim.Stranger }).Step);
        Assert.Equal(SwapStep.None, TankSwap.Next(boss with { OtherStacks = 2, MaySwap = false }).Step);
        Assert.Equal(SwapStep.Provoke, TankSwap.Next(boss with { IsWanted = true, MaySwap = false }).Step);
        Assert.Equal(SwapStep.Provoke, TankSwap.Next(boss with { IsWanted = true }).Step);
        Assert.Equal(SwapStep.Shirk, TankSwap.Next(boss with { IsWanted = true, Aim = Aim.Me }).Step);
        Assert.Equal(SwapStep.None, TankSwap.Next(boss with { IsReady = false, OtherStacks = 5 }).Step);
    }

    [Fact]
    public void Nothing_is_eaten_or_broken_unless_it_is_switched_on()
    {
        Assert.False(Supplies.WantsFood(false, true, false, false, 0));
        Assert.True(Supplies.WantsFood(true, true, false, false, 100));
        Assert.False(Supplies.WantsFood(true, true, true, false, 0));
        Assert.False(Supplies.WantsHealing(false, true, 0.1f, 1, false));
        Assert.True(Supplies.WantsHealing(true, true, 0.2f, 0, true));
        Assert.False(Supplies.WantsHealing(true, true, 0.8f, 0.05f, false));
        Assert.False(Supplies.WantsStrength(false, true, 15, 100));
        Assert.True(Supplies.WantsStrength(true, true, 15, 100));
        var melee = new LimitBreakInput { Setting = LimitBreakUse.Always, Role = FightRole.Melee, Bars = 1, MostBars = 1, IsBoss = true, FightLeft = 30, Group = 4, AverageHealth = 1, HitForAllIn = 99 };
        Assert.True(Supplies.WantsLimitBreak(melee));
        Assert.False(Supplies.WantsLimitBreak(melee with { Setting = LimitBreakUse.Off }));
        Assert.False(Supplies.WantsLimitBreak(melee with { Setting = LimitBreakUse.WithoutPlayers, HasPlayers = true }));
        Assert.False(Supplies.WantsLimitBreak(melee with { FightLeft = 3 }));
        Assert.False(Supplies.WantsLimitBreak(melee with { IsBoss = false }));
        Assert.False(Supplies.WantsLimitBreak(melee with { Role = FightRole.Healer }));
        Assert.True(Supplies.WantsLimitBreak(melee with { Role = FightRole.Healer, Bars = 3, MostBars = 3, Group = 8, Dead = 4 }));
    }

    [Fact]
    public void In_an_emergency_a_tank_uses_what_it_would_save()
    {
        var emergency = new Emergency();
        Assert.False(emergency.IsOn(0));
        emergency.Call(10);
        Assert.True(emergency.IsOn(12));
        Assert.False(emergency.IsOn(30));

        var calm = new Threat { Health = 0.9f, Loss = 0.01f, Attackers = 1, BigHitIn = float.PositiveInfinity, HitForAllIn = float.PositiveInfinity };
        foreach (var job in Arena.Tanks)
        {
            var w = new World(Arena.RulesOf(job), 60) { InFight = true };
            w.Enemies.Add(new Dummy(1e6) { Distance = 2 });
            w.Target = w.Enemies[0];
            var rotation = Arena.RotationOf(job);
            var b = new PlannedBattle(new SimBattle(w), rotation, () => Outlook.Unknown);
            Assert.True(rotation.Defend(b, calm).IsNone, $"{job} wastes something");
            b.IsUrgent = true;
            HashSet<uint> used = [];
            for (var i = 0; i < 400; i++)
            {
                var guard = rotation.Defend(b, Emergency.Worst(calm));
                if (!guard.IsNone && w.Use(guard.Skill, w.Target))
                    used.Add(guard.Skill);
                w.Move(0, false);
            }

            Assert.True(used.Count >= 3, $"{job} uses only {string.Join(", ", used.Select(x => w.Fact(x)!.Name))}");
            // The very last way out waits until it is needed.
            Assert.DoesNotContain(used, x => w.Fact(x)!.Name is "Hallowed Ground" or "Holmgang" or "Living Dead" or "Superbolide");
        }
    }

    [Fact]
    public void An_enemy_that_should_only_be_weakened_is_not_killed()
    {
        var rules = new TargetRules { Mode = DPSRotationMode.Smart };
        var enemy = new Enemy(1) { Health = 60, MaxHealth = 100, SpareAt = 0.3f };
        Assert.Equal(1ul, TargetPicker.Pick([enemy], rules).Id);
        Assert.Null(TargetPicker.Pick([enemy with { Health = 30 }], rules).Id);
        // Not even if it is selected.
        Assert.Null(TargetPicker.Pick([enemy with { Health = 30 }], rules with { Chosen = 1, HasSelection = true, Mode = DPSRotationMode.Manual }).Id);
        Assert.Equal(1ul, TargetPicker.Pick([enemy with { Health = 5, SpareAt = 0 }], rules).Id);
    }
}
