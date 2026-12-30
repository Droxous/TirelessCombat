namespace TirelessCombat.Core.Jobs;

/// <summary>A battle that is seen a little differently. Whatever isn't changed comes from the one below.</summary>
public abstract class BattleView(IBattle battle) : IBattle
{
    protected IBattle Under => battle;

    public virtual int Level => battle.Level;

    public virtual bool InFight => battle.InFight;

    public virtual bool Knows(uint skill) => battle.Knows(skill);

    public virtual uint Now(uint skill) => battle.Now(skill);

    public virtual float Wait(uint skill) => battle.Wait(skill);

    public virtual float WaitForAll(uint skill) => battle.WaitForAll(skill);

    public virtual int Charges(uint skill) => battle.Charges(skill);

    public virtual float TurnLeft => battle.TurnLeft;

    public virtual float Turn => battle.Turn;

    public virtual float Locked => battle.Locked;

    public virtual int Woven => battle.Woven;

    public virtual int MaxWoven => battle.MaxWoven;

    public virtual bool HasWoven(uint skill) => battle.HasWoven(skill);

    public virtual uint Combo => battle.Combo;

    public virtual float Mine(uint status) => battle.Mine(status);

    public virtual int Stacks(uint status) => battle.Stacks(status);

    public virtual float OnTarget(uint status) => battle.OnTarget(status);

    public virtual float Count(Gauge gauge) => battle.Count(gauge);

    public virtual int Mana => battle.Mana;

    public virtual int ManaFor(uint skill) => battle.ManaFor(skill);

    public virtual bool HasTarget => battle.HasTarget;

    public virtual bool InReach(uint skill) => battle.InReach(skill);

    public virtual int Hits(uint skill) => battle.Hits(skill);

    public virtual bool IsMoving => battle.IsMoving;

    public virtual float FightTime => battle.FightTime;

    public virtual float TargetLife => battle.TargetLife;

    public virtual float FightLeft => battle.FightLeft;

    public virtual bool CanSpread(uint skill, uint status, float life) => battle.CanSpread(skill, status, life);
}
