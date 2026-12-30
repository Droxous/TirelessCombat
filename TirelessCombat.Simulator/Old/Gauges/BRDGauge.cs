using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class BRDGauge
{
    public ushort SongTimer { get; set; }

    public byte Repertoire { get; set; }

    public byte SoulVoice { get; set; }

    public Song Song { get; set; }

    public Song LastSong { get; set; }

    public Song[] Coda { get; set; } = [];
}
