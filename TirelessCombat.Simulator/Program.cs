using System.Collections.Concurrent;
using System.Globalization;
using TirelessCombat.Simulator;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

int[] Levels(Played job) => args.Length > 1
    ? [.. args[1].Split(',').Select(int.Parse)]
    : [.. Arena.RulesOf(job).Facts.Select(x => x.Level).Concat([1, 10, 50, 53, 60, 70, 80, 90, 94, 100]).Distinct().Order()];

if (args is ["log", ..])
{
    // log <job> <level> <own|old> <number of the fight>, or the number of the pull and "hard"
    var job = Enum.Parse<Played>(args[1], true);
    var level = int.Parse(args[2]);
    var number = args.Length > 4 ? int.Parse(args[4]) : 1;
    var pull = args is [.., "hard"] ? Pull.All[number] : null;
    var (w, time) = Arena.Watch(job, level, pull?.Fight ?? Fight.All[number], args[3] == "own" ? Arena.Own(job) : new OldPlayer(job), w =>
    {
        if (pull is not null)
            (w.EnemyHit, w.Healing) = (pull.Hit, pull.Healing);
    });
    foreach (var ((at, skill), health) in w.Log.Zip(w.HealthLog))
        Console.WriteLine($"{at,7:0.00} {(pull is null ? "" : health.ToString("0% "))}{(w.Fact(skill)!.Kind == TirelessCombat.Core.Jobs.SkillKind.Ability ? "    " : "")}{w.Fact(skill)!.Name}");
    Console.WriteLine($"{time:0.0} s, {w.Damage / time:0.0} potency in a second, idle {w.Idle:0.0} s");
    return;
}

if (args is ["tank", ..])
{
    // How much health a pull costs, and whether the tank survives it: tank [job] [levels]
    foreach (var job in Arena.Tanks.Where(x => args.Length == 1 || args[1] is "all" || x.ToString().Equals(args[1], StringComparison.OrdinalIgnoreCase)))
    {
        Console.WriteLine($"\n### {job}\n");
        Console.WriteLine("| Level | Enemies | Old: lost | Ours: lost | Old: lowest | Ours: lowest | Old: deaths | Ours: deaths |");
        Console.WriteLine("|---|---|---:|---:|---:|---:|---:|---:|");
        foreach (var level in args.Length > 2 ? args[2].Split(',').Select(int.Parse) : [15, 30, 38, 45, 53, 60, 74, 82, 92, 100])
        {
            foreach (var pull in Pull.All)
            {
                var (old, own) = (Arena.Defend(job, level, pull, false), Arena.Defend(job, level, pull, true));
                Console.WriteLine($"| {level} | {pull.Fight.Enemies} | {old.Suffered:0.00} | {own.Suffered:0.00} | {Lowest(old)} | {Lowest(own)} | {old.Deaths} | {own.Deaths} |");
            }
        }
    }

    return;

    static string Lowest(Result x) => x.Deaths > 0 ? "dead" : x.Lowest.ToString("0%");
}

foreach (var job in Enum.GetValues<Played>().Where(x => args.Length == 0 || args[0] is "all" || x.ToString().Equals(args[0], StringComparison.OrdinalIgnoreCase)))
{
    var results = new ConcurrentDictionary<(int, int), double>();
    var levels = Levels(job);
    Parallel.ForEach(levels.SelectMany(l => Enumerable.Range(0, Fight.All.Length).Select(f => (Level: l, Fight: f))), x =>
    {
        var old = Arena.Run(job, x.Level, Fight.All[x.Fight], () => new OldPlayer(job));
        var own = Arena.Run(job, x.Level, Fight.All[x.Fight], () => Arena.Own(job));
        results[(x.Level, x.Fight)] = (own.Power / old.Power - 1) * 100;
    });

    Console.WriteLine($"\n### {job}\n");
    Console.WriteLine($"| Level | {string.Join(" | ", Fight.All.Select(x => x.Name))} |");
    Console.WriteLine($"|---|{string.Concat(Fight.All.Select(_ => "---:|"))}");
    foreach (var level in levels)
        Console.WriteLine($"| {level} | {string.Join(" | ", Fight.All.Select((_, f) => results[(level, f)].ToString("+0.0;-0.0;0.0")))} |");
}
