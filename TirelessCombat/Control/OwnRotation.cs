using Dalamud.Game.ClientState.Objects.Types;
using ECommons.ExcelServices;
using ECommons.GameFunctions;
using ECommons.GameHelpers;
using ECommons.Throttlers;
using FFXIVClientStructs.FFXIV.Client.Game;
using System;
using System.Collections.Generic;
using System.Linq;
using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;
using WrathCombo.AutoRotation;
using WrathCombo.Combos.PvE;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Extensions;
using WrathCombo.Native;
using WrathCombo.Services;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

namespace TirelessCombat.Control;

/// <summary>Lets the rotations of TirelessCombat.Core play the simple mode, instead of those of Wrath Combo.</summary>
internal static unsafe class OwnRotation
{
    /// <summary>What Wrath Combo comes with, for every job. Our rotations know a better number for each level.</summary>
    private const int UsualGroup = 3;

    /// <summary>The simple modes that a rotation takes over.</summary>
    private static readonly Dictionary<Preset, (Job Job, Aimed Aimed)> Modes = new()
    {
        [Preset.PLD_ST_SimpleMode] = (Job.PLD, Aimed.Single), [Preset.PLD_AoE_SimpleMode] = (Job.PLD, Aimed.Group),
        [Preset.WAR_ST_Simple] = (Job.WAR, Aimed.Single), [Preset.WAR_AoE_Simple] = (Job.WAR, Aimed.Group),
        [Preset.DRK_ST_Simple] = (Job.DRK, Aimed.Single), [Preset.DRK_AoE_Simple] = (Job.DRK, Aimed.Group),
        [Preset.GNB_ST_Simple] = (Job.GNB, Aimed.Single), [Preset.GNB_AoE_Simple] = (Job.GNB, Aimed.Group),
        [Preset.MNK_ST_SimpleMode] = (Job.MNK, Aimed.Single), [Preset.MNK_AoE_SimpleMode] = (Job.MNK, Aimed.Group),
        [Preset.DRG_ST_SimpleMode] = (Job.DRG, Aimed.Single), [Preset.DRG_AoE_SimpleMode] = (Job.DRG, Aimed.Group),
        [Preset.NIN_ST_SimpleMode] = (Job.NIN, Aimed.Single), [Preset.NIN_AoE_SimpleMode] = (Job.NIN, Aimed.Group),
        [Preset.SAM_ST_SimpleMode] = (Job.SAM, Aimed.Single), [Preset.SAM_AoE_SimpleMode] = (Job.SAM, Aimed.Group),
        [Preset.RPR_ST_SimpleMode] = (Job.RPR, Aimed.Single), [Preset.RPR_AoE_SimpleMode] = (Job.RPR, Aimed.Group),
        [Preset.VPR_ST_SimpleMode] = (Job.VPR, Aimed.Single), [Preset.VPR_AoE_SimpleMode] = (Job.VPR, Aimed.Group),
        [Preset.BRD_ST_SimpleMode] = (Job.BRD, Aimed.Single), [Preset.BRD_AoE_SimpleMode] = (Job.BRD, Aimed.Group),
        [Preset.MCH_ST_SimpleMode] = (Job.MCH, Aimed.Single), [Preset.MCH_AoE_SimpleMode] = (Job.MCH, Aimed.Group),
        [Preset.DNC_ST_SimpleMode] = (Job.DNC, Aimed.Single), [Preset.DNC_AoE_SimpleMode] = (Job.DNC, Aimed.Group),
        [Preset.BLM_ST_SimpleMode] = (Job.BLM, Aimed.Single), [Preset.BLM_AoE_SimpleMode] = (Job.BLM, Aimed.Group),
        [Preset.SMN_ST_Simple_Combo] = (Job.SMN, Aimed.Single), [Preset.SMN_AoE_Simple_Combo] = (Job.SMN, Aimed.Group),
        [Preset.RDM_ST_SimpleMode] = (Job.RDM, Aimed.Single), [Preset.RDM_AoE_SimpleMode] = (Job.RDM, Aimed.Group),
        [Preset.PCT_ST_SimpleMode] = (Job.PCT, Aimed.Single), [Preset.PCT_AoE_SimpleMode] = (Job.PCT, Aimed.Group),
        [Preset.WHM_ST_Simple_DPS] = (Job.WHM, Aimed.Single), [Preset.WHM_AoE_Simple_DPS] = (Job.WHM, Aimed.Group),
        [Preset.SCH_ST_Simple_DPS] = (Job.SCH, Aimed.Single), [Preset.SCH_AoE_Simple_DPS] = (Job.SCH, Aimed.Group),
        [Preset.AST_ST_Simple_DPS] = (Job.AST, Aimed.Single), [Preset.AST_AOE_Simple_DPS] = (Job.AST, Aimed.Group),
        [Preset.SGE_ST_Simple_DPS] = (Job.SGE, Aimed.Single), [Preset.SGE_AoE_Simple_DPS] = (Job.SGE, Aimed.Group),
    };

    private static readonly Dictionary<IRotation, LiveBattle> Battles = Rotations.All.ToDictionary(x => x, x => new LiveBattle(x.Buttons(Aimed.Single)[0]));
    private static readonly Dictionary<uint, string> Reasons = [];

    /// <summary>The one for this job, if there is one.</summary>
    public static IRotation? Current => Rotations.Of((uint)Player.Job);

    public static bool IsPlaying => Current is not null && Service.Configuration.RotationConfig.PlaysOwnRotations;

    public static LiveBattle Battle => Battles[Current!];

    /// <summary>Somebody else than the target gets the last skill that was chosen.</summary>
    public static IBattleChara? Other
    {
        get => IsPlaying ? field : null;
        private set;
    }

    /// <summary>Why this skill was chosen last. Null if it wasn't one of our choices.</summary>
    public static string? WhyOf(uint skill) => IsPlaying ? Reasons.GetValueOrDefault(skill) : null;

    /// <summary>From how many enemies on all of them are hit at once. Null if the setting decides.</summary>
    public static int? GroupFrom(Preset preset)
    {
        if (!IsPlaying || !Modes.TryGetValue(preset, out var mode) || mode.Aimed != Aimed.Group || AutoRotationController.cfg.DPSSettings.DPSAoETargets != UsualGroup)
            return null;
        return GroupNow;
    }

    public static int GroupNow => Current?.GroupFrom(Battle) ?? UsualGroup;

    /// <summary>What a button of the simple mode does. Null if this isn't ours.</summary>
    public static uint? Play(Preset preset, uint button)
    {
        if (!IsPlaying || !Modes.TryGetValue(preset, out var mode) || Rotations.Of((uint)mode.Job) is not { } rotation || rotation != Current)
            return null;
        if (!CustomActionHelper.OneButtonRotationChecker(button, mode.Aimed == Aimed.Single ? CustomActionType.SingleTargetDPS : CustomActionType.AoEDPS, rotation.Buttons(mode.Aimed)))
            return null;
        Other = null;
        if (ContentSpecificActions.TryGet(ref button, out var special))
            return special;

        var b = Battle;
        if (InCombat() && ForRole(rotation, b) is { IsNone: false } role)
            return Say(role);
        if (InCombat() && DefendsItself(preset) && rotation.Defend(b, Fight.Threat) is { IsNone: false } guard)
            return Say(guard);

        var choice = rotation.Next(b, mode.Aimed);
        if (choice.IsNone)
            return null;
        // If nobody has walked to the right side in time.
        var side = rotation.SideOf(choice.Skill);
        if (side != 0 && choice.Spreads == 0 && b.Fits() && RoleActions.Melee.CanTrueNorth() && !(side == 2 ? OnTargetsRear() : OnTargetsFlank()))
            return Say(new(RoleActions.Melee.TrueNorth, "You don't stand on the right side"));
        if (choice.Spreads != 0)
            Other = b.Spread(choice.Skill, choice.Spreads, 0);
        return Say(choice);
    }

    /// <summary>What all jobs of a kind can do besides fighting.</summary>
    private static Choice ForRole(IRotation rotation, LiveBattle b)
    {
        if (!b.Fits())
            return Choice.None;
        const string stops = "Stops what it is casting", low = "Your health is low", big = "A big hit is coming";
        var hitIsComing = Fight.Threat.HitForAllIn < 5 || Fight.Threat.BigHitIn < 5;
        switch ((Job)rotation.Numbers.Job)
        {
            case Job.PLD or Job.WAR or Job.DRK or Job.GNB:
                if (RoleActions.Tank.CanInterject())
                    return new(RoleActions.Tank.Interject, stops);
                if (RoleActions.Tank.CanLowBlow())
                    return new(RoleActions.Tank.LowBlow, stops);
                break;
            case Job.MNK or Job.DRG or Job.NIN or Job.SAM or Job.RPR or Job.VPR:
                if (RoleActions.Melee.CanLegSweep())
                    return new(RoleActions.Melee.LegSweep, stops);
                if (RoleActions.Physical.CanSecondWind(40))
                    return new(RoleActions.Physical.SecondWind, low);
                if (RoleActions.Melee.CanBloodBath(30) && b.InReach(rotation.Buttons(Aimed.Single)[0]))
                    return new(RoleActions.Melee.Bloodbath, low);
                if (hitIsComing && RoleActions.Melee.CanFeint() && InActionRange(RoleActions.Melee.Feint))
                    return new(RoleActions.Melee.Feint, big);
                break;
            case Job.BRD or Job.MCH or Job.DNC:
                if (RoleActions.PhysRanged.CanHeadGraze(true))
                    return new(RoleActions.PhysRanged.HeadGraze, stops);
                if (RoleActions.Physical.CanSecondWind(40))
                    return new(RoleActions.Physical.SecondWind, low);
                break;
            case Job.BLM or Job.SMN or Job.RDM or Job.PCT:
                if (hitIsComing && RoleActions.Caster.CanAddle() && InActionRange(RoleActions.Caster.Addle))
                    return new(RoleActions.Caster.Addle, big);
                break;
        }

        return Choice.None;
    }

    /// <summary>This choice belongs to the settings of the job, unless another plugin leads.</summary>
    private static bool DefendsItself(Preset preset) => preset switch
    {
        Preset.PLD_ST_SimpleMode => PLD.Config.PLD_ST_MitOptions != 1,
        Preset.PLD_AoE_SimpleMode => PLD.Config.PLD_AoE_MitOptions != 1,
        Preset.WAR_ST_Simple => WAR.Config.WAR_ST_MitsOptions != 1,
        Preset.WAR_AoE_Simple => WAR.Config.WAR_AoE_MitsOptions != 1,
        Preset.GNB_ST_Simple => GNB.Config.GNB_ST_MitOptions != 1,
        Preset.GNB_AoE_Simple => GNB.Config.GNB_AoE_MitOptions != 1,
        Preset.DRK_ST_Simple => (int)DRK.Config.DRK_ST_SimpleMitigation == (int)DRK.Config.SimpleMitigation.On,
        Preset.DRK_AoE_Simple => (int)DRK.Config.DRK_AoE_SimpleMitigation == (int)DRK.Config.SimpleMitigation.On,
        _ => true,
    } || P.UIHelper.PresetControlled(preset)?.enabled == true;

    /// <summary>What helps others or belongs to a tank. Only while the plugin presses the buttons.</summary>
    public static (uint Skill, ulong Target)? Support()
    {
        if (!Fight.Presses)
            return null;
        var config = Service.Configuration.RotationConfig;
        if (config.KeepsStance && StanceOf(Player.Job) is { } stance && Fight.InDuty && !PlayerHasTankStance() && !Fight.OtherTankHasStance && ActionReady(stance)
            // It is a switch. Pressed twice, it would be off again.
            && EzThrottler.Throttle("Stance", 4000))
            return Say(stance, "Enemies should attack you", Player.Object!.GameObjectId);

        if (!config.ProtectsAllies || !IsPlaying || !InCombat())
            return null;
        var help = Current!.Protect(Battle, Fight.Threat, Fight.Allies, Fight.HasHealer, (skill, id) =>
            ((ulong?)id).GetObject() is IBattleChara ally && InActionRange(skill, ally) && IsInLineOfSight(ally) && ActionManager.CanUseActionOnTarget(skill, ally.GameObject()));
        if (help.Choice.IsNone || !ActionReady(help.Choice.Skill))
            return null;
        return Say(help.Choice.Skill, help.Choice.Why, help.Id == 0 ? Player.Object!.GameObjectId : help.Id);
    }

    private static uint? StanceOf(Job job) => job switch
    {
        Job.GLA or Job.PLD => PLD.IronWill,
        Job.MRD or Job.WAR => WAR.Defiance,
        Job.DRK => DRK.Grit,
        Job.GNB => GNB.RoyalGuard,
        _ => null,
    };

    private static uint Say(Choice choice)
    {
        Reasons[choice.Skill] = choice.Why;
        return choice.Skill;
    }

    private static (uint, ulong) Say(uint skill, string why, ulong target)
    {
        Reasons[skill] = why;
        return (skill, target);
    }
}
