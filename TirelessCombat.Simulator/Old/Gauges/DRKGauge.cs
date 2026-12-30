using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class DRKGauge(System.Func<DRKGauge>? now)
{
    private readonly System.Func<DRKGauge>? now = now;

    public DRKGauge() : this(null)
    {
    }

    public byte Blood { get => this.now is null ? field : this.now().Blood; set; }

    public ushort DarksideTimeRemaining { get => this.now is null ? field : this.now().DarksideTimeRemaining; set; }

    public ushort ShadowTimeRemaining { get => this.now is null ? field : this.now().ShadowTimeRemaining; set; }

    public bool HasDarkArts { get => this.now is null ? field : this.now().HasDarkArts; set; }

    public DeliriumStep DeliriumComboStep { get => this.now is null ? field : this.now().DeliriumComboStep; set; }
}
