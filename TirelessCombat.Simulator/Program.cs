using System.Collections.Concurrent;
using System.Globalization;
using TirelessCombat.Simulator;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

int[] Levels(Played job) => [.. (args.Length > 1
    ? args[1].Split(',').Select(int.Parse)
    : Arena.RulesOf(job).Facts.Select(x => x.Level).Concat([1, 10, 50, 53, 60, 70, 80, 90, 94, 100]).Append(Arena.RulesOf(job).MaxLevel).Distinct().Order()).Where(x => x <= Arena.RulesOf(job).MaxLevel)];

if (args is ["log", ..])
{
    // log <job> <level> <own|old|hand> <number of the fight>, or the number of the pull and "hard"
    var job = Enum.Parse<Played>(args[1], true);
    var level = int.Parse(args[2]);
    var number = args.Length > 4 ? int.Parse(args[4]) : 1;
    var pull = args is [.., "hard"] ? Pull.All[number] : null;
    var (w, time) = Arena.Watch(job, level, pull?.Fight ?? Fight.All[number], args[3] == "own" ? Arena.Own(job) : new OldPlayer(job, pull is not null), w =>
    {
        if (pull is not null)
            (w.EnemyHit, w.Healing) = (pull.Hit, pull.Healing);
    }, pull is not null);
    foreach (var ((at, skill), health) in w.Log.Zip(w.HealthLog))
        Console.WriteLine($"{at,7:0.00} {(pull is null ? "" : health.ToString("0% "))}{(w.Fact(skill)!.Kind == TirelessCombat.Core.Jobs.SkillKind.Ability ? "    " : "")}{w.Fact(skill)!.Name}");
    Console.WriteLine($"{time:0.0} s, {w.Damage / time:0.0} potency in a second, idle {w.Idle:0.0} s");
    return;
}

if (args is ["plan", ..])
{
    // Whether it helps to know what the boss will do: plan [job] [levels]
    foreach (var job in Enum.GetValues<Played>().Where(x => args.Length == 1 || args[1] is "all" || x.ToString().Equals(args[1], StringComparison.OrdinalIgnoreCase)))
    {
        foreach (var level in args.Length > 2 ? args[2].Split(',').Select(int.Parse) : [50, 60, 70, 80, 90, 100])
            Console.WriteLine($"{job,-12} {level,3} {string.Join(" ", Phase.All.Select(x => ((Arena.Plan(job, level, x, true).Power / Arena.Plan(job, level, x, false).Power - 1) * 100).ToString("+0.0;-0.0;0.0").PadLeft(6)))}");
    }

    return;
}

if (args is ["heal", "log", ..])
{
    // heal log <job> <level> <number of the trouble> <own|old|hand>
    var (w, care) = Clinic.Play(Enum.Parse<Played>(args[2], true), int.Parse(args[3]), Trouble.All[int.Parse(args[4])], args[5] == "own", 0, isByHand: args[5] == "hand");
    foreach (var ((at, skill), health) in w.Log.Zip(w.HealthLog))
        Console.WriteLine($"{at,7:0.00} {health,4:0%} {(w.Fact(skill)!.Kind == TirelessCombat.Core.Jobs.SkillKind.Ability ? "    " : "")}{w.Fact(skill)!.Name}");
    Console.WriteLine($"{care.Power:0.0} potency in a second, {care.Deaths} deaths, lowest {care.Lowest:0%}, mana {care.Mana:0}");
    return;
}

if (args is ["openers", ..])
{
    // Whether a fixed opener is better than how our rotation starts by itself, in percent: openers [job] [levels] [buff of the others]
    var buff = args.Length > 3 ? double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : 1.15;
    var isFair = args is not [.., "late"];
    var lengths = new[] { 30, 60, 180, 420 };
    foreach (var job in Enum.GetValues<Played>().Where(x => args.Length == 1 || args[1] is "all" || x.ToString().Equals(args[1], StringComparison.OrdinalIgnoreCase)))
    {
        foreach (var level in args.Length > 2 ? args[2].Split(',').Select(int.Parse) : [70, 80, 90, 92, 100])
        {
            foreach (var opener in Openers.Of(job, level))
            {
                var stopped = "";
                var gains = lengths.Select(length => Enumerable.Range(0, 8).Average(luck =>
                {
                    var player = new OpenerPlayer(job, opener);
                    var with = Openers.Run(job, level, length, buff, luck, () => player, true, true).Power;
                    if (player.StoppedAt != 0)
                        stopped = $"stopped at step {player.StoppedAt} of {opener.OpenerActions.Count}, {player.StoppedWith}";
                    return (with / Openers.Run(job, level, length, buff, luck, () => Arena.Own(job), true, isFair).Power - 1) * 100;
                })).ToArray();
                Console.WriteLine($"| {job} | {level} | {opener.GetType().Name} | {string.Join(" | ", gains.Select(x => $"{x:+0.0;-0.0;0.0}"))} | {stopped} |");
            }
        }
    }

    return;
}

if (args is ["together", ..])
{
    // What it brings to wait for the burst of the others from the start on, in percent: together [job] [levels] [buff of the others]
    var buff = args.Length > 3 ? double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : 1.15;
    foreach (var job in Enum.GetValues<Played>().Where(x => args.Length == 1 || args[1] is "all" || x.ToString().Equals(args[1], StringComparison.OrdinalIgnoreCase)))
    {
        foreach (var level in args.Length > 2 ? args[2].Split(',').Select(int.Parse) : [50, 60, 70, 80, 90, 92, 100])
        {
            var gains = new[] { 30, 60, 180, 420 }.Select(length => Enumerable.Range(0, 8).Average(luck =>
                (Openers.Run(job, level, length, buff, luck, () => Arena.Own(job), true).Power / Openers.Run(job, level, length, buff, luck, () => Arena.Own(job)).Power - 1) * 100));
            Console.WriteLine($"| {job} | {level} | waits | {string.Join(" | ", gains.Select(x => $"{x:+0.0;-0.0;0.0}"))} |");
        }
    }

    return;
}

if (args is ["countdown", ..])
{
    // What it brings to use the countdown, in percent: countdown [job] [levels]
    foreach (var job in Enum.GetValues<Played>().Where(x => args.Length == 1 || args[1] is "all" || x.ToString().Equals(args[1], StringComparison.OrdinalIgnoreCase)))
    {
        foreach (var level in args.Length > 2 ? args[2].Split(',').Select(int.Parse) : [15, 30, 50, 60, 70, 80, 90, 100])
        {
            var gains = new[] { 30, 60, 180, 420 }.Select(length => Enumerable.Range(0, 8).Average(luck =>
                (Openers.Run(job, level, length, 1.15, luck, () => Arena.Own(job), true, true).Power / Openers.Run(job, level, length, 1.15, luck, () => Arena.Own(job), true).Power - 1) * 100));
            Console.WriteLine($"| {job} | {level} | counts | {string.Join(" | ", gains.Select(x => $"{x:+0.0;-0.0;0.0}"))} |");
        }
    }

    return;
}

if (args is ["openers log", ..])
{
    // What both do: "openers log" <job> <level> <number of the opener, or own>
    var (job, level) = (Enum.Parse<Played>(args[1], true), int.Parse(args[2]));
    var (power, w) = Openers.Run(job, level, 45, 1.15, 0, () => args[3] is "own" or "late" ? Arena.Own(job) : new OpenerPlayer(job, Openers.Of(job, level)[int.Parse(args[3])]), true, args[3] != "late");
    foreach (var (at, skill) in w.Log)
        Console.WriteLine($"{at - w.FightStart,7:0.00} {(w.Fact(skill)!.Kind == TirelessCombat.Core.Jobs.SkillKind.Ability ? "    " : "")}{w.Fact(skill)!.Name}");
    Console.WriteLine($"{power:0.0} potency in a second");
    return;
}

if (args is ["hand", ..])
{
    // The heal buttons for playing by hand, pressed at the same moments: hand [job] [levels]
    foreach (var job in Clinic.Healers.Concat(Clinic.SometimesHealers).Where(x => args.Length == 1 || args[1] is "all" || x.ToString().Equals(args[1], StringComparison.OrdinalIgnoreCase)))
    {
        Console.WriteLine($"\n### {job}\n");
        Console.WriteLine("| Level | Fight | Old: deaths | Ours: deaths | Old: lowest | Ours: lowest | Damage |");
        Console.WriteLine("|---|---|---:|---:|---:|---:|---:|");
        foreach (var level in args.Length > 2 ? args[2].Split(',').Select(int.Parse) : new[] { 30, 45, 53, 74, 92, 100 }.Where(x => x <= Arena.RulesOf(job).MaxLevel))
        {
            foreach (var trouble in Trouble.All.Where(x => x.Members == 4 || level >= 50))
            {
                var (old, own) = (Clinic.Run(job, level, trouble, false), Clinic.Run(job, level, trouble, false, isByHand: true));
                Console.WriteLine($"| {level} | {trouble.Name} | {old.Deaths} | {own.Deaths} | {old.Lowest:0%} | {own.Lowest:0%} | {(own.Power / old.Power - 1) * 100:+0.0;-0.0;0.0} |");
            }
        }
    }

    return;
}

if (args is ["heal", ..])
{
    // Whether everybody survives, and what is left for attacks: heal [job] [levels]
    foreach (var job in Clinic.Healers.Concat(Clinic.SometimesHealers).Where(x => args.Length == 1 || args[1] is "all" || x.ToString().Equals(args[1], StringComparison.OrdinalIgnoreCase)))
    {
        Console.WriteLine($"\n### {job}\n");
        Console.WriteLine("| Level | Fight | Old: deaths | Old, prepared: deaths | Ours: deaths | Old: lowest | Old, prepared: lowest | Ours: lowest | Damage | Damage, prepared |");
        Console.WriteLine("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var level in args.Length > 2 ? args[2].Split(',').Select(int.Parse) : new[] { 15, 30, 45, 53, 60, 74, 82, 92, 100 }.Where(x => x <= Arena.RulesOf(job).MaxLevel))
        {
            foreach (var trouble in Trouble.All.Where(x => x.Members == 4 || level >= 50))
            {
                var (old, prepared, own) = (Clinic.Run(job, level, trouble, false), Clinic.Run(job, level, trouble, false, prepares: true), Clinic.Run(job, level, trouble, true));
                Console.WriteLine($"| {level} | {trouble.Name} | {old.Deaths} | {prepared.Deaths} | {own.Deaths} | {old.Lowest:0%} | {prepared.Lowest:0%} | {own.Lowest:0%} | {(own.Power / old.Power - 1) * 100:+0.0;-0.0;0.0} | {(own.Power / prepared.Power - 1) * 100:+0.0;-0.0;0.0} |");
            }
        }
    }

    return;
}

if (args is ["tank", ..])
{
    // How much health a pull costs, and whether the tank survives it: tank [job] [levels] [how often]
    var tries = args.Length > 3 ? int.Parse(args[3]) : Arena.Tries;
    foreach (var job in Arena.Tanks.Concat(Arena.SometimesTanks).Where(x => args.Length == 1 || args[1] is "all" || x.ToString().Equals(args[1], StringComparison.OrdinalIgnoreCase)))
    {
        Console.WriteLine($"\n### {job}\n");
        Console.WriteLine("| Level | Enemies | Old: lost | Ours: lost | Old: lowest | Ours: lowest | Old: deaths | Ours: deaths |");
        Console.WriteLine("|---|---|---:|---:|---:|---:|---:|---:|");
        foreach (var level in args.Length > 2 ? args[2].Split(',').Select(int.Parse) : new[] { 15, 30, 38, 45, 53, 60, 74, 82, 92, 100 }.Where(x => x <= Arena.RulesOf(job).MaxLevel))
        {
            foreach (var pull in Pull.All)
            {
                var (old, own) = (Arena.Defend(job, level, pull, false, tries), Arena.Defend(job, level, pull, true, tries));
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
