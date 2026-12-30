using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class DNCGauge(System.Func<DNCGauge>? now)
{
    private readonly System.Func<DNCGauge>? now = now;

    public DNCGauge() : this(null)
    {
    }

    public byte Feathers { get => this.now is null ? field : this.now().Feathers; set; }

    public byte Esprit { get => this.now is null ? field : this.now().Esprit; set; }

    public byte CompletedSteps { get => this.now is null ? field : this.now().CompletedSteps; set; }

    public uint[] Steps { get => this.now is null ? field : this.now().Steps; set; } = [];

    public uint NextStep { get => this.now is null ? field : this.now().NextStep; set; }

    public bool IsDancing { get => this.now is null ? field : this.now().IsDancing; set; }
}
