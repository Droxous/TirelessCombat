using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class GNBGauge(System.Func<GNBGauge>? now)
{
    private readonly System.Func<GNBGauge>? now = now;

    public GNBGauge() : this(null)
    {
    }

    public byte Ammo { get => this.now is null ? field : this.now().Ammo; set; }

    public short MaxTimerDuration { get => this.now is null ? field : this.now().MaxTimerDuration; set; }

    public byte AmmoComboStep { get => this.now is null ? field : this.now().AmmoComboStep; set; }
}
