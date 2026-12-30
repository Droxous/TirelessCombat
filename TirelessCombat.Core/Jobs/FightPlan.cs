namespace TirelessCombat.Core.Jobs;

/// <summary>What is known about the next moments of the fight. All in seconds, infinite if nothing is known.</summary>
public readonly record struct Outlook
{
    public static readonly Outlook Unknown = new() { GoneIn = float.PositiveInfinity, WeakIn = float.PositiveInfinity, GroupIn = float.PositiveInfinity };

    /// <summary>Until the enemy can't be attacked for a while.</summary>
    public float GoneIn { get; init; }

    /// <summary>How long it stays away. 0 if nobody knows.</summary>
    public float GoneFor { get; init; }

    /// <summary>Until every hit does more to it.</summary>
    public float WeakIn { get; init; }

    /// <summary>Until the others of the group make everybody stronger.</summary>
    public float GroupIn { get; init; }
}

/// <summary>The skills that begin the burst of a job. Whatever else belongs to it waits for them by itself.</summary>
public static class Bursts
{
    private static readonly Dictionary<string, uint[]> Known = new()
    {
        [nameof(Paladin)] = [Paladin.FightOrFlight],
        [nameof(Warrior)] = [Warrior.Berserk, Warrior.InnerRelease],
        [nameof(DarkKnight)] = [DarkKnight.BloodWeapon, DarkKnight.Delirium, DarkKnight.LivingShadow],
        [nameof(Gunbreaker)] = [Gunbreaker.NoMercy],
        [nameof(Dragoon)] = [Dragoon.LanceCharge, Dragoon.BattleLitany],
        [nameof(WhiteMage)] = [WhiteMage.PresenceOfMind],
        [nameof(Scholar)] = [Scholar.ChainStratagem],
        [nameof(Astrologian)] = [Astrologian.Divination],
        [nameof(Reaper)] = [Reaper.ArcaneCircle],
        [nameof(Viper)] = [Viper.SerpentsIre],
        [nameof(RedMage)] = [RedMage.Embolden, RedMage.Manafication],
        [nameof(BlackMage)] = [BlackMage.LeyLines],
        [nameof(Summoner)] = [Summoner.SearingLight],
        [nameof(Pictomancer)] = [Pictomancer.StarryMuse],
        [nameof(Monk)] = [Monk.RiddleOfFire, Monk.Brotherhood],
        [nameof(Ninja)] = [Ninja.Mug, Ninja.Dokumori, Ninja.TrickAttack, Ninja.KunaisBane],
        [nameof(Samurai)] = [Samurai.Ikishoten],
        [nameof(Bard)] = [Bard.RagingStrikes, Bard.BattleVoice, Bard.RadiantFinale],
        [nameof(Machinist)] = [Machinist.Wildfire, Machinist.BarrelStabilizer],
        [nameof(Dancer)] = [Dancer.TechnicalStep, Dancer.Devilment],
    };

    public static uint[] Of(IRotation rotation) => Known.GetValueOrDefault(rotation.GetType().Name, []);
}

/// <summary>Decides how long the burst waits for a better moment.</summary>
public static class FightPlan
{
    /// <summary>With less time than this most of a burst would hit nothing.</summary>
    private const float TooShort = 9;

    /// <summary>So long it may wait for an enemy that takes more damage, as a part of the recast time.</summary>
    private const float ForWeakness = 0.2f;

    /// <summary>The same for the burst of the others.</summary>
    private const float ForGroup = 0.08f;

    /// <summary>Seconds that the burst should still wait, and why. 0 if now is as good as later.</summary>
    /// <param name="recast">Of the skill that begins the burst.</param>
    /// <param name="fightLeft">A guess how long the fight will still last.</param>
    public static (float Wait, string Why) Hold(Outlook next, float recast, float fightLeft)
    {
        // It would be ready again before the enemy is back. Then a part of it is better than nothing.
        if (next.GoneIn < TooShort && next.GoneFor < recast - next.GoneIn - 2)
        {
            var back = next.GoneIn + next.GoneFor;
            // The enemy never comes back if the group is quick enough.
            return fightLeft < next.GoneIn || Costs(back, recast, fightLeft) ? (0, "") : (Math.Max(back, 1), "The enemy will be out of reach soon");
        }

        if (next.WeakIn > 0 && next.WeakIn <= recast * ForWeakness && next.WeakIn < fightLeft - 10 && !Costs(next.WeakIn, recast, fightLeft))
            return (next.WeakIn, "The enemy will soon take more damage");
        if (next.GroupIn > 0 && next.GroupIn <= recast * ForGroup && next.GroupIn < fightLeft - 15 && !Costs(next.GroupIn, recast, fightLeft))
            return (next.GroupIn, "Waits for the burst of the group");
        return (0, "");
    }

    /// <summary>It would be used once less until the fight is over.</summary>
    private static bool Costs(float wait, float recast, float fightLeft) =>
        !float.IsInfinity(fightLeft) && MathF.Floor(fightLeft / recast) > MathF.Floor((fightLeft - wait) / recast);
}

/// <summary>
/// The fight as the plan sees it: a burst that should wait looks as if it isn't ready yet, and an enemy that goes away
/// looks as if it doesn't live longer. So every rotation follows the plan without knowing about it.
/// </summary>
public sealed class PlannedBattle(IBattle battle, IRotation rotation, Func<Outlook> next) : IBattle
{
    private readonly Dictionary<uint, float> recasts = rotation.Skills.Where(x => Bursts.Of(rotation).Contains(x.Id)).ToDictionary(x => x.Id, x => x.Recast);

    /// <summary>An emergency: whatever helps comes at once, even if the next attack has to wait for it.</summary>
    public bool IsUrgent { get; set; }

    /// <summary>What the burst waits for. Null if it doesn't.</summary>
    public string? Holds => this.recasts.Where(x => battle.Knows(x.Key) && battle.Wait(x.Key) <= 0).Select(x => FightPlan.Hold(next(), x.Value, battle.FightLeft)).Where(x => x.Wait > 0).Select(x => x.Why).FirstOrDefault();

    public float Wait(uint skill)
    {
        var wait = battle.Wait(skill);
        return this.recasts.TryGetValue(skill, out var recast) ? Math.Max(wait, FightPlan.Hold(next(), recast, battle.FightLeft).Wait) : wait;
    }

    public float TargetLife => Math.Min(battle.TargetLife, next().GoneIn);

    public float FightLeft => battle.FightLeft;

    public int Level => battle.Level;

    public bool InFight => battle.InFight;

    public bool Knows(uint skill) => battle.Knows(skill);

    public uint Now(uint skill) => battle.Now(skill);

    public float WaitForAll(uint skill) => battle.WaitForAll(skill);

    public int Charges(uint skill) => battle.Charges(skill);

    public float TurnLeft => this.IsUrgent ? Math.Max(1.5f, battle.TurnLeft) : battle.TurnLeft;

    public float Turn => battle.Turn;

    public float Locked => battle.Locked;

    public int Woven => this.IsUrgent ? 0 : battle.Woven;

    public int MaxWoven => battle.MaxWoven;

    public bool HasWoven(uint skill) => battle.HasWoven(skill);

    public uint Combo => battle.Combo;

    public float Mine(uint status) => battle.Mine(status);

    public int Stacks(uint status) => battle.Stacks(status);

    public float OnTarget(uint status) => battle.OnTarget(status);

    public float Count(Gauge gauge) => battle.Count(gauge);

    public int Mana => battle.Mana;

    public int ManaFor(uint skill) => battle.ManaFor(skill);

    public bool HasTarget => battle.HasTarget;

    public bool InReach(uint skill) => battle.InReach(skill);

    public int Hits(uint skill) => battle.Hits(skill);

    public bool IsMoving => battle.IsMoving;

    public float FightTime => battle.FightTime;

    public bool CanSpread(uint skill, uint status, float life) => battle.CanSpread(skill, status, life);
}
