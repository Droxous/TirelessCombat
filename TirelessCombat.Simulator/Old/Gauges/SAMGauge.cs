using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class SAMGauge
{
    public Kaeshi Kaeshi { get; set; }

    public byte Kenki { get; set; }

    public byte MeditationStacks { get; set; }

    public Sen Sen { get; set; }

    public bool HasSetsu { get; set; }

    public bool HasGetsu { get; set; }

    public bool HasKa { get; set; }
}
