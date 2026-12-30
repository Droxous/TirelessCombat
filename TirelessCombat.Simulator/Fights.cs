using System.Reflection;

using TirelessCombat.Core.Jobs;

namespace TirelessCombat.Simulator;

/// <summary>What is fought. The length is what the old rotation needs for it, roughly.</summary>
/// <param name="Enemies">In each wave.</param>
/// <param name="Seconds">That a wave takes.</param>
/// <param name="Friends">What the others do, compared with the character. 0 is alone.</param>
/// <param name="Walks">Every 15 seconds the character has to walk for three of them, but stays close enough to hit.</param>
public sealed record Fight(string Name, int Enemies, double Seconds, int Waves = 1, double Friends = 0, bool Walks = false)
{
    /// <summary>Wrath Combo plays some jobs differently against a boss.</summary>
    public bool IsBoss => this.Enemies == 1 && this.Seconds >= 120;

    public static readonly Fight[] All =
    [
        new("Weak enemies, one by one", 1, 12, 5),
        new("One enemy, 45 s", 1, 45),
        new("Boss, 3 min", 1, 180, 1, 3),
        new("Boss, 7 min", 1, 420, 1, 3),
        new("Groups of 2", 2, 25, 4, 1.5),
        new("Groups of 3", 3, 25, 4, 1.5),
        new("Groups of 5", 5, 30, 4, 1.5),
        new("Boss that makes you walk, 3 min", 1, 180, 1, 3, true),
    ];
}

/// <summary>A fight in which the enemies hit back.</summary>
/// <param name="Hit">What one hit costs without any defence, as a part of all health.</param>
/// <param name="Healing">What the others heal in a second.</param>
public sealed record Pull(Fight Fight, double Hit, double Healing)
{
    public static readonly Pull[] All = [new(Fight.All[1], 0.12, 0.02), new(Fight.All[4], 0.075, 0.03), new(Fight.All[5], 0.06, 0.04), new(Fight.All[6], 0.045, 0.05)];
}

/// <param name="Time">Seconds of fighting until all are dead.</param>
/// <param name="Power">Own damage in a second of fighting.</param>
/// <param name="Idle">Seconds in which a weaponskill could have been used, but wasn't.</param>
public readonly record struct Result(double Time, double Power, double Idle, double Lowest, double Suffered, int Deaths);

public static class Arena
{
    /// <summary>Every fight is played with this many kinds of luck, the same ones for both sides.</summary>
    public const int Tries = 24;

    /// <summary>How long the way to the next enemies takes.</summary>
    private const double Way = 8;

    /// <summary>To get ready before the first enemy.</summary>
    private const double Before = 10;

    private static readonly Dictionary<(Played, int), double> Strengths = [];

    /// <summary>The jobs whose old code is played by one fight at a time.</summary>
    public static IEnumerable<string> PlaysAlone() => Entry.All.Values.Select(x => x.Keeps?.Name).OfType<string>();

    /// <summary>The jobs whose old code keeps something from one moment to the next. When the pet was there last is only for the game, here it always is.</summary>
    public static IEnumerable<string> Remembering() => typeof(OldPlayer).Assembly.GetTypes()
        .Where(x => x.Namespace == "WrathCombo.Combos.PvE" && !x.ContainsGenericParameters && Entry.All.Values.Any(y => JobOf(x) == JobOf(y.Old().Single.GetType())))
        .Where(x => x.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Any(y => OldPlayer.IsKept(y) && !y.Name.Contains("SummonTime") && !y.FieldType.Name.EndsWith("Gauge", StringComparison.Ordinal)))
        .Select(JobOf).Distinct();

    private static string JobOf(Type type) => type.DeclaringType is { } outer ? JobOf(outer) : type.Name;

    public static IRotation RotationOf(Played job) => Entry.All[job].Own;

    public static JobRules RulesOf(Played job) => Entry.All[job].Rules();

    public static SimPlayer Own(Played job) => new OwnPlayer(Entry.All[job].Own);

    public static IEnumerable<Played> Tanks => Entry.All.Where(x => x.Value.Own.Skills.Any(y => y.Id == Role.Rampart)).Select(x => x.Key);

    public static Result Defend(Played job, int level, Pull pull, bool isOwn, int tries = Tries) =>
        Run(job, level, pull.Fight, () => isOwn ? Own(job) : new OldPlayer(job), w => (w.EnemyHit, w.Healing) = (pull.Hit, pull.Healing), tries);

    /// <summary>What the old rotation does to one enemy in a second. All enemies get their health from it.</summary>
    public static double Strength(Played job, int level)
    {
        lock (Strengths)
        {
            if (Strengths.TryGetValue((job, level), out var known))
                return known;
        }

        var w = new World(RulesOf(job), level) { IsBoss = true };
        Play(w, new OldPlayer(job), [[1e9]], 0, false, 120);
        var strength = w.Damage / 120;
        lock (Strengths)
            Strengths[(job, level)] = strength;
        return strength;
    }

    /// <summary>One fight, to look at every single skill.</summary>
    public static (World World, double Time) Watch(Played job, int level, Fight fight, SimPlayer player, Action<World>? prepare = null)
    {
        var w = new World(RulesOf(job), level) { IsBoss = fight.IsBoss };
        prepare?.Invoke(w);
        return (w, Play(w, player, Waves(fight, Strength(job, level), 0), fight.Friends * Strength(job, level), fight.Enemies > 1, 3000, fight.Walks));
    }

    /// <summary>The health of all enemies. To hit them all at once is worth less for each.</summary>
    public static double[][] Waves(Fight fight, double strength, int luck)
    {
        var random = new Random(luck);
        var each = fight.Seconds * strength * (1 + fight.Friends) / fight.Enemies * (1 + 0.35 * (fight.Enemies - 1));
        return [.. Enumerable.Range(0, fight.Waves).Select(_ => Enumerable.Range(0, fight.Enemies).Select(_ => each * (0.85 + 0.3 * random.NextDouble())).ToArray())];
    }

    public static Result Run(Played job, int level, Fight fight, Func<SimPlayer> player, Action<World>? prepare = null, int tries = Tries)
    {
        var strength = Strength(job, level);
        var all = Enumerable.Range(0, tries).AsParallel().AsOrdered().Select(luck =>
        {
            var w = new World(RulesOf(job), level, luck) { IsBoss = fight.IsBoss };
            prepare?.Invoke(w);
            var waves = Waves(fight, strength, luck);
            var time = Play(w, player(), waves, fight.Friends * strength, fight.Enemies > 1, 3000, fight.Walks);
            return new Result(time, w.Damage / time, w.Idle, w.LowestHealth, w.Suffered, w.Deaths);
        }).ToArray();
        return new Result(all.Average(x => x.Time), all.Average(x => x.Power), all.Average(x => x.Idle), all.Min(x => x.Lowest), all.Average(x => x.Suffered), all.Sum(x => x.Deaths));
    }

    /// <summary>Plays until all are dead and gives back how long there was somebody to fight.</summary>
    public static double Play(World w, SimPlayer player, double[][] waves, double friends, bool friendsHitAll, double limit, bool walks = false)
    {
        lock (player.Gate)
            return PlayAlone(w, player, waves, friends, friendsHitAll, limit, walks);
    }

    private static double PlayAlone(World w, SimPlayer player, double[][] waves, double friends, bool friendsHitAll, double limit, bool walks = false)
    {
        // Whoever fights a tank hits it. Some of its skills count on that, for example a barrier that has to break.
        if (w.EnemyHit <= 0 && w.Fact(Role.Rampart) is not null)
            (w.EnemyHit, w.Healing) = waves[0].Length == 1 ? (0.15, 0.1) : (0.07, 0.15);
        player.Start(w);
        // Nobody is there yet.
        for (var t = 0.0; t < Before; t += World.Step)
        {
            player.Play(w);
            w.Move(0, false);
        }

        var time = 0.0;
        foreach (var wave in waves)
        {
            // Stagger their hits, as in the game.
            var i = 0;
            foreach (var health in wave)
                w.Enemies.Add(new Dummy(health) { Distance = 2, NextHit = 1 + 0.4 * i++ });
            w.InFight = true;
            w.FightStart = w.Now;
            w.Turns = 0;
            while (w.Alive.Any() && time < limit)
            {
                if (w.Target is not { IsAlive: true })
                    w.Target = w.Alive.MinBy(x => x.Distance);
                w.Walk(walks && (w.Now - w.FightStart) % 15 > 12);
                player.Play(w);
                w.Move(friends, friendsHitAll);
                time += World.Step;
            }

            w.InFight = false;
            w.Target = null;
            w.IsWalking = true;
            for (var t = 0.0; t < Way; t += World.Step)
            {
                player.Play(w);
                w.Move(0, false);
            }

            w.IsWalking = false;
        }

        return time;
    }
}
