using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class WHMGauge(System.Func<WHMGauge>? now)
{
    private readonly System.Func<WHMGauge>? now = now;

    public WHMGauge() : this(null)
    {
    }

    public short LilyTimer { get => this.now is null ? field : this.now().LilyTimer; set; }

    public byte Lily { get => this.now is null ? field : this.now().Lily; set; }

    public byte BloodLily { get => this.now is null ? field : this.now().BloodLily; set; }
}
