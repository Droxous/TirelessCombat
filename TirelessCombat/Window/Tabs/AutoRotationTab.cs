#region

using Dalamud.Interface.Components;
using Dalamud.Interface.Utility.Raii;
using ECommons;
using ECommons.DalamudServices;
using ECommons.ExcelServices;
using ECommons.ImGuiMethods;
using Lumina.Excel.Sheets;
using System;
using System.Linq;
using TirelessCombat.Core;
using WrathCombo.Combos.PvE;
using WrathCombo.Extensions;
using WrathCombo.Resources.Localization.UI.AutoRotation;
using WrathCombo.Services;
using WrathCombo.Services.IPC_Subscriber;
using static WrathCombo.Window.Text.Misc.Strings;

#endregion

namespace WrathCombo.Window.Tabs;

internal class AutoRotationTab : ConfigWindow
{
    private static uint _selectedNpc = 0;
    internal new static void Draw()
    {
        ImGui.TextWrapped(AutoRotationUI.Info_Header);
        ImGui.Separator();

        var cfg = Service.Configuration.RotationConfig;
        bool changed = false;

        if (P.UIHelper.ShowIPCControlledIndicatorIfNeeded())
            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                AutoRotationUI.Checkbox_EnableAutoRotation, ref cfg.Enabled);
        else
            changed |= Look.Checkbox(AutoRotationUI.Checkbox_EnableAutoRotation, ref cfg.Enabled);

        Look.Heading(AutoRotationUI.CombatSettingHeader);

        var inCombatOnly = (bool)P.IPC.GetAutoRotationConfigState(
            Enum.Parse<AutoRotationConfigOption>("InCombatOnly"))!;
        changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
            AutoRotationUI.Checkbox_OnlyInCombat, ref cfg.InCombatOnly, "InCombatOnly");

        if (inCombatOnly)
        {
            ImGuiExtensions.Prefix(false);
            changed |= Look.Checkbox(AutoRotationUI.Checkbox_BypassSelfUse, ref cfg.BypassBuffs);
            Look.HelpMarker(
                Text.FormatAndCache(
                    AutoRotationUI.HelpText_BypassSelfUse,
                    RPR.Soulsow.ActionName(),
                    MNK.ForbiddenMeditation.ActionName())
            );

            ImGuiExtensions.Prefix(false);
            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(AutoRotationUI.Checkbox_BypassQuestTargets, ref cfg.BypassQuest, "BypassQuest");
            Look.HelpMarker(AutoRotationUI.HelpText_BypassQuestTargets);

            ImGuiExtensions.Prefix(false);
            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(AutoRotationUI.Checkbox_BypassFATETargets, ref cfg.BypassFATE, "BypassFATE");
            Look.HelpMarker(AutoRotationUI.HelpText_BypassFATETargets);

            ImGuiExtensions.Prefix(true);
            ImGuiEx.SetNextItemWidthScaled(100);
            changed |= ImGui.InputInt(AutoRotationUI.Input_AutoRotationDelay, ref cfg.CombatDelay);

            if (cfg.CombatDelay < 0)
                cfg.CombatDelay = 0;
        }

        ImGuiEx.SetNextItemWidthScaled(100);
        changed |= ImGuiEx.SliderFloat(AutoRotationUI.Input_QueueWindow, ref cfg.QueueWindow, 0f, 0.5f, $"{cfg.QueueWindow:N1}");
        cfg.QueueWindow = (float)Math.Round(cfg.QueueWindow, 1);
        Look.HelpMarker(AutoRotationUI.HelpText_QueueWindow);
        if (cfg.QueueWindow > 0.5f)
            cfg.QueueWindow = 0.5f;
        if (cfg.QueueWindow < 0)
            cfg.QueueWindow = 0;

        changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
    AutoRotationUI.Checkbox_UnTargetAndDisableForPenalty, ref cfg.DPSSettings.UnTargetAndDisableForPenalty,
    "UnTargetAndDisableForPenalty");

        Look.HelpMarker(AutoRotationUI.HelpText_UnTargetAndDisableForPenalty);

        changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
            AutoRotationUI.PauseNoTarget, ref cfg.PauseWhenNoTarget);

        Look.HelpMarker(AutoRotationUI.PauseNoTargetHelp);

        Look.Heading(AutoRotationUI.AutomaticActivationHeader);

        changed |= Look.Checkbox(AutoRotationUI.Checkbox_EnableInstancedEnter, ref cfg.EnableInInstance);
        changed |= Look.Checkbox(AutoRotationUI.Checkbox_DisableInstanceExit, ref cfg.DisableAfterInstance);

        if (Look.Fold(AutoRotationUI.Label_DamageSettings))
        {
            Look.Heading(AutoRotationUI.Label_DPSTargetingMode);

            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("DPSRotationMode");
            changed |= P.UIHelper.ShowIPCControlledComboIfNeeded(
                "###DPSTargetingMode", true, ref cfg.DPSRotationMode,
                ref cfg.HealerRotationMode, "DPSRotationMode");

            Look.HelpMarker(AutoRotationUI.HelpText_DPSTargettingMode);
            ImGui.Spacing();

            if (cfg.DPSRotationMode is DPSRotationMode.Manual)
            {
                ImGuiExtensions.Prefix(!cfg.DPSSettings.AoEIgnoreManual);
                changed |= Look.Checkbox(AutoRotationUI.Checkbox_EnforceBestAoETarget, ref cfg.DPSSettings.AoEIgnoreManual);

                Look.HelpMarker(AutoRotationUI.HelpText_EnforceBestAoETarget);

                if (cfg.DPSSettings.AoEIgnoreManual)
                {
                    ImGuiExtensions.Prefix(true);
                    changed |= Look.Checkbox(AutoRotationUI.OnlyAoEManualTargetSet, ref cfg.DPSSettings.AoEOnlyWhenTargeting);

                    Look.HelpMarker(AutoRotationUI.OnlyAoEManualTargetSetHelp);
                }

            }


            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("DPSAoETargets");
            var input = P.UIHelper.ShowIPCControlledNumberInputIfNeeded(
                AutoRotationUI.Input_AoETargetCount, ref cfg.DPSSettings.DPSAoETargets, "DPSAoETargets");
            if (input)
            {
                changed |= input;
                if (cfg.DPSSettings.DPSAoETargets < 0)
                    cfg.DPSSettings.DPSAoETargets = 0;
            }
            Look.HelpMarker(AutoRotationUI.HelpText_AoETargetCount);

            ImGuiEx.SetNextItemWidthScaled(100);
            changed |= ImGui.SliderFloat(AutoRotationUI.Label_DPSMaxTargetDistance, ref cfg.DPSSettings.MaxDistance, 1, 30, $"{cfg.DPSSettings.MaxDistance:0}");
            cfg.DPSSettings.MaxDistance =
                Math.Clamp(cfg.DPSSettings.MaxDistance, 1, 30);

            Look.HelpMarker(AutoRotationUI.HelpText_DPSMaxTargetDistance);

            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("IgnoreRangeInBoss");
            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(AutoRotationUI.Label_IgnoreRangeInBoss, ref cfg.DPSSettings.IgnoreRangeInBoss, "IgnoreRangeInBoss");

            Look.HelpMarker(AutoRotationUI.HelpText_IgnoreRangeInBoss);

            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("FATEPriority");
            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                AutoRotationUI.Checkbox_FATEPriority, ref cfg.DPSSettings.FATEPriority, "FATEPriority");
            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("QuestPriority");
            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                AutoRotationUI.Checkbox_QuestPriority, ref cfg.DPSSettings.QuestPriority, "QuestPriority");
            changed |= Look.Checkbox(AutoRotationUI.Checkbox_TreasureHuntPriority, ref cfg.DPSSettings.TreasureHuntPriority);
            Look.HelpMarker(AutoRotationUI.HelpText_TreasureHuntPriority);
            changed |= Look.Checkbox(AutoRotationUI.Checkbox_PreferNonCombat, ref cfg.DPSSettings.PreferNonCombat);

            if (cfg.DPSSettings.PreferNonCombat && changed)
                cfg.DPSSettings.OnlyAttackInCombat = false;

            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                AutoRotationUI.Checkbox_OnlyAttackInCombat, ref cfg.DPSSettings.OnlyAttackInCombat,
                "OnlyAttackInCombat");

            if (cfg.DPSSettings.OnlyAttackInCombat && changed)
                cfg.DPSSettings.PreferNonCombat = false;

            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(AutoRotationUI.Checkbox_DPSAlwaysHardTarget, ref cfg.DPSSettings.DPSAlwaysHardTarget, "DPSAlwaysHardTarget");

            Look.HelpMarker(AutoRotationUI.HelpText_DPSAlwaysHardTarget);

            var npcs = Service.Configuration.IgnoredNPCs.ToList();
            var selected = npcs.FirstOrNull(x => x.Key == _selectedNpc);
            var prev = selected is null ? "" : $"{Svc.Data.Excel.GetSheet<BNpcName>().GetRow(selected.Value.Value).Singular} (ID: {selected.Value.Key})";
            Look.Heading(AutoRotationUI.Label_IgnoredNPCs);
            using (var combo = ImRaii.Combo("###Ignore", prev))
            {
                if (combo)
                {
                    if (ImGui.Selectable(""))
                    {
                        _selectedNpc = 0;
                    }

                    foreach (var npc in npcs)
                    {
                        var npcData = Svc.Data.Excel
                            .GetSheet<BNpcName>().GetRow(npc.Value);
                        if (ImGui.Selectable($"{npcData.Singular} (ID: {npc.Key})"))
                        {
                            _selectedNpc = npc.Key;
                        }
                    }
                }
            }
            Look.HelpMarker(AutoRotationUI.HelpText_IgnoredNPCs);

            if (_selectedNpc > 0)
            {
                if (ImGui.Button(AutoRotationUI.Button_DeleteFromIgnored))
                {
                    Service.Configuration.IgnoredNPCs.Remove(_selectedNpc);
                    Service.Configuration.Save();

                    _selectedNpc = 0;
                }
            }

        }
        ImGui.Spacing();
        if (Look.Fold(AutoRotationUI.Header_HealingSettings))
        {
            Look.Heading(AutoRotationUI.Label_HealingTargetingMode);
            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("HealerRotationMode");
            changed |= P.UIHelper.ShowIPCControlledComboIfNeeded(
                "###HealerTargetingMode", false, ref cfg.DPSRotationMode,
                ref cfg.HealerRotationMode, "HealerRotationMode");
            Look.HelpMarker(AutoRotationUI.HelpText_HealerTargetingMode);

            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("SingleTargetHPP");
            changed |= P.UIHelper.ShowIPCControlledSliderIfNeeded(
                AutoRotationUI.Slider_SingleTargetHPP, ref cfg.HealerSettings.SingleTargetHPP, "SingleTargetHPP");

            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("SingleTargetRegenHPP");
            changed |= P.UIHelper.ShowIPCControlledSliderIfNeeded(
                AutoRotationUI.Slider_SingleTargetRegenHPP, ref cfg.HealerSettings.SingleTargetRegenHPP, "SingleTargetRegenHPP");
            Look.HelpMarker(AutoRotationUI.HelpText_SingleTargetRegenHPP);

            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("SingleTargetExcogHPP");
            changed |= P.UIHelper.ShowIPCControlledSliderIfNeeded(
                AutoRotationUI.Slider_SingleTargetExcogHPP, ref cfg.HealerSettings.SingleTargetExcogHPP, "SingleTargetExcogHPP");
            Look.HelpMarker(AutoRotationUI.HelpText_SingleTargetExcogHPP);

            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("AoETargetHPP");
            changed |= P.UIHelper.ShowIPCControlledSliderIfNeeded(
                AutoRotationUI.Slider_AoETargetHPP, ref cfg.HealerSettings.AoETargetHPP, "AoETargetHPP");

            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                AutoRotationUI.Include_Shields, ref cfg.HealerSettings.IncludeShields, "IncludeShields");

            Look.HelpMarker(AutoRotationUI.Include_Shields_Helptext);

            var input = ImGuiEx.InputInt(100f.Scale(), AutoRotationUI.Input_AoEHealTargetCount, ref cfg.HealerSettings.AoEHealTargetCount);
            if (input)
            {
                changed |= input;
                if (cfg.HealerSettings.AoEHealTargetCount < 0)
                    cfg.HealerSettings.AoEHealTargetCount = 0;
            }
            Look.HelpMarker(AutoRotationUI.HelpText_AoEHealTargetCount);
            ImGuiEx.SetNextItemWidthScaled(100);
            changed |= ImGui.InputInt(AutoRotationUI.Input_HealDelay, ref cfg.HealerSettings.HealDelay);

            if (cfg.HealerSettings.HealDelay < 0)
                cfg.HealerSettings.HealDelay = 0;
            Look.HelpMarker(AutoRotationUI.HelpText_HealDelay);

            ImGui.Spacing();

            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("AutoRez");
            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                AutoRotationUI.Checkbox_AutoRez, ref cfg.HealerSettings.AutoRez, "AutoRez");
            Look.HelpMarker(
                Text.FormatAndCache(AutoRotationUI.HelpText_AutoRez,
                    Job.CNJ.Shorthand(),
                    Job.WHM.Shorthand(),
                    Job.SCH.Shorthand(),
                    Job.AST.Shorthand(),
                    Job.SGE.Shorthand(),
                    // Occult Crescent phantom raises
                    Text.Misc.GetString(OccultCrescentContentName),
                    OccultCrescent.Revive.ActionName(),
                    OccultCrescent.OccultRaise.ActionName()
                )
            );
            var autoRez = (bool)P.IPC.GetAutoRotationConfigState(AutoRotationConfigOption.AutoRez)!;
            if (autoRez)
            {
                ImGuiExtensions.Prefix(false);
                P.UIHelper.ShowIPCControlledIndicatorIfNeeded("AutoRezOutOfParty");
                changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                    AutoRotationUI.Checkbox_AutoRezOutOfParty, ref cfg.HealerSettings.AutoRezOutOfParty, "AutoRezOutOfParty");

                ImGuiExtensions.Prefix(false);
                changed |= Look.Checkbox(
                    Text.FormatAndCache(
                                AutoRotationUI.Checkbox_AutoRezRequireSwift,
                                RoleActions.Magic.Swiftcast.ActionName(),
                                RDM.Buffs.Dualcast.StatusName()),
                    ref cfg.HealerSettings.AutoRezRequireSwift);
                Look.HelpMarker(
                    Text.FormatAndCache(
                        AutoRotationUI.HelpText_AutoRezRequireSwift,
                        RoleActions.Magic.Swiftcast.ActionName(), Job.RDM.Shorthand(), RDM.Buffs.Dualcast.StatusName()
                    )
                );

                ImGuiExtensions.Prefix(true);
                P.UIHelper.ShowIPCControlledIndicatorIfNeeded("AutoRezDPSJobs");
                changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                    Text.FormatAndCache(
                        AutoRotationUI.Checkbox_AutoRezDPSJobs,
                        Job.SMN.Shorthand(),
                        Job.RDM.Shorthand()
                    ), ref cfg.HealerSettings.AutoRezDPSJobs, "AutoRezDPSJobs");
                Look.HelpMarker(
                    Text.FormatAndCache(
                        AutoRotationUI.HelpText_AutoRezDPSJobs,
                        Job.SMN.Shorthand(),
                        Job.RDM.Shorthand(),
                        Job.RDM.Shorthand(),
                        RoleActions.Magic.Buffs.Swiftcast.StatusName(),
                        RDM.Buffs.Dualcast.StatusName()
                    )
                );

                if (cfg.HealerSettings.AutoRezDPSJobs)
                {
                    ImGuiExtensions.Prefix(true);
                    P.UIHelper.ShowIPCControlledIndicatorIfNeeded("AutoRezDPSJobsHealersOnly");
                    changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                        AutoRotationUI.Checkbox_AutoRezDPSJobsHealersOnly, ref cfg.HealerSettings.AutoRezDPSJobsHealersOnly, "AutoRezDPSJobsHealersOnly");
                    Look.HelpMarker(
                        Text.FormatAndCache(
                            AutoRotationUI.HelpText_AutoRezDPSJobsHealersOnly,
                            Job.SMN.Shorthand(),
                            Job.RDM.Shorthand()
                        )
                    );
                }
            }

            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("AutoCleanse");
            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                Text.FormatAndCache(
                    AutoRotationUI.Checkbox_AutoCleanse,
                    RoleActions.Healer.Esuna.ActionName()),
                ref cfg.HealerSettings.AutoCleanse, "AutoCleanse");
            Look.HelpMarker(
                Text.FormatAndCache(
                    AutoRotationUI.HelpText_AutoCleanse,
                    RoleActions.Healer.Esuna.ActionName())
            );

            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("ManageKardia");
            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                Text.FormatAndCache(
                    AutoRotationUI.Checkbox_ManageKardia,
                    Job.SGE.Shorthand(),
                    SGE.Kardia.ActionName()),
                ref cfg.HealerSettings.ManageKardia, "ManageKardia");
            Look.HelpMarker(
                Text.FormatAndCache(
                    AutoRotationUI.HelpText_ManageKardia,
                    SGE.Kardia.ActionName()));

            if (cfg.HealerSettings.ManageKardia)
            {
                ImGuiExtensions.Prefix(cfg.HealerSettings.ManageKardia);
                changed |= Look.Checkbox(
                    Text.FormatAndCache(
                        AutoRotationUI.Checkbox_KardiaTanksOnly,
                        SGE.Kardia.ActionName()),
                    ref cfg.HealerSettings.KardiaTanksOnly);
            }

            changed |= Look.Checkbox(
                Text.FormatAndCache(
                    AutoRotationUI.Checkbox_PreEmptiveHoT,
                    Job.WHM.Shorthand(),
                    Job.AST.Shorthand(),
                    Job.SCH.Shorthand(),
                    Job.SGE.Shorthand()),
                ref cfg.HealerSettings.PreEmptiveHoT);
            Look.HelpMarker(
                Text.FormatAndCache(
                    AutoRotationUI.HelpText_PreEmptiveHoT,
                    WHM.Regen.ActionName(),
                    AST.AspectedBenefic.ActionName(),
                    SGE.EukrasianDiagnosis.ActionName(),
                    SCH.Adloquium.ActionName()));

            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("IncludeNPCs");
            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                AutoRotationUI.Checkbox_IncludeNPCs,
                ref cfg.HealerSettings.IncludeNPCs);
            Look.HelpMarker(AutoRotationUI.HelpText_IncludeNPCs);

            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                AutoRotationUI.Checkbox_HealerAlwaysHardTarget,
                ref cfg.HealerSettings.HealerAlwaysHardTarget,
                "HealerAlwaysHardTarget");
            Look.HelpMarker(AutoRotationUI.HelpText_HealerAlwaysHardTarget);

            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                AutoRotationUI.Checkbox_HandleRaidwides,
                ref cfg.HealerSettings.HandleRaidwides);
            Look.HelpMarker(Text.FormatAndCache(AutoRotationUI.HelpText_HandleRaidwides, SGE.Eukrasia.ActionName()));

            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                AutoRotationUI.Checkbox_HandleTankbusters,
                ref cfg.HealerSettings.HandleTankbusters);
            Look.HelpMarker(Text.FormatAndCache(AutoRotationUI.HelpText_HandleTankbusters, SGE.Eukrasia.ActionName()));

        }

        Look.Heading(AutoRotationUI.Label_Advanced);
        changed |= ImGui.InputInt(AutoRotationUI.Input_ThrottleDelay, ref cfg.Throttler);
        Look.HelpMarker(AutoRotationUI.HelpText_ThrottleDelay);

        var orbwalker = OrbwalkerIPC.IsEnabled && OrbwalkerIPC.PluginEnabled();
        using (ImRaii.Disabled(!orbwalker))
        {
            P.UIHelper.ShowIPCControlledIndicatorIfNeeded("OrbwalkerIntegration");
            changed |= P.UIHelper.ShowIPCControlledCheckboxIfNeeded(
                AutoRotationUI.Checkbox_Orbwalker, ref cfg.OrbwalkerIntegration, "OrbwalkerIntegration");

            Look.HelpMarker(AutoRotationUI.HelpText_Orbwalker);
        }

        if (changed)
            Service.Configuration.Save();

    }
}