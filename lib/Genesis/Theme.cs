using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace Genesis;

public sealed record Accent(Vector4 Main, Vector4 Bright, Vector4 Dark, Vector4 Heading)
{
    public static readonly Accent Gold = new(
        new(0xD0 / 255f, 0x9E / 255f, 0x43 / 255f, 1f),
        new(0xF1 / 255f, 0xCA / 255f, 0x6E / 255f, 1f),
        new(0x93 / 255f, 0x6E / 255f, 0x30 / 255f, 1f),
        new(0.85f, 0.72f, 0.35f, 1f));
}

public sealed record Palette(
    Accent Accent, Vector4 OnAccent, Vector4 Text, Vector4 Muted, Vector4 Panel, Vector4 PanelBorder,
    Vector4 Control, Vector4 ControlHover, Vector4 ControlActive, Vector4 Track);

public sealed record Look(Palette Colors, (ImGuiCol Col, Vector4 Color)[] Styles);

// Saved in plugin configs, so keep the order. Kage and Punish were looks of Questionable, and both are Tireless's own now.
public enum ThemeChoice
{
    Kage,
    Dalamud,
    Punish,
}

public static class Theme
{
    // The same in every plugin. There is no green for done: that is a misty grey with a tick, see Widgets.Block.
    public static readonly Vector4 Warning = new(0xF2 / 255f, 0x8E / 255f, 0x42 / 255f, 1f);
    public static readonly Vector4 Danger = new(0xF2 / 255f, 0x73 / 255f, 0x73 / 255f, 1f);

    // One corner for everything, so that nothing looks like it comes from somewhere else.
    internal const float Corner = 6f;

    private static Look look = Trio.Tireless.Look;
    private static int pushedColors;
    private static int pushedVars;
    private static IFontHandle? titleFont;

    public static ThemeChoice Choice { get; set; }

    // For plugins that still save only this switch.
    public static bool UseDalamudTheme
    {
        get => Choice == ThemeChoice.Dalamud;
        set => Choice = value ? ThemeChoice.Dalamud : UseDalamudTheme ? ThemeChoice.Kage : Choice;
    }

    public static Palette Colors { get; private set; } = look.Colors;

    internal static Vector4 OwnAccent => look.Colors.Accent.Main;

    // Call once when the plugin loads. Without it titles are drawn in the normal size. The plugin's font atlas disposes the font.
    public static void LoadTitleFont(IUiBuilder uiBuilder) =>
        titleFont = uiBuilder.FontAtlas.NewDelegateFontHandle(build => build.OnPreBuild(toolkit => toolkit.AddDalamudDefaultFont(-1.3f)));

    // SetWindowFontScale only stretches the normal font, which makes it blurry.
    internal static IDisposable? PushTitleFont() => UseDalamudTheme ? null : titleFont?.Push();

    public static void Push()
    {
        if (UseDalamudTheme)
        {
            Colors = FromDalamud();
            return;
        }

        PushVar(ImGuiStyleVar.WindowRounding, Corner + 2f);
        PushVar(ImGuiStyleVar.ChildRounding, Corner);
        PushVar(ImGuiStyleVar.PopupRounding, Corner);
        PushVar(ImGuiStyleVar.FrameRounding, Corner);
        PushVar(ImGuiStyleVar.GrabRounding, Corner);
        PushVar(ImGuiStyleVar.ScrollbarRounding, Corner);
        PushVar(ImGuiStyleVar.TabRounding, Corner);
        PushVar(ImGuiStyleVar.ScrollbarSize, 7f);
        PushVar(ImGuiStyleVar.WindowBorderSize, 1f);
        PushVar(ImGuiStyleVar.FrameBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, ImGuiHelpers.ScaledVector2(9f, 4f));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, ImGuiHelpers.ScaledVector2(7f, 5f));
        pushedVars += 2;
        Colors = look.Colors;
        foreach (var (col, color) in look.Styles)
        {
            ImGui.PushStyleColor(col, color);
        }

        pushedColors = look.Styles.Length;
    }

    // Pops what Push really pushed: the Dalamud theme switch can be clicked between the two.
    public static void Pop()
    {
        ImGui.PopStyleVar(pushedVars);
        ImGui.PopStyleColor(pushedColors);
        pushedVars = 0;
        pushedColors = 0;
    }

    private static void PushVar(ImGuiStyleVar var, float value)
    {
        ImGui.PushStyleVar(var, value * ImGuiHelpers.GlobalScale);
        pushedVars++;
    }

    private static Palette FromDalamud()
    {
        static Vector4 Get(ImGuiCol col) => ImGui.GetStyle().Colors[(int)col];
        var text = Get(ImGuiCol.Text);
        var main = Get(ImGuiCol.CheckMark) with { W = 1f };
        var bright = 0.2126f * main.X + 0.7152f * main.Y + 0.0722f * main.Z > 0.45f;
        return new(
            new(main, main, main with { W = 0.6f }, text), bright ? new(0f, 0f, 0f, 1f) : Vector4.One, text, Get(ImGuiCol.TextDisabled),
            text with { W = 0.05f }, Get(ImGuiCol.Border), Get(ImGuiCol.Button), Get(ImGuiCol.ButtonHovered), Get(ImGuiCol.ButtonActive),
            text with { W = 0.12f });
    }
}

public abstract class ThemedWindow(string name, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : Window(name, flags)
{
    public override void PreDraw() => Theme.Push();

    public override void PostDraw() => Theme.Pop();

    public sealed override void Draw()
    {
        using var text = ImRaii.PushColor(ImGuiCol.Text, Theme.Colors.Text);
        DrawContent();
    }

    protected abstract void DrawContent();

    protected void DrawTitleBarVersion(Version version)
    {
        var style = ImGui.GetStyle();
        var text = "v" + version.ToString(version.Revision >= 0 ? 4 : 3);
        var buttons = 1 + TitleBarButtons.Count + (AllowPinning || AllowClickthrough ? 1 : 0) + (style.WindowMenuButtonPosition == ImGuiDir.Right ? 1 : 0);
        var min = ImGui.GetWindowPos();
        var max = min + ImGui.GetWindowSize();
        var left = max.X - (buttons * (ImGui.GetFontSize() + style.ItemInnerSpacing.X)) - ImGui.CalcTextSize(text).X;
        var drawList = ImGui.GetWindowDrawList();
        drawList.PushClipRect(min, max, false);
        drawList.AddText(new Vector2(left, min.Y + style.FramePadding.Y), ImGui.GetColorU32(Theme.Colors.Muted), text);
        drawList.PopClipRect();
    }
}
