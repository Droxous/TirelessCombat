using TirelessCombat.Core.Jobs;

namespace TirelessCombat.Core.Tests;

public class DefenceTest
{
    private static readonly Threat Calm = new() { Health = 1, Attackers = 1, BigHitIn = float.PositiveInfinity, HitForAllIn = float.PositiveInfinity };
    private static readonly Threat Pull = Calm with { Health = 0.8f, Loss = 0.05f, Attackers = 4 };

    private readonly FakeBattle b = new();

    private uint Next(Threat threat) => new Paladin().Defend(this.b, threat).Skill;

    [Fact]
    public void One_strong_skill_after_the_other()
    {
        Assert.Equal(Paladin.Sentinel, this.Next(Pull));
        this.b.Effects[Paladin.HasSentinel] = 12;
        this.b.Waits[Paladin.Sentinel] = 117;
        // The next strong one waits. Only the small one goes with it.
        this.b.Oath = 100;
        Assert.Equal(Paladin.Sheltron, this.Next(Pull));
        this.b.Effects[Paladin.HasSheltron] = 5;
        Assert.Equal(0u, this.Next(Pull));
        this.b.Effects.Clear();
        this.b.Oath = 0;
        Assert.Equal(Role.Rampart, this.Next(Pull));
    }

    [Fact]
    public void Nothing_is_wasted()
    {
        Assert.Equal(0u, this.Next(Calm));
        Assert.Equal(0u, this.Next(Calm with { Loss = 0.01f }));
        // They are almost dead.
        this.b.FightLeft = 3;
        Assert.Equal(0u, this.Next(Pull));
        // The pull is still being gathered.
        (this.b.FightLeft, this.b.IsMoving, this.b.FightTime) = (60, true, 5);
        Assert.Equal(0u, this.Next(Pull));
        Assert.NotEqual(0u, this.Next(Pull with { Health = 0.5f }));
    }

    [Fact]
    public void Hallowed_ground_is_the_last_way()
    {
        Assert.NotEqual(Paladin.HallowedGround, this.Next(Pull with { Health = 0.5f }));
        Assert.Equal(Paladin.HallowedGround, this.Next(Pull with { Health = 0.15f }));
        // It can't wait for a gap between two attacks.
        this.b.TurnLeft = 0;
        Assert.Equal(Paladin.HallowedGround, this.Next(Pull with { Health = 0.15f }));
        this.b.TurnLeft = 2;
        this.b.Effects[Paladin.HasHallowedGround] = 9;
        this.b.Waits[Paladin.HallowedGround] = 419;
        Assert.Equal(0u, this.Next(Pull with { Health = 0.15f }));
    }

    [Fact]
    public void It_is_ready_for_what_is_coming()
    {
        Assert.Equal(Paladin.Sentinel, this.Next(Calm with { BigHitIn = 2 }));
        Assert.Equal(0u, this.Next(Calm with { BigHitIn = 20 }));
        Assert.Equal(Paladin.DivineVeil, this.Next(Calm with { HitForAllIn = 4 }));
    }

    [Fact]
    public void It_protects_who_is_attacked()
    {
        uint Help(float health, bool isAttacked, bool hasHealer = false, bool reaches = true) =>
            new Paladin().Protect(this.b, Calm, [new Ally(7, health, isAttacked)], hasHealer, (_, _) => reaches).Choice.Skill;

        this.b.Oath = 50;
        Assert.Equal(0u, Help(0.9f, true));
        Assert.Equal(0u, Help(0.3f, false));
        Assert.Equal(Paladin.Intervention, Help(0.6f, true));
        Assert.Equal(Paladin.Cover, Help(0.3f, true));
        this.b.Oath = 0;
        Assert.Equal(Paladin.Clemency, Help(0.3f, true));
        Assert.Equal(0u, Help(0.3f, true, hasHealer: true));
        Assert.Equal(0u, Help(0.3f, true, reaches: false));
        this.b.IsMoving = true;
        Assert.Equal(0u, Help(0.3f, true));
    }

    [Fact]
    public void It_heals_itself_when_nobody_else_does()
    {
        var danger = Calm with { Health = 0.3f, Loss = 0.03f };
        Assert.Equal(new Help(new Choice(Paladin.Clemency, "Nobody else heals you"), 0), new Paladin().Protect(this.b, danger, [], false, (_, _) => true));
        Assert.Equal(Help.None, new Paladin().Protect(this.b, danger, [], true, (_, _) => true));
    }

    [Fact]
    public void A_dragoon_gives_its_damage_over_time_to_the_second_enemy()
    {
        this.b.Combo = Dragoon.Disembowel;
        this.b.TurnLeft = 0;
        this.b.Effects[Dragoon.HasChaosThrust] = 20;
        Assert.Equal(0u, new Dragoon().Next(this.b, Aimed.Single).Spreads);
        this.b.HasSecond = true;
        var next = new Dragoon().Next(this.b, Aimed.Single);
        Assert.Equal((Dragoon.ChaosThrust, Dragoon.HasChaosThrust), (next.Skill, next.Spreads));
    }

    /// <summary>A fight at level 60 in which everything is ready.</summary>
    private sealed class FakeBattle : IBattle
    {
        public readonly Dictionary<uint, float> Effects = [];
        public readonly Dictionary<uint, float> Waits = [];
        public int Oath;
        public bool HasSecond;

        public int Level => 62;
        public bool InFight => true;
        public bool Knows(uint skill) => Paladin.Facts.Concat(Dragoon.Facts).Any(x => x.Id == skill && x.Level <= this.Level);
        public uint Now(uint skill) => skill;
        public float Wait(uint skill) => this.Waits.GetValueOrDefault(skill);
        public float WaitForAll(uint skill) => this.Wait(skill);
        public int Charges(uint skill) => this.Wait(skill) > 0 ? 0 : 1;
        public float TurnLeft { get; set; } = 2;
        public float Turn => 2.5f;
        public float Locked => 0;
        public int Woven => 0;
        public int MaxWoven => 2;
        public bool HasWoven(uint skill) => false;
        public uint Combo { get; set; }
        public float Mine(uint status) => this.Effects.GetValueOrDefault(status);
        public int Stacks(uint status) => 0;
        public float OnTarget(uint status) => this.Effects.GetValueOrDefault(status);
        public float Count(Gauge gauge) => gauge == Gauge.Oath ? this.Oath : 0;
        public int Mana => 10000;
        public int ManaFor(uint skill) => 1000;
        public bool HasTarget => true;
        public bool InReach(uint skill) => true;
        public int Hits(uint skill) => 4;
        public bool IsMoving { get; set; }
        public float FightTime { get; set; } = 30;
        public float TargetLife => 60;
        public float FightLeft { get; set; } = 60;
        public bool CanSpread(uint skill, uint status, float life) => this.HasSecond;
    }
}
