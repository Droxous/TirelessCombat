using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class SMNGauge
{
    public ushort SummonTimerRemaining { get; set; }

    public ushort AttunmentTimerRemaining { get; set; }

    public ushort AttunementTimerRemaining { get; set; }

    public SummonPet ReturnSummon { get; set; }

    public PetGlam ReturnSummonGlam { get; set; }

    public byte Attunement { get; set; }

    public byte AttunementCount { get; set; }

    public SummonAttunement AttunementType { get; set; }

    public AetherFlags AetherFlags { get; set; }

    public bool IsBahamutReady { get; set; }

    public bool IsPhoenixReady { get; set; }

    public bool IsIfritReady { get; set; }

    public bool IsTitanReady { get; set; }

    public bool IsGarudaReady { get; set; }

    public bool IsIfritAttuned { get; set; }

    public bool IsTitanAttuned { get; set; }

    public bool IsGarudaAttuned { get; set; }

    public bool HasAetherflowStacks { get; set; }

    public byte AetherflowStacks { get; set; }
}
