using System.Reflection;

using TirelessCombat.Core.Jobs;

namespace TirelessCombat.Simulator;

public static partial class Arena
{
    /// <summary>Every fight is played with this many kinds of luck, the same ones for both sides.</summary>
    public const int Tries = 24;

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

    /// <summary>A job that can only be a tank with another set of skills, so it isn't among <see cref="Tanks"/>.</summary>
    public static IEnumerable<Played> SometimesTanks => Entry.All.Where(x => x.Value.AsTank is not null).Select(x => x.Key);

    public static SimPlayer Own(Played job) => new OwnPlayer(Entry.All[job].Own);

    public static IEnumerable<Played> Tanks => Entry.All.Where(x => x.Value.Own.Skills.Any(y => y.Id == Role.Rampart)).Select(x => x.Key);

    public static Result Defend(Played job, int level, Pull pull, bool isOwn, int tries = Tries) =>
        Run(job, level, pull.Fight, () => isOwn ? Own(job) : new OldPlayer(job, true), w => (w.EnemyHit, w.Healing) = (pull.Hit, pull.Healing), tries, Entry.All[job].AsTank?.Rules);

    /// <summary>Our rotation in a fight of five minutes, with or without knowing what the boss will do.</summary>
    public static Result Plan(Played job, int level, Phase phase, bool isTold) => Run(job, level, new Fight(phase.Name, 1, 300, 1, 3), () => Own(job), w =>
    {
        w.Happens = phase.Play;
        w.Outlook = isTold ? () => phase.Tell(w) : null;
    });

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
    public static (World World, double Time) Watch(Played job, int level, Fight fight, SimPlayer player, Action<World>? prepare = null, bool isTank = false)
    {
        var w = new World(isTank && Entry.All[job].AsTank is { } tank ? tank.Rules() : RulesOf(job), level) { IsBoss = fight.IsBoss };
        prepare?.Invoke(w);
        return (w, Play(w, player, Waves(fight, Strength(job, level), 0), fight.Friends * Strength(job, level), fight.Enemies > 1, 3000, fight.Walks));
    }

    public static Result Run(Played job, int level, Fight fight, Func<SimPlayer> player, Action<World>? prepare = null, int tries = Tries, Func<JobRules>? rules = null)
    {
        var strength = Strength(job, level);
        var all = Enumerable.Range(0, tries).AsParallel().AsOrdered().Select(luck =>
        {
            var w = new World((rules ?? Entry.All[job].Rules)(), level, luck) { IsBoss = fight.IsBoss };
            prepare?.Invoke(w);
            var waves = Waves(fight, strength, luck);
            var time = Play(w, player(), waves, fight.Friends * strength, fight.Enemies > 1, 3000, fight.Walks);
            return new Result(time, w.Damage / time, w.Idle, w.LowestHealth, w.Suffered, w.Deaths);
        }).ToArray();
        return new Result(all.Average(x => x.Time), all.Average(x => x.Power), all.Average(x => x.Idle), all.Min(x => x.Lowest), all.Average(x => x.Suffered), all.Sum(x => x.Deaths));
    }
}
