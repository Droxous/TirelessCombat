using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class RDMGauge
{
    public byte WhiteMana { get; set; }

    public byte BlackMana { get; set; }

    public byte ManaStacks { get; set; }
}
