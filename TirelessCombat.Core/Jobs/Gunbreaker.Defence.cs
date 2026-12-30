using static TirelessCombat.Core.Jobs.Role;

namespace TirelessCombat.Core.Jobs;

public sealed partial class Gunbreaker
{
    private static readonly Protection[] Low = Guards(Nebula, HasNebula, 0.3f, HeartOfStone, HasHeartOfStone, 7);

    private static readonly Protection[] Middle = Guards(Nebula, HasNebula, 0.3f, HeartOfCorundum, HasHeartOfCorundum, 8);

    private static readonly Protection[] High = Guards(GreatNebula, HasGreatNebula, 0.4f, HeartOfCorundum, HasHeartOfCorundum, 8);

    public Choice Defend(IBattle b, Threat threat) =>
        Defence.Next(b, threat, b.Now(Nebula) == GreatNebula ? High : b.Now(HeartOfStone) == HeartOfCorundum ? Middle : Low);

    public Help Protect(IBattle b, Threat threat, IReadOnlyList<Ally> allies, bool hasHealer, Func<uint, ulong, bool> mayUse)
    {
        if (!b.Fits())
            return Help.None;
        var worst = allies.Where(x => x.IsAttacked).OrderBy(x => x.Health).FirstOrDefault();
        if (worst.Id != 0 && worst.Health < 0.7f && threat.Health > worst.Health)
        {
            var heart = b.Now(HeartOfStone);
            if (b.IsReady(heart) && mayUse(heart, worst.Id))
                return new(new(heart, "An ally is in trouble"), worst.Id);
            if (b.IsReady(Aurora) && mayUse(Aurora, worst.Id))
                return new(new(Aurora, "An ally is in trouble"), worst.Id);
        }

        if (b.IsReady(HeartOfLight) && allies.Count(x => x.Health < 0.7f) >= 2)
            return new(new(HeartOfLight, "Several allies are hurt"), 0);
        return Help.None;
    }

    private static Protection[] Guards(uint nebula, uint hasNebula, float strength, uint heart, uint hasHeart, float length) =>
    [
        new(Superbolide, HasSuperbolide, Guarding.Invulnerable, 1, 10),
        new(nebula, hasNebula, Guarding.Strong, strength, 15),
        new(Rampart, HasRampart, Guarding.Strong, 0.2f, 20),
        // It slows everybody who hits, so it is for many.
        new(ArmsLength, HasArmsLength, Guarding.Strong, 0.17f, 15, Enemies: 3),
        new(Camouflage, HasCamouflage, Guarding.Strong, 0.17f, 20),
        new(heart, hasHeart, Guarding.Small, 0.15f, length, IsFree: true),
        new(Aurora, HasAurora, Guarding.Heal, 0, 18, Below: 0.75f),
        new(Reprisal, HasReprisal, Guarding.Small, 0.1f, 10, IsOnEnemy: true, Enemies: 2),
        new(HeartOfLight, HasHeartOfLight, Guarding.ForAll, 0.1f, 15),
        new(Reprisal, HasReprisal, Guarding.ForAll, 0.1f, 10, IsOnEnemy: true),
    ];
}
