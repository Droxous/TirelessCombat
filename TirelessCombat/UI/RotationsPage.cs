using ECommons.ExcelServices;
using ECommons.GameHelpers;
using Genesis;
using WrathCombo.Extensions;
using System.Linq;
using TirelessCombat.Control;
using TirelessCombat.Core.Jobs;
using WrathCombo.Services;

namespace TirelessCombat.UI;

/// <summary>Who plays the simple mode, and where the rotation of the job comes from.</summary>
internal static class RotationsPage
{
    public static void Draw()
    {
        var config = Service.Configuration.RotationConfig;
        var changed = false;
        if (Player.Available)
            DrawState();

        DrawMissing();
        Widgets.Section("Simple mode");
        var who = config.PlaysOwnRotations ? 0 : 1;
        Widgets.Segments("whoplays", ["Tireless Combat", "Wrath Combo"], ref who);
        if (who == 0 != config.PlaysOwnRotations)
        {
            config.PlaysOwnRotations = who == 0;
            changed = true;
        }

        Widgets.TextWrapped($"Tireless Combat has its own rotation for every job: {Jobs}. The detailed mode of each job plays the one of Wrath Combo, except for Blue Mage, which has only one mode. Healers heal on their own when it fights for you. The heal buttons for playing by hand are ours too, except for Astrologian.", Theme.Colors.Muted);

        Widgets.Section("In a duty");
        changed |= Widgets.CheckRow("Keep the tank stance on", ref config.KeepsStance, "Unless another tank already has it. Only when it fights for you.");
        changed |= Widgets.CheckRow("Protect allies", ref config.ProtectsAllies, "Tanks use their shields and skills for others when somebody is in trouble. Only when it fights for you.");
        if (changed)
            Service.Configuration.Save();

        if (OwnRotation.Current is not { About: var sources })
            return;
        Widgets.Section("Where it comes from");
        Widgets.TextWrapped($"{sources.Job}, checked with patch {sources.Patch}.", Theme.Colors.Text);
        foreach (var source in sources.From)
            Widgets.TextWrapped(source, Theme.Colors.Muted);
        Widgets.Section("Where they disagree");
        foreach (var note in sources.Notes)
            Widgets.TextWrapped(note, Theme.Colors.Muted);
    }

    private static void DrawMissing()
    {
        var missing = MissingSkills.All;
        if (missing.Count == 0)
            return;
        Widgets.Section("Skills you could have");
        Widgets.TextWrapped("Your level is high enough for these, but they aren't unlocked yet. The rotation does without them.", Theme.Colors.Muted);
        TryOut.Measure(missing);
        foreach (var skill in missing)
        {
            Widgets.TextWrapped($"{skill.Name}, level {skill.Level}{TryOut.WorthOf(skill.Id)}", Theme.Colors.Text);
            if (skill.Quest.Length > 0)
                Widgets.TextWrapped(skill.Place.Length > 0 ? $"Quest: {skill.Quest}, begins in {skill.Place}." : $"Quest: {skill.Quest}.", Theme.Colors.Muted);
        }
    }

    private static readonly string Jobs = string.Join(", ", Rotations.All.Select(x => x.About.Job));

    private static void DrawState()
    {
        using var card = Widgets.Card();
        ImGui.TextUnformatted($"{Player.Job.Name()}, level {Player.Level}");
        if (!OwnRotation.IsPlaying)
        {
            Widgets.TextWrapped("Plays the rotation of Wrath Combo.", Theme.Colors.Muted);
            return;
        }

        var group = OwnRotation.GroupNow;
        Widgets.TextWrapped(group > 20 ? "Plays the rotation of Tireless Combat. There is no other order of skills for groups at this level." : $"Plays the rotation of Tireless Combat. Hits groups all at once from {group} enemies on, unless you set another number under Automatic.", Theme.Colors.Muted);
        var changes = SkillCheck.Changes;
        if (changes.Length == 0)
        {
            Widgets.TextWrapped("All its skills are as expected.", Theme.Colors.Muted);
            return;
        }

        Widgets.TextWrapped("A game patch has changed these skills. The rotation may play wrong until it is updated:", Theme.Warning);
        foreach (var change in changes)
            Widgets.TextWrapped(change, Theme.Warning);
    }
}
