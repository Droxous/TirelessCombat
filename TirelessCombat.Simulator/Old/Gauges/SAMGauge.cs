using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class SAMGauge(System.Func<SAMGauge>? now)
{
    private readonly System.Func<SAMGauge>? now = now;

    public SAMGauge() : this(null)
    {
    }

    public Kaeshi Kaeshi { get => this.now is null ? field : this.now().Kaeshi; set; }

    public byte Kenki { get => this.now is null ? field : this.now().Kenki; set; }

    public byte MeditationStacks { get => this.now is null ? field : this.now().MeditationStacks; set; }

    public Sen Sen { get => this.now is null ? field : this.now().Sen; set; }

    public bool HasSetsu { get => this.now is null ? field : this.now().HasSetsu; set; }

    public bool HasGetsu { get => this.now is null ? field : this.now().HasGetsu; set; }

    public bool HasKa { get => this.now is null ? field : this.now().HasKa; set; }
}
