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
    BlueMage,
    Beastmaster,
}

/// <summary>What the simulator needs to play a job on both sides.</summary>
/// <param name="Old">The simple mode for one enemy, and the one for groups.</param>
/// <param name="Heals">The same for healing, if the job heals others.</param>
/// <param name="AsTank">What is different if the job can be a tank too, with another set of skills.</param>
/// <param name="AsHealer">The same for healing. Without it the job always is a healer if it heals.</param>
/// <param name="Keeps">The old job remembers things between two looks, in one place for all. So it plays one fight at a time, and forgets them before the next.</param>
internal sealed record Entry(IRotation Own, Func<(CustomCombo Single, CustomCombo Group)> Old, Type? Keeps = null, Func<(CustomCombo Single, CustomCombo Group)>? Heals = null, (Func<JobRules> Rules, Func<(CustomCombo Single, CustomCombo Group)> Old)? AsTank = null, Func<JobRules>? AsHealer = null)
{
    public Func<JobRules> Rules => Roster.Rules[this.Own.GetType()];

    public static readonly Dictionary<Played, Entry> All = new()
    {
        [Played.Paladin] = new(new Paladin(), () => (new PLD.PLD_ST_SimpleMode(), new PLD.PLD_AoE_SimpleMode())),
        [Played.Warrior] = new(new Warrior(), () => (new WAR.WAR_ST_Simple(), new WAR.WAR_AoE_Simple())),
        [Played.DarkKnight] = new(new DarkKnight(), () => (new DRK.DRK_ST_Simple(), new DRK.DRK_AoE_Simple()), typeof(DRK)),
        [Played.Gunbreaker] = new(new Gunbreaker(), () => (new GNB.GNB_ST_Simple(), new GNB.GNB_AoE_Simple())),
        [Played.Dragoon] = new(new Dragoon(), () => (new DRG.DRG_ST_SimpleMode(), new DRG.DRG_AoE_SimpleMode())),
        [Played.WhiteMage] = new(new WhiteMage(), () => (new WHM.WHM_ST_Simple_DPS(), new WHM.WHM_AoE_Simple_DPS()), Heals: () => (new WHM.WHM_SimpleST_Heals(), new WHM.WHM_Simple_AoEHeals())),
        [Played.Sage] = new(new Sage(), () => (new SGE.SGE_ST_Simple_DPS(), new SGE.SGE_AoE_Simple_DPS()), Heals: () => (new SGE.SGE_ST_Simple_Heal(), new SGE.SGE_AoE_Simple_Heal())),
        [Played.Scholar] = new(new Scholar(), () => (new SCH.SCH_ST_Simple_DPS(), new SCH.SCH_AoE_Simple_DPS()), Heals: () => (new SCH.SCH_Simple_ST_Heal(), new SCH.SCH_Simple_AoE_Heal())),
        [Played.Astrologian] = new(new Astrologian(), () => (new AST.AST_ST_Simple_DPS(), new AST.AST_AOE_Simple_DPS()), typeof(AST), () => (new AST.AST_Simple_ST_Heals(), new AST.AST_Simple_AoE_Heals())),
        [Played.Reaper] = new(new Reaper(), () => (new RPR.RPR_ST_SimpleMode(), new RPR.RPR_AoE_SimpleMode())),
        [Played.Viper] = new(new Viper(), () => (new VPR.VPR_ST_SimpleMode(), new VPR.VPR_AoE_SimpleMode())),
        [Played.RedMage] = new(new RedMage(), () => (new RDM.RDM_ST_SimpleMode(), new RDM.RDM_AoE_SimpleMode())),
        [Played.BlackMage] = new(new BlackMage(), () => (new BLM.BLM_ST_SimpleMode(), new BLM.BLM_AoE_SimpleMode())),
        [Played.Summoner] = new(new Summoner(), () => (new SMN.SMN_Simple_Combo(), new SMN.SMN_Simple_Combo_AoE())),
        [Played.Pictomancer] = new(new Pictomancer(), () => (new PCT.PCT_ST_SimpleMode(), new PCT.PCT_AoE_SimpleMode())),
        [Played.Monk] = new(new Monk(), () => (new MNK.MNK_ST_SimpleMode(), new MNK.MNK_AoE_SimpleMode())),
        [Played.Samurai] = new(new Samurai(), () => (new SAM.SAM_ST_SimpleMode(), new SAM.SAM_AoE_SimpleMode())),
        [Played.Ninja] = new(new Ninja(), () => (new NIN.NIN_ST_SimpleMode(), new NIN.NIN_AoE_SimpleMode())),
        [Played.Bard] = new(new Bard(), () => (new BRD.BRD_ST_SimpleMode(), new BRD.BRD_AoE_SimpleMode())),
        [Played.Machinist] = new(new Machinist(), () => (new MCH.MCH_ST_SimpleMode(), new MCH.MCH_AoE_SimpleMode()), typeof(MCH)),
        [Played.Dancer] = new(new Dancer(), () => (new DNC.DNC_ST_SimpleMode(), new DNC.DNC_AoE_SimpleMode()), typeof(DNC)),
        [Played.BlueMage] = new(new BlueMage(), () => (new BLU.BLU_ST_DPS(), new BLU.BLU_AoE_DPS()), typeof(BLU), () => (new BLU.BLU_ST_Heal(), new BLU.BLU_AoE_Heal()),
            (() => new BlueMageRules(BlueMage.HasTankMimicry), () => (new BLU.BLU_ST_Tank(), new BLU.BLU_AoE_Tank())), () => new BlueMageRules(BlueMage.HasHealerMimicry)),
        // There is only one mode, for any number of enemies.
        [Played.Beastmaster] = new(new Beastmaster(), () => (new BST.BST_SimpleMode(), new BST.BST_SimpleMode()), typeof(BST)),
    };
}

/// <summary>The simple mode of Wrath Combo, in its own code.</summary>
public sealed class OldPlayer(Played job, bool isTank = false) : SimPlayer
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
        this.modes = isTank && Entry.All[job].AsTank is { } tank ? tank.Old() : Entry.All[job].Old();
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
        // Lists aren't values. Who keeps one knows how to empty it.
        type.GetMethod("ForgetLists", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, null);
    }

    public override void Play(World w)
    {
        Seam.World = w;
        w.Other = null;
        if (Entry.All[job].Keeps is { } keeps)
            ECommons.DalamudServices.Svc.Framework.Pass(keeps);
        var button = w.Rules.Now(w, this.group);
        var isGroup = w.Knows(this.group) && w.HitBy(w.Knows(button) ? button : this.group, w.Target).Count() >= GroupFrom;
        var skill = isGroup ? this.modes.Group.Play(this.group) : this.modes.Single.Play(this.single);
        skill = w.Rules.Pressed(w, skill);
        if (w.Other is { Enemy: null } ally && ally.Skill == skill)
            w.Use(skill, w.Target, ally.Self ? null : ally.Friend, true);
        else if (w.Use(skill, w.Other is { Enemy: { } other } instead && instead.Skill == skill ? other : w.Target))
            OldOpener.Go(w, skill);
    }
}
