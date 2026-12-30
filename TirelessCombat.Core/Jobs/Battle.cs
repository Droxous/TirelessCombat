namespace TirelessCombat.Core.Jobs;

/// <summary>Whether to play for one enemy or for all that stand around.</summary>
public enum Aimed
{
    Single,
    Group,
}

/// <summary>What the gauge of a job counts.</summary>
public enum Gauge
{
    /// <summary>Dragoon: Firstminds' Focus, 0 to 2.</summary>
    Focus,

    /// <summary>Dragoon: seconds of Life of the Dragon that are left.</summary>
    Dragon,

    /// <summary>Paladin: oath, 0 to 100.</summary>
    Oath,

    /// <summary>Warrior: Beast Gauge, 0 to 100.</summary>
    Beast,

    /// <summary>Dark Knight: Blood Gauge, 0 to 100.</summary>
    Blood,

    /// <summary>Dark Knight: seconds of Darkside that are left.</summary>
    Darkside,

    /// <summary>Dark Knight: 1 if the next Edge or Flood costs nothing.</summary>
    DarkArts,

    /// <summary>Gunbreaker: cartridges, 0 to 6.</summary>
    Cartridges,

    /// <summary>White Mage: lilies, 0 to 3.</summary>
    Lilies,

    /// <summary>White Mage: how far the blood lily is, 0 to 3.</summary>
    BloodLilies,

    /// <summary>White Mage: seconds until the next lily.</summary>
    NextLily,

    /// <summary>Sage: Addersgall, 0 to 3.</summary>
    Addersgall,

    /// <summary>Sage: seconds until the next Addersgall.</summary>
    NextAddersgall,

    /// <summary>Sage: Addersting, 0 to 3.</summary>
    Addersting,

    /// <summary>Scholar: Aetherflow, 0 to 3.</summary>
    Flow,

    /// <summary>Scholar: 1 if the faerie or Seraph is there.</summary>
    Faerie,

    /// <summary>Scholar: Faerie Gauge, 0 to 100.</summary>
    FaeriePower,

    /// <summary>Astrologian: the card that makes somebody hit harder. 1 the Balance, 2 the Spear.</summary>
    DamageCard,

    /// <summary>Astrologian: 1 the Arrow, 2 the Bole.</summary>
    GuardCard,

    /// <summary>Astrologian: 1 the Spire, 2 the Ewer.</summary>
    HealCard,

    /// <summary>Astrologian: 1 the Lord, 2 the Lady of Crowns.</summary>
    CrownCard,

    /// <summary>Scholar: seconds until Seraph leaves.</summary>
    Seraph,
    /// <summary>Reaper: Soul Gauge, 0 to 100.</summary>
    Soul,

    /// <summary>Reaper: Shroud Gauge, 0 to 100.</summary>
    Shroud,

    /// <summary>Reaper: Lemure Shroud, 0 to 5. What is left of the avatar.</summary>
    Lemure,

    /// <summary>Reaper: Void Shroud, 0 to 5.</summary>
    Void,

    /// <summary>Viper: Rattling Coils, 0 to 3.</summary>
    Coils,

    /// <summary>Viper: Serpent Offerings, 0 to 100.</summary>
    Offerings,

    /// <summary>Viper: Anguine Tribute, 0 to 5. How many hits are left after Reawaken.</summary>
    Tribute,

    /// <summary>Viper: the last hit with the double blade. 1 Vicewinder, 2 and 3 the coils of Hunter and Swiftskin, 4 Vicepit, 5 and 6 their dens. 0 if there is nothing to go on with.</summary>
    DoubleBlade,

    /// <summary>Red Mage: white mana, 0 to 100.</summary>
    WhiteMana,

    /// <summary>Red Mage: black mana, 0 to 100.</summary>
    BlackMana,

    /// <summary>Red Mage: Mana Stacks, 0 to 3. Hits with the enchanted blade.</summary>
    ManaStacks,
    /// <summary>Black Mage: stacks of Astral Fire, 1 to 3, or of Umbral Ice, -1 to -3. 0 if there is neither.</summary>
    Element,

    /// <summary>Black Mage: Umbral Hearts, 0 to 3.</summary>
    Hearts,

    /// <summary>Black Mage: Astral Soul, 0 to 6.</summary>
    Souls,

    /// <summary>Black Mage: Polyglot, 0 to 3.</summary>
    Polyglot,

    /// <summary>Black Mage: seconds until the next Polyglot.</summary>
    NextPolyglot,

    /// <summary>Black Mage: 1 if Paradox can be used.</summary>
    Paradox,

    /// <summary>Summoner: 1 if Carbuncle or somebody in its place is there.</summary>
    Helper,

    /// <summary>Summoner: seconds that Aethercharge, Bahamut or Phoenix are left.</summary>
    Trance,

    /// <summary>Summoner: Aetherflow, 0 to 2.</summary>
    Aetherflow,

    /// <summary>Summoner: how many spells of the last gem are left, 0 to 4.</summary>
    Attunement,

    /// <summary>Summoner: 1 if Ruby or Ifrit can be summoned.</summary>
    Ruby,

    /// <summary>Summoner: 1 if Topaz or Titan can be summoned.</summary>
    Topaz,

    /// <summary>Summoner: 1 if Emerald or Garuda can be summoned.</summary>
    Emerald,

    /// <summary>Pictomancer: the palette, 0 to 100.</summary>
    Palette,

    /// <summary>Pictomancer: drops of paint, 0 to 5.</summary>
    Paint,

    /// <summary>Pictomancer: 1 if a creature is painted.</summary>
    Creature,

    /// <summary>Pictomancer: 1 if a weapon is painted.</summary>
    Weapon,

    /// <summary>Pictomancer: 1 if a landscape is painted.</summary>
    Landscape,

    /// <summary>Pictomancer: 1 if the portrait of Moogle or Madeen is ready.</summary>
    Portrait,
    /// <summary>Monk: chakra, 0 to 5, up to 10 under Brotherhood.</summary>
    Chakra,

    /// <summary>Monk: 1 if the Lunar Nadi is open.</summary>
    LunarNadi,

    /// <summary>Monk: 1 if the Solar Nadi is open.</summary>
    SolarNadi,

    /// <summary>Monk: how many of the next opo-opo hits are stronger.</summary>
    OpoOpoFury,

    /// <summary>Monk: how many of the next raptor hits are stronger.</summary>
    RaptorFury,

    /// <summary>Monk: how many of the next coeurl hits are stronger.</summary>
    CoeurlFury,

    /// <summary>Monk: Opo-opo Chakra from Perfect Balance, 0 to 3.</summary>
    OpoOpoChakra,

    /// <summary>Monk: Raptor Chakra from Perfect Balance, 0 to 3.</summary>
    RaptorChakra,

    /// <summary>Monk: Coeurl Chakra from Perfect Balance, 0 to 3.</summary>
    CoeurlChakra,

    /// <summary>Monk: seconds until the chakra from Perfect Balance are gone.</summary>
    Blitz,

    /// <summary>Samurai: Kenki, 0 to 100.</summary>
    Kenki,

    /// <summary>Samurai: stacks of Meditation, 0 to 3.</summary>
    Meditation,

    /// <summary>Samurai: 1 if Setsu is there.</summary>
    Setsu,

    /// <summary>Samurai: 1 if Getsu is there.</summary>
    Getsu,

    /// <summary>Samurai: 1 if Ka is there.</summary>
    Ka,

    /// <summary>Ninja: Ninki, 0 to 100.</summary>
    Ninki,

    /// <summary>Ninja: how many of the next Aeolian Edges are stronger, 0 to 5.</summary>
    Kazematoi,
    /// <summary>Bard: the song, 0 for none, 1 Mage's Ballad, 2 Army's Paeon, 3 the Wanderer's Minuet.</summary>
    Song,

    /// <summary>Bard: seconds of the song that are left.</summary>
    SongLeft,

    /// <summary>Bard: stacks of Repertoire, up to 3 or 4.</summary>
    Repertoire,

    /// <summary>Bard: Soul Voice, 0 to 100.</summary>
    SoulVoice,

    /// <summary>Bard: different songs since the last Radiant Finale, 0 to 3.</summary>
    Coda,

    /// <summary>Machinist: heat, 0 to 100.</summary>
    Heat,

    /// <summary>Machinist: battery, 0 to 100.</summary>
    Battery,

    /// <summary>Machinist: seconds that the turret or the Queen stays, 0 if there is none.</summary>
    Robot,

    /// <summary>Dancer: feathers, 0 to 4.</summary>
    Feathers,

    /// <summary>Dancer: Esprit, 0 to 100.</summary>
    Esprit,

    /// <summary>Dancer: steps of the dance that are done.</summary>
    DanceSteps,

    /// <summary>Dancer: the skill that is the next step of the dance, 0 if there is none.</summary>
    NextStep,

    /// <summary>Blue Mage: how many enemies hit the character.</summary>
    Attackers,

    /// <summary>Blue Mage: 1 if nobody else is in a duty made for several. Only then Basic Instinct works.</summary>
    Alone,

    /// <summary>Blue Mage: the own health, 0 to 1.</summary>
    OwnHealth,

    /// <summary>Beastmaster: the own TP, 0 to 250.</summary>
    PlayerPower,

    /// <summary>Beastmaster: the TP of the beast, 0 to 250. All beasts share it.</summary>
    BeastPower,

    /// <summary>Beastmaster: Mastered Instinct, 0 to 3. For Rally.</summary>
    MasterInstinct,

    /// <summary>Beastmaster: Natural Instinct, 0 to 3. For Rallying Cheer.</summary>
    PetInstinct,

    /// <summary>Beastmaster: combos in a row.</summary>
    ComboChain,

    /// <summary>Beastmaster: 1 if a beast is there.</summary>
    HasBeast,

    /// <summary>Beastmaster: the horn that called the beast, 1 to 3. 0 if there is none.</summary>
    Horn,

    /// <summary>Beastmaster: the affinity of Trick with the beast that is there. 1 Volant, 2 Rampant, 3 Durant, 4 Eldritch, 0 if there is none.</summary>
    BeastAffinity,

    /// <summary>Beastmaster: 1 if Tempered Release would cost the beast its life.</summary>
    DeadlyRelease,

    /// <summary>Beastmaster: the horns that have a beast to call. 1 for the first one, 2 for the second and 4 for the third, all added up.</summary>
    Beasts,
}

/// <summary>
/// Everything a rotation may know about the fight. The plugin reads it from the game, the simulator from its own world,
/// so that the same rotation plays in both. All times are in seconds.
/// </summary>
public interface IBattle
{
    int Level { get; }

    /// <summary>False before the pull.</summary>
    bool InFight { get; }

    /// <summary>Learned. Many skills need a quest, so the level alone doesn't tell.</summary>
    bool Knows(uint skill);

    /// <summary>What the button does at the moment.</summary>
    uint Now(uint skill);

    /// <summary>Until it can be used again. With charges: until there is one.</summary>
    float Wait(uint skill);

    /// <summary>Until all charges are back.</summary>
    float WaitForAll(uint skill);

    int Charges(uint skill);

    /// <summary>Until the next weaponskill or spell.</summary>
    float TurnLeft { get; }

    /// <summary>How long one weaponskill takes.</summary>
    float Turn { get; }

    /// <summary>Until the last skill lets go of the character.</summary>
    float Locked { get; }

    /// <summary>Abilities used since the last weaponskill.</summary>
    int Woven { get; }

    /// <summary>How many of them fit in between.</summary>
    int MaxWoven { get; }

    bool HasWoven(uint skill);

    /// <summary>The last hit of the combo, 0 if there is none.</summary>
    uint Combo { get; }

    /// <summary>How long an own effect lasts, 0 if there is none.</summary>
    float Mine(uint status);

    int Stacks(uint status);

    /// <summary>How long an own effect on the enemy lasts, 0 if there is none.</summary>
    float OnTarget(uint status);

    float Count(Gauge gauge);

    int Mana { get; }

    int ManaFor(uint skill);

    bool HasTarget { get; }

    bool InReach(uint skill);

    /// <summary>How many enemies the skill would hit.</summary>
    int Hits(uint skill);

    bool IsMoving { get; }

    /// <summary>How long the fight has lasted.</summary>
    float FightTime { get; }

    /// <summary>How long the enemy will live, a guess. Infinite if nobody knows.</summary>
    float TargetLife { get; }

    /// <summary>How long the last one of all enemies will live, a guess.</summary>
    float FightLeft { get; }

    /// <summary>Another enemy in reach doesn't have this effect and will live at least so long.</summary>
    bool CanSpread(uint skill, uint status, float life);
}

/// <param name="Skill">0 if there is nothing to do.</param>
/// <param name="Why">For the player.</param>
/// <param name="Spreads">An effect of this skill. It goes to another enemy in reach that doesn't have it yet, not to the target.</param>
public readonly record struct Choice(uint Skill, string Why, uint Spreads = 0)
{
    public static readonly Choice None = new(0, "");

    public bool IsNone => this.Skill == 0;
}

/// <summary>Plays one job.</summary>
public interface IRotation
{
    /// <summary>Its number in the game, and that of the class it comes from, 0 if there is none.</summary>
    (uint Job, uint Class) Numbers { get; }

    SkillFact[] Skills { get; }

    Sources About { get; }

    /// <summary>The buttons that it plays on. The first one also tells how long a turn is.</summary>
    uint[] Buttons(Aimed aimed);

    /// <summary>From how many enemies on it is better to hit them all at once.</summary>
    int GroupFrom(IBattle battle);

    Choice Next(IBattle battle, Aimed aimed);

    /// <summary>The weaponskill that would come next, and whether it wants a side of the enemy.</summary>
    Choice NextTurn(IBattle battle, Aimed aimed);

    /// <summary>From where on the enemy a skill does more: 1 for the flank, 2 for the rear, 0 for anywhere.</summary>
    int SideOf(uint skill) => 0;

    /// <summary>Any skill besides its own next one would spoil what it is doing, for example hand signs or a dance.</summary>
    bool IsBusy(IBattle battle) => false;

    /// <summary>What to do while the group counts down. The first hit should come when it ends.</summary>
    /// <param name="left">Seconds until the end of the countdown.</param>
    Choice BeforePull(IBattle battle, float left) => Countdown.Usual(this, battle, left);

    /// <summary>What a tank does for itself.</summary>
    Choice Defend(IBattle battle, Threat threat) => Choice.None;

    /// <summary>Helps those who are attacked. This matters most in story fights, where the fight is lost when one of them dies.</summary>
    /// <param name="allies">Without the character.</param>
    /// <param name="hasHealer">Somebody else heals.</param>
    /// <param name="mayUse">Whether the skill reaches this ally.</param>
    Help Protect(IBattle battle, Threat threat, IReadOnlyList<Ally> allies, bool hasHealer, Func<uint, ulong, bool> mayUse) => Help.None;
}

/// <summary>All jobs that have a rotation of their own.</summary>
public static class Rotations
{
    public static readonly IRotation[] All =
    [
        new Paladin(),
        new Warrior(),
        new DarkKnight(),
        new Gunbreaker(),
        new Dragoon(),
        new WhiteMage(),
        new Scholar(),
        new Astrologian(),
        new Sage(),
        new Reaper(),
        new Viper(),
        new RedMage(),
        new BlackMage(),
        new Summoner(),
        new Pictomancer(),
        new Monk(),
        new Samurai(),
        new Ninja(),
        new Bard(),
        new Machinist(),
        new Dancer(),
        new BlueMage(),
        new Beastmaster(),
    ];

    /// <param name="job">The number of a job or class.</param>
    public static IRotation? Of(uint job) => All.FirstOrDefault(x => x.Numbers.Job == job || x.Numbers.Class == job && job != 0);
}

public static class BattleExtensions
{
    /// <summary>Learned and usable now or with the next turn.</summary>
    public static bool IsReady(this IBattle battle, uint skill) => battle.Knows(skill) && battle.Wait(skill) <= 0;

    /// <summary>An ability fits in without delaying the next weaponskill.</summary>
    /// <param name="length">How long it holds the character.</param>
    public static bool Fits(this IBattle battle, float length = 0.6f) =>
        battle.Woven < battle.MaxWoven && battle.Locked <= 0.6f && battle.TurnLeft > battle.Locked + length;
}
