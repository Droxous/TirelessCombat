extern alias practice;

using Genesis;
using System;
using System.Collections.Generic;
using System.Linq;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using practice::TirelessCombat.Simulator;
using TirelessCombat.Control;
using TirelessCombat.Core.Jobs;

namespace TirelessCombat.UI;

/// <summary>What does it cost or bring? The answer comes from the simulator, not from the game.</summary>
internal static class TryOutPage
{
    private static readonly float[] Lengths = [20, 45, 120, 300];

    private static string? chosen;
    private static int level;
    private static int enemies = 1;
    private static int length = 1;
    private static int question;
    private static bool walks;
    private static string asked = "";
    private static string[] rows = [];

    public static void Draw()
    {
        Widgets.TextWrapped("Plays short fights in numbers with the rotation of Tireless Combat. It doesn't know your equipment, other players or what bosses do, so it is good for comparing, not for real damage.", Theme.Colors.Muted);
        var own = Player.Available ? OwnRotation.Current : null;
        var rotation = Rotations.All.FirstOrDefault(x => x.About.Job == chosen) ?? own ?? Rotations.All[0];
        if (level == 0)
            level = Player.Available ? Svc.PlayerState.Level : 50;

        Widgets.ComboRow("Job", rotation.About.Job, () =>
        {
            foreach (var x in Rotations.All)
            {
                if (ImGui.Selectable(x.About.Job, x == rotation))
                    chosen = x.About.Job;
            }
        });
        if (rotation is BlueMage)
            Widgets.TextWrapped("It plays with spells that are usual at this level, not with your own set.", Theme.Colors.Muted);
        var max = TryOut.MaxLevelOf(rotation);
        level = Math.Clamp(level, 1, max);
        Widgets.NumberRow("Level", ref level, 1, max);
        Widgets.Segments("question", ["Groups", "Level", "Skills"], ref question);
        Widgets.TextWrapped(question switch
        {
            0 => "From how many enemies on is it better to hit all of them at once?",
            1 => "How much stronger does the job get with the next levels?",
            _ => "What does each skill bring? It plays without one of them at a time.",
        }, Theme.Colors.Muted);
        if (question == 2)
            Widgets.NumberRow("Enemies", ref enemies, 1, 8);
        Widgets.Segments("length", [.. Lengths.Select(x => x < 60 ? $"{x:0} s" : $"{x / 60:0} min")], ref length);
        Widgets.CheckRow("The boss makes you walk", ref walks, "Three of every fifteen seconds, without leaving its reach.");

        if (TryOut.IsBusy)
        {
            if (ImGui.Button("Stop"))
                TryOut.Stop();
            Widgets.TextWrapped("Playing.", Theme.Colors.Muted);
        }
        else if (Widgets.PrimaryButton("Try it out"))
            Ask(rotation);
        DrawResult();
    }

    private static void Ask(IRotation rotation)
    {
        var seconds = Lengths[length];
        var setup = new Setup(level, enemies, seconds, 0, walks);
        List<(string Name, Setup Setup)> all;
        switch (question)
        {
            case 0:
                // For each number of enemies: one after the other, and all at once.
                all = [.. new[] { 2, 3, 4, 5 }.SelectMany(x => new[]
                {
                    ($"{x} enemies, one after the other", setup with { Enemies = x, GroupFrom = 99 }),
                    ($"{x} enemies, all at once", setup with { Enemies = x, GroupFrom = 1 }),
                })];
                break;
            case 1:
                all = [.. new[] { 0, 1, 2, 3, 5, 10 }.Select(x => level + x).Where(x => x <= TryOut.MaxLevelOf(rotation)).Select(x => ($"Level {x}", setup with { Enemies = 1, Level = x }))];
                break;
            default:
                all = [("Everything", setup), .. rotation.Skills.Where(x => x.Level <= level).DistinctBy(x => x.Id).Select(x => (x.Name, setup with { Without = [x.Id] }))];
                break;
        }

        asked = $"{rotation.About.Job}, level {level}";
        rows = [.. all.Select(x => x.Name)];
        TryOut.Play(rotation, [.. all.Select(x => x.Setup)]);
    }

    private static void DrawResult()
    {
        if (TryOut.Result is not { } result || result.Length != rows.Length)
            return;
        Widgets.Section(asked);
        // The question may have been changed since then, so the rows say themselves what they are.
        if (rows[0] == "Everything")
        {
            var worth = rows.Zip(result).Skip(1).Select(x => (Name: x.First, Brings: x.Second > 0 ? (1 / x.Second) - 1 : 0)).Where(x => Math.Abs(x.Brings) >= 0.005).OrderByDescending(x => x.Brings).ToArray();
            foreach (var (name, brings) in worth)
                Row(name, $"{brings:+0.0 %;-0.0 %}");
            Widgets.TextWrapped("All others bring less than half a percent. They heal, protect, or are for other situations. If a skill has a minus, it is better in fights of another length, or the rotation uses it at a bad time.", Theme.Colors.Muted);
            return;
        }

        if (rows[0].StartsWith("Level", StringComparison.Ordinal))
        {
            for (var i = 0; i < rows.Length; i++)
                Row(rows[i], $"{result[i]:P0}");
            Widgets.TextWrapped("Only from skills and traits. Attributes and equipment come on top.", Theme.Colors.Muted);
            return;
        }

        for (var i = 0; i + 1 < rows.Length; i += 2)
        {
            var gain = result[i] > 0 ? (result[i + 1] / result[i]) - 1 : 0;
            Row($"{rows[i].Split(' ')[0]} enemies", Math.Abs(gain) < 0.01 ? "both the same" : gain > 0 ? $"all at once is {gain:P0} better" : $"one after the other is {-gain:P0} better");
        }
    }

    private static void Row(string label, string value)
    {
        ImGui.TextUnformatted(label);
        ImGui.SameLine();
        ImGui.TextColored(Theme.Colors.Muted, value);
    }
}
