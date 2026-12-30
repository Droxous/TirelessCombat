using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class DRKGauge
{
    public byte Blood { get; set; }

    public ushort DarksideTimeRemaining { get; set; }

    public ushort ShadowTimeRemaining { get; set; }

    public bool HasDarkArts { get; set; }

    public DeliriumStep DeliriumComboStep { get; set; }
}
