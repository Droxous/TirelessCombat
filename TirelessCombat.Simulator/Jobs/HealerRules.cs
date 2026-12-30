using TirelessCombat.Core.Jobs;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>What all healers have in common.</summary>
public abstract class HealerRules(SkillFact[] facts) : JobRules(facts)
{
    /// <summary>They stand far away and don't hit with the weapon.</summary>
    public override double AutoRange => 25;

    public override double AutoDelay => 3;

    public override double AutoPotency => 0;

    public override double Buffs(World w) => 1;

    public override double CastOf(World w, uint skill) => w.Has(Role.HasSwiftcast) ? 0 : base.CastOf(w, skill) * this.Haste(w);

    public sealed override void Apply(World w, uint skill, Dummy? target)
    {
        if (this.FactOf(skill) is { Cast: > 0 })
            w.Take(Role.HasSwiftcast);
        switch (skill)
        {
            case Role.LucidDreaming:
                w.Give(Role.HasLucidDreaming, 21);
                break;
            case Role.Swiftcast:
                w.Give(Role.HasSwiftcast, 10);
                break;
            default:
                this.ApplyJob(w, skill, target);
                break;
        }
    }

    protected abstract void ApplyJob(World w, uint skill, Dummy? target);
}
