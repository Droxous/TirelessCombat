using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class NINGauge(System.Func<NINGauge>? now)
{
    private readonly System.Func<NINGauge>? now = now;

    public NINGauge() : this(null)
    {
    }

    public byte Ninki { get => this.now is null ? field : this.now().Ninki; set; }

    public byte Kazematoi { get => this.now is null ? field : this.now().Kazematoi; set; }
}
