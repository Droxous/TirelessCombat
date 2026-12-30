using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class PLDGauge(System.Func<PLDGauge>? now)
{
    private readonly System.Func<PLDGauge>? now = now;

    public PLDGauge() : this(null)
    {
    }

    public byte OathGauge { get => this.now is null ? field : this.now().OathGauge; set; }
}
