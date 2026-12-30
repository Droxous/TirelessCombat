using static TirelessCombat.Core.Jobs.Role;

namespace TirelessCombat.Core.Jobs;

public sealed partial class DarkKnight
{
    private static readonly Protection[] Low = Guards(ShadowWall, HasShadowWall, 0.3f);

    private static readonly Protection[] High = Guards(ShadowedVigil, HasShadowedVigil, 0.4f);

    public Choice Defend(IBattle b, Threat threat) =>
        b.Mine(HasWalkingDead) > 0 ? Choice.None : Defence.Next(b, threat, b.Now(ShadowWall) == ShadowedVigil ? High : Low);

    public Help Protect(IBattle b, Threat threat, IReadOnlyList<Ally> allies, bool hasHealer, Func<uint, ulong, bool> mayUse)
    {
        if (!b.Fits())
            return Help.None;
        var worst = allies.Where(x => x.IsAttacked).OrderBy(x => x.Health).FirstOrDefault();
        if (worst.Id != 0 && worst.Health < 0.7f && threat.Health > worst.Health)
        {
            if (b.IsReady(TheBlackestNight) && b.Mana >= EdgeCost && mayUse(TheBlackestNight, worst.Id))
                return new(new(TheBlackestNight, "An ally is in trouble"), worst.Id);
            if (b.IsReady(Oblation) && mayUse(Oblation, worst.Id))
                return new(new(Oblation, "An ally is in trouble"), worst.Id);
        }

        if (b.IsReady(DarkMissionary) && allies.Count(x => x.Health < 0.7f) >= 2)
            return new(new(DarkMissionary, "Several allies are hurt"), 0);
        return Help.None;
    }

    private static Protection[] Guards(uint wall, uint hasWall, float strength) =>
    [
        new(LivingDead, HasLivingDead, Guarding.Invulnerable, 1, 10),
        new(wall, hasWall, Guarding.Strong, strength, 15),
        new(Rampart, HasRampart, Guarding.Strong, 0.2f, 20),
        // It slows everybody who hits, so it is for many.
        new(ArmsLength, HasArmsLength, Guarding.Strong, 0.17f, 15, Enemies: 3),
        // Its mana comes back only if the barrier breaks, so it needs somebody who hits hard enough.
        new(TheBlackestNight, HasBlackestNight, Guarding.Small, 0.25f, 7, IsFree: true, Loss: 0.045f, If: b => b.Mana >= EdgeCost && b.Count(Gauge.DarkArts) <= 0),
        new(DarkMind, HasDarkMind, Guarding.Small, 0.1f, 10),
        new(Oblation, HasOblation, Guarding.Small, 0.1f, 10),
        new(Reprisal, HasReprisal, Guarding.Small, 0.1f, 10, IsOnEnemy: true, Enemies: 2),
        new(DarkMissionary, HasDarkMissionary, Guarding.ForAll, 0.1f, 15),
        new(Reprisal, HasReprisal, Guarding.ForAll, 0.1f, 10, IsOnEnemy: true),
    ];
}
