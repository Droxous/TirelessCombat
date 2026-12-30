using ECommons.DalamudServices;
using ECommons.GameHelpers;
using Genesis;
using System;
using System.Linq;
using TirelessCombat.Core;
using WrathCombo.AutoRotation;
using WrathCombo.Data.Conflicts;
using WrathCombo.Extensions;
using WrathCombo.Services;
using WrathCombo.Window;

namespace TirelessCombat.UI;

/// <summary>What is going on now, and who decides.</summary>
internal static class OverviewPage
{
    public static void Draw()
    {
        DrawState();
        DrawControl();
        DrawPartners();
        ConflictingPlugins.Draw();
    }

    private static void DrawState()
    {
        var isOn = P.IPC.GetAutoRotationState();
        var reason = Guard.Check(isOn);
        using (Widgets.Card(null, reason is HoldReason.None))
        {
            var mayDecide = P.UIHelper.AutoRotationStateControlled() is null;
            var value = isOn;
            if (Widgets.SwitchRow("Fight for me", ref value, "Picks targets and presses the buttons. When it is off, your own buttons still work."))
            {
                if (mayDecide || value)
                    AutoRotationController.ToggleAutoRotation(value);
                else
                    TakeBack();
            }

            Widgets.TextWrapped(StateText(reason), reason is HoldReason.None or HoldReason.Off ? Theme.Colors.Muted : Theme.Warning);
            if (reason is HoldReason.None && Fight.Target is { } target)
            {
                Widgets.TextWrapped($"{target.Name.TextValue}: {TargetsPage.Explain(Fight.Choice.Reason)}", Theme.Colors.Text);
                var last = AutoRotationController.Suggestion;
                if (Environment.TickCount64 - last.At < 5000 && OwnRotation.WhyOf(last.Action) is { } why)
                    Widgets.TextWrapped($"{last.Action.ActionName()}: {why}", Theme.Colors.Muted);
                if (OwnRotation.Holds is { } holds)
                    Widgets.TextWrapped($"Saves the burst: {holds}", Theme.Colors.Muted);
                if (TargetsPage.Explain(Fight.Walk) is { } walk)
                    Widgets.TextWrapped(walk, Fight.Walk == Walk.Impossible ? Theme.Warning : Theme.Colors.Muted);
            }

            // One line that says why nothing happens. The other reasons are in the text above already.
            if (reason is HoldReason.None && Fight.Trouble is { } trouble && TargetsPage.Explain(Fight.Walk) is null)
                Widgets.TextWrapped(trouble, Theme.Warning);
        }

        DrawByHand();
        if (!Player.Available)
            return;
        Widgets.Section("Now");
        var isReady = P.IPC.IsCurrentJobAutoRotationReady();
        ImGui.TextUnformatted($"{Player.Job.Name()}, level {Player.Level}");
        ImGui.SameLine();
        ImGui.TextColored(Theme.Colors.Muted, isReady ? $"{P.IPCSearch.ActiveJobPresets} features on" : "no feature is on for this job");
        if (SkillCheck.Changes.Length > 0)
            Widgets.TextWrapped("A game patch has changed skills of this job. See Rotations.", Theme.Warning);
        if (MissingSkills.All.Count is > 0 and var missing)
            Widgets.TextWrapped(missing == 1 ? "One skill of your level isn't unlocked yet. See Rotations." : $"{missing} skills of your level aren't unlocked yet. See Rotations.", Theme.Colors.Muted);
        if (isReady)
            return;
        Widgets.TextWrapped("Without a feature it doesn't know which skills to use.", Theme.Colors.Muted);
        if (JobSetup.IsFighter(Player.Job) && Widgets.PrimaryButton("Use the simple mode"))
            JobSetup.UseSimpleMode();
        ImGui.SameLine();
        if (ImGui.Button("Choose the skills myself"))
            P.HandleOpenCommand([Player.Job.Shorthand()], forceOpen: true);
    }

    private static void DrawByHand()
    {
        Widgets.Section("When you press the buttons");
        var config = Service.Configuration.RotationConfig;
        var style = (int)config.ByHand;
        Widgets.Segments("byhand", ["One button", "Only suggestions"], ref style);
        if (style != (int)config.ByHand)
        {
            config.ByHand = (PlayStyle)style;
            // For suggestions the buttons stay as they are.
            Service.Configuration.SetActionChanging(config.ByHand == PlayStyle.OneButton);
            Service.Configuration.Save();
        }

        Widgets.TextWrapped(config.ByHand == PlayStyle.OneButton
            ? "Your main button turns into the right skill, over and over. You press it."
            : "A small window shows the next skill. Your buttons stay as they are.", Theme.Colors.Muted);
    }

    private static string StateText(HoldReason reason) => reason switch
    {
        HoldReason.None when AutoRotationController.Paused => "Paused. It goes on after this fight.",
        HoldReason.None => Fight.State switch
        {
            FightState.Fighting => $"Fighting for {Fight.Length.TotalSeconds:0} s.",
            FightState.Won => $"The last fight is over: won after {Fight.Length.TotalSeconds:0} s.",
            FightState.Lost => "The last fight is over: you died.",
            FightState.BrokenOff => "The last fight is over, but not all enemies are defeated.",
            _ => "Ready. It fights as soon as there is something to attack.",
        },
        HoldReason.OtherPlayers => "Off while you fight other players. Your one-button features for that still work.",
        HoldReason.OtherPlugin => $"{Guard.Rival?.Name} is running. Two plugins must never press buttons at once, so this one waits until you switch the other one off in the plugin list (/xlplugins).",
        HoldReason.BossRotation => "The rotation of your boss plugin is on. Two plugins must never press buttons at once, so this one waits until you switch that rotation off.",
        _ => "Off. You press the buttons.",
    };

    private static void DrawControl()
    {
        Widgets.Section("Who decides");
        var leases = P.IPC.Leasing.Book.Leases.Values.OrderBy(x => x.Created).ToArray();
        if (leases.Length == 0)
        {
            Widgets.TextWrapped("You do. Other plugins can take control for their fights, and you can always take it back.", Theme.Colors.Muted);
            return;
        }

        foreach (var lease in leases)
        {
            using var id = Dalamud.Interface.Utility.Raii.ImRaii.PushId(lease.Id.ToString());
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(lease.Name);
            ImGui.SameLine();
            ImGui.TextColored(Theme.Colors.Muted, $"for {Since(DateTime.Now - lease.Created)}{(lease.State is { } state ? state ? ", fights" : ", keeps it off" : "")}");
            ImGui.SameLine();
            if (ImGui.Button("Take back"))
                P.IPC.Leasing.Book.Revoke(lease.Id);
            Widgets.Tooltip("It can't take control again for two minutes.");
        }
    }

    private static string Since(TimeSpan time) =>
        time.TotalMinutes < 1 ? "less than a minute" : time.TotalHours < 1 ? $"{time.TotalMinutes:0} min" : $"{(int)time.TotalHours} h {time.Minutes} min";

    private static void DrawPartners()
    {
        Widgets.Section("Works with");
        Row("Tireless Boss", Guard.Boss switch
        {
            Partnership.Agreed => "moves the character and leaves the skills to Tireless Combat",
            Partnership.Refused => "another plugin already does the fighting there",
            _ when Svc.PluginInterface.InstalledPlugins.Any(x => x.IsLoaded && x.InternalName is "TirelessBoss" or "BossMod" or "BossModReborn") =>
                "is running. They arrange who does what as soon as Tireless Combat fights",
            _ => "isn't running. Nobody dodges for you",
        });
        Row("Tireless Navigation", Walker.IsInstalled
            ? "walks up to enemies when Tireless Boss doesn't"
            : "isn't running. Without it, only Tireless Boss can walk up to enemies");
        Row("Plugins made for Wrath Combo", Guard.HasWrathCombo
            ? "reach Wrath Combo, because it is installed. Remove it, and they reach Tireless Combat"
            : "reach Tireless Combat, because Wrath Combo isn't installed");
    }

    private static void Row(string name, string state)
    {
        ImGui.TextUnformatted(name);
        Widgets.TextWrapped(state, Theme.Colors.Muted);
    }

    /// <summary>Stops everything: also takes control back from every plugin.</summary>
    public static void TakeBack()
    {
        P.IPC.Leasing.Book.RevokeAll();
        if (Service.Configuration.RotationConfig.Enabled)
            AutoRotationController.ToggleAutoRotation(false);
    }
}
