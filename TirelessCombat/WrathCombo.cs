using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using ECommons;
using ECommons.Automation.LegacyTaskManager;
using ECommons.DalamudServices;
using ECommons.ExcelServices;
using ECommons.Throttlers;
using ECommons.GameHelpers;
using ECommons.Logging;
using Lumina.Excel.Sheets;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TirelessCombat.Control;
using TirelessCombat.Core;
using WrathCombo.AutoRotation;
using WrathCombo.Core;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Data.BattleData;
using WrathCombo.Data.Conflicts;
using WrathCombo.Native;
using WrathCombo.Resources.Localization.UI.MainWindow;
using WrathCombo.Services;
using WrathCombo.Services.ActionRequestIPC;
using WrathCombo.Services.IPC;
using WrathCombo.Services.IPC_Subscriber;
using WrathCombo.Window;
using WrathCombo.Window.Tabs;
using GenericHelpers = ECommons.GenericHelpers;

namespace WrathCombo;

/// <summary> Main plugin implementation. </summary>
public sealed partial class WrathCombo : IDalamudPlugin
{
    internal static TaskManager? TM;
    internal readonly ConfigWindow ConfigWindow;
    private readonly TargetHelper TargetHelper;
    internal static WrathCombo? P;
    private readonly WindowSystem ws;
    private readonly IDtrBarEntry DtrBarEntry;
    public readonly IDtrBarEntry OpenerDtr;
    internal Provider IPC;
    internal Search IPCSearch = null!;
    internal UIHelper UIHelper = null!;
    internal ActionRetargeting ActionRetargeting = null!;
    internal MovementHook MoveHook;
    internal CustomActionSetup CustomActions;
    //private readonly CustomActionListAddon _listAddon;

    private static Job? jobID;
    private static bool EnteringInstancedContent
    {
        get
        {
            return field;
        }
        set
        {
            if (field != value)
            {
                if (Service.Configuration.RotationConfig.EnableInInstance && value)
                    Service.Configuration.RotationConfig.Enabled = true;

                if (Service.Configuration.RotationConfig.DisableAfterInstance && !value)
                    Service.Configuration.RotationConfig.Enabled = false;

                field = value;
            }
        }
    }

    public static readonly List<Job> DisabledJobsPVE =
    [
        //Job.ADV,
        //Job.AST,
        //Job.BLM,
        //Job.BLU,
        //Job.BRD,
        //Job.DNC,
        //Job.DOL,
        //Job.DRG,
        //Job.DRK,
        //Job.GNB,
        //Job.MCH,
        //Job.MNK,
        //Job.NIN,
        //Job.PCT,
        //Job.PLD,
        //Job.RDM,
        //Job.RPR,
        //Job.SAM,
        //Job.SCH,
        //Job.SGE,
        //Job.SMN,
        //Job.VPR,
        //Job.WAR,
        //Job.WHM
    ];

    public static readonly List<Job> DisabledJobsPVP = [];

    public static Job? JobID
    {
        get => jobID;
        private set
        {
            if (jobID != value && value != null)
                UpdateCaches(jobID != null, false, jobID == null);
            jobID = value;
        }
    }

    public static void UpdateCaches
        (bool onJobChange, bool onTerritoryChange, bool firstRun)
    {
        ActionRequestIPCProvider.ResetAllBlacklist();
        ActionRequestIPCProvider.ResetAllRequests();
        UpcomingPositionalHintService.Reset();
        CustomComboFunctions.CleanupExpiredLineOfSightCache();
        TM.Enqueue(() =>
        {
            if (!Player.Available)
                return false;

            Service.ActionReplacer.UpdateFilteredCombos();
            P.ActionRetargeting.ClearCachedRetargets();
            if (onJobChange)
                PvEFeatures.OpenToCurrentJob(true);
            if (onJobChange || firstRun)
            {
                WrathOpener.CurrentOpener?.CacheReady = false;
                WrathOpener.CurrentOpener?.ResetOpener(); //Clears opener values, just in case
                WrathOpener.SelectOpener();
                Svc.Framework.RunOnTick(Provider.BuildCachesAction());
                P.IPCSearch.UpdateActiveJobPresets();
            }

            if (onTerritoryChange || firstRun)
            {
                if (Content.InstanceContentRow?.RowId > 0)
                    EnteringInstancedContent = true;
                else if (Content.InstanceContentRow?.RowId == 0)
                    EnteringInstancedContent = false;

                BattleData.LoadCombatData(Content.TerritoryID);
            }

            return true;
        }, "UpdateCaches");
    }

    /// <summary> Initializes a new instance of the <see cref="WrathCombo"/> class. </summary>
    /// <param name="pluginInterface"> Dalamud plugin interface. </param>
    public WrathCombo(IDalamudPluginInterface pluginInterface)
    {
        P = this;
        pluginInterface.Create<Service>();
        ECommonsMain.Init(pluginInterface, this, Module.All);

        TM = new();
        RemoveNullAutos();
        Service.Configuration = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        Service.Address = new AddressResolver();
        Service.Address.Setup(Svc.SigScanner);
        MoveHook = new();
        CustomActions = new();
        PresetStorage.RemoveRedundantPresets();

        Service.ComboCache = new CustomComboCache();
        Service.ActionReplacer = new ActionReplacer();
        Service.AutoRotationController = new AutoRotationController();
        ActionRetargeting = new ActionRetargeting();
        ActionWatching.Enable();
        IPC = Provider.Init();
        Guard.Start(IPC);
        PingPluginIPC.Init();
        ConflictingPluginsChecks.Begin();

        // Subscribe to language changes to update localized text if needed (Client != Selected UI)
        Svc.PluginInterface.LanguageChanged += Text.OnLanguageChanged;

        // Ensure startup culture matches Dalamud UI language
        var dalamudCulture = Svc.PluginInterface.UiLanguage.ToCulture();

        if (!Equals(CultureInfo.CurrentUICulture, dalamudCulture))
        {
            Text.OnLanguageChanged(Svc.PluginInterface.UiLanguage);
        }

        Genesis.Theme.LoadTitleFont(pluginInterface.UiBuilder);
        Genesis.Theme.Choice = Service.Configuration.Theme;
        ConfigWindow = new ConfigWindow();
        Settings.SanitiseSettings();
        TargetHelper = new();
        ws = new();
        ws.AddWindow(ConfigWindow);
        ws.AddWindow(TargetHelper);
        ws.AddWindow(new SuggestionWindow());
        JobSetup.UpdateDefaults(Service.Configuration.RotationConfig);
        Notes.Start();

        Configuration.ConfigChanged += DebugFile.LoggingConfigChanges;

        Svc.PluginInterface.UiBuilder.Draw += ws.Draw;
        Svc.PluginInterface.UiBuilder.OpenMainUi += OnOpenMainUi;
        Svc.PluginInterface.UiBuilder.OpenConfigUi += OnOpenConfigUi;

        RegisterCommands();

        DtrBarEntry ??= Svc.DtrBar.Get("Tireless Combat");
        DtrBarEntry.OnClick = (c) =>
        {
            if (c.ClickType == MouseClickType.Right)
                HandleOpenCommand(tab: ConfigWindow.OpenWindow, forceOpen: true);
            else
                AutoRotationController.ToggleAutoRotation(!Service.Configuration.RotationConfig.Enabled);
        };
        DtrBarEntry.Tooltip = new SeString(
        new TextPayload("Left click: fight on or off.\n"),
        new TextPayload("Right click: open the window.\n"),
        new TextPayload("Disable this icon in /xlsettings -> Server Info Bar"));

        OpenerDtr ??= Svc.DtrBar.Get("Tireless Combat Opener");

        OpenerDtr.OnClick += (_) =>
        {
            var preset = WrathOpener.CurrentOpener?.Preset;
            if (preset is not { } pre)
                return;

            PresetStorage.TogglePreset(pre);
        };

        OpenerDtr.Tooltip = new SeString(
        new TextPayload("Click to toggle Opener Preset.\n"),
        new TextPayload("Disable this icon in /xlsettings -> Server Info Bar"));

        Svc.ClientState.Login += PrintLoginMessage;
        if (Svc.ClientState.IsLoggedIn) ResetFeatures();

        Svc.Framework.Update += OnFrameworkUpdate;
        Svc.ClientState.TerritoryChanged += ClientState_TerritoryChanged;
        Svc.Toasts.ErrorToast += OnErrorToast;

        CustomComboFunctions.TimerSetup();

        // Starts Retarget list cleaning process after a delay
        Svc.Framework.RunOnTick(ActionRetargeting.ClearOldRetargets,
            TimeSpan.FromSeconds(60));

        Svc.Data.GameData.Options.PanicOnSheetChecksumMismatch = false; //Remove this once schema is stable

#if DEBUG
        VfxManager.Logging = true;
        ConfigWindow.IsOpen = true;
        Svc.Framework.RunOnTick(() =>
        {
            if (Service.Configuration.OpenToCurrentJob && Player.Available)
                HandleOpenCommand([""], forceOpen: true);
        });
#endif
    }

    private void OnErrorToast(ref SeString message, ref bool isHandled)
    {
        var txt = message.TextValue;
        if (Svc.Data.GetExcelSheet<LogMessage>().TryGetFirst(x => x.Text == txt, out var row))
        {
            if (row.RowId == 2288) //Aetherial Interference
            {
                if (AutoRotationController.cfg.Enabled)
                {
                    AutoRotationController.Paused = true;
                    DuoLog.Information($"Autorotation paused due to Aetherial Interference error. Will resume once party has left combat or autorotation is toggled off/on again.");
                }
            }
        }
    }

    private void RemoveNullAutos()
    {
        try
        {
            var save = false;
            if (!Svc.PluginInterface.ConfigFile.Exists) return;

            var json = JObject.Parse(File.ReadAllText(Svc.PluginInterface.ConfigFile.FullName));
            if (json["AutoActions"] is JObject autoActions)
            {
                var clone = autoActions.JSONClone();
                foreach (var a in clone)
                {
                    if (a.Key == "$type")
                        continue;

                    if (Enum.TryParse(typeof(Preset), a.Key, out _))
                        continue;

                    Svc.Log.Debug($"Couldn't find {a.Key}");
                    autoActions[a.Key].Parent.Remove();
                    save = true;
                }
            }
            if (save)
                File.WriteAllText(Svc.PluginInterface.ConfigFile.FullName, json.ToString());
        }
        catch (Exception e)
        {
            e.Log();
        }
    }

    private void ClientState_TerritoryChanged(uint territoryId)
    {
        UpdateCaches(false, true, false);
        Fight.Leave();
        Task.Run(StancePartner.CheckForIPCControl);
    }

    public const string OptionControlledByIPC =
        "(being overwritten by another plugin, check the setting in /tcombat)";

    private void OnFrameworkUpdate(IFramework framework)
    {
        try
        {
            #region Checks that don't require the Player to be loaded

            Configuration.ProcessSaveQueue();
            Guard.Update(IPC.GetAutoRotationState());

            //Hacky workaround to ensure it's always running
            CustomComboFunctions.IsMoving();

            #endregion

            // Skip Player-requiring code if not ready
            if (Player.Object is null ||
                !GenericHelpers.IsScreenReady() ||
                !Svc.ClientState.IsLoggedIn)
                return;

            #region Checks and Updates that require the Player

            JobID = Player.Job;

            PresetStorage.HandleCurrentConflicts();

            BlueMageService.PopulateBLUSpells();
            TargetHelper.Draw();

            IPC.Leasing.Update();
            UpdateFight();
            if (!Extras.Update())
                AutoRotationController.Run();

            UpcomingPositionalHintService.Tick();
            if (EzThrottler.Throttle("TellSide", 200))
                Fight.TellSide();

            if (Player.IsDead)
            {
                ActionRetargeting.Retargets.Clear();
                CustomComboFunctions.CleanupExpiredLineOfSightCache();
            }

            #endregion

            #region DTR Bar Updating

            var autoOn = IPC.GetAutoRotationState();
            var icon = new IconPayload(autoOn
                ? BitmapFontIcon.SwordUnsheathed
                : BitmapFontIcon.SwordSheathed);

            var text = autoOn ? ": On" : ": Off";
            if (!Service.Configuration.ShortDTRText && autoOn)
                text += $" ({P.IPCSearch.ActiveJobPresets} active)";
            var ipcControlledText =
                P.UIHelper.AutoRotationStateControlled() is not null
                    ? "(Locked)"
                    : "";

            var pausedText =
                AutoRotationController.Paused ? "(Paused)" : "";

            var statusText = string.Join(" ", [text, ipcControlledText, pausedText]);

            var payloadText = new TextPayload(statusText);
            DtrBarEntry.Text = new SeString(icon, payloadText);

            #endregion

            if (Service.Configuration.ShowOpenerDtr)
            {
                var status = new TextPayload(WrathOpener.OpenerStatus());
                OpenerDtr.Text = new SeString(status);
                OpenerDtr.Shown = true;
            }
            else
                OpenerDtr.Shown = false;

            if (Service.Configuration.TankbusterTTS || Service.Configuration.TankbusterToast)
                CustomComboFunctions.PlayTankbusterAlert();

            if (Service.Configuration.AoEDamageTTS || Service.Configuration.AoEDamageToast)
                CustomComboFunctions.PlayGroupwideAlert();

            SimpleTargetState.ManageStateList();
        }
        catch (Exception ex)
        {
            ex.Log("Pls no crash game ty");
        }
    }

    private void UpdateFight()
    {
        if (Svc.ClientState.IsPvP)
        {
            Fight.Stop();
            return;
        }

        var isOn = IPC.GetAutoRotationState();
        var config = Service.Configuration.RotationConfig;
        // Whoever leads makes the job ready themselves.
        if ((config.Enabled || config.ByHand == AutoRotation.PlayStyle.Suggestions) && IPC.Leasing.Book.Leases.Count == 0 && EzThrottler.Throttle("JobSetup", 1000))
            JobSetup.Update();
        AutoRotationController.cfg ??= new(config);
        Fight.Update(AutoRotationController.cfg, Guard.Check(isOn) is TirelessCombat.Core.HoldReason.None && !AutoRotationController.Paused && !Player.IsDead);
    }

    private static void ResetFeatures()
    {
        // Enumerable.Range is a start and count, not a start and end.
        // Enumerable.Range(Start, Count)
        Service.Configuration.ResetFeatures("1.0.0.6_DNCRework", Enumerable.Range(4000, 150).ToArray());
        Service.Configuration.ResetFeatures("1.0.0.11_DRKRework", Enumerable.Range(5000, 200).ToArray());
        Service.Configuration.ResetFeatures("1.0.1.11_RDMRework", Enumerable.Range(13000, 999).ToArray());
        Service.Configuration.ResetFeatures("1.0.2.3_NINRework", Enumerable.Range(10000, 100).ToArray());
        Service.Configuration.ResetFeatures("1.0.4.21_SAMRework", Enumerable.Range(15000, 301).ToArray());
        Service.Configuration.ResetFeatures("1.0.4.21_SGERework", Enumerable.Range(14000, 100).ToArray());
    }

    private void PrintLoginMessage()
    {
        Task.Delay(TimeSpan.FromSeconds(5)).ContinueWith(_ => ResetFeatures());
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Used for non-static only window initialization")]
    public string Name => MainWindowUI.Wrath_Combo;

    /// <inheritdoc/>
    public void Dispose()
    {
        ActionRetargeting.Dispose();
        Debug.Dispose();

        // Try to force a config save if there are some pending
        if (Configuration.SaveQueue.Count > 0)
            lock (Configuration.SaveQueue)
            {
                Configuration.SaveQueue.Clear();
                Service.Configuration.Save();
                Configuration.ProcessSaveQueue();
            }

        Fight.Stop();
        ws.RemoveAllWindows();
        Svc.DtrBar.Remove("Tireless Combat");
        Svc.DtrBar.Remove("Tireless Combat Opener");
        Configuration.ConfigChanged -= DebugFile.LoggingConfigChanges;
        Svc.Framework.Update -= OnFrameworkUpdate;
        Svc.ClientState.TerritoryChanged -= ClientState_TerritoryChanged;
        Svc.PluginInterface.UiBuilder.OpenConfigUi -= OnOpenConfigUi;
        Svc.PluginInterface.UiBuilder.OpenMainUi -= OnOpenMainUi;
        Svc.PluginInterface.UiBuilder.Draw -= ws.Draw;
        Svc.PluginInterface.LanguageChanged -= Text.OnLanguageChanged;
        Svc.Toasts.ErrorToast -= OnErrorToast;

        Service.ActionReplacer.Dispose();
        Service.ComboCache.Dispose();
        Service.AutoRotationController.Dispose();
        ActionWatching.Dispose();
        CustomComboFunctions.TimerDispose();
        Guard.Stop();
        IPC.Dispose();
        MoveHook.Dispose();
        CustomActions.Dispose();

        ConflictingPluginsChecks.Dispose();
        AllStaticIPCSubscriptions.Dispose();
        Svc.ClientState.Login -= PrintLoginMessage;
        ECommonsMain.Dispose();
        P = null;
    }

    private void OnOpenMainUi() =>
        HandleOpenCommand(forceOpen: true);

    internal void OnOpenConfigUi() =>
        HandleOpenCommand(tab: OpenWindow.Settings, forceOpen: true);
}
