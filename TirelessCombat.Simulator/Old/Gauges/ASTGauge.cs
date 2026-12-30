using Dalamud.Game.ClientState.JobGauge.Enums;

namespace Dalamud.Game.ClientState.JobGauge.Types;

public sealed class ASTGauge
{
    public CardType[] DrawnCards { get; set; } = [];

    public CardType Card1 { get; set; }

    public CardType Card2 { get; set; }

    public CardType Card3 { get; set; }

    public CardType DrawnCrownCard { get; set; }

    public DrawType ActiveDraw { get; set; }
}
