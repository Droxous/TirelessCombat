using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class MNKGauge(System.Func<MNKGauge>? now)
{
    private readonly System.Func<MNKGauge>? now = now;

    public MNKGauge() : this(null)
    {
    }

    public byte Chakra { get => this.now is null ? field : this.now().Chakra; set; }

    public BeastChakra[] BeastChakra { get => this.now is null ? field : this.now().BeastChakra; set; } = [];

    public BeastChakra BeastChakra1 { get => this.now is null ? field : this.now().BeastChakra1; set; }

    public BeastChakra BeastChakra2 { get => this.now is null ? field : this.now().BeastChakra2; set; }

    public BeastChakra BeastChakra3 { get => this.now is null ? field : this.now().BeastChakra3; set; }

    public Nadi Nadi { get => this.now is null ? field : this.now().Nadi; set; }

    public int OpoOpoFury { get => this.now is null ? field : this.now().OpoOpoFury; set; }

    public int RaptorFury { get => this.now is null ? field : this.now().RaptorFury; set; }

    public int CoeurlFury { get => this.now is null ? field : this.now().CoeurlFury; set; }

    public ushort BlitzTimeRemaining { get => this.now is null ? field : this.now().BlitzTimeRemaining; set; }
}
