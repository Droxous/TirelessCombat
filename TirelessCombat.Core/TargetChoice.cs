namespace TirelessCombat.Core;

/// <summary>Whom an enemy attacks.</summary>
public enum Aim
{
    Nobody,
    Me,
    Tank,

    /// <summary>Somebody else of the group, or an ally in a story fight.</summary>
    Friend,
    Stranger,
}

public enum FightRole
{
    Tank,
    Melee,
    Ranged,
    Healer,
}

/// <summary>What is known about an enemy at this moment.</summary>
public sealed record Enemy(ulong Id)
{
    /// <summary>Enemies of the same kind share this number.</summary>
    public uint Kind { get; init; }

    /// <summary>From edge to edge, as the game measures it.</summary>
    public float Distance { get; init; }

    public uint Health { get; init; } = 1;

    public uint MaxHealth { get; init; } = 1;

    /// <summary>It is alive, in sight, close enough to matter, and not invincible.</summary>
    public bool CanBeHit { get; init; } = true;

    /// <summary>It already fights with the player, the group or an ally.</summary>
    public bool IsFighting { get; init; } = true;

    public Aim Aim { get; init; }

    public bool IsForQuest { get; init; }

    public bool IsForFate { get; init; }

    /// <summary>The order of a treasure hunt, from 1. 0 if there is none.</summary>
    public int HuntOrder { get; init; }

    /// <summary>The sign that somebody put over it: 1 to 8 to attack in this order, -1 to leave alone, 0 for none.</summary>
    public int Sign { get; init; }

    /// <summary>What Tireless Boss says: more is more urgent, 0 is normal, below that it should be left alone. Null if it says nothing.</summary>
    public int? Urgency { get; init; }

    /// <summary>With this share of its health it is left alone, because it should be weakened and not killed. 0 for all others.</summary>
    public float SpareAt { get; init; }

    public bool IsSpared => this.SpareAt > 0 && this.HealthLeft <= this.SpareAt;

    public float HealthLeft => this.MaxHealth == 0 ? 0 : (float)this.Health / this.MaxHealth;
}

public sealed record TargetRules
{
    public DPSRotationMode Mode { get; init; } = DPSRotationMode.Smart;

    public FightRole Role { get; init; } = FightRole.Melee;

    /// <summary>How far the usual attacks reach.</summary>
    public float Reach { get; init; } = 3;

    /// <summary>Kinds that are attacked before all others.</summary>
    public IReadOnlyCollection<uint> First { get; init; } = [];

    /// <summary>Kinds that are never attacked, unless the player does the choosing.</summary>
    public IReadOnlyCollection<uint> Never { get; init; } = [];

    /// <summary>Enemies that don't fight yet may be attacked.</summary>
    public bool MayPull { get; init; }

    /// <summary>Enemies that don't fight yet are even preferred.</summary>
    public bool PrefersNew { get; init; }

    public bool QuestFirst { get; init; }

    public bool FateFirst { get; init; }

    public bool HuntFirst { get; init; }

    /// <summary>What the player, or the plugin that leads, has selected. Not what was selected here.</summary>
    public ulong? Chosen { get; init; }

    /// <summary>Something is selected and alive, whether it is an enemy or not.</summary>
    public bool HasSelection { get; init; }

    /// <summary>What was attacked last.</summary>
    public ulong? Current { get; init; }

    /// <summary>What the mechanics of the fight demand.</summary>
    public ulong? Demanded { get; init; }

    public ulong? TargetOfTank { get; init; }

    public bool HasTank { get; init; }

    /// <summary>Somebody can walk up to an enemy that is out of reach.</summary>
    public bool CanWalk { get; init; }

    /// <summary>Attack back when nothing is selected, also when the player does the choosing.</summary>
    public bool FightsBack { get; init; } = true;
}

public enum TargetReason
{
    Nothing,
    Chosen,
    FightsBack,
    Demanded,
    OnTheList,
    Marked,
    Urgent,
    ForQuest,
    Protects,
    StaysOnIt,
    HelpsTheTank,
    IsAlmostDead,
    IsClose,
    Rule,
}

public readonly record struct TargetChoice(ulong? Id, TargetReason Reason)
{
    public static readonly TargetChoice None = new(null, TargetReason.Nothing);
}

/// <summary>Decides which enemy is attacked.</summary>
public static class TargetPicker
{
    /// <summary>With less than this share of its health an enemy is finished off first.</summary>
    private const float AlmostDead = 0.25f;

    /// <summary>Whether an enemy may be attacked at all. This also counts for skills that hit several enemies.</summary>
    public static bool MayAttack(Enemy enemy, TargetRules rules)
    {
        // This also counts for one that was selected: a quest would fail if it died.
        if (!enemy.CanBeHit || enemy.IsSpared)
            return false;
        if (enemy.Id == rules.Chosen)
            return true;
        return !rules.Never.Contains(enemy.Kind) && enemy.Sign >= 0 && enemy.Urgency is not < 0 && (enemy.IsFighting || rules.MayPull);
    }

    public static TargetChoice Pick(IReadOnlyCollection<Enemy> enemies, TargetRules rules)
    {
        if (rules.Mode == DPSRotationMode.Manual)
        {
            if (rules.HasSelection)
                return enemies.Any(x => x.Id == rules.Chosen && MayAttack(x, rules)) ? new(rules.Chosen, TargetReason.Chosen) : TargetChoice.None;
            if (!rules.FightsBack)
                return TargetChoice.None;
            // Only what attacks us. Everything else is up to the one who leads.
            var attackers = enemies.Where(x => x.IsFighting && x.Aim is Aim.Me or Aim.Tank or Aim.Friend).ToArray();
            var answer = Smart(attackers, rules with { MayPull = false, Chosen = null });
            return answer.Id is null ? answer : answer with { Reason = TargetReason.FightsBack };
        }

        var smart = Smart(enemies, rules);
        if (rules.Mode == DPSRotationMode.Smart || smart.Reason is TargetReason.Demanded or TargetReason.OnTheList or TargetReason.Marked or TargetReason.Urgent or TargetReason.ForQuest)
            return smart;

        var allowed = enemies.Where(x => MayAttack(x, rules)).ToArray();
        if (rules.Mode == DPSRotationMode.Tank_Target)
            return allowed.Any(x => x.Id == rules.TargetOfTank) ? new(rules.TargetOfTank, TargetReason.HelpsTheTank) : smart;

        var sorted = allowed
            .OrderByDescending(x => rules.PrefersNew && !x.IsFighting)
            .ThenByDescending(x => rules.Role == FightRole.Tank && x.Aim != Aim.Me);
        sorted = rules.Mode switch
        {
            DPSRotationMode.Highest_Max => sorted.ThenByDescending(x => x.MaxHealth).ThenBy(x => x.HealthLeft),
            DPSRotationMode.Lowest_Max => sorted.ThenBy(x => x.MaxHealth).ThenBy(x => x.HealthLeft),
            DPSRotationMode.Highest_Current => sorted.ThenByDescending(x => x.Health),
            DPSRotationMode.Lowest_Current => sorted.ThenBy(x => x.Health),
            DPSRotationMode.Furthest => sorted.ThenByDescending(x => x.Distance),
            _ => sorted.ThenBy(x => x.Distance),
        };
        // With equal enemies it stays with the one it has.
        return sorted.ThenByDescending(x => x.Id == rules.Current).ThenBy(x => x.Distance).FirstOrDefault() is { } best
            ? new(best.Id, TargetReason.Rule)
            : TargetChoice.None;
    }

    private static TargetChoice Smart(IReadOnlyCollection<Enemy> enemies, TargetRules rules)
    {
        List<Enemy> left = [.. enemies.Where(x => MayAttack(x, rules))];
        if (left.Count == 0)
            return TargetChoice.None;

        // What has to die first, whoever it attacks.
        if (Only(x => x.Id == rules.Demanded))
            return Result(TargetReason.Demanded);
        var reason = TargetReason.Nothing;
        if (Only(x => rules.First.Contains(x.Kind)))
            reason = TargetReason.OnTheList;
        else if (left.Any(x => x.Sign > 0))
        {
            Keep(x => x.Sign > 0 ? x.Sign : int.MaxValue);
            reason = TargetReason.Marked;
        }
        else if (left.Any(x => x.Urgency > 0))
        {
            Keep(x => -(x.Urgency ?? 0));
            reason = TargetReason.Urgent;
        }
        else if (rules.HuntFirst && left.Any(x => x.HuntOrder > 0))
        {
            Keep(x => x.HuntOrder > 0 ? x.HuntOrder : int.MaxValue);
            reason = TargetReason.ForQuest;
        }
        else if (rules.FateFirst && Only(x => x.IsForFate) || rules.QuestFirst && Only(x => x.IsForQuest))
            reason = TargetReason.ForQuest;

        if (rules.PrefersNew)
            Only(x => !x.IsFighting);

        // A tank takes enemies off the others. Without a tank everybody looks after everybody.
        if (rules.Role == FightRole.Tank && Only(x => x.Aim == Aim.Friend))
            reason = Or(TargetReason.Protects);

        // Changing all the time wastes damage. It only lets go of an enemy that it can't get at.
        // Where the player starts, it starts too.
        var current = left.Find(x => x.Id == rules.Chosen) ?? left.Find(x => x.Id == rules.Current);
        if (current is not null && (rules.CanWalk || InReach(current) || !left.Any(InReach)))
            return new(current.Id, Or(current.Id == rules.Chosen ? TargetReason.Chosen : TargetReason.StaysOnIt));

        if (rules.HasTank && rules.Role != FightRole.Tank && Only(x => x.Id == rules.TargetOfTank))
            return Result(Or(TargetReason.HelpsTheTank));
        if (!rules.HasTank && rules.Role != FightRole.Tank && left.Any(x => x.Aim == Aim.Friend) && left.Any(x => x.Aim != Aim.Friend))
        {
            Only(x => x.Aim == Aim.Friend);
            reason = Or(TargetReason.Protects);
        }

        Only(InReach);
        if (Only(x => x.HealthLeft < AlmostDead))
        {
            Keep(x => x.Health);
            reason = Or(TargetReason.IsAlmostDead);
        }

        return new(left.OrderBy(x => x.Distance).ThenBy(x => x.Health).First().Id, Or(TargetReason.IsClose));

        bool InReach(Enemy x) => x.Distance <= rules.Reach;

        TargetReason Or(TargetReason other) => reason == TargetReason.Nothing ? other : reason;

        TargetChoice Result(TargetReason why) => new(left[0].Id, why);

        // Leaves out all others, if there is one like that.
        bool Only(Predicate<Enemy> isGood)
        {
            if (!left.Exists(isGood))
                return false;
            left.RemoveAll(x => !isGood(x));
            return true;
        }

        void Keep(Func<Enemy, long> order)
        {
            var best = left.Min(order);
            left.RemoveAll(x => order(x) != best);
        }
    }
}

/// <summary>Tells what the player has selected from what was selected here.</summary>
public sealed class Selection
{
    private ulong? own;

    public ulong? Chosen { get; private set; }

    /// <summary>To be called when something is selected from here.</summary>
    public void SetHere(ulong id) => this.own = id;

    public void Update(ulong? selected)
    {
        if (selected is null)
        {
            this.Chosen = null;
            this.own = null;
        }
        else if (selected == this.own)
            this.Chosen = null;
        else
        {
            this.Chosen = selected;
            this.own = null;
        }
    }
}

public static class RaiseOrder
{
    /// <summary>Who is raised first: healers, then tanks, then those who can raise others.</summary>
    public static int Of(bool isHealer, bool isTank, bool canRaise) => isHealer ? 0 : isTank ? 1 : canRaise ? 2 : 3;
}
