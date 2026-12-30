using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class PCTGauge
{
    public byte PalleteGauge { get; set; }

    public byte Paint { get; set; }

    public bool CreatureMotifDrawn { get; set; }

    public bool WeaponMotifDrawn { get; set; }

    public bool LandscapeMotifDrawn { get; set; }

    public bool MooglePortraitReady { get; set; }

    public bool MadeenPortraitReady { get; set; }

    public CreatureFlags CreatureFlags { get; set; }

    public CanvasFlags CanvasFlags { get; set; }
}
