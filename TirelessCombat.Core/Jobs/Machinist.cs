namespace TirelessCombat.Core.Jobs;

/// <summary>Machinist, from level 1 to 100. The game begins it at level 30. Where it comes from: <see cref="Sources"/>.</summary>
public sealed partial class Machinist : IRotation
{
    public (uint Job, uint Class) Numbers => (31, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? SplitShot : SpreadShot];

    /// <summary>Five fast shots take as long as three others. No tool should be ready in this time.</summary>
    private const float FastShots = 7.5f;

    /// <summary>For so long all heat is kept for Wildfire, so that it comes with five fast shots.</summary>
    private const float SavesHeat = 25;

    /// <summary>How long Reassemble takes to come back.</summary>
    private const float ReassembleBack = 55;

    /// <summary>With heat and battery the combo for one enemy is as good against two, except at some levels.</summary>
    public int GroupFrom(IBattle b) => !b.Knows(SpreadShot) ? int.MaxValue : b.Level is < 40 or >= 82 and < 86 ? 2 : 3;

    public Choice Next(IBattle b, Aimed aimed)
    {
        var turn = this.NextTurn(b, aimed);
        // Any other skill would end the flames.
        if (turn.IsNone)
            return turn;
        var ability = Between(b, aimed, turn.Skill);
        return ability.IsNone ? turn : ability;
    }

    public bool IsBusy(IBattle b) => b.Mine(HasFlamethrower) > 0;

    public Choice Defend(IBattle b, Threat threat)
    {
        if (!b.Fits() || b.Mine(HasFlamethrower) > 0 || b.Mine(HasTactician) > 0 || b.OnTarget(HasDismantled) > 0)
            return Choice.None;
        if (threat.HitForAllIn < 5 && b.IsReady(Tactician))
            return new(Tactician, "A hit for everybody is coming");
        return Math.Min(threat.HitForAllIn, threat.BigHitIn) < 5 && b.HasTarget && b.IsReady(Dismantle) && b.InReach(Dismantle) ? new(Dismantle, "A big hit is coming") : Choice.None;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        // Any other skill would end the flames, and even against one enemy they do more than the normal shots.
        if (b.Mine(HasFlamethrower) > 0)
            return Choice.None;
        var near = b.Hits(b.Now(SpreadShot));
        var isGroup = aimed == Aimed.Group && near >= 2;

        if (b.Knows(HeatBlast) && b.Stacks(HasOverheated) > 0 && b.Mine(HasOverheated) > b.TurnLeft)
            return isGroup && b.Knows(AutoCrossbow) && near >= (b.Knows(DoubleCheck) ? 6 : 4) ? new(AutoCrossbow, "Fast shots at all of them") : new(b.Now(HeatBlast), "Fast shots while it is hot");

        var tool = NextTool(b, isGroup, near);
        if (!tool.IsNone)
            return tool;

        if (isGroup && near >= 3 && WantsFlames(b))
            // It can't be pressed in advance.
            return b.TurnLeft > 0 ? Choice.None : new(Flamethrower, "Burns all of them while you stand still");

        if (isGroup && b.Knows(SpreadShot))
            return new(b.Now(SpreadShot), "Hits all of them");
        return b.Combo switch
        {
            SplitShot or HeatedSplitShot when b.Knows(SlugShot) => new(b.Now(SlugShot), "Next hit of the combo"),
            SlugShot or HeatedSlugShot when b.Knows(CleanShot) => new(b.Now(CleanShot), "Strongest hit of the combo"),
            _ => new(b.Now(SplitShot), "Starts the combo"),
        };
    }

    private static bool WantsFlames(IBattle b) =>
        b.IsReady(Flamethrower) && !b.IsMoving && b.TargetLife > 5 && b.FightLeft > 8 && b.Mine(HasReassembled) <= 0 && b.Mine(HasWildfire) <= 0 && b.Woven == 0;

    private static Choice NextTool(IBattle b, bool isGroup, int near)
    {
        if (b.Mine(HasFullMetalMachinist) > b.TurnLeft && b.Mine(HasReassembled) <= b.TurnLeft)
            return new(FullMetalField, "Always hits critically");
        if (b.Mine(HasExcavatorReady) > b.TurnLeft)
            return new(Excavator, "Follows Chain Saw");
        if (b.IsReady(ChainSaw))
            return new(ChainSaw, "Strong tool, ready again");
        // Both are good for one enemy. Many at once lose more by the normal shots than they do.
        if (b.IsReady(HotShot) && (!isGroup || near <= (b.Knows(AirAnchor) ? 6 : 2)))
            return new(b.Now(HotShot), "Strong tool, ready again");
        if (isGroup && near >= 3 && b.IsReady(Bioblaster) && b.OnTarget(HasBioblaster) <= b.TurnLeft && b.TargetLife > 9)
            return new(Bioblaster, "Burns all of them for some time");
        if (b.IsReady(Drill) && (!isGroup || near <= 5) && (b.Mine(HasReassembled) > 0 || !isGroup || near <= 2 || !b.Knows(Bioblaster) || b.OnTarget(HasBioblaster) > 0))
            return new(Drill, "Strong tool, ready again");
        return Choice.None;
    }

    private static Choice Between(IBattle b, Aimed aimed, uint turn)
    {
        if (!b.Fits() || !b.InFight || !b.HasTarget || !b.InReach(SplitShot))
            return Choice.None;

        var left = b.FightLeft;
        var isGroup = aimed == Aimed.Group && b.Hits(b.Now(SpreadShot)) >= 2;
        var hot = b.Mine(HasOverheated);
        var untilFire = b.Knows(Wildfire) ? b.Wait(Wildfire) : float.PositiveInfinity;
        var heat = b.Count(Gauge.Heat);
        var battery = b.Count(Gauge.Battery);

        // They would be lost with the enemy.
        if (b.Mine(HasWildfire) > 0 && b.TargetLife < 1.3f && b.IsReady(Detonator))
            return new(Detonator, "Before the enemy is dead");
        if (b.Count(Gauge.Robot) > 0 && left < 3.5f && b.IsReady(RookOverdrive))
            return new(b.Now(RookOverdrive), "The last strong hits before the fight is over");

        if (b.Mine(HasWildfire) <= 0 && untilFire <= 0 && hot > 7 && b.TargetLife > 8)
            return new(Wildfire, "Counts all the fast shots");
        if (hot <= 0 && WantsHypercharge(b, isGroup, heat, untilFire))
            return new(Hypercharge, "Enough heat for fast shots");

        if (b.IsReady(BarrelStabilizer) && b.Mine(HasHypercharged) <= 0 && left > 15 && (untilFire < 25 || untilFire > 60))
            return new(BarrelStabilizer, "Hypercharge without heat");

        if (hot <= 0 && b.IsReady(Reassemble) && b.Mine(HasReassembled) <= 0 && WantsReassemble(b, isGroup, turn))
            return new(Reassemble, "The next one hits critically");

        // Its hits take a while. Before Wildfire the battery is saved for a stronger one.
        if (battery >= 50 && b.IsReady(RookAutoturret) && b.Count(Gauge.Robot) <= 0 && left > (b.Knows(AutomatonQueen) ? 14 : 8)
            && (battery >= 90 || untilFire is < 5 or > 25))
            return new(b.Now(RookAutoturret), "Enough battery");

        var gauss = b.Knows(GaussRound) ? b.WaitForAll(GaussRound) : float.PositiveInfinity;
        var ricochet = b.Knows(Ricochet) ? b.WaitForAll(Ricochet) : float.PositiveInfinity;
        if (gauss <= ricochet && b.IsReady(GaussRound))
            return new(b.Now(GaussRound), "A charge is ready");
        if (b.IsReady(Ricochet))
            return new(b.Now(Ricochet), "A charge is ready");
        return b.IsReady(GaussRound) ? new(b.Now(GaussRound), "A charge is ready") : Choice.None;
    }

    private static bool WantsHypercharge(IBattle b, bool isGroup, float heat, float untilFire)
    {
        if (!b.IsReady(Hypercharge) || heat < 50 && b.Mine(HasHypercharged) <= 0 || b.Mine(HasReassembled) > 0)
            return false;
        // Below level 35 it only makes the normal shots a little stronger.
        if (!b.Knows(HeatBlast))
            return !isGroup;
        if (b.FightLeft < b.TurnLeft + 3 || isGroup && !b.Knows(AutoCrossbow) && b.Hits(SpreadShot) >= 5)
            return false;
        var isFull = heat >= 95;
        if (untilFire is > 0 and < SavesHeat && b.FightLeft > untilFire + 8 && !isFull && b.Mine(HasHypercharged) is <= 0 or > SavesHeat)
            return false;

        var end = b.TurnLeft + FastShots;
        // A tool that comes back in the meantime would have to wait.
        if (b.Mine(HasExcavatorReady) > 0 && b.Mine(HasExcavatorReady) < end + b.Turn)
            return false;
        var tools = b.Knows(HotShot) ? b.Wait(HotShot) : end;
        if (b.Knows(ChainSaw))
            tools = Math.Min(tools, b.Wait(ChainSaw));
        if (b.Knows(Drill))
            tools = Math.Min(tools, b.WaitForAll(Drill));
        return tools + b.TurnLeft >= end - 1 || isFull && tools > 0;
    }

    /// <summary>Reassemble belongs to the strongest hit, unless that one is so far away that it would come back too late.</summary>
    private static bool WantsReassemble(IBattle b, bool isGroup, uint turn)
    {
        if (turn is FullMetalField or Bioblaster or Flamethrower)
            return false;
        var now = Strength(b, isGroup, turn);
        return Later(b, isGroup, ChainSaw) <= now && Later(b, isGroup, b.Now(HotShot)) <= now && Later(b, isGroup, Drill) <= now && Combo(b) <= now;

        static float Later(IBattle b, bool isGroup, uint skill) => !b.Knows(skill) ? 0 : Worth(Strength(b, isGroup, skill), b.Wait(skill));

        static float Combo(IBattle b) => !b.Knows(CleanShot) ? 0 : Worth(Strength(b, false, b.Now(CleanShot)), b.Turn * (b.Combo is SlugShot or HeatedSlugShot ? 1 : b.Combo is SplitShot or HeatedSplitShot ? 2 : 3));

        static float Worth(float strength, float wait) => strength * (1 - Math.Max(0, wait) / ReassembleBack);
    }

    /// <summary>What a skill does to all it hits.</summary>
    private static float Strength(IBattle b, bool isGroup, uint skill)
    {
        var first = skill switch
        {
            Drill or AirAnchor or ChainSaw or Excavator => 620,
            HotShot => 240,
            CleanShot => 270,
            HeatedCleanShot => 380,
            SlugShot => 210,
            HeatedSlugShot => 300,
            HeatedSplitShot => 190,
            SplitShot => 140,
            SpreadShot => 110,
            Scattergun => 130,
            _ => 0,
        };
        var others = !isGroup ? 0 : skill is ChainSaw or Excavator ? 0.75f : skill is SpreadShot or Scattergun ? 1 : 0;
        return first * (1 + others * (Math.Max(1, b.Hits(skill)) - 1));
    }
}
