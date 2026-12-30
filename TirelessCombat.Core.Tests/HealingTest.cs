using TirelessCombat.Core.Jobs;
using TirelessCombat.Simulator;

namespace TirelessCombat.Core.Tests;

public class HealingTest
{
    public static TheoryData<Played> Healers => [.. Clinic.Healers];

    public static TheoryData<Played, int> Levels
    {
        get
        {
            var all = new TheoryData<Played, int>();
            foreach (var job in Clinic.Healers)
            {
                foreach (var level in new[] { 30, 45, 53, 74, 100 })
                    all.Add(job, level);
            }

            return all;
        }
    }

    private static (World World, IHealer Healer) Ready(Played job, int level)
    {
        var world = new World(Arena.RulesOf(job), level) { InFight = true };
        world.Enemies.Add(new Dummy(1e9) { Distance = 2 });
        world.Target = world.Enemies[0];
        return (world, (IHealer)Arena.RotationOf(job));
    }

    private static Patient Somebody(ulong id, float health, float loss = 0, bool isTank = false, bool isMe = false) =>
        new(id, health, loss, 0, 0.05f, isTank, isMe, true, _ => 0);

    private static Help Ask(Played job, int level, Ward ward)
    {
        var (world, healer) = Ready(job, level);
        // The spell of this turn is already done, so there is only room for abilities.
        return Healing.Next(new SimBattle(world), ward, healer);
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void Whoever_is_almost_dead_gets_a_heal(Played job, int level)
    {
        var help = Ask(job, level, new Ward([Somebody(1, 1, isMe: true), Somebody(10, 0.15f, 0.05f, true), Somebody(11, 0.8f)]));
        Assert.False(help.Choice.IsNone);
        Assert.True(help.Id is 10 or 0, $"{help.Choice.Skill} for {help.Id}");
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void Nobody_is_healed_without_need(Played job, int level)
    {
        var (world, healer) = Ready(job, level);
        var help = Healing.Next(new SimBattle(world), new Ward([Somebody(1, 1, isMe: true), Somebody(10, 0.97f, 0.005f, true), Somebody(11, 1)]), healer);
        // Cards and the like are fine, a spell isn't.
        Assert.True(help.Choice.IsNone || world.Fact(help.Choice.Skill)!.Kind == SkillKind.Ability, $"{help.Choice.Skill}: {help.Choice.Why}");
    }

    [Theory]
    [MemberData(nameof(Healers))]
    public void A_hit_for_everybody_is_expected(Played job)
    {
        var help = Ask(job, 100, new Ward([Somebody(1, 0.7f, isMe: true), Somebody(10, 0.7f, isTank: true), Somebody(11, 0.7f), Somebody(12, 0.7f)]) { HitForAllIn = 3 });
        Assert.False(help.Choice.IsNone);
        Assert.Equal(0u, help.Id);
    }

    [Theory]
    [InlineData(10000, 1, true)]
    [InlineData(5000, 1, false)]
    [InlineData(5000, 0.4f, true)]
    public void A_barrier_for_everybody_waits_if_mana_is_short(int mana, float health, bool isWanted)
    {
        // At this level there is no ability yet that protects everybody.
        var (world, healer) = Ready(Played.Scholar, 38);
        world.Mana = mana;
        var help = Healing.Next(new SimBattle(world), new Ward([Somebody(1, health, isMe: true), Somebody(10, 1, isTank: true), Somebody(11, 1), Somebody(12, 1)]) { HitForAllIn = 3 }, healer);
        Assert.Equal(isWanted, help.Choice.Skill == Scholar.Succor);
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void A_heal_button_always_heals(Played job, int level)
    {
        foreach (var aimed in new[] { Aimed.Single, Aimed.Group })
        {
            foreach (var (health, isWalking, isFighting) in new[] { (1f, false, false), (0.9f, false, true), (0.5f, true, true), (0.1f, false, true) })
            {
                var (world, healer) = Ready(job, level);
                (world.IsWalking, world.InFight) = (isWalking, isFighting);
                var help = Healing.ByHand(new SimBattle(world), new Ward([Somebody(1, health, isMe: true), Somebody(10, health, 0.03f, true), Somebody(11, 1)]), healer, aimed, 10);
                // Without a spell for the group at this level the button of Wrath Combo answers.
                if (help.Choice.IsNone && aimed == Aimed.Group && !healer.Remedies(new SimBattle(world)).Any(x => x is { ForAll: true, IsSpell: true } && world.Knows(x.Skill)))
                    continue;
                Assert.False(help.Choice.IsNone, $"{aimed}, {health}");
                Assert.True(help.Id is 0 or 10, $"{help.Choice.Skill} for {help.Id}");
                if (!isFighting)
                    Assert.True(world.Fact(help.Choice.Skill)!.Kind != SkillKind.Ability || help.Choice.Skill is Sage.Eukrasia or Scholar.EmergencyTactics, $"{help.Choice.Skill}: {help.Choice.Why}");
            }
        }
    }

    [Theory]
    // Astrologian isn't here: its buttons are still those of Wrath Combo, because they are better.
    [InlineData(Played.WhiteMage)]
    [InlineData(Played.Scholar)]
    [InlineData(Played.Sage)]
    [InlineData(Played.BlueMage)]
    public void The_heal_buttons_save_more_people_than_the_old_ones(Played job)
    {
        var (old, own) = (0, 0);
        foreach (var level in job == Played.BlueMage ? new[] { 60, 80 } : new[] { 45, 60, 74, 92 })
        {
            foreach (var trouble in Trouble.All.Where(x => x.Members <= 4 || level >= 50))
                (old, own) = (old + Clinic.Run(job, level, trouble, false, 8).Deaths, own + Clinic.Run(job, level, trouble, false, 8, isByHand: true).Deaths);
        }

        Assert.True(own < old, $"{own} died, not {old}");
    }

    [Theory]
    [MemberData(nameof(Healers))]
    public void Not_more_people_die_than_with_the_old_one(Played job)
    {
        // Once as it comes, and once with its settings for announced hits, which make it a good deal safer.
        var (old, prepared, own) = (0, 0, 0);
        var (oldLowest, ownLowest) = (0.0, 0.0);
        foreach (var level in new[] { 30, 45, 53, 74, 100 })
        {
            foreach (var trouble in Trouble.All.Where(x => x.Members <= 4 || level >= 50))
            {
                var (a, b, c) = (Clinic.Run(job, level, trouble, false, 8), Clinic.Run(job, level, trouble, false, 8, true), Clinic.Run(job, level, trouble, true, 8));
                (old, prepared, own) = (old + a.Deaths, prepared + b.Deaths, own + c.Deaths);
                (oldLowest, ownLowest) = (oldLowest + b.Lowest, ownLowest + c.Lowest);
            }
        }

        // Every fight by itself is in docs/ROTATIONS.md.
        Assert.True(own <= old, $"{own} died, not {old}");
        Assert.True(own <= prepared * 1.1, $"{own} died, not {prepared}");
        Assert.True(ownLowest >= oldLowest, $"Lowest health {ownLowest:0.00}, not {oldLowest:0.00}");
    }
}
