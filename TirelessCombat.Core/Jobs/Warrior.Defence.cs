using static TirelessCombat.Core.Jobs.Role;

namespace TirelessCombat.Core.Jobs;

public sealed partial class Warrior
{
    private static readonly Protection[] Low = Guards(Vengeance, HasVengeance, 0.3f, RawIntuition, HasRawIntuition, 6);

    private static readonly Protection[] Middle = Guards(Vengeance, HasVengeance, 0.3f, Bloodwhetting, HasBloodwhetting, 8);

    private static readonly Protection[] High = Guards(Damnation, HasDamnation, 0.4f, Bloodwhetting, HasBloodwhetting, 8);

    public Choice Defend(IBattle b, Threat threat) =>
        Defence.Next(b, threat, b.Now(Vengeance) == Damnation ? High : b.Now(RawIntuition) == Bloodwhetting ? Middle : Low);

    public Help Protect(IBattle b, Threat threat, IReadOnlyList<Ally> allies, bool hasHealer, Func<uint, ulong, bool> mayUse)
    {
        if (!b.Fits())
            return Help.None;
        var worst = allies.Where(x => x.IsAttacked).OrderBy(x => x.Health).FirstOrDefault();
        // What it heals comes from the own hits, so there has to be somebody to hit.
        if (worst.Id != 0 && worst.Health < 0.7f && threat.Health > worst.Health && b.IsReady(NascentFlash) && b.InReach(HeavySwing) && mayUse(NascentFlash, worst.Id))
            return new(new(NascentFlash, "An ally is in trouble"), worst.Id);
        if (b.IsReady(ShakeItOff) && allies.Count(x => x.Health < 0.7f) >= 2)
            return new(new(ShakeItOff, "Several allies are hurt"), 0);
        return Help.None;
    }

    private static Protection[] Guards(uint vengeance, uint hasVengeance, float strength, uint intuition, uint hasIntuition, float length) =>
    [
        new(Holmgang, HasHolmgang, Guarding.Invulnerable, 1, 10),
        new(vengeance, hasVengeance, Guarding.Strong, strength, 15),
        new(Rampart, HasRampart, Guarding.Strong, 0.2f, 20),
        // It slows everybody who hits, so it is for many.
        new(ArmsLength, HasArmsLength, Guarding.Strong, 0.17f, 15, Enemies: 3),
        // It heals with every hit, so it is wasted on somebody who is healthy.
        new(intuition, hasIntuition, Guarding.Small, 0.1f, length, IsFree: true, Below: 0.85f),
        new(ThrillOfBattle, HasThrillOfBattle, Guarding.Heal, 0.17f, 10, Below: 0.5f),
        new(Equilibrium, HasEquilibrium, Guarding.Heal, 0, 15, Below: 0.6f),
        new(Reprisal, HasReprisal, Guarding.Small, 0.1f, 10, IsOnEnemy: true, Enemies: 2),
        new(ShakeItOff, HasShakeItOff, Guarding.ForAll, 0.1f, 30),
        new(Reprisal, HasReprisal, Guarding.ForAll, 0.1f, 10, IsOnEnemy: true),
    ];
}
