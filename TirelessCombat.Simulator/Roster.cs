using TirelessCombat.Core.Jobs;
using TirelessCombat.Simulator.Jobs;

namespace TirelessCombat.Simulator;

/// <summary>Which rules of the game belong to which rotation.</summary>
public static class Roster
{
    public static readonly Dictionary<Type, Func<JobRules>> Rules = new()
    {
        [typeof(Paladin)] = () => new PaladinRules(),
        [typeof(Warrior)] = () => new WarriorRules(),
        [typeof(DarkKnight)] = () => new DarkKnightRules(),
        [typeof(Gunbreaker)] = () => new GunbreakerRules(),
        [typeof(Dragoon)] = () => new DragoonRules(),
        [typeof(WhiteMage)] = () => new WhiteMageRules(),
        [typeof(Sage)] = () => new SageRules(),
        [typeof(Scholar)] = () => new ScholarRules(),
        [typeof(Astrologian)] = () => new AstrologianRules(),
        [typeof(Reaper)] = () => new ReaperRules(),
        [typeof(Viper)] = () => new ViperRules(),
        [typeof(RedMage)] = () => new RedMageRules(),
        [typeof(BlackMage)] = () => new BlackMageRules(),
        [typeof(Summoner)] = () => new SummonerRules(),
        [typeof(Pictomancer)] = () => new PictomancerRules(),
        [typeof(Monk)] = () => new MonkRules(),
        [typeof(Samurai)] = () => new SamuraiRules(),
        [typeof(Ninja)] = () => new NinjaRules(),
        [typeof(Bard)] = () => new BardRules(),
        [typeof(Machinist)] = () => new MachinistRules(),
        [typeof(Dancer)] = () => new DancerRules(),
        [typeof(BlueMage)] = () => new BlueMageRules(),
        [typeof(Beastmaster)] = () => new BeastmasterRules(),
    };
}
