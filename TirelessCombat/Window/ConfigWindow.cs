using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Utility;
using ECommons.DalamudServices;
using ECommons.ExcelServices;
using ECommons.ImGuiMethods;
using ECommons.Logging;
using ECommons.Throttlers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using WrathCombo.Core;
using WrathCombo.Data.Conflicts;
using WrathCombo.Resources.Localization.UI.MainWindow;
using WrathCombo.Services;
using WrathCombo.Window.Functions;
using WrathCombo.Window.Tabs;
using static WrathCombo.Core.PresetStorage;
using static WrathCombo.CustomComboNS.Functions.Jobs;
using Debug = WrathCombo.Window.Tabs.Debug;
using Genesis;
namespace WrathCombo.Window;

/// <summary> Plugin configuration window. </summary>
internal class ConfigWindow : ThemedWindow
{
    /// <summary>
    /// Dictionary of top level presets grouped by job, ordered by role and then job order, with their preset data pre-cached for quick access.
    /// </summary>
    internal static readonly Dictionary<Job, List<PresetData>> groupedPresets = GetGroupedPresets();

    /// <summary>
    ///  Dictionary of a preset and an array of it's children, with their preset data pre-cached for quick access.
    /// </summary>
    internal static readonly Dictionary<Preset, (Preset Preset, PresetData Attr)[]> presetChildren = GetPresetChildren();

    internal static float lastLeftColumnWidth;

    #region Search Variables
    internal static string Search = string.Empty;
    internal static string UsableSearch => Search.Trim().ToLowerInvariant();
    internal static bool SearchDescription = true;

    internal static bool IsSearching => !UsableSearch.IsNullOrWhitespace() &&
                                        UsableSearch.Length > 2;
    #endregion

    private static int GetRoleOrder(JobRole role) => role switch
    {
        JobRole.Tank => 0,
        JobRole.Healer => 1,
        JobRole.MeleeDPS => 2,
        JobRole.RangedDPS => 3,
        JobRole.MagicalDPS => 4,
        JobRole.Limited => 5,
        _ => 99
    };

    internal static Dictionary<Job, List<PresetData>> GetGroupedPresets()
    {
        return AllPresets
            .Where(kvp => (int)kvp.Key > 100)
            .Where(kvp => kvp.Value.Parent == null)
            .Where(kvp => kvp.Value.JobInfo != null)
            .OrderBy(kvp => kvp.Value.JobInfo.Job is Job.ADV ? 5 : GetRoleOrder(kvp.Value.JobInfo.Role))
            .ThenByDescending(kvp => kvp.Value.JobInfo.Job is Job.ADV)
            .ThenByDescending(kvp => kvp.Value.JobInfo.Job is Job.MIN)
            .ThenBy(kvp => kvp.Value.JobInfo.Job)
            .ThenBy(kvp => kvp.Value.JobInfo.Order)
            .GroupBy(kvp => kvp.Value.JobInfo.Job)
            .ToDictionary(
                g => g.Key,
                g => g.Select(kvp => kvp.Value).ToList()
            );
    }

    internal static Dictionary<Preset, (Preset Preset, PresetData Info)[]> GetPresetChildren()
    {
        // Initialize dictionary with all presets as keys
        var childCombos = AllPresets.Keys
            .ToDictionary(p => p, _ => new List<Preset>());

        // Build parent → children map using cached Parent
        foreach (var (preset, attrs) in AllPresets)
        {
            if (attrs.Parent is { } parent)
            {
                childCombos[parent].Add(preset);
            }
        }

        // Project to final structure using cached CustomComboInfo
        return childCombos.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value
                .Select(child =>
                {
                    var info = PresetStorage.AllPresets[child]!;
                    return (Preset: child, Info: info);
                })
                .OrderBy(tpl => tpl.Info.JobInfo.Order)
                .ToArray()
        );
    }

    public OpenWindow OpenWindow
    {
        get;
        set
        {
            ClearAnySearches();
            field = value;
        }
    } = OpenWindow.Overview;

    private static readonly MenuPage[] Pages =
    [
        new("Fight", nameof(OpenWindow.Overview), "Overview", FontAwesomeIcon.Home),
        new("Fight", nameof(OpenWindow.AutoRotation), "Automatic", FontAwesomeIcon.Bolt),
        new("Fight", nameof(OpenWindow.Targets), "Enemies", FontAwesomeIcon.Crosshairs),
        new("Fight", nameof(OpenWindow.Safety), "Safety", FontAwesomeIcon.Heartbeat),
        new("Fight", nameof(OpenWindow.Reports), "Reports", FontAwesomeIcon.ClipboardList),
        new("Skills", nameof(OpenWindow.PvE), "Jobs", FontAwesomeIcon.ShieldAlt),
        new("Skills", nameof(OpenWindow.Rotations), "Rotations", FontAwesomeIcon.Sync),
        new("Skills", nameof(OpenWindow.TryOut), "Try it out", FontAwesomeIcon.Flask),
        new("Skills", nameof(OpenWindow.PvP), "Against players", FontAwesomeIcon.Users),
        new("Skills", nameof(OpenWindow.CustomActions), "Extra buttons", FontAwesomeIcon.ThLarge),
        new("Plugin", nameof(OpenWindow.Settings), "Settings", FontAwesomeIcon.Cog),
        new("Plugin", nameof(OpenWindow.About), "About", FontAwesomeIcon.InfoCircle),
        new("Plugin", nameof(OpenWindow.Debug), "For developers", FontAwesomeIcon.Bug),
    ];

    private static readonly MenuTexts Texts = new("Tireless Combat", "Search", "Nothing found", "Fold the menu", "Unfold the menu");

    private readonly SideMenu _menu = new("TirelessCombat");

    /// <summary> Initializes a new instance of the <see cref="ConfigWindow"/> class. </summary>
    public ConfigWindow() : base("Tireless Combat###TirelessCombat")
    {
        RespectCloseHotkey = true;
        Size = new Vector2(820, 600);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(400, 400), MaximumSize = new Vector2(float.MaxValue) };
    }

    protected override void DrawContent()
    {
        _menu.Collapsed = Service.Configuration.UILeftColumnCollapsed;
        if (OpenWindow == OpenWindow.None)
            OpenWindow = OpenWindow.Overview;

        var page = OpenWindow.ToString();
        var pages = Pages.Where(x => x.Id != nameof(OpenWindow.Debug) || ShowsDebug || OpenWindow == OpenWindow.Debug)
            .Select(x => x.Id == nameof(OpenWindow.Overview) ? x with { Active = Guard.Check(P.IPC.GetAutoRotationState()) is TirelessCombat.Core.HoldReason.None } : x).ToArray();
        _menu.Draw(pages, ref page, Texts, Logo);
        if (page != OpenWindow.ToString())
            OpenWindow = Enum.Parse<OpenWindow>(page);
        if (_menu.Collapsed != Service.Configuration.UILeftColumnCollapsed)
        {
            Service.Configuration.UILeftColumnCollapsed = _menu.Collapsed;
            Service.Configuration.Save();
        }

        using (var content = _menu.Page(pages.First(x => x.Id == page).Label, $"v{P.GetType().Assembly.GetName().Version}"))
        {
            if (content.Visible)
                DrawPage();
        }

        Presets.DrawDragDrop();
    }

    private static bool ShowsDebug =>
#if DEBUG
        true;
#else
        false;
#endif

    private static Dalamud.Interface.Textures.TextureWraps.IDalamudTextureWrap? Logo =>
        Svc.Texture.GetFromFile(Path.Combine(Svc.PluginInterface.AssemblyLocation.DirectoryName!, "Resources", "icon.png")).GetWrapOrDefault();

    public static void ClearAnySearches()
    {
        Search = string.Empty;
        SearchDescription = true;
    }

    public override void OnClose()
    {
        ClearAnySearches();

        // Normal close
        base.OnClose();
    }

    private void DrawPage()
    {
        switch (OpenWindow)
        {
            case OpenWindow.Overview:
                OverviewPage.Draw();
                break;
            case OpenWindow.Targets:
                TargetsPage.Draw();
                break;
            case OpenWindow.Safety:
                SafetyPage.Draw();
                break;
            case OpenWindow.Reports:
                ReportsPage.Draw();
                break;
            case OpenWindow.TryOut:
                TryOutPage.Draw();
                break;
            case OpenWindow.Rotations:
                RotationsPage.Draw();
                break;
            case OpenWindow.PvE:
                PvEFeatures.Draw();
                break;
            case OpenWindow.PvP:
                PvPFeatures.Draw();
                break;
            case OpenWindow.Settings:
                Settings.Draw();
                break;
            case OpenWindow.About:
                AboutPage.Draw();
                break;
            case OpenWindow.Debug:
                Debug.Draw();
                break;
            case OpenWindow.AutoRotation:
                AutoRotationTab.Draw();
                break;
            case OpenWindow.CustomActions:
                CustomActions.Draw();
                break;
        }
    }
}

public enum OpenWindow
{
    None = 0,
    PvE = 1,
    PvP = 2,
    Settings = 3,
    AutoRotation = 4,
    About = 5,
    Debug = 6,
    CustomActions = 7,
    Overview = 8,
    Targets = 9,
    Rotations = 10,
    Safety = 11,
    Reports = 12,
    TryOut = 13,
}