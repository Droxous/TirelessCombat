using TirelessCombat.Core;

namespace TirelessCombat.Core.Tests;

public class ControlOptionsTest
{
    // Another plugin has its own enum with the same numbers.
    private enum Theirs { Manual = 0, LowestCurrent = 4, Wrong = 99 }

    [Theory]
    [InlineData(AutoRotationConfigOption.InCombatOnly, 0)]
    [InlineData(AutoRotationConfigOption.DPSRotationMode, 1)]
    [InlineData(AutoRotationConfigOption.HealerRotationMode, 2)]
    [InlineData(AutoRotationConfigOption.AutoRez, 9)]
    [InlineData(AutoRotationConfigOption.IncludeNPCs, 12)]
    [InlineData(AutoRotationConfigOption.OnlyAttackInCombat, 13)]
    [InlineData(AutoRotationConfigOption.AutoRezDPSJobsHealersOnly, 18)]
    [InlineData(AutoRotationConfigOption.IncludeShields, 25)]
    public void The_numbers_never_change(AutoRotationConfigOption option, int number) => Assert.Equal(number, (int)option);

    [Fact]
    public void Every_option_is_taken()
    {
        foreach (var option in Enum.GetValues<AutoRotationConfigOption>())
        {
            Assert.Equal(SetResult.Okay, ControlOptions.Read((int)option, 1, out var known, out var number));
            Assert.Equal(option, known);
            Assert.Equal(1, number);
        }
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(1L, 4L)]
    [InlineData((byte)1, "4")]
    [InlineData(1, Theirs.LowestCurrent)]
    public void Numbers_come_in_many_kinds(object option, object value)
    {
        Assert.Equal(SetResult.Okay, ControlOptions.Read(option, value, out var known, out var number));
        Assert.Equal(DPSRotationMode.Lowest_Current, ControlOptions.ToValue(known, number));
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    [InlineData(1, 1)]
    [InlineData(7, 1)]
    public void Yes_or_no(object value, int expected)
    {
        Assert.Equal(SetResult.Okay, ControlOptions.Read(0, value, out var known, out var number));
        Assert.Equal(expected, number);
        Assert.Equal(expected == 1, ControlOptions.ToValue(known, number));
    }

    [Theory]
    [InlineData(26)]
    [InlineData(-1)]
    [InlineData("what")]
    [InlineData(null)]
    public void Unknown_options_are_refused(object? option) => Assert.Equal(SetResult.InvalidConfiguration, ControlOptions.Read(option, 1, out _, out _));

    [Theory]
    [InlineData(1, Theirs.Wrong)]
    [InlineData(2, 3)]
    [InlineData(5, "many")]
    [InlineData(5, null)]
    public void Wrong_values_are_refused(object option, object? value) => Assert.Equal(SetResult.InvalidValue, ControlOptions.Read(option, value, out _, out _));

    [Fact]
    public void The_hint_keeps_its_order() => Assert.Equal(
        [1u, 88u, 2u, 7u, 900u, 3u, 1u],
        new PositionalHint { Direction = PositionalDirection.Rear, ActionId = 88, GcdsUntil = 2, TargetObjectId = 7, ExpiresInMs = 900, CurrentAngle = 3, IsSatisfied = true }.ToNumbers());
}
