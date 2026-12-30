using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class BLMGauge(System.Func<BLMGauge>? now)
{
    private readonly System.Func<BLMGauge>? now = now;

    public BLMGauge() : this(null)
    {
    }

    public short EnochianTimer { get => this.now is null ? field : this.now().EnochianTimer; set; }

    public byte PolyglotStacks { get => this.now is null ? field : this.now().PolyglotStacks; set; }

    public byte UmbralHearts { get => this.now is null ? field : this.now().UmbralHearts; set; }

    public byte UmbralIceStacks { get => this.now is null ? field : this.now().UmbralIceStacks; set; }

    public byte AstralFireStacks { get => this.now is null ? field : this.now().AstralFireStacks; set; }

    public int AstralSoulStacks { get => this.now is null ? field : this.now().AstralSoulStacks; set; }

    public bool InUmbralIce { get => this.now is null ? field : this.now().InUmbralIce; set; }

    public bool InAstralFire { get => this.now is null ? field : this.now().InAstralFire; set; }

    public bool IsEnochianActive { get => this.now is null ? field : this.now().IsEnochianActive; set; }

    public bool IsParadoxActive { get => this.now is null ? field : this.now().IsParadoxActive; set; }
}
