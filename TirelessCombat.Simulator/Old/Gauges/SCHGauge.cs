using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class SCHGauge
{
    public byte Aetherflow { get; set; }

    public byte FairyGauge { get; set; }

    public short SeraphTimer { get; set; }

    public DismissedFairy DismissedFairy { get; set; }
}
