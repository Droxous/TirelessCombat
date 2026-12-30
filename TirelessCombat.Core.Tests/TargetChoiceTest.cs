using TirelessCombat.Core;

namespace TirelessCombat.Core.Tests;

public class TargetChoiceTest
{
    private static readonly TargetRules Melee = new() { CanWalk = true };
    private static readonly TargetRules Tank = Melee with { Role = FightRole.Tank };

    private static Enemy Foe(ulong id, float distance = 2, Aim aim = Aim.Me, float health = 1, uint kind = 1) =>
        new(id) { Kind = kind, Distance = distance, Aim = aim, Health = (uint)(health * 1000), MaxHealth = 1000 };

    private static void Expect(ulong? id, TargetReason reason, TargetRules rules, params Enemy[] enemies) =>
        Assert.Equal(new TargetChoice(id, reason), TargetPicker.Pick(enemies, rules));

    [Fact]
    public void The_next_enemy_comes_at_once_when_one_dies()
    {
        var rules = Melee with { Current = 1 };
        Expect(1, TargetReason.StaysOnIt, rules, Foe(1, health: 0.01f), Foe(2));
        Expect(2, TargetReason.IsClose, rules, Foe(1) with { CanBeHit = false }, Foe(2));
        Expect(2, TargetReason.IsClose, rules, Foe(2), Foe(3, 12));
    }

    [Fact]
    public void It_never_stands_still_while_something_can_be_attacked()
    {
        var random = new Random(4);
        for (var i = 0; i < 20000; i++)
        {
            var enemies = Enumerable.Range(1, random.Next(1, 7)).Select(x => new Enemy((ulong)x)
            {
                Kind = (uint)random.Next(4), Distance = random.Next(30), Health = (uint)random.Next(1, 1000), MaxHealth = 1000,
                CanBeHit = random.Next(4) != 0, IsFighting = random.Next(3) != 0, Aim = (Aim)random.Next(5), Sign = random.Next(-1, 9),
                Urgency = random.Next(2) == 0 ? null : random.Next(-4, 3), IsForFate = random.Next(2) == 0, IsForQuest = random.Next(2) == 0, HuntOrder = random.Next(3),
            }).ToArray();
            ulong? Some() => random.Next(2) == 0 ? null : (ulong)random.Next(1, 8);
            var modes = Enum.GetValues<DPSRotationMode>().Where(x => x != DPSRotationMode.Manual).ToArray();
            var rules = new TargetRules
            {
                Mode = modes[random.Next(modes.Length)], Role = (FightRole)random.Next(4), First = [1], Never = [2], MayPull = random.Next(2) == 0,
                PrefersNew = random.Next(2) == 0, QuestFirst = random.Next(2) == 0, FateFirst = random.Next(2) == 0, HuntFirst = random.Next(2) == 0,
                Chosen = Some(), Current = Some(), Demanded = Some(), TargetOfTank = Some(), HasTank = random.Next(2) == 0, CanWalk = random.Next(2) == 0,
            };
            var allowed = enemies.Where(x => TargetPicker.MayAttack(x, rules)).Select(x => (ulong?)x.Id).ToArray();
            var choice = TargetPicker.Pick(enemies, rules);
            if (allowed.Length == 0)
                Assert.Null(choice.Id);
            else
                Assert.Contains(choice.Id, allowed);
        }
    }

    [Fact]
    public void Enemies_that_dont_fight_yet_are_left_alone()
    {
        var sleeping = Foe(1) with { IsFighting = false, Aim = Aim.Nobody };
        Expect(null, TargetReason.Nothing, Melee, sleeping);
        Expect(2, TargetReason.IsClose, Melee, sleeping, Foe(2, 20));
        Expect(1, TargetReason.IsClose, Melee with { MayPull = true }, sleeping);
        Expect(1, TargetReason.Chosen, Melee with { Chosen = 1 }, sleeping, Foe(2));
    }

    [Fact]
    public void The_lists_are_respected()
    {
        var rules = Melee with { First = [7], Never = [8], Current = 1 };
        Expect(3, TargetReason.OnTheList, rules, Foe(1), Foe(2, kind: 8), Foe(3, 9, kind: 7));
        Expect(null, TargetReason.Nothing, rules, Foe(2, kind: 8));
        Expect(2, TargetReason.Chosen, rules with { Chosen = 2 }, Foe(1), Foe(2, kind: 8));
    }

    [Fact]
    public void Signs_are_followed_in_their_order()
    {
        Expect(3, TargetReason.Marked, Melee with { Current = 1 }, Foe(1), Foe(2) with { Sign = 2 }, Foe(3, 15) with { Sign = 1 });
        Expect(1, TargetReason.IsClose, Melee, Foe(1, 10), Foe(2) with { Sign = -1 });
    }

    [Fact]
    public void Tireless_Boss_is_heard()
    {
        Expect(2, TargetReason.Demanded, Melee with { Current = 1, Demanded = 2, First = [1] }, Foe(1), Foe(2, kind: 5));
        Expect(2, TargetReason.Urgent, Melee with { Current = 1 }, Foe(1) with { Urgency = 0 }, Foe(2) with { Urgency = 1 });
        Expect(null, TargetReason.Nothing, Melee, Foe(1) with { Urgency = -2 });
    }

    [Fact]
    public void A_tank_takes_enemies_off_the_others()
    {
        Expect(2, TargetReason.Protects, Tank with { Current = 1 }, Foe(1), Foe(2, 15, Aim.Friend));
        Expect(1, TargetReason.StaysOnIt, Tank with { Current = 1 }, Foe(1), Foe(2));
        Expect(1, TargetReason.StaysOnIt, Tank with { Current = 1 }, Foe(1), Foe(2, aim: Aim.Tank));
    }

    [Fact]
    public void Others_help_the_tank_but_dont_jump_around()
    {
        var rules = Melee with { HasTank = true, TargetOfTank = 2 };
        Expect(2, TargetReason.HelpsTheTank, rules, Foe(1), Foe(2, 8, Aim.Tank));
        Expect(1, TargetReason.StaysOnIt, rules with { Current = 1 }, Foe(1), Foe(2, 8, Aim.Tank));
    }

    [Fact]
    public void Allies_without_a_tank_are_protected() =>
        Expect(2, TargetReason.Protects, Melee, Foe(1), Foe(2, 10, Aim.Friend));

    [Fact]
    public void Weak_enemies_are_finished_off() =>
        Expect(3, TargetReason.IsAlmostDead, Melee, Foe(1, 1), Foe(2, 2, health: 0.2f), Foe(3, 3, health: 0.1f), Foe(4, 20, health: 0.01f));

    [Fact]
    public void Without_anybody_to_walk_it_takes_what_is_in_reach()
    {
        var rules = Melee with { Current = 1, CanWalk = false };
        Expect(2, TargetReason.IsClose, rules, Foe(1, 15), Foe(2));
        Expect(1, TargetReason.StaysOnIt, rules, Foe(1, 15), Foe(2, 9));
        Expect(1, TargetReason.StaysOnIt, rules with { CanWalk = true }, Foe(1, 15), Foe(2));
    }

    [Fact]
    public void When_somebody_else_chooses_it_does_as_told()
    {
        var rules = Melee with { Mode = DPSRotationMode.Manual };
        Expect(1, TargetReason.Chosen, rules with { Chosen = 1, HasSelection = true }, Foe(1, 20, Aim.Nobody, kind: 9) with { IsFighting = false }, Foe(2));
        // Somebody friendly is selected.
        Expect(null, TargetReason.Nothing, rules with { HasSelection = true }, Foe(2));
        Expect(2, TargetReason.FightsBack, rules, Foe(1) with { IsFighting = false, Aim = Aim.Nobody }, Foe(2, 5), Foe(3, 1, Aim.Stranger));
        Expect(null, TargetReason.Nothing, rules with { FightsBack = false }, Foe(2));
    }

    [Theory]
    [InlineData(DPSRotationMode.Highest_Max, 3)]
    [InlineData(DPSRotationMode.Lowest_Max, 1)]
    [InlineData(DPSRotationMode.Highest_Current, 2)]
    [InlineData(DPSRotationMode.Lowest_Current, 1)]
    [InlineData(DPSRotationMode.Nearest, 2)]
    [InlineData(DPSRotationMode.Furthest, 3)]
    [InlineData(DPSRotationMode.Tank_Target, 3)]
    public void The_simple_rules_still_work(DPSRotationMode mode, int expected) => Assert.Equal((ulong)expected, TargetPicker.Pick(
    [
        new(1) { Distance = 5, Health = 100, MaxHealth = 100 },
        new(2) { Distance = 1, Health = 900, MaxHealth = 1000 },
        new(3) { Distance = 9, Health = 500, MaxHealth = 5000 },
    ], Melee with { Mode = mode, TargetOfTank = 3 }).Id);

    [Fact]
    public void Simple_rules_dont_change_between_equal_enemies() =>
        Expect(2, TargetReason.Rule, Melee with { Mode = DPSRotationMode.Highest_Max, Current = 2 }, Foe(1), Foe(2), Foe(3));

    [Fact]
    public void What_the_player_selects_is_told_from_what_was_selected_here()
    {
        var selection = new Selection();
        selection.Update(5);
        Assert.Equal(5ul, selection.Chosen);
        selection.SetHere(6);
        selection.Update(6);
        Assert.Null(selection.Chosen);
        selection.Update(7);
        Assert.Equal(7ul, selection.Chosen);
        // It stays the choice of the player.
        selection.Update(7);
        Assert.Equal(7ul, selection.Chosen);
        selection.Update(null);
        Assert.Null(selection.Chosen);
    }

    [Fact]
    public void Raising_goes_by_who_is_needed_most() =>
        Assert.Equal([0, 1, 2, 3], [RaiseOrder.Of(true, false, true), RaiseOrder.Of(false, true, false), RaiseOrder.Of(false, false, true), RaiseOrder.Of(false, false, false)]);
}
