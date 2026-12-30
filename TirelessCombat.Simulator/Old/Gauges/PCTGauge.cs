using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class PCTGauge(System.Func<PCTGauge>? now)
{
    private readonly System.Func<PCTGauge>? now = now;

    public PCTGauge() : this(null)
    {
    }

    public byte PalleteGauge { get => this.now is null ? field : this.now().PalleteGauge; set; }

    public byte Paint { get => this.now is null ? field : this.now().Paint; set; }

    public bool CreatureMotifDrawn { get => this.now is null ? field : this.now().CreatureMotifDrawn; set; }

    public bool WeaponMotifDrawn { get => this.now is null ? field : this.now().WeaponMotifDrawn; set; }

    public bool LandscapeMotifDrawn { get => this.now is null ? field : this.now().LandscapeMotifDrawn; set; }

    public bool MooglePortraitReady { get => this.now is null ? field : this.now().MooglePortraitReady; set; }

    public bool MadeenPortraitReady { get => this.now is null ? field : this.now().MadeenPortraitReady; set; }

    public CreatureFlags CreatureFlags { get => this.now is null ? field : this.now().CreatureFlags; set; }

    public CanvasFlags CanvasFlags { get => this.now is null ? field : this.now().CanvasFlags; set; }
}
