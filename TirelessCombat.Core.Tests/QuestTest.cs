using TirelessCombat.Core.Jobs;
using TirelessCombat.Simulator;

namespace TirelessCombat.Core.Tests;

/// <summary>Whoever skips a quest of the job lacks its skill and all later ones, whatever the level is. The rotation has to do without them.</summary>
public class QuestTest
{
    /// <summary>Skills that come from a quest, from the game's own data (patch 7.58).</summary>
    private static readonly HashSet<uint> FromQuests =
    [
        // Paladin
        24, 27, 29, 30, 3538, 3539, 3540, 3541, 3542, 16457,
        // Warrior
        40, 46, 49, 51, 52, 3549, 3550, 3551, 3552, 7389, 16462,
        // DarkKnight
        3625, 3638, 3639, 3641, 3643, 7393, 16466, 16467, 25755, 36926,
        // Gunbreaker
        16155, 16156, 16157, 16158,
        // Dragoon
        85, 86, 90, 92, 96, 3554, 3555, 3556, 3557, 7400, 36953,
        // WhiteMage
        131, 135, 136, 137, 139, 140, 3568, 3569, 3570, 3571, 7430, 7433,
        // Scholar
        185, 186, 188, 189, 3583, 3584, 3586, 3587, 7437,
        // Astrologian
        3598, 3601, 3613, 3615, 16553,
        // Sage
        24311,
        // Reaper
        24394, 24395, 24396, 24397,
        // RedMage
        7521, 7526,
        // BlackMage
        153, 154, 156, 157, 158, 159, 162, 3573, 3576, 3577, 7422,
        // Summoner
        172, 3578, 3579, 3581, 3582, 7427, 7429, 16510, 25803, 25805, 25806, 25807, 25809, 25811, 25812, 25813, 25817, 25818, 25819, 25820, 25821,
        // Monk
        69, 70, 3543, 3545, 3547, 4262, 7396, 16473, 25761, 25763, 25764, 25765, 25882, 36940, 36941, 36942,
        // Samurai
        7496,
        // Ninja
        2247, 2248, 2259, 2261, 2263, 2264, 2265, 2266, 2267, 2268, 2269, 2270, 2271, 2272, 3563, 3566, 7403, 16488, 18805, 18806, 18807, 18873, 18874, 18875, 18876, 18877, 18878, 18879, 18880, 18881,
        // Bard
        113, 114, 116, 117, 118, 3558, 3559, 3560, 3562, 7409,
        // Machinist
        2864, 2890, 7410, 7411, 7412, 7418, 16497, 16498, 16889, 17209,
        // Dancer
        15998, 16004, 16193, 16194, 16195, 16196,
    ];

    public static TheoryData<Played> All => [.. Enum.GetValues<Played>()];

    [Theory]
    [MemberData(nameof(All))]
    public void A_skipped_quest_stops_nobody(Played job)
    {
        var rotation = Arena.RotationOf(job);
        var linked = rotation.Skills.Where(x => FromQuests.Contains(x.Id)).ToArray();
        foreach (var skipped in linked.Select(x => x.Level).Distinct())
        {
            var missing = linked.Where(x => x.Level >= skipped).Select(x => x.Id).ToArray();
            foreach (var (level, enemies) in new[] { (skipped, 1), (skipped + 5, 1), (skipped + 5, 3), (skipped + 30, 1), (skipped + 30, 4) })
            {
                var max = Math.Min(level, Arena.RulesOf(job).MaxLevel);
                var (some, player) = Play(job, max, enemies, missing);
                var (full, _) = Play(job, max, enemies, []);
                Assert.True(some.Idle < full.Idle + 2.5, $"{job} without the quest of level {skipped} stands still for {some.Idle:0.0} s at level {max} against {enemies}");
                Assert.True(player.Refused.All(x => x == 0), $"{job} without the quest of level {skipped} presses {string.Join(", ", player.Refused.Select(x => some.Fact(x)?.Name))} at level {max} against {enemies}");
            }
        }
    }

    private static (World World, OwnPlayer Player) Play(Played job, int level, int enemies, uint[] missing)
    {
        var w = new World(Arena.RulesOf(job), level, 1);
        w.Unlearn(missing);
        var player = new OwnPlayer(Arena.RotationOf(job));
        Arena.Play(w, player, [[.. Enumerable.Repeat(1e9, enemies)]], 0, false, 60);
        return (w, player);
    }
}
