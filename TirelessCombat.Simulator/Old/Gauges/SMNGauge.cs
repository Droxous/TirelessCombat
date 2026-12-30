using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class SMNGauge(System.Func<SMNGauge>? now)
{
    private readonly System.Func<SMNGauge>? now = now;

    public SMNGauge() : this(null)
    {
    }

    public ushort SummonTimerRemaining { get => this.now is null ? field : this.now().SummonTimerRemaining; set; }

    public ushort AttunmentTimerRemaining { get => this.now is null ? field : this.now().AttunmentTimerRemaining; set; }

    public ushort AttunementTimerRemaining { get => this.now is null ? field : this.now().AttunementTimerRemaining; set; }

    public SummonPet ReturnSummon { get => this.now is null ? field : this.now().ReturnSummon; set; }

    public PetGlam ReturnSummonGlam { get => this.now is null ? field : this.now().ReturnSummonGlam; set; }

    public byte Attunement { get => this.now is null ? field : this.now().Attunement; set; }

    public byte AttunementCount { get => this.now is null ? field : this.now().AttunementCount; set; }

    public SummonAttunement AttunementType { get => this.now is null ? field : this.now().AttunementType; set; }

    public AetherFlags AetherFlags { get => this.now is null ? field : this.now().AetherFlags; set; }

    public bool IsBahamutReady { get => this.now is null ? field : this.now().IsBahamutReady; set; }

    public bool IsPhoenixReady { get => this.now is null ? field : this.now().IsPhoenixReady; set; }

    public bool IsIfritReady { get => this.now is null ? field : this.now().IsIfritReady; set; }

    public bool IsTitanReady { get => this.now is null ? field : this.now().IsTitanReady; set; }

    public bool IsGarudaReady { get => this.now is null ? field : this.now().IsGarudaReady; set; }

    public bool IsIfritAttuned { get => this.now is null ? field : this.now().IsIfritAttuned; set; }

    public bool IsTitanAttuned { get => this.now is null ? field : this.now().IsTitanAttuned; set; }

    public bool IsGarudaAttuned { get => this.now is null ? field : this.now().IsGarudaAttuned; set; }

    public bool HasAetherflowStacks { get => this.now is null ? field : this.now().HasAetherflowStacks; set; }

    public byte AetherflowStacks { get => this.now is null ? field : this.now().AetherflowStacks; set; }
}
