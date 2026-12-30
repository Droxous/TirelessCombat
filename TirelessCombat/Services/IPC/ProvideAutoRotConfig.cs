#region

using ECommons.EzIpcManager;
using System;
using TirelessCombat.Core;
using arcOption = TirelessCombat.Core.AutoRotationConfigOption;

#endregion

namespace WrathCombo.Services.IPC;

public partial class Provider
{
    /// <summary>
    ///     Get the state of Auto-Rotation Configuration in Wrath Combo.
    /// </summary>
    /// <param name="passedOption">
    ///     The option to check the value of.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    /// <returns>The correctly-typed value of the configuration.</returns>
    [EzIPC]
    public object? GetAutoRotationConfigState(object passedOption)
    {
        // Try to cast the input to an Auto-Rotation Configuration option
        arcOption option;
        try
        {
            option = (arcOption)Convert.ToInt32(passedOption);

            // Check if the config is overriden by a lease
            var checkControlled = Leasing.CheckAutoRotationConfigControlled(option);
            if (checkControlled is not null)
            {
                return ControlOptions.TypeOf(option).IsEnum
                    ? checkControlled.Value
                    : ControlOptions.ToValue(option, checkControlled.Value);
            }
        }
        catch (Exception)
        {
            Logging.Warn("Invalid or not-yet-implemented `option` of " +
                          $"'{passedOption}'. Please refer to " +
                          "WrathCombo.Services.IPC.AutoRotationConfigOption");
            return null;
        }

        // Otherwise, return the actual config value
        var arc = Service.Configuration.RotationConfig;
        var arcD = Service.Configuration.RotationConfig.DPSSettings;
        var arcH = Service.Configuration.RotationConfig.HealerSettings;
        try
        {
            return option switch
            {
                arcOption.InCombatOnly => arc.InCombatOnly,
                arcOption.DPSRotationMode => arc.DPSRotationMode,
                arcOption.HealerRotationMode => arc.HealerRotationMode,
                arcOption.FATEPriority => arcD.FATEPriority,
                arcOption.QuestPriority => arcD.QuestPriority,
                arcOption.SingleTargetHPP => arcH.SingleTargetHPP,
                arcOption.AoETargetHPP => arcH.AoETargetHPP,
                arcOption.SingleTargetRegenHPP => arcH.SingleTargetRegenHPP,
                arcOption.SingleTargetExcogHPP => arcH.SingleTargetExcogHPP,
                arcOption.ManageKardia => arcH.ManageKardia,
                arcOption.AutoRez => arcH.AutoRez,
                arcOption.AutoRezDPSJobs => arcH.AutoRezDPSJobs,
                arcOption.AutoRezDPSJobsHealersOnly => arcH.AutoRezDPSJobsHealersOnly,
                arcOption.AutoCleanse => arcH.AutoCleanse,
                arcOption.IncludeNPCs => arcH.IncludeNPCs,
                arcOption.OnlyAttackInCombat => arcD.OnlyAttackInCombat,
                arcOption.OrbwalkerIntegration => arc.OrbwalkerIntegration,
                arcOption.AutoRezOutOfParty => arcH.AutoRezOutOfParty,
                arcOption.DPSAoETargets => arcD.DPSAoETargets,
                arcOption.DPSAlwaysHardTarget => arcD.DPSAlwaysHardTarget,
                arcOption.HealerAlwaysHardTarget  => arcH.HealerAlwaysHardTarget ,
                arcOption.BypassQuest => arc.BypassQuest,
                arcOption.BypassFATE => arc.BypassFATE,
                arcOption.IgnoreRangeInBoss => arcD.IgnoreRangeInBoss,
                arcOption.UnTargetAndDisableForPenalty => arcD.UnTargetAndDisableForPenalty,
                arcOption.IncludeShields => arcH.IncludeShields,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(passedOption), passedOption, null),
            };
        }
        catch (Exception)
        {
            Logging.Error($"Invalid `option` of '{passedOption}'. Please refer to " +
                          "WrathCombo.Services.IPC.AutoRotationConfigOption");
            return null;
        }
    }

    /// <summary>
    ///     Set the state of Auto-Rotation Configuration in Wrath Combo.
    /// </summary>
    /// <param name="lease">Your lease ID from <see cref="RegisterForLease(string,string)" /></param>
    /// <param name="passedOption">
    ///     The Auto-Rotation Configuration option you want to set.<br />
    ///     This is a subset of the Auto-Rotation options, flattened into a single
    ///     enum.
    /// </param>
    /// <param name="value">
    ///     The value you want to set the option to.<br />
    ///     All valid options can be parsed from an int, or the exact expected types.
    /// </param>
    /// <returns>
    ///     The <see cref="SetResult" /> status code indicating the result of the
    ///     operation.
    /// </returns>
    /// <seealso cref="AutoRotationConfigOption"/>
    [EzIPC]
    public SetResult SetAutoRotationConfigState
        (Guid lease, object passedOption, object value)
    {
        // Bail for standard conditions
        if (Helper.CheckForBailConditionsAtSetTime(out var result, lease))
            return result;

        return Leasing.Book.SetOption(lease, passedOption, value);
    }
}
