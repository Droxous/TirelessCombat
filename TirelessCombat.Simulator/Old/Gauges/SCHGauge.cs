using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class SCHGauge(System.Func<SCHGauge>? now)
{
    private readonly System.Func<SCHGauge>? now = now;

    public SCHGauge() : this(null)
    {
    }

    public byte Aetherflow { get => this.now is null ? field : this.now().Aetherflow; set; }

    public byte FairyGauge { get => this.now is null ? field : this.now().FairyGauge; set; }

    public short SeraphTimer { get => this.now is null ? field : this.now().SeraphTimer; set; }

    public DismissedFairy DismissedFairy { get => this.now is null ? field : this.now().DismissedFairy; set; }
}
