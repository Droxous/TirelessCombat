using System.Reflection;
using Dalamud.Game.ClientState.Objects.Types;
using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;
using TirelessCombat.Simulator.Jobs;
using WrathCombo.Combos.PvE;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;

namespace TirelessCombat.Simulator;

public enum Played
{
    Paladin,
    Warrior,
    DarkKnight,
    Gunbreaker,
    Dragoon,
    WhiteMage,
    Sage,
    Scholar,
    Astrologian,
    Reaper,
    Viper,
    RedMage,
    BlackMage,
    Summoner,
    Pictomancer,
    Monk,
    Samurai,
    Ninja,
    Bard,
    Machinist,
    Dancer,
}

/// <summary>What the simulator needs to play a job on both sides.</summary>
/// <param name="Old">The simple mode for one enemy, and the one for groups.</param>
/// <param name="Heals">The same for healing, if the job heals others.</param>
/// <param name="Keeps">The old job remembers things between two looks, in one place for all. So it plays one fight at a time, and forgets them before the next.</param>
internal sealed record Entry(IRotation Own, Func<JobRules> Rules, Func<(CustomCombo Single, CustomCombo Group)> Old, Type? Keeps = null, Func<(CustomCombo Single, CustomCombo Group)>? Heals = null)
{
    public static readonly Dictionary<Played, Entry> All = new()
    {
        [Played.Paladin] = new(new Paladin(), () => new PaladinRules(), () => (new PLD.PLD_ST_SimpleMode(), new PLD.PLD_AoE_SimpleMode())),
        [Played.Warrior] = new(new Warrior(), () => new WarriorRules(), () => (new WAR.WAR_ST_Simple(), new WAR.WAR_AoE_Simple())),
        [Played.DarkKnight] = new(new DarkKnight(), () => new DarkKnightRules(), () => (new DRK.DRK_ST_Simple(), new DRK.DRK_AoE_Simple()), typeof(DRK)),
        [Played.Gunbreaker] = new(new Gunbreaker(), () => new GunbreakerRules(), () => (new GNB.GNB_ST_Simple(), new GNB.GNB_AoE_Simple())),
        [Played.Dragoon] = new(new Dragoon(), () => new DragoonRules(), () => (new DRG.DRG_ST_SimpleMode(), new DRG.DRG_AoE_SimpleMode())),
        [Played.WhiteMage] = new(new WhiteMage(), () => new WhiteMageRules(), () => (new WHM.WHM_ST_Simple_DPS(), new WHM.WHM_AoE_Simple_DPS()), Heals: () => (new WHM.WHM_SimpleST_Heals(), new WHM.WHM_Simple_AoEHeals())),
        [Played.Sage] = new(new Sage(), () => new SageRules(), () => (new SGE.SGE_ST_Simple_DPS(), new SGE.SGE_AoE_Simple_DPS()), Heals: () => (new SGE.SGE_ST_Simple_Heal(), new SGE.SGE_AoE_Simple_Heal())),
        [Played.Scholar] = new(new Scholar(), () => new ScholarRules(), () => (new SCH.SCH_ST_Simple_DPS(), new SCH.SCH_AoE_Simple_DPS()), Heals: () => (new SCH.SCH_Simple_ST_Heal(), new SCH.SCH_Simple_AoE_Heal())),
        [Played.Astrologian] = new(new Astrologian(), () => new AstrologianRules(), () => (new AST.AST_ST_Simple_DPS(), new AST.AST_AOE_Simple_DPS()), typeof(AST), () => (new AST.AST_Simple_ST_Heals(), new AST.AST_Simple_AoE_Heals())),
        [Played.Reaper] = new(new Reaper(), () => new ReaperRules(), () => (new RPR.RPR_ST_SimpleMode(), new RPR.RPR_AoE_SimpleMode())),
        [Played.Viper] = new(new Viper(), () => new ViperRules(), () => (new VPR.VPR_ST_SimpleMode(), new VPR.VPR_AoE_SimpleMode())),
        [Played.RedMage] = new(new RedMage(), () => new RedMageRules(), () => (new RDM.RDM_ST_SimpleMode(), new RDM.RDM_AoE_SimpleMode())),
        [Played.BlackMage] = new(new BlackMage(), () => new BlackMageRules(), () => (new BLM.BLM_ST_SimpleMode(), new BLM.BLM_AoE_SimpleMode())),
        [Played.Summoner] = new(new Summoner(), () => new SummonerRules(), () => (new SMN.SMN_Simple_Combo(), new SMN.SMN_Simple_Combo_AoE())),
        [Played.Pictomancer] = new(new Pictomancer(), () => new PictomancerRules(), () => (new PCT.PCT_ST_SimpleMode(), new PCT.PCT_AoE_SimpleMode())),
        [Played.Monk] = new(new Monk(), () => new MonkRules(), () => (new MNK.MNK_ST_SimpleMode(), new MNK.MNK_AoE_SimpleMode())),
        [Played.Samurai] = new(new Samurai(), () => new SamuraiRules(), () => (new SAM.SAM_ST_SimpleMode(), new SAM.SAM_AoE_SimpleMode())),
        [Played.Ninja] = new(new Ninja(), () => new NinjaRules(), () => (new NIN.NIN_ST_SimpleMode(), new NIN.NIN_AoE_SimpleMode())),
        [Played.Bard] = new(new Bard(), () => new BardRules(), () => (new BRD.BRD_ST_SimpleMode(), new BRD.BRD_AoE_SimpleMode())),
        [Played.Machinist] = new(new Machinist(), () => new MachinistRules(), () => (new MCH.MCH_ST_SimpleMode(), new MCH.MCH_AoE_SimpleMode()), typeof(MCH)),
        [Played.Dancer] = new(new Dancer(), () => new DancerRules(), () => (new DNC.DNC_ST_SimpleMode(), new DNC.DNC_AoE_SimpleMode()), typeof(DNC)),
    };
}

/// <summary>Presses the buttons in the simulated world.</summary>
public abstract class SimPlayer
{
    /// <summary>Only one of those that share it plays at a time.</summary>
    public virtual object Gate { get; } = new();

    public abstract void Start(World w);

    public abstract void Play(World w);
}

/// <summary>Our own rotation.</summary>
public sealed class OwnPlayer(IRotation rotation) : SimPlayer
{
    private readonly HealthWatch health = new();
    private SimBattle battle = null!;
    private IBattle seen = null!;
    private double looked;

    /// <summary>Skills that were chosen although they can't be used, not even with the next turn.</summary>
    public HashSet<uint> Refused { get; } = [];

    public override void Start(World w)
    {
        this.battle = new SimBattle(w);
        this.seen = w.Outlook is { } next ? new PlannedBattle(this.battle, rotation, next) : this.battle;
        this.looked = 0;
    }

    public override void Play(World w)
    {
        if (w.Now - this.looked > 0.24)
        {
            this.looked = w.Now;
            this.health.Look(w.Now, w.HealthShare);
            this.battle.Lives.Look(w.Now, w.InFight ? w.Alive.Select(x => ((ulong)w.Enemies.IndexOf(x), x.Health)) : []);
        }

        if (w.InFight && w.EnemyHit > 0)
        {
            var defence = rotation.Defend(this.battle, new Threat
            {
                Health = (float)w.HealthShare,
                Loss = this.health.Loss,
                Attackers = w.Alive.Count(x => x.Distance <= 3),
                BigHitIn = w.BigHitIn > 0 && !w.BigHitIsForAll ? (float)w.BigHitIn : float.PositiveInfinity,
                HitForAllIn = w.BigHitIn > 0 && w.BigHitIsForAll ? (float)w.BigHitIn : float.PositiveInfinity,
            });
            if (!defence.IsNone && w.Use(defence.Skill, w.Target))
                return;
        }

        var count = w.Alive.Count(x => x.Distance <= 5);
        var choice = rotation.Next(this.seen, count >= rotation.GroupFrom(this.seen) ? Aimed.Group : Aimed.Single);
        var target = choice.Spreads != 0 ? this.battle.Spread(choice.Skill, choice.Spreads) ?? w.Target : w.Target;
        // A weaponskill may be chosen early. An ability has to work at once.
        if (!w.Use(choice.Skill, target) && w.InFight && target is not null && w.Now >= w.LockEnd && w.Now >= w.CastEnd && (w.TurnLeft <= 0 || w.Fact(choice.Skill) is { Kind: SkillKind.Ability } && !w.Rules.TakesTurn(choice.Skill))
            // Without Lucid Dreaming mana runs out in a long fight, whatever is played.
            && (w.Level >= 14 || w.Mana >= w.ManaFor(choice.Skill)))
            this.Refused.Add(choice.Skill);
    }
}

/// <summary>The simple mode of Wrath Combo, in its own code.</summary>
public sealed class OldPlayer(Played job) : SimPlayer
{
    /// <summary>From how many enemies on Wrath Combo uses its mode for groups, as it comes.</summary>
    private const int GroupFrom = 3;

    private readonly uint single = Entry.All[job].Own.Buttons(Aimed.Single)[0];
    private readonly uint group = Entry.All[job].Own.Buttons(Aimed.Group)[0];
    private (CustomCombo Single, CustomCombo Group) modes;

    public override object Gate { get; } = Entry.All[job].Keeps ?? new object();

    public override void Start(World w)
    {
        Seam.World = w;
        CustomComboFunctions.ForgetHandlers();
        if (Entry.All[job].Keeps is { } keeps)
            Forget(keeps);
        this.modes = Entry.All[job].Old();
        w.Changed = CustomComboFunctions.TellHandlers;
    }

    /// <summary>It changes while the old code plays.</summary>
    internal static bool IsKept(FieldInfo x) => x is { IsLiteral: false, IsInitOnly: false } && (x.FieldType.IsValueType || x.FieldType == typeof(IGameObject));

    private static void Forget(Type type)
    {
        foreach (var x in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Where(x => IsKept(x)))
            x.SetValue(null, null);
        foreach (var x in type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Where(x => !x.ContainsGenericParameters && x.Name != "Config"))
            Forget(x);
    }

    public override void Play(World w)
    {
        Seam.World = w;
        w.Other = null;
        var button = w.Rules.Now(w, this.group);
        var isGroup = w.Knows(this.group) && w.HitBy(w.Knows(button) ? button : this.group, w.Target).Count() >= GroupFrom;
        var skill = isGroup ? this.modes.Group.Play(this.group) : this.modes.Single.Play(this.single);
        if (w.Other is { Enemy: null } ally && ally.Skill == skill)
            w.Use(skill, w.Target, ally.Self ? null : ally.Friend, true);
        else
            w.Use(skill, w.Other is { Enemy: { } other } instead && instead.Skill == skill ? other : w.Target);
    }
}
