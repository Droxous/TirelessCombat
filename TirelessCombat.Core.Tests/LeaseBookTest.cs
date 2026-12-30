using TirelessCombat.Core;

namespace TirelessCombat.Core.Tests;

public class LeaseBookTest
{
    private sealed class Host : ILeaseHost
    {
        public DateTime Now { get; set; } = new(2026, 1, 1, 12, 0, 0);
        public HashSet<string> Loaded { get; } = ["TirelessDuty", "Tireless", "AutoDuty"];
        public List<(string Name, CancellationReason Reason)> Told { get; } = [];
        public bool IsLoaded(string internalName) => this.Loaded.Contains(internalName);
        public void Notify(Lease lease, CancellationReason reason, string info) => this.Told.Add((lease.InternalName, reason));
    }

    private readonly Host host = new();
    private readonly LeaseBook book;

    public LeaseBookTest() => this.book = new LeaseBook(this.host);

    private Guid Register(string name) => this.book.Register(name, name)!.Id;

    [Fact]
    public void Nobody_decides_at_first()
    {
        Assert.Null(this.book.State);
        Assert.Null(this.book.Option(AutoRotationConfigOption.InCombatOnly));
        Assert.Null(this.book.Combo(1));
    }

    [Fact]
    public void An_unknown_number_is_refused_everywhere()
    {
        var id = Guid.NewGuid();
        Assert.Equal(SetResult.InvalidLease, this.book.SetState(id, true));
        Assert.Equal(SetResult.InvalidLease, this.book.SetOption(id, 0, true));
        Assert.Equal(SetResult.InvalidLease, this.book.WantJobReady(id));
        Assert.Equal(SetResult.InvalidLease, this.book.SetCombo(id, 1, true, true));
        Assert.Equal(SetResult.InvalidLease, this.book.SetComboOption(id, 1, true));
        Assert.False(this.book.Release(id));
        Assert.False(this.book.Revoke(id));
    }

    [Fact]
    public void Options_may_come_before_the_state()
    {
        var id = this.Register("TirelessDuty");
        Assert.Equal(SetResult.Okay, this.book.SetOption(id, 0, false));
        Assert.Equal(SetResult.Okay, this.book.SetState(id, true));
        Assert.True(this.book.State);
        Assert.Equal(0, this.book.Option(AutoRotationConfigOption.InCombatOnly));
    }

    [Fact]
    public void The_same_wish_twice_changes_nothing()
    {
        var id = this.Register("TirelessDuty");
        this.book.SetState(id, true);
        this.book.SetOption(id, 5, 60);
        var version = this.book.Version;
        Assert.Equal(SetResult.Duplicate, this.book.SetState(id, true));
        Assert.Equal(SetResult.Duplicate, this.book.SetOption(id, 5, 60));
        Assert.Equal(version, this.book.Version);
    }

    [Fact]
    public void The_newest_wish_wins_even_in_the_same_moment()
    {
        var first = this.Register("TirelessDuty");
        var second = this.Register("AutoDuty");
        this.book.SetState(first, true);
        this.book.SetState(second, false);
        Assert.False(this.book.State);
        this.book.Release(second);
        Assert.True(this.book.State);
    }

    [Fact]
    public void Registering_again_gives_the_same_control()
    {
        var id = this.Register("TirelessDuty");
        Assert.Equal(id, this.Register("TirelessDuty"));
        Assert.Single(this.book.Leases);
        Assert.NotEqual(id, this.book.Register("TirelessDuty", "Another part")!.Id);
    }

    [Fact]
    public void Control_stays_through_a_change_of_the_job()
    {
        var id = this.Register("TirelessDuty");
        this.book.SetState(id, true);
        this.book.WantJobReady(id);
        this.book.MakeReady(id, 22, [(4000, true, true)], [(4001, true)]);
        Assert.True(this.book.IsJobReady(22));
        Assert.Empty(this.book.WaitingFor(22));

        // Now a Paladin.
        Assert.Equal(id, Assert.Single(this.book.WaitingFor(19)).Id);
        this.book.MakeReady(id, 19, [(11000, true, true)], []);
        Assert.True(this.book.State);
        Assert.Equal((true, true), this.book.Combo(11000));
        Assert.Null(this.book.Combo(4000));
        Assert.Null(this.book.ComboOption(4001));
        Assert.False(this.book.IsJobReady(22));
        Assert.Empty(this.host.Told);
    }

    [Fact]
    public void What_a_plugin_set_itself_survives_the_job()
    {
        var id = this.Register("TirelessDuty");
        this.book.SetCombo(id, 4000, false, false);
        this.book.WantJobReady(id);
        this.book.MakeReady(id, 22, [(4000, true, true)], []);
        Assert.Equal((false, false), this.book.Combo(4000));
        this.book.MakeReady(id, 19, [], []);
        Assert.Equal((false, false), this.book.Combo(4000));
    }

    [Fact]
    public void Simple_and_detailed_are_never_on_together()
    {
        var id = this.Register("TirelessDuty");
        this.book.SetCombo(id, 1, true, true, opposite: 2);
        this.book.SetCombo(id, 2, true, true, opposite: 1);
        Assert.Equal((false, false), this.book.Combo(1));
        Assert.Equal((true, true), this.book.Combo(2));
    }

    [Fact]
    public void A_plugin_that_stops_or_crashes_loses_control()
    {
        var id = this.Register("TirelessDuty");
        this.Register("Tireless");
        this.book.SetState(id, true);
        Assert.False(this.book.DropUnloaded());
        this.host.Loaded.Remove("TirelessDuty");
        Assert.True(this.book.DropUnloaded());
        Assert.Null(this.book.State);
        Assert.Equal(("TirelessDuty", CancellationReason.LeaseePluginDisabled), Assert.Single(this.host.Told));
        Assert.Equal(SetResult.InvalidLease, this.book.SetState(id, true));
    }

    [Fact]
    public void A_plugin_that_was_loaded_again_starts_fresh()
    {
        var id = this.Register("TirelessDuty");
        this.book.SetState(id, true);
        this.book.DropPlugin("TirelessDuty");
        Assert.Null(this.book.State);
        Assert.NotEqual(id, this.Register("TirelessDuty"));
    }

    [Fact]
    public void Control_taken_back_by_the_player_stays_away_for_a_while()
    {
        var id = this.Register("TirelessDuty");
        this.book.SetState(id, true);
        this.book.RevokeAll();
        Assert.Null(this.book.State);
        Assert.Equal(SetResult.InvalidLease, this.book.SetState(id, true));
        Assert.Null(this.book.Register("TirelessDuty", "TirelessDuty"));
        Assert.NotNull(this.book.Register("Tireless", "Tireless"));
        this.host.Now += LeaseBook.RevokedFor;
        Assert.NotNull(this.book.Register("TirelessDuty", "TirelessDuty"));
        Assert.Equal(("TirelessDuty", CancellationReason.WrathUserManuallyCancelled), Assert.Single(this.host.Told));
    }

    [Fact]
    public void Everybody_is_told_when_this_plugin_ends()
    {
        this.Register("TirelessDuty");
        this.Register("Tireless");
        this.book.Close();
        Assert.Empty(this.book.Leases);
        Assert.Equal(2, this.host.Told.Count(x => x.Reason == CancellationReason.WrathPluginDisabled));
    }

    [Fact]
    public void Giving_back_ends_everything_at_once()
    {
        var id = this.Register("TirelessDuty");
        this.book.SetState(id, true);
        this.book.WantJobReady(id);
        this.book.MakeReady(id, 22, [(4000, true, true)], []);
        Assert.True(this.book.Release(id));
        Assert.Null(this.book.State);
        Assert.Null(this.book.Combo(4000));
        Assert.Empty(this.book.WaitingFor(19));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void A_plugin_without_a_name_gets_nothing(string name) => Assert.Null(this.book.Register(name, "x"));
}
