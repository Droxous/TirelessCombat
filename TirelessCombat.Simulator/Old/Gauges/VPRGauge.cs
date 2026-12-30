using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class VPRGauge(System.Func<VPRGauge>? now)
{
    private readonly System.Func<VPRGauge>? now = now;

    public VPRGauge() : this(null)
    {
    }

    public byte RattlingCoilStacks { get => this.now is null ? field : this.now().RattlingCoilStacks; set; }

    public byte SerpentOffering { get => this.now is null ? field : this.now().SerpentOffering; set; }

    public byte AnguineTribute { get => this.now is null ? field : this.now().AnguineTribute; set; }

    public DreadCombo DreadCombo { get => this.now is null ? field : this.now().DreadCombo; set; }

    public SerpentCombo SerpentCombo { get => this.now is null ? field : this.now().SerpentCombo; set; }
}
