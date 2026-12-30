using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;
using TirelessCombat.Simulator.Jobs;

namespace TirelessCombat.Simulator;

/// <summary>Shows the simulated world to our rotations, just as the plugin shows them the game.</summary>
public sealed class SimBattle(World w) : IBattle
{
    public readonly LifeWatch Lives = new();

    public int Level => w.Level;

    public bool Knows(uint skill) => w.Knows(skill);

    public uint Now(uint skill) => w.Rules.Now(w, skill);

    public float Wait(uint skill) => (float)w.Wait(skill);

    public float WaitForAll(uint skill) => (float)w.WaitForAll(skill);

    public int Charges(uint skill) => w.Charges(skill);

    public float TurnLeft => (float)w.TurnLeft;

    public float Turn => 2.5f;

    public float Locked => (float)w.Locked;

    public int Woven => w.Woven.Count;

    public int MaxWoven => 2;

    public bool HasWoven(uint skill) => w.Woven.Contains(skill);

    public uint Combo => w.Combo;

    public float Mine(uint status) => (float)w.Left(status);

    public int Stacks(uint status) => w.Stacks(status);

    public float OnTarget(uint status) => Left(w.Target, status);

    public float Count(Gauge gauge) => gauge switch
    {
        Gauge.Focus => (w.Rules as DragoonRules)?.Focus ?? 0,
        Gauge.Dragon => (float)Math.Max(0, ((w.Rules as DragoonRules)?.DragonEnd ?? 0) - w.Now),
        Gauge.Oath => (w.Rules as PaladinRules)?.Oath ?? 0,
        _ => 0,
    };

    public int Mana => w.Mana;

    public int ManaFor(uint skill) => w.Rules.ManaFor(skill);

    public bool HasTarget => w.Target is { IsAlive: true };

    public bool InReach(uint skill) => w.IsInReach(skill, w.Target);

    public int Hits(uint skill) => w.HitBy(skill, w.Target).Count();

    public float FightTime => (float)(w.Now - w.FightStart);

    public bool IsMoving => w.IsMoving;

    public float TargetLife => w.Target is { } target ? this.Lives.LifeOf((ulong)w.Enemies.IndexOf(target)) : float.PositiveInfinity;

    public float FightLeft => this.Lives.FightLeft;

    public bool CanSpread(uint skill, uint status, float life) => this.Spread(skill, status, life) is not null;

    public Dummy? Spread(uint skill, uint status, float life = 0) =>
        w.Alive.FirstOrDefault(x => x != w.Target && w.IsInReach(skill, x) && Left(x, status) <= 0 && this.Lives.LifeOf((ulong)w.Enemies.IndexOf(x)) > life);

    private float Left(Dummy? enemy, uint status) => enemy is null ? 0 : (float)Math.Max(0, enemy.Effects.GetValueOrDefault(status) - w.Now);
}
