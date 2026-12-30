using Genesis;
using System.Numerics;

namespace TirelessCombat.UI;

/// <summary>The colors of the imported pages, as shades of the theme. The names are the ones Dalamud uses for its own.</summary>
internal static class Tint
{
    public static Vector4 DalamudWhite => Theme.Colors.Text;
    public static Vector4 DalamudWhite2 => Theme.Colors.Text;
    public static Vector4 DalamudGrey => Theme.Colors.Muted;
    public static Vector4 DalamudGrey2 => Theme.Colors.Muted;
    public static Vector4 DalamudGrey3 => Theme.Colors.Muted;
    public static Vector4 DalamudYellow => Theme.Warning;
    public static Vector4 DalamudOrange => Theme.Warning;
    public static Vector4 DalamudRed => Theme.Danger;
    public static Vector4 DPSRed => Theme.Danger;
    public static Vector4 HealerGreen => Theme.Colors.Accent.Main;
    public static Vector4 ParsedGreen => Theme.Colors.Accent.Main;
    public static Vector4 ParsedPink => Theme.Warning;
    public static Vector4 TankBlue => Theme.Colors.Accent.Main;
    public static Vector4 ParsedGold => Theme.Colors.Accent.Bright;
}
