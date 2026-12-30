using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class DNCGauge
{
    public byte Feathers { get; set; }

    public byte Esprit { get; set; }

    public byte CompletedSteps { get; set; }

    public uint[] Steps { get; set; } = [];

    public uint NextStep { get; set; }

    public bool IsDancing { get; set; }
}
