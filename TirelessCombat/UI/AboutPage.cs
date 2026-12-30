using Dalamud.Utility;
using Genesis;

namespace TirelessCombat.UI;

internal static class AboutPage
{
    public static void Draw()
    {
        Widgets.TextWrapped("Tireless Combat by Droxous. Fights for you, or puts a whole rotation on one button.", Theme.Colors.Text);
        if (ImGui.Button("Page on GitHub"))
            Util.OpenLink("https://github.com/Droxous/TirelessCombat");
        ImGui.SameLine();
        if (ImGui.Button("Report a problem"))
            Util.OpenLink("https://github.com/Droxous/TirelessCombat/issues");

        Widgets.Section("Thanks to");
        Credit("Wrath Combo", "Team Wrath and Puni.sh. Tireless Combat started from it", "https://github.com/PunishXIV/WrathCombo");
        Credit("XIVSlothCombo and XIVCombo", "where Wrath Combo came from", "https://github.com/Nik-Potokar/XIVSlothCombo");
        Credit("ECommons", "NightmareXIV and contributors", "https://github.com/NightmareXIV/ECommons");
        Credit("Additional icons", "alexisoffline", "https://ko-fi.com/alexisoffline/");

        Widgets.Section("Your data");
        Widgets.TextWrapped("Nothing about your fights or about players leaves your computer.", Theme.Colors.Muted);
    }

    private static void Credit(string name, string who, string link)
    {
        ImGui.TextUnformatted(name);
        if (ImGui.IsItemClicked())
            Util.OpenLink(link);
        Widgets.Tooltip(link);
        ImGui.SameLine();
        Widgets.TextWrapped(who, Theme.Colors.Muted);
    }
}
