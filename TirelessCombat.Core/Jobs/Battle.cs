namespace TirelessCombat.Core.Jobs;

/// <summary>Whether to play for one enemy or for all that stand around.</summary>
public enum Aimed
{
    Single,
    Group,
}

/// <summary>What the gauge of a job counts.</summary>
public enum Gauge
{
    /// <summary>Dragoon: Firstminds' Focus, 0 to 2.</summary>
    Focus,

    /// <summary>Dragoon: seconds of Life of the Dragon that are left.</summary>
    Dragon,

    /// <summary>Paladin: oath, 0 to 100.</summary>
    Oath,

    /// <summary>Warrior: Beast Gauge, 0 to 100.</summary>
    Beast,

    /// <summary>Dark Knight: Blood Gauge, 0 to 100.</summary>
    Blood,

    /// <summary>Dark Knight: seconds of Darkside that are left.</summary>
    Darkside,

    /// <summary>Dark Knight: 1 if the next Edge or Flood costs nothing.</summary>
    DarkArts,

    /// <summary>Gunbreaker: cartridges, 0 to 6.</summary>
    Cartridges,
}

/// <summary>
/// Everything a rotation may know about the fight. The plugin reads it from the game, the simulator from its own world,
/// so that the same rotation plays in both. All times are in seconds.
/// </summary>
public interface IBattle
{
    int Level { get; }

    /// <summary>False before the pull.</summary>
    bool InFight { get; }

    /// <summary>Learned. Many skills need a quest, so the level alone doesn't tell.</summary>
    bool Knows(uint skill);

    /// <summary>What the button does at the moment.</summary>
    uint Now(uint skill);

    /// <summary>Until it can be used again. With charges: until there is one.</summary>
    float Wait(uint skill);

    /// <summary>Until all charges are back.</summary>
    float WaitForAll(uint skill);

    int Charges(uint skill);

    /// <summary>Until the next weaponskill or spell.</summary>
    float TurnLeft { get; }

    /// <summary>How long one weaponskill takes.</summary>
    float Turn { get; }

    /// <summary>Until the last skill lets go of the character.</summary>
    float Locked { get; }

    /// <summary>Abilities used since the last weaponskill.</summary>
    int Woven { get; }

    /// <summary>How many of them fit in between.</summary>
    int MaxWoven { get; }

    bool HasWoven(uint skill);

    /// <summary>The last hit of the combo, 0 if there is none.</summary>
    uint Combo { get; }

    /// <summary>How long an own effect lasts, 0 if there is none.</summary>
    float Mine(uint status);

    int Stacks(uint status);

    /// <summary>How long an own effect on the enemy lasts, 0 if there is none.</summary>
    float OnTarget(uint status);

    float Count(Gauge gauge);

    int Mana { get; }

    int ManaFor(uint skill);

    bool HasTarget { get; }

    bool InReach(uint skill);

    /// <summary>How many enemies the skill would hit.</summary>
    int Hits(uint skill);

    bool IsMoving { get; }

    /// <summary>How long the fight has lasted.</summary>
    float FightTime { get; }

    /// <summary>How long the enemy will live, a guess. Infinite if nobody knows.</summary>
    float TargetLife { get; }

    /// <summary>How long the last one of all enemies will live, a guess.</summary>
    float FightLeft { get; }

    /// <summary>Another enemy in reach doesn't have this effect and will live at least so long.</summary>
    bool CanSpread(uint skill, uint status, float life);
}

/// <param name="Skill">0 if there is nothing to do.</param>
/// <param name="Why">For the player.</param>
/// <param name="Spreads">An effect of this skill. It goes to another enemy in reach that doesn't have it yet, not to the target.</param>
public readonly record struct Choice(uint Skill, string Why, uint Spreads = 0)
{
    public static readonly Choice None = new(0, "");

    public bool IsNone => this.Skill == 0;
}

/// <summary>Plays one job.</summary>
public interface IRotation
{
    /// <summary>Its number in the game, and that of the class it comes from, 0 if there is none.</summary>
    (uint Job, uint Class) Numbers { get; }

    SkillFact[] Skills { get; }

    Sources About { get; }

    /// <summary>The buttons that it plays on. The first one also tells how long a turn is.</summary>
    uint[] Buttons(Aimed aimed);

    /// <summary>From how many enemies on it is better to hit them all at once.</summary>
    int GroupFrom(IBattle battle);

    Choice Next(IBattle battle, Aimed aimed);

    /// <summary>The weaponskill that would come next, and whether it wants a side of the enemy.</summary>
    Choice NextTurn(IBattle battle, Aimed aimed);

    /// <summary>From where on the enemy a skill does more: 1 for the flank, 2 for the rear, 0 for anywhere.</summary>
    int SideOf(uint skill) => 0;

    /// <summary>What a tank does for itself.</summary>
    Choice Defend(IBattle battle, Threat threat) => Choice.None;

    /// <summary>Helps those who are attacked. This matters most in story fights, where the fight is lost when one of them dies.</summary>
    /// <param name="allies">Without the character.</param>
    /// <param name="hasHealer">Somebody else heals.</param>
    /// <param name="mayUse">Whether the skill reaches this ally.</param>
    Help Protect(IBattle battle, Threat threat, IReadOnlyList<Ally> allies, bool hasHealer, Func<uint, ulong, bool> mayUse) => Help.None;
}

/// <summary>All jobs that have a rotation of their own.</summary>
public static class Rotations
{
    public static readonly IRotation[] All =
    [
        new Paladin(),
        new Warrior(),
        new DarkKnight(),
        new Gunbreaker(),
        new Dragoon(),
    ];

    /// <param name="job">The number of a job or class.</param>
    public static IRotation? Of(uint job) => All.FirstOrDefault(x => x.Numbers.Job == job || x.Numbers.Class == job && job != 0);
}

public static class BattleExtensions
{
    /// <summary>Learned and usable now or with the next turn.</summary>
    public static bool IsReady(this IBattle battle, uint skill) => battle.Knows(skill) && battle.Wait(skill) <= 0;

    /// <summary>An ability fits in without delaying the next weaponskill.</summary>
    /// <param name="length">How long it holds the character.</param>
    public static bool Fits(this IBattle battle, float length = 0.6f) =>
        battle.Woven < battle.MaxWoven && battle.Locked <= 0.6f && battle.TurnLeft > battle.Locked + length;
}
