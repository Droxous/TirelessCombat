using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class BRDGauge(System.Func<BRDGauge>? now)
{
    private readonly System.Func<BRDGauge>? now = now;

    public BRDGauge() : this(null)
    {
    }

    public ushort SongTimer { get => this.now is null ? field : this.now().SongTimer; set; }

    public byte Repertoire { get => this.now is null ? field : this.now().Repertoire; set; }

    public byte SoulVoice { get => this.now is null ? field : this.now().SoulVoice; set; }

    public Song Song { get => this.now is null ? field : this.now().Song; set; }

    public Song LastSong { get => this.now is null ? field : this.now().LastSong; set; }

    public Song[] Coda { get => this.now is null ? field : this.now().Coda; set; } = [];
}
