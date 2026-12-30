using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class MCHGauge
{
    public short OverheatTimeRemaining { get; set; }

    public short SummonTimeRemaining { get; set; }

    public byte Heat { get; set; }

    public byte Battery { get; set; }

    public byte LastSummonBatteryPower { get; set; }

    public bool IsOverheated { get; set; }

    public bool IsRobotActive { get; set; }
}
