using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class BLMGauge
{
    public short EnochianTimer { get; set; }

    public byte PolyglotStacks { get; set; }

    public byte UmbralHearts { get; set; }

    public byte UmbralIceStacks { get; set; }

    public byte AstralFireStacks { get; set; }

    public int AstralSoulStacks { get; set; }

    public bool InUmbralIce { get; set; }

    public bool InAstralFire { get; set; }

    public bool IsEnochianActive { get; set; }

    public bool IsParadoxActive { get; set; }
}
