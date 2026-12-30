using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class GNBGauge
{
    public byte Ammo { get; set; }

    public short MaxTimerDuration { get; set; }

    public byte AmmoComboStep { get; set; }
}
