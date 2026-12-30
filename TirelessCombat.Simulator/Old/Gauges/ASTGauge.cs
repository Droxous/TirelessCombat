using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class ASTGauge(System.Func<ASTGauge>? now)
{
    private readonly System.Func<ASTGauge>? now = now;

    public ASTGauge() : this(null)
    {
    }

    public CardType[] DrawnCards { get => this.now is null ? field : this.now().DrawnCards; set; } = [];

    public CardType Card1 { get => this.now is null ? field : this.now().Card1; set; }

    public CardType Card2 { get => this.now is null ? field : this.now().Card2; set; }

    public CardType Card3 { get => this.now is null ? field : this.now().Card3; set; }

    public CardType DrawnCrownCard { get => this.now is null ? field : this.now().DrawnCrownCard; set; }

    public DrawType ActiveDraw { get => this.now is null ? field : this.now().ActiveDraw; set; }
}
