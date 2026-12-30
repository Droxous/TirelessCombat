using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Genesis;

namespace WrathCombo.Window;

public static class WarningMarkerComponent
{
    public static void WarningMarker(string warningText)
    {
        ImGui.SameLine();
        using (ImRaii.PushFont(UiBuilder.IconFont))
            ImGui.TextColored(Theme.Warning, FontAwesomeIcon.ExclamationTriangle.ToIconString());
        Widgets.Tooltip(warningText);
    }
}
