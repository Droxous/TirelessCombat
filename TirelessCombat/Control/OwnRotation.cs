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
using WrathCombo.Services;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

namespace TirelessCombat.Control;

/// <summary>Lets the rotations of TirelessCombat.Core play the simple mode, instead of those of Wrath Combo.</summary>
internal static unsafe class OwnRotation
{
    /// <summary>What Wrath Combo comes with, for every job. Our rotations know a better number for each level.</summary>
    private const int UsualGroup = 3;

    private static readonly Dragoon OwnDragoon = new();
    private static readonly Paladin OwnPaladin = new();
    private static readonly LiveBattle DragoonBattle = new(Dragoon.TrueThrust);
    private static readonly LiveBattle PaladinBattle = new(Paladin.FastBlade);
    private static readonly Dictionary<uint, string> Reasons = [];

    /// <summary>There is one for this job.</summary>
    public static bool Exists => RotationOf(Player.Job) is not null;

    public static bool IsPlaying => Exists && Service.Configuration.RotationConfig.PlaysOwnRotations;

    public static LiveBattle Battle => RotationOf(Player.Job) is Paladin ? PaladinBattle : DragoonBattle;

    /// <summary>Somebody else than the target gets the last skill that was chosen.</summary>
    public static IBattleChara? Other
    {
        get => IsPlaying ? field : null;
        private set;
    }

    public static (Sources Sources, SkillFact[] Facts)? Knowledge => RotationOf(Player.Job) switch
    {
        Dragoon => (Dragoon.Sources, Dragoon.Facts),
        Paladin => (Paladin.Sources, Paladin.Facts),
        _ => null,
    };

    /// <summary>Why this skill was chosen last. Null if it wasn't one of our choices.</summary>
    public static string? WhyOf(uint skill) => IsPlaying ? Reasons.GetValueOrDefault(skill) : null;

    /// <summary>From how many enemies on all of them are hit at once. Null if the setting decides.</summary>
    public static int? GroupFrom(Preset preset)
    {
        if (!IsPlaying || preset is not (Preset.DRG_AoE_SimpleMode or Preset.PLD_AoE_SimpleMode) || AutoRotationController.cfg.DPSSettings.DPSAoETargets != UsualGroup)
            return null;
        return GroupNow;
    }

    public static int GroupNow => RotationOf(Player.Job)?.GroupFrom(Battle) ?? UsualGroup;

    public static bool TakeDragoon(Aimed aimed, ref uint skill)
    {
        Other = null;
        if (!IsPlaying)
            return false;
        var b = DragoonBattle;
        if (b.Fits())
        {
            if (RoleActions.Melee.CanLegSweep())
                return Take(RoleActions.Melee.LegSweep, "Stops what it is casting", ref skill);
            if (RoleActions.Physical.CanSecondWind(40) && InCombat())
                return Take(RoleActions.Physical.SecondWind, "Your health is low", ref skill);
            if (RoleActions.Melee.CanBloodBath(30) && b.InReach(Dragoon.TrueThrust))
                return Take(RoleActions.Melee.Bloodbath, "Your health is low", ref skill);
            if (RoleActions.Melee.CanFeint() && InActionRange(RoleActions.Melee.Feint) && (Fight.Threat.HitForAllIn < 5 || Fight.Threat.BigHitIn < 5))
                return Take(RoleActions.Melee.Feint, "A big hit is coming", ref skill);
        }

        var choice = OwnDragoon.Next(b, aimed);
        // If nobody has walked to the right side in time.
        var side = Dragoon.SideOf(choice.Skill);
        if (side != 0 && !choice.OnOther && b.Fits() && RoleActions.Melee.CanTrueNorth() && !(side == 2 ? OnTargetsRear() : OnTargetsFlank()))
            return Take(RoleActions.Melee.TrueNorth, "You don't stand on the right side", ref skill);
        if (choice.OnOther)
            Other = b.Spread(choice.Skill, choice.Skill == Dragoon.ChaoticSpring ? Dragoon.HasChaoticSpring : Dragoon.HasChaosThrust, 0);
        return Take(choice.Skill, choice.Why, ref skill);
    }

    public static bool TakePaladin(Aimed aimed, ref uint skill)
    {
        Other = null;
        if (!IsPlaying)
            return false;
        var b = PaladinBattle;
        if (InCombat())
        {
            if (b.Fits())
            {
                if (RoleActions.Tank.CanInterject())
                    return Take(RoleActions.Tank.Interject, "Stops what it is casting", ref skill);
                if (RoleActions.Tank.CanLowBlow())
                    return Take(RoleActions.Tank.LowBlow, "Stops what it is casting", ref skill);
            }

            // This choice belongs to the settings of the job, unless another plugin leads.
            var (mode, setting) = aimed == Aimed.Group ? (Preset.PLD_AoE_SimpleMode, PLD.Config.PLD_AoE_MitOptions) : (Preset.PLD_ST_SimpleMode, PLD.Config.PLD_ST_MitOptions);
            if ((setting != 1 || P.UIHelper.PresetControlled(mode)?.enabled == true) && Paladin.Defend(b, Fight.Threat) is { IsNone: false } guard)
                return Take(guard.Skill, guard.Why, ref skill);
        }

        var choice = OwnPaladin.Next(b, aimed);
        return Take(choice.Skill, choice.Why, ref skill);
    }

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

        if (!config.ProtectsAllies || !IsPlaying || RotationOf(Player.Job) is not Paladin || !InCombat())
            return null;
        var help = Paladin.Protect(PaladinBattle, Fight.Threat, Fight.Allies, Fight.HasHealer, (skill, id) =>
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

    private static IRotation? RotationOf(Job job) => job switch
    {
        Job.LNC or Job.DRG => OwnDragoon,
        Job.GLA or Job.PLD => OwnPaladin,
        _ => null,
    };

    private static bool Take(uint chosen, string why, ref uint skill)
    {
        if (chosen == 0)
            return false;
        Reasons[chosen] = why;
        skill = chosen;
        return true;
    }

    private static (uint, ulong) Say(uint skill, string why, ulong target)
    {
        Reasons[skill] = why;
        return (skill, target);
    }
}
