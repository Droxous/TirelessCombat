using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Role;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>What all tanks share.</summary>
public abstract class TankRules(SkillFact[] facts) : JobRules(facts)
{
    /// <summary>What a cure potency of 100 brings back, as a part of all health. A guess, the same for both sides.</summary>
    private const double CureStrength = 0.015;

    public sealed override double Defence(World w) => (w.Has(HasRampart) ? 0.8 : 1) * this.Guarded(w);

    /// <summary>Which part of a hit gets through the skills of the job.</summary>
    protected abstract double Guarded(World w);

    public override double Weakened(World w, Dummy enemy) => enemy.Effects.GetValueOrDefault(HasReprisal) > w.Now ? 0.9 : 1;

    public override bool Slows(World w) => w.Has(HasArmsLength);

    protected static double Cured(double potency) => potency / 100 * CureStrength;

    /// <summary>More health at most, and that much more of it at once.</summary>
    protected static void GrowHealth(World w) => w.HealthShare = (w.HealthShare + 0.2) / 1.2;

    protected static void ApplyRole(World w, uint skill)
    {
        switch (skill)
        {
            case Rampart:
                w.Give(HasRampart, 20);
                break;
            case ArmsLength:
                w.Give(HasArmsLength, 15);
                break;
            case Reprisal:
                foreach (var enemy in w.HitBy(skill, null))
                    enemy.Effects[HasReprisal] = w.Now + (w.Level >= 98 ? 15 : 10);
                break;
        }
    }
}
