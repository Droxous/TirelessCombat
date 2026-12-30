namespace TirelessCombat.Core.Jobs;

/// <summary>Dancer, from level 1 to 100. The game begins it at level 60. Where it comes from: <see cref="Sources"/>.</summary>
public sealed partial class Dancer : IRotation
{
    public (uint Job, uint Class) Numbers => (38, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? Cascade : Windmill];

    /// <summary>A Standard Step that begins later would push back Technical Step.</summary>
    private const float StandardDance = 5;

    /// <summary>For so long feathers and the like are kept for the burst.</summary>
    private const float SavesForBurst = 20;

    public int GroupFrom(IBattle b) => b.Knows(Windmill) ? 2 : int.MaxValue;

    public bool IsBusy(IBattle b) => IsDancing(b);

    public Choice Next(IBattle b, Aimed aimed)
    {
        if (IsDancing(b))
            return Dance(b);
        var ability = Between(b, aimed);
        return ability.IsNone ? this.NextTurn(b, aimed) : ability;
    }

    public Choice BeforePull(IBattle b, float left)
    {
        // A dance lasts 15 seconds. The last step is what hits.
        if (!IsDancing(b))
            return left < 4 || !b.Knows(StandardStep) ? Countdown.Usual(this, b, left)
                : left < 14.5f && b.IsReady(StandardStep) ? new(StandardStep, "Dances before the fight begins") : Choice.None;
        var step = Dance(b);
        return step.Skill != DoubleStandardFinish || left <= Countdown.Early ? step : Choice.None;
    }

    public Choice Defend(IBattle b, Threat threat)
    {
        if (!b.Fits())
            return Choice.None;
        if (threat.HitForAllIn < 5 && b.IsReady(ShieldSamba) && b.Mine(HasShieldSamba) <= 0)
            return new(ShieldSamba, "A hit for everybody is coming");
        return threat.Health < 0.4f && b.IsReady(CuringWaltz) ? new(CuringWaltz, "Your health is low") : Choice.None;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        if (IsDancing(b))
            return Dance(b);

        var isGroup = aimed == Aimed.Group && b.Hits(Windmill) >= 2;
        var burst = b.Mine(HasTechnicalFinish);
        var left = b.FightLeft;
        var untilTechnical = b.Knows(TechnicalStep) ? b.Wait(TechnicalStep) : float.PositiveInfinity;
        var untilStandard = b.Knows(StandardStep) ? b.Wait(StandardStep) : float.PositiveInfinity;
        var esprit = b.Count(Gauge.Esprit);

        // A dance nobody is near enough for would be lost.
        var isNear = b.HasTarget && b.Hits(DoubleStandardFinish) > 0;
        if (isNear && untilTechnical <= 0 && left > 8 && (b.Mine(HasStandardFinish) > 9 || untilStandard > 0) && b.Mine(HasFlourishingFinish) <= 0)
            return new(TechnicalStep, "Dances for the burst");

        // What runs out first goes first.
        if (IsLate(b, HasFlourishingStarfall))
            return new(StarfallDance, "It runs out");
        if (IsLate(b, HasLastDanceReady))
            return new(LastDance, "It runs out");
        if (isNear && IsLate(b, HasFlourishingFinish))
            return new(Tillana, "It runs out");
        if (esprit >= 50 && b.Mine(HasDawnReady) > b.TurnLeft)
            return new(DanceOfTheDawn, "Strongest dance");

        if (untilStandard <= 0 && isNear)
        {
            // Both give the next Last Dance, so the old one has to go first.
            var isMove = b.Mine(HasFinishingMoveReady) > b.TurnLeft;
            var pushes = untilTechnical < (isMove ? 2 : StandardDance) && left > untilTechnical + 8 && b.Mine(HasStandardFinish) > untilTechnical + 9;
            var waitsForMove = !isMove && b.Knows(FinishingMove) && b.Wait(Flourish) < 4 && FlourishMayCome(b) && left > 8;
            if (!pushes && !waitsForMove && (isMove || left > StandardDance - 0.5f))
            {
                if (b.Mine(HasLastDanceReady) > b.TurnLeft)
                    return new(LastDance, "Before the next one is given");
                return isMove ? new(FinishingMove, "Strong, and no steps to dance") : new(StandardStep, "The dance is ready again");
            }
        }

        if (b.Mine(HasFlourishingStarfall) > b.TurnLeft)
            return new(StarfallDance, "Always hits critically");
        if (isNear && b.Mine(HasFlourishingFinish) > b.TurnLeft && esprit <= 50)
            return new(Tillana, "Hits and fills the gauge");
        if (b.Mine(HasLastDanceReady) > b.TurnLeft && (burst > b.TurnLeft || left < 10 || untilTechnical > SavesForBurst || b.Mine(HasLastDanceReady) < untilTechnical + 9))
            return new(LastDance, "Follows the dance");
        if (b.Knows(SaberDance) && esprit >= 50 && (burst > b.TurnLeft || esprit >= 80 || left < 10))
            return new(SaberDance, esprit >= 80 ? "The gauge is nearly full" : "Now it does the most");

        return Steps(b, isGroup);
    }

    private static bool IsDancing(IBattle b) => b.Mine(DancesStandard) > 0 || b.Mine(DancesTechnical) > 0;

    /// <summary>Every second one belongs to the burst.</summary>
    private static bool FlourishMayCome(IBattle b) => b.Mine(HasDevilment) > 0 || !b.Knows(Devilment) || b.Wait(Devilment) > 25;

    private static bool IsLate(IBattle b, uint effect) => b.Mine(effect) > b.TurnLeft && b.Mine(effect) < b.TurnLeft + b.Turn + 0.5f;

    private static Choice Dance(IBattle b)
    {
        var isTechnical = b.Mine(DancesTechnical) > 0;
        if (b.Count(Gauge.DanceSteps) < (isTechnical ? 4 : 2))
            return new((uint)b.Count(Gauge.NextStep), "Next step of the dance");
        var finish = isTechnical ? QuadrupleTechnicalFinish : DoubleStandardFinish;
        // It waits for the next enemies, but not for longer than the dance lasts.
        return b.Hits(finish) > 0 || b.HasTarget || b.Mine(isTechnical ? DancesTechnical : DancesStandard) < b.TurnLeft + 1 ? new(finish, "All steps are danced") : Choice.None;
    }

    /// <summary>The normal combo, and what it unlocks by luck. That goes first, or the next one would be lost.</summary>
    private static Choice Steps(IBattle b, bool isGroup)
    {
        var symmetry = Math.Max(b.Mine(HasSilkenSymmetry), b.Mine(HasFlourishingSymmetry)) > b.TurnLeft;
        var flow = Math.Max(b.Mine(HasSilkenFlow), b.Mine(HasFlourishingFlow)) > b.TurnLeft;
        const string luck = "Unlocked by luck", next = "Next hit of the combo", start = "Starts the combo";
        if (isGroup)
        {
            if (flow && b.Knows(Bloodshower))
                return new(Bloodshower, luck);
            if (symmetry && b.Knows(RisingWindmill))
                return new(RisingWindmill, luck);
            // Before the group has its own ones, those for one enemy are only good enough against two.
            if (b.Hits(Windmill) <= 2)
            {
                if (flow && b.Knows(Fountainfall))
                    return new(Fountainfall, luck);
                if (symmetry && b.Knows(ReverseCascade))
                    return new(ReverseCascade, luck);
            }

            return b.Knows(Bladeshower) && b.Combo == Windmill ? new(Bladeshower, next) : new(Windmill, start);
        }

        if (flow && b.Knows(Fountainfall))
            return new(Fountainfall, luck);
        if (symmetry && b.Knows(ReverseCascade))
            return new(ReverseCascade, luck);
        return b.Knows(Fountain) && b.Combo == Cascade ? new(Fountain, next) : new(Cascade, start);
    }

    private static Choice Between(IBattle b, Aimed aimed)
    {
        if (!b.Fits() || !b.InFight || !b.HasTarget || !b.InReach(Cascade))
            return Choice.None;

        var left = b.FightLeft;
        var knowsTechnical = b.Knows(TechnicalStep);
        var untilDevilment = b.Knows(Devilment) ? b.Wait(Devilment) : float.PositiveInfinity;
        var isBurst = b.Mine(HasDevilment) > 0 || b.Mine(HasTechnicalFinish) > 0;

        if (untilDevilment <= 0 && (b.Mine(HasTechnicalFinish) > 0 || !knowsTechnical && left > 10 || knowsTechnical && b.Wait(TechnicalStep) is > 30 and < 100 && left > 10))
            return new(Devilment, "Together with the burst of the group");

        // Another one would take the place of the first.
        if (b.IsReady(Flourish) && left > 4 && FlourishMayCome(b)
            && b.Mine(HasThreefoldFan) <= 0 && b.Mine(HasFourfoldFan) <= 0 && b.Mine(HasFlourishingSymmetry) <= 0 && b.Mine(HasFlourishingFlow) <= 0 && b.Mine(HasFinishingMoveReady) <= 0)
            return new(Flourish, "Unlocks everything at once");

        if (b.Mine(HasThreefoldFan) > 0 && b.Knows(FanDance3))
            return new(FanDance3, "Unlocked by luck");
        if (b.Mine(HasFourfoldFan) > 0 && b.InReach(FanDance4))
            return new(FanDance4, "Unlocked by Flourish");

        // Feathers do more in the burst. Only the fourth one is in the way.
        var feathers = b.Count(Gauge.Feathers);
        var fan = aimed == Aimed.Group && b.Knows(FanDance2) && b.Hits(FanDance2) >= 2 ? FanDance2 : FanDance;
        if (b.IsReady(fan) && feathers > 0 && (isBurst || !b.Knows(Devilment) || feathers >= 4 || left < 8))
            return new(fan, isBurst || !b.Knows(Devilment) ? "Uses a feather" : feathers >= 4 ? "No room for another feather" : "The fight is nearly over");

        return Choice.None;
    }
}
