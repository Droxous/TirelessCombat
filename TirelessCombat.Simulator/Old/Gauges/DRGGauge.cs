using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class DRGGauge(System.Func<DRGGauge>? now)
{
    private readonly System.Func<DRGGauge>? now = now;

    public DRGGauge() : this(null)
    {
    }

    public short LOTDTimer { get => this.now is null ? field : this.now().LOTDTimer; set; }

    public bool IsLOTDActive { get => this.now is null ? field : this.now().IsLOTDActive; set; }

    public byte EyeCount { get => this.now is null ? field : this.now().EyeCount; set; }

    public byte FirstmindsFocusCount { get => this.now is null ? field : this.now().FirstmindsFocusCount; set; }
}
