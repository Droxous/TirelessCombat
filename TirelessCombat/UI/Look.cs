using Dalamud.Interface.Utility.Raii;
using Genesis;

namespace TirelessCombat.UI;

/// <summary>
///     The controls of the imported pages, drawn with the shared look of the Tireless plugins. They take the same arguments as those
///     of ImGui, so that a page only has to name them differently.
/// </summary>
internal static class Look
{
    public static bool Checkbox(string label, ref bool value)
    {
        var (name, id) = Split(label);
        using var pushed = ImRaii.PushId(id);
        return Widgets.Check(name, ref value);
    }

    public static bool RadioButton(string label, bool selected)
    {
        var (name, id) = Split(label);
        using var pushed = ImRaii.PushId(id);
        return Widgets.Radio(name, selected);
    }

    public static void HelpMarker(string text) => Widgets.HelpMarker(text);

    public static void Heading(string text) => Widgets.Section(text);

    public static bool Fold(string label) => Widgets.FoldSection(label);

    public static bool Fold(string label, ImGuiTreeNodeFlags flags) => Widgets.FoldSection(label, flags.HasFlag(ImGuiTreeNodeFlags.DefaultOpen));

    /// <summary>The page that is open is underlined, because the theme draws no box around it.</summary>
    public static bool BeginTab(string label)
    {
        var open = ImGui.BeginTabItem(label);
        if (open)
            Widgets.TabUnderline();
        return open;
    }

    /// <summary>The part after ## is only the id.</summary>
    private static (string Name, string Id) Split(string label)
    {
        var at = label.IndexOf("##", System.StringComparison.Ordinal);
        return at < 0 ? (label, label) : (label[..at], label);
    }
}
