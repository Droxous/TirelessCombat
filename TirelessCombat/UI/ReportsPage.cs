using Dalamud.Interface.Utility.Raii;
using Genesis;
using System;
using System.Linq;
using TirelessCombat.Control;
using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;
using WrathCombo.Extensions;
using WrathCombo.Services;

namespace TirelessCombat.UI;

/// <summary>What the last fights were like, and what could be better.</summary>
internal static class ReportsPage
{
    private static int selected;

    public static void Draw()
    {
        var config = Service.Configuration.RotationConfig;
        if (Widgets.CheckRow("Tell me in the chat", ref config.TellsReport, "One line after a fight in which something could be better. Only you can see it."))
            Service.Configuration.Save();
        var all = Notes.Reports;
        if (all.Count == 0)
        {
            Widgets.TextWrapped("There is no report yet. One is written after every fight that lasts at least ten seconds, also when you press the buttons yourself.", Theme.Colors.Muted);
            return;
        }

        selected = Math.Clamp(selected, 0, all.Count - 1);
        Widgets.ComboRow("Fight", TitleOf(all[selected]), () =>
        {
            for (var i = 0; i < all.Count; i++)
            {
                if (ImGui.Selectable($"{TitleOf(all[i])}###{i}", i == selected))
                    selected = i;
            }
        });
        var report = all[selected];
        DrawSummary(report);
        DrawTips(report);
        DrawDetails(report);
        Widgets.TextWrapped("Reports stay on this computer and are gone when the plugin is closed.", Theme.Colors.Muted);
    }

    /// <summary>The most important tip in one line. Null if there is none.</summary>
    public static string? Short(FightReport report) => report.Tips.Count == 0 ? null : Explain(report.Tips[0]).What;

    private static string TitleOf(FightReport x) => $"{x.When:HH:mm}  {x.Place}  {x.Length:0} s, {EndOf(x.End)}";

    private static string EndOf(FightState end) => end switch
    {
        FightState.Won => "won",
        FightState.Lost => "lost",
        _ => "broken off",
    };

    private static void DrawSummary(FightReport x)
    {
        using var card = Widgets.Card();
        ImGui.TextUnformatted($"{x.Job}, {EndOf(x.End)} after {x.Length:0} s");
        Widgets.TextWrapped(x.ByHand ? "You pressed the buttons." : "Tireless Combat pressed the buttons.", Theme.Colors.Muted);
        ImGui.TextUnformatted($"Busy {x.Busy:P0} of the time");
        Widgets.Bar((float)x.Busy, Widgets.Available, Theme.Colors.Muted);
        Widgets.TextWrapped($"{x.Turns} weaponskills and spells. Lowest health {x.LowestHealth:P0}.", Theme.Colors.Muted);
    }

    private static void DrawTips(FightReport x)
    {
        Widgets.Section(x.Tips.Count > 1 ? "What cost the most" : "What could be better");
        if (x.Tips.Count == 0)
        {
            Widgets.TextWrapped("Nothing that is worth mentioning.", Theme.Colors.Muted);
            return;
        }

        foreach (var tip in x.Tips)
        {
            var (what, how) = Explain(tip);
            Widgets.TextWrapped(what, Theme.Colors.Text);
            Widgets.TextWrapped(how, Theme.Colors.Muted);
            ImGui.Spacing();
        }
    }

    private static void DrawDetails(FightReport x)
    {
        if (!Widgets.FoldSection("All numbers"))
            return;
        Row("Out of reach", $"{x.TooFar:0.0} s");
        Row("Held back by Tireless Boss", $"{x.Held:0.0} s");
        Row("Nothing done", $"{x.Idle:0.0} s");
        if (x.ByHand)
            Row("Other skill than suggested", x.Wrong.ToString());
        foreach (var (gauge, seconds) in x.Full.Where(y => y.Value >= 1))
            Row($"{GaugeLimits.NameOf(gauge)} full", $"{seconds:0.0} s");
        foreach (var (skill, seconds) in x.Unused.Where(y => y.Value >= 1))
            Row($"{skill.ActionName()} ready but not used", $"{seconds:0.0} s");
        foreach (var death in x.Deaths)
            Row($"{death.Name ?? "You"} died", $"after {death.At:0} s");
    }

    private static void Row(string label, string value)
    {
        ImGui.TextUnformatted(label);
        ImGui.SameLine();
        ImGui.TextColored(Theme.Colors.Muted, value);
    }

    private static (string What, string How) Explain(Tip tip) => tip.Kind switch
    {
        TipKind.TooFar => ($"{tip.Seconds:0} s out of reach of any enemy.", "Go back as soon as it is safe. Skills for a distance are better than none."),
        TipKind.Idle => ($"{tip.Seconds:0} s without doing anything, although an enemy was in reach.", "Press the next skill shortly before the last one is over. The game remembers it."),
        TipKind.Wrong => ($"{tip.Skill.ActionName()} {tip.Times} times where {tip.Instead.ActionName()} would have been better.", "Watch the suggestion, it also says why."),
        TipKind.Burst => ($"{tip.Skill.ActionName()} was ready for {tip.Seconds:0} s and wasn't used.", "Use it as soon as it is ready, unless the enemy is about to die or to go away."),
        TipKind.Full => ($"{GaugeLimits.NameOf(tip.Gauge ?? default)} was full for {tip.Seconds:0} s.", "Whatever you gain while it is full is lost. Spend some of it earlier."),
        TipKind.Death when tip.Death is { } death => (
            death.Name is { } name ? $"{name} died after {death.At:0} s." : $"You died after {death.At:0} s.",
            death.Falls < 3 ? "It was a single hard hit or almost one. Only getting out of the way or a defensive skill before it helps."
            : death is { Name: null, HadGuard: false } ? "It went down slowly, and no defensive skill was used. Use one earlier."
            : "It went down slowly. Earlier heals or fewer enemies at once would have helped."),
        _ => ("", ""),
    };
}
