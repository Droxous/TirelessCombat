using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using ECommons.DalamudServices;
using ECommons.ImGuiMethods;
using Genesis;
using System;
using System.Numerics;
using WrathCombo.AutoRotation;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Services;

namespace TirelessCombat.UI;

/// <summary>Shows the next skill to a player who presses the buttons.</summary>
internal sealed class SuggestionWindow : Window
{
    /// <summary>After this time without a new one there is nothing to do.</summary>
    private const int MaxAge = 800;

    public SuggestionWindow() : base("Next skill###TirelessCombatNextSkill",
        ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoCollapse)
    {
        this.IsOpen = true;
        this.RespectCloseHotkey = false;
        this.Position = new Vector2(600, 600);
        this.PositionCondition = ImGuiCond.FirstUseEver;
    }

    private static bool IsNew => Environment.TickCount64 - AutoRotationController.Suggestion.At < MaxAge;

    public override bool DrawConditions() =>
        Service.Configuration.RotationConfig.ByHand == PlayStyle.Suggestions && AutoRotationController.OnlySuggests && Svc.ClientState.IsLoggedIn && !Svc.ClientState.IsPvP;

    public override void Draw()
    {
        var (action, target, _) = AutoRotationController.Suggestion;
        var size = new Vector2(44) * ImGuiHelpers.GlobalScale;
        if (!IsNew || !ActionWatching.ActionSheet.TryGetValue(action, out var skill) || !ThreadLoadImageHandler.TryGetIconTextureWrap(skill.Icon, false, out var icon))
        {
            ImGui.Dummy(size);
            return;
        }

        ImGui.Image(icon.Handle, size);
        ImGui.SameLine();
        using var group = Dalamud.Interface.Utility.Raii.ImRaii.Group();
        ImGui.TextUnformatted(skill.Name.ExtractText());
        if (OwnRotation.WhyOf(action) is { } why)
            ImGui.TextColored(Theme.Colors.Muted, why);
        // Only worth saying when it isn't the one that is selected anyway.
        if (target != Svc.Targets.Target?.GameObjectId && ((ulong?)target).GetObject() is { } other)
            ImGui.TextColored(Theme.Colors.Muted, other.GameObjectId == Svc.Objects.LocalPlayer?.GameObjectId ? "on yourself" : $"on {other.Name.TextValue}");
    }
}
