namespace TirelessCombat.Core;

/// <summary>What the leases need from the game and from other plugins.</summary>
public interface ILeaseHost
{
    DateTime Now { get; }

    /// <summary>Whether that plugin is running.</summary>
    bool IsLoaded(string internalName);

    /// <summary>Tells the plugin that it lost control.</summary>
    void Notify(Lease lease, CancellationReason reason, string info);
}

/// <summary>The control another plugin has, and what it set.</summary>
public sealed class Lease
{
    internal Lease(string internalName, string name, DateTime now)
    {
        this.InternalName = internalName;
        this.Name = name;
        this.Created = this.LastUpdated = now;
    }

    public Guid Id { get; } = Guid.NewGuid();

    public string InternalName { get; }

    /// <summary>The name the player sees.</summary>
    public string Name { get; }

    public DateTime Created { get; }

    public DateTime LastUpdated { get; internal set; }

    /// <summary>Where to call when control is lost, if the plugin wants to know.</summary>
    public string? CallbackPrefix { get; internal set; }

    public Action<int, string>? Callback { get; internal set; }

    /// <summary>On, off, or not decided.</summary>
    public bool? State { get; internal set; }

    public Dictionary<AutoRotationConfigOption, int> Options { get; } = [];

    /// <summary>The plugin wants whatever job is played to be ready, also after a change.</summary>
    public bool WantsJobReady { get; internal set; }

    /// <summary>The job that was made ready last.</summary>
    public uint? ReadyJob { get; internal set; }

    /// <summary>Features set one by one. The number is that of the feature.</summary>
    public Dictionary<int, (bool Enabled, bool AutoMode)> Combos { get; } = [];

    public Dictionary<int, bool> ComboOptions { get; } = [];

    /// <summary>Features that were switched on to make the job ready. They go when the job changes.</summary>
    internal HashSet<int> FromJob { get; } = [];

    public int Count => (this.State is null ? 0 : 1) + (this.ReadyJob is null ? 0 : 1) + this.Options.Count + this.Combos.Count + this.ComboOptions.Count;
}

/// <summary>
///     Who has control from outside, and what counts when several plugins want something: the newest wish wins.
///     Calls may come in any order, and control stays through a change of the job.
/// </summary>
public sealed class LeaseBook(ILeaseHost host)
{
    /// <summary>For how long a plugin can't come back after the player took control away.</summary>
    public static readonly TimeSpan RevokedFor = TimeSpan.FromMinutes(2);

    private readonly Dictionary<Guid, Lease> leases = [];
    private readonly Dictionary<string, DateTime> revoked = [];

    public IReadOnlyDictionary<Guid, Lease> Leases => this.leases;

    /// <summary>Goes up with every change, so that nobody has to look at everything all the time.</summary>
    public int Version { get; private set; }

    /// <summary>Null when the player took control away from this plugin a moment ago.</summary>
    public Lease? Register(string internalName, string name, string? callbackPrefix = null, Action<int, string>? callback = null)
    {
        if (string.IsNullOrWhiteSpace(internalName) || this.IsRevoked(internalName))
            return null;

        // A plugin that lost its number, for example because it was loaded again, gets the same control back instead of a second one.
        var lease = this.leases.Values.FirstOrDefault(x => x.InternalName == internalName && x.Name == name);
        if (lease is null)
        {
            lease = new Lease(internalName, string.IsNullOrWhiteSpace(name) ? internalName : name, host.Now);
            this.leases.Add(lease.Id, lease);
            this.Version++;
        }

        lease.CallbackPrefix = callbackPrefix;
        lease.Callback = callback;
        return lease;
    }

    public bool IsRevoked(string internalName)
    {
        if (!this.revoked.TryGetValue(internalName, out var since))
            return false;
        if (host.Now - since < RevokedFor)
            return true;
        this.revoked.Remove(internalName);
        return false;
    }

    public SetResult SetState(Guid id, bool on)
    {
        if (!this.leases.TryGetValue(id, out var lease))
            return SetResult.InvalidLease;
        if (lease.State == on)
            return SetResult.Duplicate;
        lease.State = on;
        this.Touch(lease);
        return SetResult.Okay;
    }

    public SetResult SetOption(Guid id, object? option, object? value)
    {
        if (!this.leases.TryGetValue(id, out var lease))
            return SetResult.InvalidLease;
        var read = ControlOptions.Read(option, value, out var known, out var number);
        if (read != SetResult.Okay)
            return read;
        if (lease.Options.TryGetValue(known, out var before) && before == number)
            return SetResult.Duplicate;
        lease.Options[known] = number;
        this.Touch(lease);
        return SetResult.Okay;
    }

    /// <summary>Remembers that the plugin wants the job to be ready. <see cref="MakeReady" /> does it for the job that is played.</summary>
    public SetResult WantJobReady(Guid id)
    {
        if (!this.leases.TryGetValue(id, out var lease))
            return SetResult.InvalidLease;
        lease.WantsJobReady = true;
        return SetResult.OkayWorking;
    }

    /// <summary>The leases that still wait for this job to be made ready.</summary>
    public Lease[] WaitingFor(uint job) => [.. this.leases.Values.Where(x => x.WantsJobReady && x.ReadyJob != job)];

    /// <summary>Switches on what the job needs, and takes back what an earlier job needed.</summary>
    public void MakeReady(Guid id, uint job, IEnumerable<(int Feature, bool Enabled, bool AutoMode)> combos, IEnumerable<(int Feature, bool Enabled)> options)
    {
        if (!this.leases.TryGetValue(id, out var lease))
            return;
        foreach (var feature in lease.FromJob)
        {
            lease.Combos.Remove(feature);
            lease.ComboOptions.Remove(feature);
        }

        lease.FromJob.Clear();
        // What the plugin set itself stays as it is.
        foreach (var (feature, enabled, autoMode) in combos)
        {
            if (lease.Combos.TryAdd(feature, (enabled, autoMode)))
                lease.FromJob.Add(feature);
        }

        foreach (var (feature, enabled) in options)
        {
            if (!lease.Combos.ContainsKey(feature) && lease.ComboOptions.TryAdd(feature, enabled))
                lease.FromJob.Add(feature);
        }

        lease.ReadyJob = job;
        this.Touch(lease);
    }

    public SetResult SetCombo(Guid id, int feature, bool enabled, bool autoMode, int? opposite = null)
    {
        if (!this.leases.TryGetValue(id, out var lease))
            return SetResult.InvalidLease;
        // Simple and detailed mode of the same thing are never on together.
        if (opposite is { } other)
        {
            lease.Combos[other] = (false, false);
            lease.FromJob.Remove(other);
        }

        lease.Combos[feature] = (enabled, autoMode);
        lease.FromJob.Remove(feature);
        this.Touch(lease);
        return SetResult.Okay;
    }

    public SetResult SetComboOption(Guid id, int feature, bool enabled)
    {
        if (!this.leases.TryGetValue(id, out var lease))
            return SetResult.InvalidLease;
        lease.ComboOptions[feature] = enabled;
        lease.FromJob.Remove(feature);
        this.Touch(lease);
        return SetResult.Okay;
    }

    /// <summary>On or off, or null when no plugin decided it.</summary>
    public bool? State => this.Newest(x => x.State is not null)?.State;

    public int? Option(AutoRotationConfigOption option) => this.Newest(x => x.Options.ContainsKey(option))?.Options[option];

    public (bool Enabled, bool AutoMode)? Combo(int feature) => this.Newest(x => x.Combos.ContainsKey(feature))?.Combos[feature];

    public bool? ComboOption(int feature) => this.Newest(x => x.ComboOptions.ContainsKey(feature))?.ComboOptions[feature];

    public bool IsJobReady(uint job) => this.leases.Values.Any(x => x.ReadyJob == job);

    /// <summary>The plugin gives control back.</summary>
    public bool Release(Guid id) => this.Remove(id, CancellationReason.LeaseeReleased, string.Empty);

    /// <summary>The player takes control back. The plugin can't have it again for a while.</summary>
    public bool Revoke(Guid id)
    {
        if (!this.leases.TryGetValue(id, out var lease))
            return false;
        this.revoked[lease.InternalName] = host.Now;
        return this.Remove(id, CancellationReason.WrathUserManuallyCancelled, string.Empty);
    }

    public void RevokeAll()
    {
        foreach (var id in this.leases.Keys.ToArray())
            this.Revoke(id);
    }

    /// <summary>For the end of this plugin.</summary>
    public void Close()
    {
        foreach (var id in this.leases.Keys.ToArray())
            this.Remove(id, CancellationReason.WrathPluginDisabled, string.Empty);
    }

    /// <summary>Takes control back from plugins that aren't running any more. True when there were some.</summary>
    public bool DropUnloaded()
    {
        var gone = this.leases.Values.Where(x => !host.IsLoaded(x.InternalName)).ToArray();
        foreach (var lease in gone)
            this.Remove(lease.Id, CancellationReason.LeaseePluginDisabled, string.Empty);
        return gone.Length > 0;
    }

    /// <summary>For a plugin that was just switched off, even if it runs again by now.</summary>
    public void DropPlugin(string internalName)
    {
        foreach (var lease in this.leases.Values.Where(x => x.InternalName == internalName).ToArray())
            this.Remove(lease.Id, CancellationReason.LeaseePluginDisabled, string.Empty);
    }

    private Lease? Newest(Func<Lease, bool> decides) => this.leases.Values.Where(decides).MaxBy(x => x.LastUpdated);

    private void Touch(Lease lease)
    {
        // Two calls in the same moment still have an order.
        var last = this.leases.Values.Max(x => x.LastUpdated);
        lease.LastUpdated = host.Now > last ? host.Now : last.AddTicks(1);
        this.Version++;
    }

    private bool Remove(Guid id, CancellationReason reason, string info)
    {
        // Taken off the list first: the plugin may ask for control again while it is told.
        if (!this.leases.Remove(id, out var lease))
            return false;
        this.Version++;
        host.Notify(lease, reason, info);
        return true;
    }
}
