using ECommons.ExcelServices;
using ECommons.GameHelpers;
using ECommons.Logging;
using System;
using TirelessCombat.Core;
using WrathCombo.AutoRotation;
using WrathCombo.Core;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Extensions;
using WrathCombo.Services;
using Helper = WrathCombo.Services.IPC.Helper;

namespace TirelessCombat.Control;

/// <summary>Makes it work right after installing: a job without any features gets the simple mode.</summary>
internal static class JobSetup
{
    /// <summary>To be called now and then while the player wants it to fight.</summary>
    public static void Update()
    {
        var job = Player.Job.GetUpgradedJob();
        var done = Service.Configuration.RotationConfig.PreparedJobs;
        if (done.Contains((uint)job) || !IsFighter(job))
            return;
        if (!P.IPC.IsCurrentJobAutoRotationReady() && !UseSimpleMode())
            return;
        done.Add((uint)job);
        Service.Configuration.Save();
    }

    public static bool IsFighter(Job job) => job.IsTank() || job.IsHealer() || job.IsDps();

    /// <summary>Switches the simple mode on for the job of this moment. False if there is none, or not yet.</summary>
    public static bool UseSimpleMode()
    {
        var job = Player.Job.GetUpgradedJob();
        try
        {
            var main = Helper.GetCombosToSetJobAutoRotationReady(job, false) ?? [];
            foreach (var name in main)
            {
                if (PresetStorage.GetPresetByIdentifier(name) is not { } preset)
                    continue;
                if (Helper.GetOppositeModeCombo(preset) is { } opposite)
                {
                    PresetStorage.DisablePreset(opposite);
                    PresetStorage.DisableAutoModeForPreset(opposite);
                }

                PresetStorage.EnablePreset(preset);
                PresetStorage.EnableAutoModeForPreset(preset);
            }

            // Where there is only the detailed mode, it is nothing without its options.
            foreach (var name in Helper.GetCombosToSetJobAutoRotationReady(job) ?? [])
            {
                if (!main.Contains(name) && PresetStorage.GetPresetByIdentifier(name) is { } option)
                    PresetStorage.EnablePreset(option);
            }

            return main.Count > 0;
        }
        catch (Exception e)
        {
            PluginLog.Warning($"{job} has no simple mode: {e.Message}");
            return false;
        }
    }

    /// <summary>The first version came with everything off. What was never changed gets the new defaults, once.</summary>
    public static void UpdateDefaults(AutoRotationConfig config)
    {
        if (config.HasNewDefaults)
            return;
        var fresh = new AutoRotationConfig();
        if (config.DPSRotationMode == DPSRotationMode.Manual)
            config.DPSRotationMode = fresh.DPSRotationMode;
        if (config.HealerRotationMode == HealerRotationMode.Manual)
            config.HealerRotationMode = fresh.HealerRotationMode;
        config.InCombatOnly = fresh.InCombatOnly;
        var (damage, healing) = (config.DPSSettings, config.HealerSettings);
        damage.OnlyAttackInCombat = !damage.PreferNonCombat;
        damage.UnTargetAndDisableForPenalty = true;
        healing.ManageKardia = healing.AutoRez = healing.AutoRezDPSJobs = healing.AutoCleanse = true;
        healing.IncludeNPCs = healing.HandleRaidwides = healing.HandleTankbusters = true;
        config.HasNewDefaults = true;
        Service.Configuration.Save();
    }
}
