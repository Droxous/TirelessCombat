using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class DRGGauge
{
    public short LOTDTimer { get; set; }

    public bool IsLOTDActive { get; set; }

    public byte EyeCount { get; set; }

    public byte FirstmindsFocusCount { get; set; }
}
