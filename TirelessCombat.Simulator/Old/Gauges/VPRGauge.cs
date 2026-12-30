using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class VPRGauge
{
    public byte RattlingCoilStacks { get; set; }

    public byte SerpentOffering { get; set; }

    public byte AnguineTribute { get; set; }

    public DreadCombo DreadCombo { get; set; }

    public SerpentCombo SerpentCombo { get; set; }
}
