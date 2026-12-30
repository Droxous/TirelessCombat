namespace TirelessCombat.Core.Jobs;

public sealed partial class Paladin
{
    public const uint Rampart = 7531, Reprisal = 7535, ArmsLength = 7548, HasRampart = 1191, HasArmsLength = 1209, HasReprisal = 1193;

    /// <summary>The strongest first, as long as all enemies are alive.</summary>
    private static readonly Protection[] Low = Guards(Sentinel, HasSentinel, 0.3f, Sheltron, HasSheltron, 6);

    private static readonly Protection[] Middle = Guards(Sentinel, HasSentinel, 0.3f, HolySheltron, HasHolySheltron, 8);

    private static readonly Protection[] High = Guards(Guardian, HasGuardian, 0.4f, HolySheltron, HasHolySheltron, 8);

    public static Choice Defend(IBattle b, Threat threat) =>
        Defence.Next(b, threat, b.Now(Sentinel) == Guardian ? High : b.Now(Sheltron) == HolySheltron ? Middle : Low);

    /// <summary>Helps those who are attacked. This matters most in story fights, where the fight is lost when one of them dies.</summary>
    /// <param name="allies">Without the character.</param>
    /// <param name="hasHealer">Somebody else heals.</param>
    /// <param name="mayUse">Whether the skill reaches this ally.</param>
    public static Help Protect(IBattle b, Threat threat, IReadOnlyList<Ally> allies, bool hasHealer, Func<uint, ulong, bool> mayUse)
    {
        var worst = allies.Where(x => x.IsAttacked).OrderBy(x => x.Health).FirstOrDefault();
        if (b.Fits() && worst.Id != 0 && worst.Health < 0.7f)
        {
            if (worst.Health < 0.4f && threat.Health > 0.6f && b.Count(Gauge.Oath) >= 50 && b.IsReady(Cover) && mayUse(Cover, worst.Id))
                return new(new(Cover, "An ally is about to die"), worst.Id);
            if (threat.Health > worst.Health && b.Count(Gauge.Oath) >= 50 && b.IsReady(Intervention) && mayUse(Intervention, worst.Id))
                return new(new(Intervention, "An ally is in trouble"), worst.Id);
            if (b.IsReady(DivineVeil) && allies.Count(x => x.Health < 0.7f) >= 2)
                return new(new(DivineVeil, "Several allies are hurt"), 0);
        }

        // It costs a turn, so it is only for those who would die otherwise.
        if (hasHealer || b.IsMoving || !b.Knows(Clemency) || !HasMana(b, Clemency) || b.Locked > 0)
            return Help.None;
        var isInvulnerable = b.Mine(HasHallowedGround) > 2;
        if (threat.Health < 0.35f && threat.Loss > 0 && threat.TimeLeft > 2 && !isInvulnerable && b.FightLeft > 4)
            return new(new(Clemency, "Nobody else heals you"), 0);
        return worst.Id != 0 && worst.Health < 0.4f && b.FightLeft > 4 && mayUse(Clemency, worst.Id)
            ? new(new(Clemency, "Nobody else heals this ally"), worst.Id)
            : Help.None;
    }

    private static Protection[] Guards(uint sentinel, uint hasSentinel, float strength, uint sheltron, uint hasSheltron, float length) =>
    [
        new(HallowedGround, HasHallowedGround, Guarding.Invulnerable, 1, 10),
        new(sentinel, hasSentinel, Guarding.Strong, strength, 15),
        new(Rampart, HasRampart, Guarding.Strong, 0.2f, 20),
        new(Bulwark, HasBulwark, Guarding.Strong, 0.2f, 10),
        // It slows everybody who hits, so it is for many.
        new(ArmsLength, HasArmsLength, Guarding.Strong, 0.17f, 15, Enemies: 3),
        new(sheltron, hasSheltron, Guarding.Small, 0.15f, length, Cost: 50),
        new(Reprisal, HasReprisal, Guarding.Small, 0.1f, 10, IsOnEnemy: true, Enemies: 2),
        new(DivineVeil, 0, Guarding.ForAll, 0.1f, 30),
        new(Reprisal, HasReprisal, Guarding.ForAll, 0.1f, 10, IsOnEnemy: true),
    ];
}
