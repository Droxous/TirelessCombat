using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class RPRGauge(System.Func<RPRGauge>? now)
{
    private readonly System.Func<RPRGauge>? now = now;

    public RPRGauge() : this(null)
    {
    }

    public byte Soul { get => this.now is null ? field : this.now().Soul; set; }

    public byte Shroud { get => this.now is null ? field : this.now().Shroud; set; }

    public ushort EnshroudedTimeRemaining { get => this.now is null ? field : this.now().EnshroudedTimeRemaining; set; }

    public byte LemureShroud { get => this.now is null ? field : this.now().LemureShroud; set; }

    public byte VoidShroud { get => this.now is null ? field : this.now().VoidShroud; set; }
}
