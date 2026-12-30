using Dalamud.Plugin;
using ECommons.DalamudServices;
using System;
using System.Collections.Concurrent;
using System.Linq;
using TirelessCombat.Core;
using WrathCombo.Data.Conflicts;
using WrathCombo.Services.ActionRequestIPC;
using WrathCombo.Services.IPC;

namespace TirelessCombat.Control;

/// <summary>Watches the other plugins, so that never two of them press buttons, and offers the calls to them.</summary>
internal static class Guard
{
    private const string OwnName = "TirelessCombat";

    private static readonly TimeSpan Every = TimeSpan.FromSeconds(1);
    private static readonly ConcurrentQueue<string> Unloaded = new();
    private static BossPartner boss = new(new BossCalls());
    private static Provider? provider;
    private static CallNames[] ownNames = [];
    private static CallNames[] oldNames = [];
    private static DateTime looked;
    private static volatile bool lookNow = true;
    private static bool bossFights;

    /// <summary>Another plugin that fights on its own and is running.</summary>
    public static OtherPlugin? Rival { get; private set; }

    /// <summary>Wrath Combo is there, so the calls with its name are left to it.</summary>
    public static bool HasWrathCombo { get; private set; }

    public static Partnership Boss => boss.State;

    /// <summary>While Wrath Combo runs, it changes the same buttons.</summary>
    public static bool LeavesButtonsAlone => Rival?.InternalName == Rivals.WrathCombo;

    public static HoldReason Check(bool isOn) =>
        Safety.Check(isOn, Svc.ClientState.IsPvP, Rival is not null, bossFights && boss.State != Partnership.Agreed);

    public static void Start(Provider calls)
    {
        provider = calls;
        boss = new BossPartner(new BossCalls());
        ownNames = [.. Names(OwnName), new(OwnName, null, typeof(FightCalls))];
        oldNames = Names(Rivals.WrathCombo);
        foreach (var names in ownNames)
            names.Register();
        Svc.PluginInterface.ActivePluginsChanged += OnPluginsChanged;
        lookNow = true;
        Update(false);
    }

    /// <summary>To be called with every frame.</summary>
    public static void Update(bool isOn)
    {
        if (provider is null)
            return;
        while (Unloaded.TryDequeue(out var name))
            provider.Leasing.Book.DropPlugin(name);

        var now = DateTime.Now;
        if (lookNow || now - looked >= Every)
        {
            lookNow = false;
            looked = now;
            Look();
        }

        boss.Update(isOn && Rival is null && !Svc.ClientState.IsPvP, now);
    }

    public static void Stop()
    {
        Svc.PluginInterface.ActivePluginsChanged -= OnPluginsChanged;
        boss.Stop();
        Look();
        foreach (var names in ownNames.Concat(oldNames))
            names.Unregister();
        ownNames = oldNames = [];
        provider = null;
        Rival = null;
    }

    private static CallNames[] Names(string prefix) =>
        [new(prefix, provider, typeof(Provider)), new($"{prefix}.ActionRequest", null, typeof(ActionRequestIPCProvider))];

    private static void Look()
    {
        var plugins = Svc.PluginInterface.InstalledPlugins.Select(x => new OtherPlugin(x.InternalName, x.Name, x.IsLoaded)).ToArray();
        Rival = Rivals.RunningFighter(plugins);
        HasWrathCombo = Rivals.HasWrathCombo(plugins);
        foreach (var names in oldNames)
        {
            switch (Rivals.ForOldNames(plugins))
            {
                case OldNames.Answer:
                    names.Register();
                    break;
                case OldNames.TakeOff:
                    names.Unregister();
                    break;
                case OldNames.LeaveAlone:
                    names.Forget();
                    break;
            }
        }

        provider?.Leasing.Book.DropUnloaded();
        bossFights = BossCalls.IsFighting() || ConflictingPluginsChecks.BossModReborn.AutorotationConflicted;
    }

    // Can come from another thread.
    private static void OnPluginsChanged(IActivePluginsChangedEventArgs args)
    {
        if (args.Kind == PluginListInvalidationKind.Unloaded)
        {
            foreach (var name in args.AffectedInternalNames)
                Unloaded.Enqueue(name);
        }

        lookNow = true;
    }
}
