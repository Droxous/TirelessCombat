using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class MCHGauge(System.Func<MCHGauge>? now)
{
    private readonly System.Func<MCHGauge>? now = now;

    public MCHGauge() : this(null)
    {
    }

    public short OverheatTimeRemaining { get => this.now is null ? field : this.now().OverheatTimeRemaining; set; }

    public short SummonTimeRemaining { get => this.now is null ? field : this.now().SummonTimeRemaining; set; }

    public byte Heat { get => this.now is null ? field : this.now().Heat; set; }

    public byte Battery { get => this.now is null ? field : this.now().Battery; set; }

    public byte LastSummonBatteryPower { get => this.now is null ? field : this.now().LastSummonBatteryPower; set; }

    public bool IsOverheated { get => this.now is null ? field : this.now().IsOverheated; set; }

    public bool IsRobotActive { get => this.now is null ? field : this.now().IsRobotActive; set; }
}
