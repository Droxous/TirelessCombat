using TirelessCombat.Core;

namespace TirelessCombat.Core.Tests;

public class SafetyTest
{
    private static OtherPlugin Plugin(string name, bool isLoaded = true) => new(name, name, isLoaded);

    [Fact]
    public void It_only_presses_when_nothing_speaks_against_it()
    {
        for (var i = 0; i < 16; i++)
        {
            var (on, players, other, boss) = ((i & 1) != 0, (i & 2) != 0, (i & 4) != 0, (i & 8) != 0);
            Assert.Equal(on && !players && !other && !boss, Safety.Check(on, players, other, boss) == HoldReason.None);
        }
    }

    [Fact]
    public void Other_players_come_first() => Assert.Equal(HoldReason.OtherPlayers, Safety.Check(true, true, true, true));

    [Theory]
    [InlineData("WrathCombo")]
    [InlineData("RotationSolver")]
    [InlineData("RotationSolverReborn")]
    [InlineData("rotationsolver")]
    public void Another_fighter_is_found_only_while_it_runs(string name)
    {
        Assert.Equal(name, Rivals.RunningFighter([Plugin("TirelessBoss"), Plugin(name)])?.InternalName);
        Assert.Null(Rivals.RunningFighter([Plugin(name, false)]));
    }

    [Fact]
    public void Our_own_plugins_are_no_rivals() =>
        Assert.Null(Rivals.RunningFighter([Plugin("TirelessCombat"), Plugin("TirelessBoss"), Plugin("TirelessDuty"), Plugin("Tireless")]));

    [Fact]
    public void The_old_names_belong_to_Wrath_Combo_while_it_is_installed()
    {
        Assert.Equal(OldNames.Answer, Rivals.ForOldNames([Plugin("TirelessDuty")]));
        Assert.Equal(OldNames.TakeOff, Rivals.ForOldNames([Plugin("WrathCombo", false)]));
        Assert.Equal(OldNames.LeaveAlone, Rivals.ForOldNames([Plugin("WrathCombo")]));
        Assert.Equal(OldNames.LeaveAlone, Rivals.ForOldNames([Plugin("WrathCombo", false), Plugin("WrathCombo")]));
    }
}

public class BossPartnerTest
{
    private sealed class Calls : IBossCalls
    {
        public bool? Answer { get; set; } = true;
        public int Asked { get; private set; }
        public int GivenBack { get; private set; }

        public bool? TakeOver(string owner)
        {
            this.Asked++;
            return this.Answer;
        }

        public void GiveBack(string owner) => this.GivenBack++;
    }

    private readonly Calls calls = new();
    private readonly BossPartner partner;
    private readonly DateTime start = new(2026, 1, 1);

    public BossPartnerTest() => this.partner = new BossPartner(this.calls);

    [Fact]
    public void It_is_told_again_well_before_it_forgets()
    {
        for (var ms = 0; ms <= 3000; ms += 10)
            this.partner.Update(true, this.start.AddMilliseconds(ms));
        Assert.Equal(4, this.calls.Asked);
        Assert.Equal(Partnership.Agreed, this.partner.State);
    }

    [Fact]
    public void Control_is_given_back_once()
    {
        this.partner.Update(true, this.start);
        this.partner.Update(false, this.start.AddSeconds(1));
        this.partner.Update(false, this.start.AddSeconds(2));
        this.partner.Stop();
        Assert.Equal(1, this.calls.GivenBack);
        Assert.Equal(Partnership.None, this.partner.State);
    }

    [Theory]
    [InlineData(false, Partnership.Refused)]
    [InlineData(null, Partnership.None)]
    public void Without_a_yes_nothing_is_given_back(bool? answer, Partnership expected)
    {
        this.calls.Answer = answer;
        this.partner.Update(true, this.start);
        Assert.Equal(expected, this.partner.State);
        this.partner.Stop();
        Assert.Equal(0, this.calls.GivenBack);
    }

    [Fact]
    public void A_partner_that_starts_later_is_found()
    {
        this.calls.Answer = null;
        this.partner.Update(true, this.start);
        this.calls.Answer = true;
        this.partner.Update(true, this.start.AddSeconds(1));
        Assert.Equal(Partnership.Agreed, this.partner.State);
    }

    [Fact]
    public void Fighting_again_asks_at_once()
    {
        this.partner.Update(true, this.start);
        this.partner.Update(false, this.start.AddMilliseconds(100));
        this.partner.Update(true, this.start.AddMilliseconds(200));
        Assert.Equal(Partnership.Agreed, this.partner.State);
    }
}
