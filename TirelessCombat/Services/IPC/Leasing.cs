using ECommons.DalamudServices;
using ECommons.ExcelServices;
using ECommons.GameHelpers;
using System;
using System.Collections.Generic;
using System.Linq;
using TirelessCombat.Core;
using WrathCombo.Core;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Extensions;

namespace WrathCombo.Services.IPC;

/// <summary>
///     Connects the control of other plugins (<see cref="LeaseBook" />) with the features of the jobs.<br />
///     The methods keep the names they had in Wrath Combo.
/// </summary>
public class Leasing : ILeaseHost, IDisposable
{
    private int _seenVersion;
    private DateTime? _updated;

    internal LeaseBook Book { get; }

    public Leasing() => Book = new LeaseBook(this);

    #region What the leases need

    DateTime ILeaseHost.Now => DateTime.Now;

    bool ILeaseHost.IsLoaded(string internalName) =>
        Svc.PluginInterface.InstalledPlugins.Any(x => x.IsLoaded && x.InternalName == internalName);

    void ILeaseHost.Notify(Lease lease, CancellationReason reason, string info)
    {
        Logging.Log($"{lease.Name} has no control any more: {reason}");
        try
        {
            if (lease.Callback is { } callback)
                callback.Invoke((int)reason, info);
            else if (lease.CallbackPrefix is { } prefix)
                Helper.CallIPCCallback(prefix, reason, info);
        }
        catch (Exception e)
        {
            Logging.Warn($"{lease.Name} failed while it was told: {e.Message}");
        }

        P.IPCSearch?.UpdateActiveJobPresets();
    }

    #endregion

    /// <summary>When something changed last. Null as long as nothing ever did.</summary>
    internal DateTime? Updated
    {
        get
        {
            if (Book.Version == _seenVersion)
                return _updated;
            _seenVersion = Book.Version;
            var now = DateTime.Now;
            return _updated = _updated is { } before && now <= before ? before.AddTicks(1) : now;
        }
    }

    internal DateTime? AutoRotationStateUpdated => Updated;
    internal DateTime? AutoRotationConfigsUpdated => Updated;
    internal DateTime? JobsUpdated => Updated;
    internal DateTime? CombosUpdated => Updated;
    internal DateTime? OptionsUpdated => Updated;

    /// <summary>To be called all the time: makes the job ready for plugins that want it, also after a change of the job.</summary>
    internal void Update()
    {
        if (Player.Object is null)
            return;
        foreach (var lease in Book.WaitingFor((uint)CurrentJob))
            MakeReady(lease, CurrentJob);
    }

    private static Job CurrentJob => Player.Job.GetUpgradedJob();

    internal IEnumerable<Job> JobsOf(Lease lease) => lease.ReadyJob is { } job ? [(Job)job] : [];

    internal Guid? CreateRegistration(string internalPluginName, string pluginName, Action<int, string>? callback = null, string? ipcPrefixForCallback = null)
    {
        var lease = Book.Register(internalPluginName, pluginName, ipcPrefixForCallback, callback);
        if (lease is null)
            Logging.Warn($"{pluginName} can't have control: the player took it away a moment ago");
        else
            Logging.Log($"{pluginName} has control");
        return lease?.Id;
    }

    internal bool CheckLeaseExists(Guid lease) => Book.Leases.ContainsKey(lease);

    internal bool? CheckAutoRotationControlled() => Book.State;

    internal int? CheckAutoRotationConfigControlled(AutoRotationConfigOption option) => Book.Option(option);

    internal bool? CheckJobControlled(Job? job = null)
    {
        if (Player.Object is null)
            return null;
        return Book.IsJobReady((uint)(job ?? CurrentJob)) ? true : null;
    }

    internal (bool Enabled, bool AutoMode)? CheckComboControlled(string combo) =>
        PresetStorage.GetPresetByIdentifier(combo) is { } preset ? Book.Combo((int)preset) : null;

    internal bool? CheckComboOptionControlled(string option) =>
        PresetStorage.GetPresetByIdentifier(option) is { } preset ? Book.ComboOption((int)preset) : null;

    internal SetResult AddRegistrationForCurrentJob(Guid lease)
    {
        var result = Book.WantJobReady(lease);
        if (result != SetResult.OkayWorking || Player.Object is null)
            return result;
        if (Book.Leases[lease].ReadyJob == (uint)CurrentJob)
            return SetResult.Duplicate;
        MakeReady(Book.Leases[lease], CurrentJob);
        return result;
    }

    private void MakeReady(Lease lease, Job job)
    {
        List<(int, bool, bool)> combos = [];
        List<(int, bool)> options = [];
        try
        {
            if (P.IPC.IsCurrentJobAutoRotationReady())
            {
                // The player has set up this job. It stays exactly like that.
                foreach (var (preset, state) in P.IPCSearch.PresetRuntimeStates)
                {
                    if (!state.Enabled || state.Data.JobInfo?.Job != job)
                        continue;
                    if (state.Data.Parent is null)
                        combos.Add(((int)preset, true, state.AutoMode));
                    else
                        options.Add(((int)preset, true));
                }
            }
            else
            {
                var main = Helper.GetCombosToSetJobAutoRotationReady(job, false) ?? [];
                foreach (var name in main)
                {
                    if (PresetStorage.GetPresetByIdentifier(name) is not { } preset)
                        continue;
                    combos.Add(((int)preset, true, true));
                    // Simple and detailed mode of the same thing are never on together.
                    if (Helper.GetOppositeModeCombo(preset) is { } opposite)
                        combos.Add(((int)opposite, false, false));
                }

                foreach (var name in Helper.GetCombosToSetJobAutoRotationReady(job) ?? [])
                {
                    if (!main.Contains(name) && PresetStorage.GetPresetByIdentifier(name) is { } preset)
                        options.Add(((int)preset, true));
                }
            }
        }
        catch (Exception e)
        {
            // A crafter, or a job without these features. The next change of the job tries again.
            Logging.Warn($"{job} can't be made ready: {e.Message}");
        }

        Book.MakeReady(lease.Id, (uint)job, combos, options);
        Logging.Log($"{lease.Name}: {job} is ready with {combos.Count} features and {options.Count} options");
        P.IPCSearch.UpdateActiveJobPresets();
    }

    internal SetResult AddRegistrationForCombo(Guid lease, string combo, bool newState, bool newAutoState)
    {
        if (!CheckLeaseExists(lease))
            return SetResult.InvalidLease;
        if (PresetStorage.GetPresetByIdentifier(combo) is not { } preset)
            return SetResult.InvalidConfiguration;
        P.IPCSearch.UpdateDue = true;
        return Book.SetCombo(lease, (int)preset, newState, newAutoState, (int?)Helper.GetOppositeModeCombo(preset));
    }

    internal SetResult AddRegistrationForOption(Guid lease, string option, bool newState)
    {
        if (!CheckLeaseExists(lease))
            return SetResult.InvalidLease;
        if (PresetStorage.GetPresetByIdentifier(option) is not { } preset)
            return SetResult.InvalidConfiguration;
        P.IPCSearch.UpdateDue = true;
        return Book.SetComboOption(lease, (int)preset, newState);
    }

    internal SetResult AddRegistrationForVariant(Guid lease, uint jobID, bool enabled)
    {
        if (!CheckLeaseExists(lease))
            return SetResult.InvalidLease;
        if (!P.IPCSearch.TryGetVariantJobRole(jobID, out var jobRole))
            return SetResult.InvalidValue;
        if (P.IPCSearch.GetVariantParentComboName(jobRole) is not { } parent)
            return SetResult.InvalidConfiguration;
        return SetWithOptions(lease, parent, P.IPCSearch.GetVariantOptionNames(jobRole), enabled);
    }

    internal SetResult AddRegistrationForOccult(Guid lease, uint phantomJobID, bool enabled)
    {
        if (!CheckLeaseExists(lease))
            return SetResult.InvalidLease;
        if (!P.IPCSearch.TryGetOccultParentComboName(phantomJobID, out var parent))
            return SetResult.InvalidValue;
        return SetWithOptions(lease, parent, P.IPCSearch.GetOccultOptionNames(phantomJobID), enabled);
    }

    private SetResult SetWithOptions(Guid lease, string parent, List<string> options, bool enabled)
    {
        var results = options.Select(x => AddRegistrationForOption(lease, x, enabled))
            .Prepend(AddRegistrationForCombo(lease, parent, enabled, false)).ToArray();
        return results.All(x => x is SetResult.Okay) ? SetResult.OkayWorking : results.Last(x => x is not SetResult.Okay);
    }

    public void Dispose() => Book.Close();
}
