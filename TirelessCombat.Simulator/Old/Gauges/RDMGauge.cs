using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class RDMGauge(System.Func<RDMGauge>? now)
{
    private readonly System.Func<RDMGauge>? now = now;

    public RDMGauge() : this(null)
    {
    }

    public byte WhiteMana { get => this.now is null ? field : this.now().WhiteMana; set; }

    public byte BlackMana { get => this.now is null ? field : this.now().BlackMana; set; }

    public byte ManaStacks { get => this.now is null ? field : this.now().ManaStacks; set; }
}
