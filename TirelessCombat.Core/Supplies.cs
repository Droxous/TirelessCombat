namespace TirelessCombat.Core;

public enum LimitBreakUse
{
    /// <summary>Never.</summary>
    Off = 0,

    /// <summary>Only where no other player is there who might want it.</summary>
    WithoutPlayers = 1,

    Always = 2,
}

public readonly record struct LimitBreakInput
{
    public LimitBreakUse Setting { get; init; }

    public FightRole Role { get; init; }

    /// <summary>A mage: it hits everything in a circle.</summary>
    public bool IsMage { get; init; }

    /// <summary>Full bars, and how many there can be.</summary>
    public int Bars { get; init; }

    public int MostBars { get; init; }

    public bool HasPlayers { get; init; }

    public bool IsBoss { get; init; }

    /// <summary>Somebody else in the group whose limit break is stronger against one enemy.</summary>
    public bool HasMelee { get; init; }

    public int Enemies { get; init; }

    public float FightLeft { get; init; }

    public int Group { get; init; }

    public int Dead { get; init; }

    public float HitForAllIn { get; init; }

    /// <summary>Of the whole group, 0 to 1.</summary>
    public float AverageHealth { get; init; }

    public bool IsMoving { get; init; }
}

/// <summary>Food, potions and the limit break. All of it only happens if the player has switched it on.</summary>
public static class Supplies
{
    /// <summary>Food is renewed with less time left than this, in seconds.</summary>
    private const float FoodLow = 300;

    public static bool WantsFood(bool isOn, bool inDuty, bool inFight, bool isBusy, float left) => isOn && inDuty && !inFight && !isBusy && left < FoodLow;

    /// <param name="heals">Somebody in the group heals.</param>
    public static bool WantsHealing(bool isOn, bool inFight, float health, float loss, bool heals) =>
        isOn && inFight && (health < 0.25f || health < (heals ? 0.35f : 0.5f) && loss > 0 && health / loss < 6);

    /// <param name="burst">Seconds that the burst has still to go, 0 if there is none.</param>
    public static bool WantsStrength(bool isOn, bool isBoss, float burst, float fightLeft) => isOn && isBoss && burst > 5 && fightLeft > 25;

    public static bool WantsLimitBreak(LimitBreakInput x)
    {
        if (x.Setting == LimitBreakUse.Off || x.Bars < 1 || x.Setting == LimitBreakUse.WithoutPlayers && x.HasPlayers)
            return false;
        switch (x.Role)
        {
            case FightRole.Healer:
                // Only the third one raises everybody.
                return x.Bars >= 3 && x.Dead >= Math.Max(2, x.Group / 2) || x.Dead == 0 && x.AverageHealth < 0.3f && x.Bars >= x.MostBars;
            case FightRole.Tank:
                return x.HitForAllIn < 2.5f && x.AverageHealth < 0.5f && x.Bars >= Math.Min(2, x.MostBars);
            default:
                if (x.IsMoving || x.Bars < x.MostBars)
                    return false;
                // It takes some seconds, and the enemy has to be alive until then.
                if (x.IsBoss)
                    return x.FightLeft is > 6 and < 90 && (x.Role == FightRole.Melee || !x.HasMelee);
                return x.Role == FightRole.Ranged && x.IsMage && x.Enemies >= 4 && x.FightLeft is > 12 and < 60;
        }
    }
}
