using Dalamud.Interface.Utility.Raii;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using Genesis;
using Lumina.Excel.Sheets;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TirelessCombat.Core;
using WrathCombo.Extensions;
using WrathCombo.Services;

namespace TirelessCombat.UI;

/// <summary>Whom it attacks, and whom not.</summary>
internal static class TargetsPage
{
    private static readonly (DPSRotationMode Mode, string Name, string Help)[] Modes =
    [
        (DPSRotationMode.Smart, "By role", "Tanks take enemies off the others, everybody else helps the tank or protects allies. It stays with an enemy until it is dead."),
        (DPSRotationMode.Manual, "I choose", "It attacks what you select."),
        (DPSRotationMode.Tank_Target, "Target of the tank", ""),
        (DPSRotationMode.Nearest, "Nearest", ""),
        (DPSRotationMode.Furthest, "Furthest", ""),
        (DPSRotationMode.Lowest_Current, "Least health now", ""),
        (DPSRotationMode.Highest_Current, "Most health now", ""),
        (DPSRotationMode.Lowest_Max, "Smallest health bar", ""),
        (DPSRotationMode.Highest_Max, "Biggest health bar", ""),
    ];

    public static void Draw()
    {
        var config = Service.Configuration.RotationConfig;
        var changed = DrawState();

        Widgets.Section("Choice");
        // While another plugin leads, its choice counts, and yours comes back afterwards.
        if (P.UIHelper.AutoRotationConfigControlled("DPSRotationMode") is { } led)
            Widgets.TextWrapped($"{led.controllers} decides this now: {NameOf((DPSRotationMode)led.state)}.", Theme.Warning);
        Widgets.ComboRow("Attack", NameOf(config.DPSRotationMode), () =>
        {
            foreach (var (mode, name, help) in Modes)
            {
                if (ImGui.Selectable(name, mode == config.DPSRotationMode))
                {
                    config.DPSRotationMode = mode;
                    changed = true;
                }

                if (help.Length > 0)
                    Widgets.Tooltip(help);
            }
        }, Modes.First(x => x.Mode == config.DPSRotationMode).Help);
        changed |= Widgets.CheckRow("Fight back when nothing is selected", ref config.FightsBack, "Also while you or another plugin do the choosing.");
        changed |= Widgets.CheckRow("Walk up to enemies", ref config.WalksToEnemies,
            "Only in a fight, only when Tireless Boss doesn't move you, and never into danger. Needs Tireless Navigation.");

        Widgets.Section("New enemies");
        var pulls = !config.DPSSettings.OnlyAttackInCombat;
        if (Widgets.CheckRow("Attack enemies that don't fight yet", ref pulls, "Off: only what already fights you, your group or your allies. An enemy that you select yourself is always allowed."))
        {
            config.DPSSettings.OnlyAttackInCombat = !pulls;
            config.DPSSettings.PreferNonCombat &= pulls;
            changed = true;
        }

        if (pulls)
            changed |= Widgets.CheckRow("Prefer them", ref config.DPSSettings.PreferNonCombat, "To gather many enemies.");
        var starts = !config.InCombatOnly;
        if (Widgets.CheckRow("Start fights", ref starts, "Off: it waits until the fight has begun."))
        {
            config.InCombatOnly = !starts;
            changed = true;
        }

        changed |= Widgets.CheckRow("Start with a countdown", ref config.StartsWithCountdown, "When your group counts down and you have selected an enemy, the first hit comes right at the end of it.");

        Widgets.Section("First");
        changed |= Widgets.CheckRow("Enemies of a quest", ref config.DPSSettings.QuestPriority);
        changed |= Widgets.CheckRow("Enemies of a FATE", ref config.DPSSettings.FATEPriority, "While you take part in it.");
        changed |= Widgets.CheckRow("The order of a treasure hunt", ref config.DPSSettings.TreasureHuntPriority);
        Widgets.TextWrapped("Signs over enemies always count: attack 1 to 8 in this order, and never one with an ignore sign.", Theme.Colors.Muted);

        changed |= DrawList("Always first", "These are attacked before all others.", Service.Configuration.FirstNPCs, Service.Configuration.IgnoredNPCs);
        changed |= DrawList("Never", "These are left alone, unless you select one yourself.", Service.Configuration.IgnoredNPCs, Service.Configuration.FirstNPCs);

        if (changed)
            Service.Configuration.Save();
    }

    /// <summary>What it does right now and why. State comes before settings.</summary>
    private static bool DrawState()
    {
        using var card = Widgets.Card(null, Control.Fight.State == FightState.Fighting);
        ImGui.TextUnformatted(Control.Fight.Target?.Name.TextValue ?? "No enemy");
        Widgets.TextWrapped(Explain(Control.Fight.Choice.Reason), Theme.Colors.Muted);
        if (Explain(Control.Fight.Walk) is { } walk)
            Widgets.TextWrapped(walk, Control.Fight.Walk == Walk.Impossible ? Theme.Warning : Theme.Colors.Muted);
        return false;
    }

    public static string Explain(TargetReason reason) => reason switch
    {
        TargetReason.Chosen => "Selected by you or by the plugin that leads.",
        TargetReason.FightsBack => "It attacked, and nothing was selected.",
        TargetReason.Demanded => "Tireless Boss says it has to be this one.",
        TargetReason.OnTheList => "It is on your list.",
        TargetReason.Marked => "It has a sign.",
        TargetReason.Urgent => "Tireless Boss says it is urgent.",
        TargetReason.ForQuest => "It counts for the quest, the FATE or the hunt.",
        TargetReason.Protects => "It attacks somebody who should be protected.",
        TargetReason.StaysOnIt => "It isn't dead yet.",
        TargetReason.HelpsTheTank => "The tank attacks it.",
        TargetReason.IsAlmostDead => "It is almost dead.",
        TargetReason.IsClose => "It is the closest.",
        TargetReason.Rule => "Your rule picked it.",
        _ => "There is nothing to attack.",
    };

    public static string? Explain(Walk walk) => walk switch
    {
        Walk.Walks => "Walking up to it.",
        Walk.WaitsForSafety => "Out of reach. The way isn't safe now.",
        Walk.Impossible => "Out of reach, and nobody can walk there. Start Tireless Navigation or Tireless Boss, or walk yourself.",
        _ => null,
    };

    private static string NameOf(DPSRotationMode mode) => Modes.FirstOrDefault(x => x.Mode == mode).Name ?? mode.ToString();

    private static bool DrawList(string title, string help, Dictionary<uint, uint> list, Dictionary<uint, uint> other)
    {
        using var pushed = ImRaii.PushId(title);
        Widgets.Section(title);
        Widgets.TextWrapped(help, Theme.Colors.Muted);
        var changed = false;
        uint? removed = null;
        foreach (var (kind, name) in list)
        {
            using var row = ImRaii.PushId((int)kind);
            if (ImGui.Button("Remove"))
                removed = kind;
            ImGui.SameLine();
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(NameOf(name, kind));
        }

        if (removed is { } gone)
            changed = list.Remove(gone);

        var target = Svc.Targets.Target;
        var isGood = target is not null && target.IsHostile() && !list.ContainsKey(target.BaseId);
        using (ImRaii.Disabled(!isGood))
        {
            if (ImGui.Button(isGood ? $"Add {target!.Name.TextValue}###add" : "Select an enemy to add it###add") && isGood)
            {
                Add(target!, list, other);
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>An enemy can't be on both lists.</summary>
    public static void Add(Dalamud.Game.ClientState.Objects.Types.IGameObject enemy, Dictionary<uint, uint> list, Dictionary<uint, uint> other)
    {
        list[enemy.BaseId] = enemy.GetNameId();
        other.Remove(enemy.BaseId);
    }

    /// <summary>From an enemy that is around, or its number.</summary>
    public static string NameOfKind(uint kind) => Svc.Objects.FirstOrDefault(x => x.BaseId == kind && x.IsHostile())?.Name.TextValue is { Length: > 0 } name ? name : $"Enemy {kind}";

    private static string NameOf(uint name, uint kind) =>
        Svc.Data.GetExcelSheet<BNpcName>().TryGetRow(name, out var row) && row.Singular.ExtractText() is { Length: > 0 } text
            ? CultureInfo.CurrentCulture.TextInfo.ToTitleCase(text)
            : $"Enemy {kind}";
}
