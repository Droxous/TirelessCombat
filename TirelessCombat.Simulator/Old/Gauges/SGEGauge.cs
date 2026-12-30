using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class SGEGauge(System.Func<SGEGauge>? now)
{
    private readonly System.Func<SGEGauge>? now = now;

    public SGEGauge() : this(null)
    {
    }

    public short AddersgallTimer { get => this.now is null ? field : this.now().AddersgallTimer; set; }

    public byte Addersgall { get => this.now is null ? field : this.now().Addersgall; set; }

    public byte Addersting { get => this.now is null ? field : this.now().Addersting; set; }

    public bool Eukrasia { get => this.now is null ? field : this.now().Eukrasia; set; }
}
