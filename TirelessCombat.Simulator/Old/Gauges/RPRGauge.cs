using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class RPRGauge
{
    public byte Soul { get; set; }

    public byte Shroud { get; set; }

    public ushort EnshroudedTimeRemaining { get; set; }

    public byte LemureShroud { get; set; }

    public byte VoidShroud { get; set; }
}
