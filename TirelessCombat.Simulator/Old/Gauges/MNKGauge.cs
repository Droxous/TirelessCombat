using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class MNKGauge
{
    public byte Chakra { get; set; }

    public BeastChakra[] BeastChakra { get; set; } = [];

    public BeastChakra BeastChakra1 { get; set; }

    public BeastChakra BeastChakra2 { get; set; }

    public BeastChakra BeastChakra3 { get; set; }

    public Nadi Nadi { get; set; }

    public int OpoOpoFury { get; set; }

    public int RaptorFury { get; set; }

    public int CoeurlFury { get; set; }

    public ushort BlitzTimeRemaining { get; set; }
}
