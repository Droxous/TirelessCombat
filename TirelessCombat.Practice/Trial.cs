using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;

namespace TirelessCombat.Simulator;

/// <param name="Level">It is cut to what the job has.</param>
/// <param name="Seconds">How long a fight takes, roughly.</param>
/// <param name="GroupFrom">So many enemies are hit all at once. 0 leaves it to the rotation.</param>
/// <param name="Walks">The character has to walk now and then, but stays in reach.</param>
public sealed record Setup(int Level, int Enemies = 1, double Seconds = 60, int GroupFrom = 0, bool Walks = false)
{
    /// <summary>Skills that the character doesn't have.</summary>
    public IReadOnlyCollection<uint> Without { get; init; } = [];
}

/// <summary>Plays a fight in numbers, to see what something costs or brings.</summary>
public static class Trial
{
    /// <summary>With fewer, luck would decide.</summary>
    private const int Tries = 12;

    /// <summary>What the others of a group do, compared with the character.</summary>
    private const double Friends = 1.5;

    /// <summary>Own damage in a second, for each setup. Every one gets the same enemies and the same luck, so they can be compared.</summary>
    /// <remarks>It takes a moment and uses one core. Not for the thread that draws the game.</remarks>
    public static double[] Run(IRotation rotation, IReadOnlyList<Setup> setups, CancellationToken stop = default)
    {
        if (setups.Count == 0)
            return [];
        var rules = Roster.Rules[rotation.GetType()];
        var first = setups[0];
        // All of them fight against what fits to the first one.
        var strength = Strength(rotation, rules, LevelOf(rules(), first), stop);
        return [.. setups.Select(x => Enumerable.Range(0, Tries).Average(luck =>
        {
            stop.ThrowIfCancellationRequested();
            var fight = new Fight("", x.Enemies, x.Seconds, 1, x.Enemies > 1 ? Friends : 0, x.Walks);
            var w = new World(rules(), LevelOf(rules(), x), luck) { IsBoss = fight.IsBoss };
            w.Unlearn(x.Without);
            var time = Arena.Play(w, new OwnPlayer(rotation, x.GroupFrom), Arena.Waves(fight, strength, luck), fight.Friends * strength, fight.Enemies > 1, x.Seconds * 4, x.Walks);
            return w.Damage / time;
        }))];
    }

    private static int LevelOf(JobRules rules, Setup setup) => Math.Clamp(setup.Level, 1, rules.MaxLevel);

    private static double Strength(IRotation rotation, Func<JobRules> rules, int level, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        var w = new World(rules(), level) { IsBoss = true };
        Arena.Play(w, new OwnPlayer(rotation), [[1e9]], 0, false, 120);
        return w.Damage / 120;
    }
}
