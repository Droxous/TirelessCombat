using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class WARGauge(System.Func<WARGauge>? now)
{
    private readonly System.Func<WARGauge>? now = now;

    public WARGauge() : this(null)
    {
    }

    public byte BeastGauge { get => this.now is null ? field : this.now().BeastGauge; set; }
}
