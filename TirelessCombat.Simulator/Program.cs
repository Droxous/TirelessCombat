using System.Collections.Concurrent;
using System.Globalization;
using TirelessCombat.Simulator;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

int[] Levels(Played job) => args.Length > 1
    ? [.. args[1].Split(',').Select(int.Parse)]
    : [.. Arena.RulesOf(job).Facts.Select(x => x.Level).Concat([1, 10, 50, 53, 60, 70, 80, 90, 94, 100]).Distinct().Order()];

if (args is ["log", ..])
{
    // log <job> <level> <own|old> <number of the fight>
    var job = Enum.Parse<Played>(args[1], true);
    var level = int.Parse(args[2]);
    var (w, time) = Arena.Watch(job, level, Fight.All[args.Length > 4 ? int.Parse(args[4]) : 1], args[3] == "own" ? Arena.Own(job) : new OldPlayer(job));
    foreach (var (at, skill) in w.Log)
        Console.WriteLine($"{at,7:0.00} {(w.Fact(skill)!.Kind == TirelessCombat.Core.Jobs.SkillKind.Ability ? "    " : "")}{w.Fact(skill)!.Name}");
    Console.WriteLine($"{time:0.0} s, {w.Damage / time:0.0} potency in a second, idle {w.Idle:0.0} s");
    return;
}

if (args is ["tank", ..])
{
    // How much health a pull costs, and whether the tank survives it.
    Console.WriteLine("| Level | Enemies | Old: lost | Ours: lost | Old: lowest | Ours: lowest | Old: deaths | Ours: deaths |");
    Console.WriteLine("|---|---|---:|---:|---:|---:|---:|---:|");
    foreach (var level in args.Length > 1 ? args[1].Split(',').Select(int.Parse) : [15, 30, 38, 45, 53, 60, 74, 82, 92, 100])
    {
        foreach (var (fight, hit, healing) in new[] { (Fight.All[1], 0.12, 0.02), (Fight.All[4], 0.075, 0.03), (Fight.All[5], 0.06, 0.04), (Fight.All[6], 0.045, 0.05) })
        {
            Result Of(Func<SimPlayer> player) => Arena.Run(Played.Paladin, level, fight, player, w => (w.EnemyHit, w.Healing) = (hit, healing));
            var old = Of(() => new OldPlayer(Played.Paladin));
            var own = Of(() => Arena.Own(Played.Paladin));
            Console.WriteLine($"| {level} | {fight.Enemies} | {old.Suffered:0.00} | {own.Suffered:0.00} | {old.Lowest:0.00} | {own.Lowest:0.00} | {old.Deaths} | {own.Deaths} |");
        }
    }

    return;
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
