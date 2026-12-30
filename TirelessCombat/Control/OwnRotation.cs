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
using WrathCombo.Core;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Native;
using WrathCombo.Services;
using WrathCombo.Window.Functions;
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
        // Wrath Combo has no simple mode for Blue Mage, so these take the place of the only ones there are.
        [Preset.BLU_ST_DPS] = (Job.BLU, Aimed.Single), [Preset.BLU_AoE_DPS] = (Job.BLU, Aimed.Group),
        [Preset.BLU_ST_Tank] = (Job.BLU, Aimed.Single), [Preset.BLU_AoE_Tank] = (Job.BLU, Aimed.Group),
        [Preset.BST_SimpleMode] = (Job.BST, Aimed.Single),
    };

    /// <summary>What Wrath Combo heals with, as it comes. Our healers take over from these.</summary>
    private static readonly Preset[] HealModes =
    [
        Preset.WHM_SimpleSTHeals, Preset.WHM_Simple_AoEHeals, Preset.SCH_Simple_ST_Heal, Preset.SCH_Simple_AoE_Heal,
        Preset.AST_Simple_ST_Heals, Preset.AST_Simple_AoE_Heals, Preset.SGE_ST_Simple_Heal, Preset.SGE_AoE_Simple_Heal,
        Preset.BLU_ST_Heal, Preset.BLU_AoE_Heal,
    ];

    /// <summary>
    /// The heal buttons for playing by hand. Those of Wrath Combo for Astrologian were better in the simulator, so they stay.
    /// </summary>
    private static readonly Dictionary<Preset, (Job Job, Aimed Aimed, uint[] Buttons)> HealButtons = new()
    {
        [Preset.WHM_SimpleSTHeals] = (Job.WHM, Aimed.Single, [WHM.Cure]), [Preset.WHM_Simple_AoEHeals] = (Job.WHM, Aimed.Group, [WHM.Medica1]),
        [Preset.SCH_Simple_ST_Heal] = (Job.SCH, Aimed.Single, [SCH.Physick]), [Preset.SCH_Simple_AoE_Heal] = (Job.SCH, Aimed.Group, [SCH.Succor, SCH.Concitation]),
        [Preset.SGE_ST_Simple_Heal] = (Job.SGE, Aimed.Single, [SGE.Diagnosis]), [Preset.SGE_AoE_Simple_Heal] = (Job.SGE, Aimed.Group, [SGE.Prognosis]),
        [Preset.BLU_ST_Heal] = (Job.BLU, Aimed.Single, [BLU.PomCure]), [Preset.BLU_AoE_Heal] = (Job.BLU, Aimed.Group, [BLU.WhiteWind]),
    };

    /// <summary>These are put on the ground.</summary>
    private static readonly HashSet<uint> OnGround = [WhiteMage.Asylum, WhiteMage.LiturgyOfTheBell, Scholar.SacredSoil];

    /// <summary>A card can't be used by its own name, only through the button it lies on.</summary>
    private static readonly Dictionary<uint, uint> ButtonOf = new()
    {
        [Astrologian.TheArrow] = Astrologian.PlayII, [Astrologian.TheBole] = Astrologian.PlayII, [Astrologian.TheSpire] = Astrologian.PlayIII, [Astrologian.TheEwer] = Astrologian.PlayIII,
        [Astrologian.LadyOfCrowns] = Astrologian.MinorArcana,
    };

    private static readonly Dictionary<IRotation, LiveBattle> Battles = Rotations.All.ToDictionary(x => x, x => new LiveBattle(x.Buttons(Aimed.Single)[0]));
    private static readonly Dictionary<uint, string> Reasons = [];

    /// <summary>The one for this job, if there is one.</summary>
    public static IRotation? Current => Rotations.Of((uint)Player.Job);

    public static bool IsPlaying => Current is not null && Service.Configuration.RotationConfig.PlaysOwnRotations;

    /// <summary>The same fights as the plan sees them.</summary>
    private static readonly Dictionary<IRotation, PlannedBattle> Plans = Battles.ToDictionary(x => x.Key, x => new PlannedBattle(x.Value, x.Key, () => Service.Configuration.RotationConfig.PlansFights ? Fight.Outlook : Outlook.Unknown));

    public static PlannedBattle Battle => Plans[Current!];

    /// <summary>What the burst waits for. Null if it doesn't.</summary>
    public static string? Holds => IsPlaying ? Battle.Holds : null;

    /// <summary>Seconds that are left of the burst, roughly, 0 if there is none.</summary>
    public static float BurstLeft => IsPlaying ? Bursts.Of(Current!).Select(TimeSinceActionUsed).Where(x => x >= 0).Select(x => 15 - x).Append(0).Max() : 0;

    /// <summary>It defends the character. So it was chosen by <see cref="IRotation.Defend"/> before, or it is one that all jobs of a kind have.</summary>
    public static bool IsGuard(uint skill) => Guards.Contains(skill) || skill is Role.Rampart or RoleActions.Physical.SecondWind or RoleActions.Melee.Bloodbath;

    private static readonly HashSet<uint> Guards = [];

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
        Other = null;
        if (IsPlaying && HealButtons.TryGetValue(preset, out var heal))
            return PressHeal(heal.Job, heal.Aimed, heal.Buttons, button);
        if (!IsPlaying || !Modes.TryGetValue(preset, out var mode) || Rotations.Of((uint)mode.Job) is not { } rotation || rotation != Current)
            return null;
        if (!CustomActionHelper.OneButtonRotationChecker(button, mode.Aimed == Aimed.Single ? CustomActionType.SingleTargetDPS : CustomActionType.AoEDPS, ButtonsOf(preset, rotation, mode.Aimed)))
            return null;
        if (ContentSpecificActions.TryGet(ref button, out var special))
            return special;

        var b = Battle;
        var buttons = CustomActionHelper.CustomActionEnabled(mode.Aimed == Aimed.Single ? CustomActionType.SingleTargetDPS : CustomActionType.AoEDPS)
            ? [mode.Aimed == Aimed.Single ? All.SingleTargetDPS : All.AoEDPS]
            : ButtonsOf(preset, rotation, mode.Aimed);
        if (rotation.IsBusy(b))
            return Aim(rotation.Next(b, mode.Aimed), buttons);
        // As in Wrath Combo: a beast that isn't in the collection yet.
        if (rotation is Beastmaster && BST.TargetIsBstPet(CurrentTarget) && !BST.PetUnlocked(BST.GetPetIdFromModel(CurrentTarget)) && !CurrentTarget!.HasStatus(BST.Debuffs.InterestCaptured) && ActionReady(BST.Capture))
            return Say(new(BST.Capture, "You don't have this beast yet"));
        // A dancer shares half of it with a partner.
        if (rotation is Dancer && DNC.CurrentPartnerNonOptimal && ActionReady(DNC.ClosedPosition) && (!InCombat() || b.Fits() && b.Mine(DNC.Buffs.ClosedPosition) <= 0))
            return b.Mine(DNC.Buffs.ClosedPosition) > 0
                ? Say(new(DNC.Ending, "Somebody else is the better dance partner"))
                : Aim(new(DNC.ClosedPosition, "Your dance partner hits harder too"), buttons);
        if (InCombat() && ForRole(rotation, b) is { IsNone: false } role)
            return Say(role);
        if (InCombat() && DefendsItself(preset) && rotation.Defend(b, Fight.Threat) is { IsNone: false } guard)
        {
            Guards.Add(guard.Skill);
            return Say(guard);
        }

        var choice = rotation.Next(b, mode.Aimed);
        // The mana of a healer belongs to whoever is hurt.
        if (Fight.Presses && Heals && b.ManaFor(choice.Skill) > 0 && Healing.KeepsMana(b, Fight.Ward))
            return All.Cease;
        // If nobody has walked to the right side in time.
        var side = rotation.SideOf(choice.Skill);
        if (side != 0 && choice.Spreads == 0 && b.Fits() && RoleActions.Melee.CanTrueNorth() && !(side == 2 ? OnTargetsRear() : OnTargetsFlank()))
            return Say(new(RoleActions.Melee.TrueNorth, "You don't stand on the right side"));
        // A button that does nothing would only confuse who presses it. Wrath Combo's mode has something for it.
        if (choice.IsNone && !Fight.Presses)
            return null;
        if (choice.Spreads != 0)
            Other = Battles[rotation].Spread(choice.Skill, choice.Spreads, 0);
        return Aim(choice, buttons);
    }

    /// <summary>What a heal button does. Who gets the heal follows the settings of Wrath Combo, as before.</summary>
    private static uint? PressHeal(Job job, Aimed aimed, uint[] buttons, uint button)
    {
        var isSingle = aimed == Aimed.Single;
        var kind = isSingle ? CustomActionType.SingleTargetHeals : CustomActionType.AoEHeals;
        if (Rotations.Of((uint)job) is not IHealer healer || healer != Current || healer is BlueMage && !BLU.HasHealerMimicry)
            return null;
        if (!CustomActionHelper.OneButtonRotationChecker(button, kind, buttons))
            return null;
        if (ContentSpecificActions.TryGet(ref button, out var special, true))
            return special;
        if (CustomActionHelper.CustomActionEnabled(kind))
            buttons = [isSingle ? All.SingleTargetHeals : All.AoeHeals];

        var patient = isSingle ? SimpleTarget.Stack.OneButtonHealLogic as IBattleChara ?? Player.Object! : Player.Object!;
        var cleanse = healer is BlueMage ? BLU.Exuviation : RoleActions.Healer.Esuna;
        if (isSingle && GetTargetHPPercent(patient) >= 40 && (HealRetargeting.RetargetSettingOn && SimpleTarget.Stack.AllyToEsuna is not null || patient.HasCleansableDebuff) && ActionReady(cleanse))
            return Say(new(cleanse, "Takes away something bad")).RetargetIfEnabled(buttons);

        var ward = Fight.Ward;
        // Somebody who isn't in the group.
        if (ward.Patients.All(x => x.Id != patient.GameObjectId))
            ward = ward with { Patients = [.. ward.Patients, Fight.PatientOf(patient)] };
        var help = Healing.ByHand(Battle, ward, healer, aimed, patient.GameObjectId);
        if (help.Choice.IsNone)
            return null;
        var skill = Say(help.Choice);
        return OnGround.Contains(skill) ? skill.Retarget(buttons, SimpleTarget.Self)
            : help.Id != 0 && help.Id == patient.GameObjectId ? skill.RetargetIfEnabled(buttons)
            : skill;
    }

    /// <summary>The spells of a Blue Mage are also used by hand, so only the button of the mode that is on becomes the rotation.</summary>
    private static uint[] ButtonsOf(Preset preset, IRotation rotation, Aimed aimed) => preset switch
    {
        // Not everybody has learned the button that Wrath Combo wants.
        Preset.BLU_ST_DPS => IsSpellActive(BLU.SonicBoom) ? [BLU.SonicBoom] : [BLU.SonicBoom, BlueMage.WaterCannon],
        Preset.BLU_AoE_DPS => IsSpellActive(BLU.Electrogenesis) ? [BLU.Electrogenesis] : [BLU.Electrogenesis, BlueMage.Plaincracker, BlueMage.BombToss],
        Preset.BLU_ST_Tank => [BLU.GoblinPunch],
        Preset.BLU_AoE_Tank => [BLU.RightRound],
        _ => rotation.Buttons(aimed),
    };

    /// <summary>Some skills don't go to the enemy.</summary>
    private static uint Aim(Choice choice, uint[] buttons)
    {
        switch (choice.Skill)
        {
            // Anything else would be worse than to wait for a moment.
            case 0:
                return All.Cease;
            case Astrologian.TheBalance or Astrologian.TheSpear:
                Other = AST.CardResolver() as IBattleChara;
                return Say(choice).Retarget(buttons, AST.CardResolver);
            case DNC.ClosedPosition:
                Other = DNC.DancePartnerResolver() as IBattleChara;
                return Say(choice).Retarget(buttons, DNC.DancePartnerResolver);
            case Astrologian.EarthlyStar:
                return Say(choice).Retarget(buttons, SimpleTarget.Self);
            default:
                return Say(choice);
        }
    }

    /// <summary>Our own rotation decides who is healed. Only where the simple modes for it are on, and not if the player wants to choose.</summary>
    public static bool Heals => IsPlaying && Current is IHealer && (Current is not BlueMage || BLU.HasHealerMimicry) && AutoRotationController.cfg.HealerRotationMode != HealerRotationMode.Manual
        && Presets.GetJobAutorots.Keys.Any(HealModes.Contains);

    /// <summary>Nobody has time for anything else.</summary>
    public static bool IsNeeded => Heals && InCombat() && Fight.Ward.Patients.Any(x => x.Health < 0.45f);

    /// <summary>The next heal, or what else helps the group.</summary>
    public static (uint Skill, ulong Target)? Heal()
    {
        if (!Heals || !InCombat())
            return null;
        var help = Healing.Next(Battle, Fight.Ward, (IHealer)Current!);
        if (help.Choice.IsNone)
            return null;
        var skill = ButtonOf.GetValueOrDefault(help.Choice.Skill, help.Choice.Skill);
        if (!ActionReady(skill))
            return null;
        var me = Player.Object!;
        var target = help.Id == 0 ? me : ((ulong?)help.Id).GetObject() as IBattleChara ?? me;
        // What makes the next heal stronger is for the character itself, and a few heals want an enemy.
        if (!ActionManager.CanUseActionOnTarget(OriginalHook(skill), target.GameObject()))
            target = ActionManager.CanUseActionOnTarget(OriginalHook(skill), me.GameObject()) || Fight.Target is not { } enemy ? me : enemy;
        Reasons[OriginalHook(skill)] = help.Choice.Why;
        return Say(skill, help.Choice.Why, target.GameObjectId);
    }

    /// <summary>What to do while the group counts down, so that the first hit comes when it ends. Null if there is nothing to do yet.</summary>
    public static (uint Skill, ulong Target)? StartWithCountdown(float left)
    {
        var (rotation, b) = (Current!, Battle);
        var choice = Countdown.Next(rotation, b, left);
        if (choice.IsNone || Player.Object is not { } me || CurrentTarget is not { } target)
            return null;
        return Say(choice.Skill, choice.Why, ActionManager.CanUseActionOnTarget(OriginalHook(choice.Skill), target.GameObject()) ? target.GameObjectId : me.GameObjectId);
    }

    /// <summary>The next skill of an emergency.</summary>
    public static (uint Skill, ulong Target)? Rescue()
    {
        if (!IsPlaying || Player.Object is not { } me)
            return null;
        var (rotation, b) = (Current!, Battle);
        b.IsUrgent = true;
        try
        {
            if (rotation is IHealer healer && Healing.Next(b, Emergency.Worst(Fight.Ward), healer) is { Choice.IsNone: false } help)
            {
                var skill = ButtonOf.GetValueOrDefault(help.Choice.Skill, help.Choice.Skill);
                if (ActionReady(skill))
                    return Say(skill, help.Choice.Why, help.Id == 0 ? me.GameObjectId : help.Id);
            }

            var threat = Emergency.Worst(Fight.Threat);
            if (rotation.Defend(b, threat) is { IsNone: false } guard)
            {
                Guards.Add(guard.Skill);
                return Say(guard.Skill, guard.Why, b.HasTarget && ActionManager.CanUseActionOnTarget(OriginalHook(guard.Skill), CurrentTarget!.GameObject()) ? CurrentTarget!.GameObjectId : me.GameObjectId);
            }

            const string why = "Emergency";
            if (RoleActions.Physical.CanSecondWind(75))
                return Say(RoleActions.Physical.SecondWind, why, me.GameObjectId);
            if (RoleActions.Melee.CanBloodBath(75))
                return Say(RoleActions.Melee.Bloodbath, why, me.GameObjectId);
            if (CurrentTarget is { } target && RoleActions.Melee.CanFeint() && InActionRange(RoleActions.Melee.Feint))
                return Say(RoleActions.Melee.Feint, why, target.GameObjectId);
            if (CurrentTarget is { } other && RoleActions.Caster.CanAddle() && InActionRange(RoleActions.Caster.Addle))
                return Say(RoleActions.Caster.Addle, why, other.GameObjectId);
            return null;
        }
        finally
        {
            b.IsUrgent = false;
        }
    }

    /// <summary>For skills that don't belong to a rotation.</summary>
    public static bool Press(uint skill, ulong target) =>
        ActionManager.Instance()->UseAction(FFXIVClientStructs.FFXIV.Client.Game.ActionType.Action, skill, target);

    /// <summary>What all jobs of a kind can do besides fighting.</summary>
    private static Choice ForRole(IRotation rotation, IBattle b)
    {
        const string stops = "Stops what it is casting";
        // This one is a spell, so it waits for the next turn.
        if (rotation is BlueMage && b.TurnLeft < 0.5f && ActionReady(BLU.FlyingSardine) && CanInterruptEnemy() && InActionRange(BLU.FlyingSardine))
            return new(BLU.FlyingSardine, stops);
        if (!b.Fits())
            return Choice.None;
        const string low = "Your health is low", big = "A big hit is coming";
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
            case Job.BLM or Job.SMN or Job.RDM or Job.PCT or Job.BLU:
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

        if (!config.ProtectsAllies || !IsPlaying || !InCombat() || Current!.IsBusy(Battle))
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
