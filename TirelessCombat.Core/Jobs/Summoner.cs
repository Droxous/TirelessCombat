namespace TirelessCombat.Core.Jobs;

/// <summary>Arcanist and Summoner, from level 1 to 100. Where it comes from: <see cref="Sources"/>.</summary>
public sealed partial class Summoner : IRotation
{
    public (uint Job, uint Class) Numbers => (27, 26);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => aimed == Aimed.Single ? [Ruin, Ruin2, Ruin3] : [Outburst, Tridisaster];

    public int GroupFrom(IBattle b) => b.Knows(Outburst) ? 3 : int.MaxValue;

    public Choice Defend(IBattle b, Threat threat)
    {
        if (!b.Fits())
            return Choice.None;
        var isComing = threat.HitForAllIn < 5 || threat.BigHitIn < 5;
        if (b.IsReady(RadiantAegis) && b.Count(Gauge.Trance) <= 0 && b.Count(Gauge.Helper) > 0 && (isComing || threat.Health < 0.7f && threat.Loss > 0))
            return new(RadiantAegis, isComing ? "A big hit is coming" : "You are losing health");
        if (b.IsReady(LuxSolaris) && b.Mine(HasRefulgentLux) is > 0 and var lux && (threat.Health < 0.8f || lux < 4))
            return new(LuxSolaris, "Heals the group");
        if (b.Now(AstralFlow) == Rekindle && b.IsReady(Rekindle) && threat.Health < 0.7f)
            return new(Rekindle, "Heals you");
        return Choice.None;
    }

    public Help Protect(IBattle b, Threat threat, IReadOnlyList<Ally> allies, bool hasHealer, Func<uint, ulong, bool> mayUse)
    {
        // It is part of Phoenix and costs nothing.
        if (b.Now(AstralFlow) != Rekindle || !b.IsReady(Rekindle) || !b.Fits())
            return Help.None;
        var weakest = allies.Where(x => x.Health is > 0 and < 0.8f && mayUse(Rekindle, x.Id)).OrderBy(x => x.Health).Take(1).ToArray();
        return weakest.Length == 0 ? Help.None : new(new(Rekindle, "Heals an ally"), weakest[0].Id);
    }

    public Choice Next(IBattle b, Aimed aimed)
    {
        var turn = NextTurn(b, aimed);
        if (!b.InFight || !b.HasTarget)
            return turn;
        var ability = Between(b, aimed);
        return ability.IsNone ? turn : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        if (b.Knows(SummonCarbuncle) && b.Count(Gauge.Helper) <= 0 && b.Count(Gauge.Trance) <= 0 && b.Count(Gauge.Attunement) <= 0 && !b.IsMoving)
            return new(SummonCarbuncle, "Nothing works without it");

        var isGroup = aimed == Aimed.Group && b.Knows(Outburst);
        var hits = isGroup ? b.Hits(Outburst) : 1;
        var filler = isGroup ? new Choice(b.Now(Outburst), "Hits all of them") : new Choice(b.Now(Ruin), "Nothing better is ready");
        if (b.Mana < b.ManaFor(filler.Skill) && b.IsReady(Role.LucidDreaming))
            filler = new(Role.LucidDreaming, "Mana is gone");
        if (!b.InFight || !b.HasTarget)
            return filler;

        if (Demi(b) is var demi and not 0 && b.IsReady(demi) && b.FightLeft > 4)
            return new(demi, demi is Aethercharge or DreadwyrmTrance ? "Makes the next spells stronger" : "Your strongest helper");
        if (b.Count(Gauge.Trance) > 0)
            return filler with { Why = "Strong as long as it lasts" };

        var isQuick = b.Mine(Role.HasSwiftcast) > 0;
        var canCast = !b.IsMoving || isQuick;
        var stacks = b.Count(Gauge.Attunement);
        var gem = stacks > 0 ? b.Now(isGroup && IsBetterForGroup(b, hits) ? PreciousBrilliance : Gemshine) : 0;
        var isFire = gem is RubyRuin or RubyRuin2 or RubyRuin3 or RubyRite or RubyOutburst or RubyDisaster or RubyCatastrophe;

        if (b.Mine(HasCrimsonStrikeReady) > 0 && b.InReach(CrimsonStrike))
            return new(CrimsonStrike, "Follows Crimson Cyclone");
        if (b.Mine(HasGarudasFavor) > 0 && canCast)
            return new(Slipstream, "Leaves a storm behind");
        if (stacks > 0 && (!isFire || canCast))
            return new(gem, "Uses up the power of the gem");
        if (b.Mine(HasIfritsFavor) > 0 && b.InReach(CrimsonCyclone))
            return new(CrimsonCyclone, "Dashes to the enemy");

        // The rest of the gem comes back to its turn after the walk.
        // It has to last until the next turn.
        var further = b.Mine(HasFurtherRuin) > b.TurnLeft && b.Mana >= b.ManaFor(Ruin4);
        if (further && !canCast)
            return new(Ruin4, "Can be cast while walking");
        if (stacks <= 0 && b.Mine(HasGarudasFavor) <= 0 && Gem(b) is { IsNone: false } next)
            return next;
        if (further)
            return new(Ruin4, "Strong and needs no time to cast");
        if (!canCast && b.IsReady(Role.Swiftcast))
            return new(Role.Swiftcast, "Makes the next spell instant");
        return filler;
    }

    private static uint Demi(IBattle b) => b.Knows(Aethercharge) ? b.Now(Aethercharge) : 0;

    /// <summary>With three enemies the rites are stronger than what hits all of them, at some levels.</summary>
    private static bool IsBetterForGroup(IBattle b, int hits)
    {
        if (hits != 3)
            return hits > 3;
        return b.Now(Gemshine) switch
        {
            EmeraldRite => b.Knows(EmeraldDisaster),
            _ => true,
        };
    }

    /// <summary>Who is summoned next. The one that does most in its time comes first, the others may come too late.</summary>
    private static Choice Gem(IBattle b)
    {
        bool Has(Gauge gem, uint summon) => b.Count(gem) > 0 && b.Knows(b.Now(summon));
        var (ruby, topaz, emerald) = (Has(Gauge.Ruby, SummonRuby), Has(Gauge.Topaz, SummonTopaz), Has(Gauge.Emerald, SummonEmerald));
        // The spells of Ifrit take so long that a dying enemy doesn't feel them.
        if (topaz && (b.IsMoving || b.Knows(MountainBuster) || b.FightLeft < 8))
            return new(b.Now(SummonTopaz), "Summons the next helper");
        if (emerald && b.IsMoving)
            return new(b.Now(SummonEmerald), "Summons the next helper");
        if (ruby)
            return new(b.Now(SummonRuby), "Summons the next helper");
        if (emerald)
            return new(b.Now(SummonEmerald), "Summons the next helper");
        return topaz ? new(b.Now(SummonTopaz), "Summons the next helper") : Choice.None;
    }

    private static Choice Between(IBattle b, Aimed aimed)
    {
        var trance = b.Count(Gauge.Trance);
        var left = b.FightLeft;
        var light = b.Mine(HasSearingLight);
        var untilLight = b.Knows(SearingLight) ? b.Wait(SearingLight) : float.PositiveInfinity;
        // These end with the helper. Better a little late for the next spell than never.
        var isLate = trance > 0 && (trance < 3 || left < 4) && b.Woven == 0 && b.Locked <= 0.6f;
        if (!b.Fits() && !isLate)
            return Choice.None;

        if (untilLight <= 0 && left > 8 && (trance > 0 || b.Wait(Demi(b)) > 20))
            return new(SearingLight, "Burst together with the group");

        if (trance > 0 && (light > 0 || untilLight > trance - 2 || isLate))
        {
            var enkindle = b.Now(EnkindleBahamut);
            if (b.IsReady(enkindle) && b.InReach(enkindle))
                return new(enkindle, "Strongest hit of the helper");
            if (b.Now(AstralFlow) is Deathflare or Sunflare && b.IsReady(b.Now(AstralFlow)))
                return new(b.Now(AstralFlow), "Part of the burst");
        }

        if (!b.Fits())
            return Choice.None;
        if (b.Mine(HasTitansFavor) > 0 && b.IsReady(MountainBuster))
            return new(MountainBuster, "Follows the spell of Titan");
        if (b.Mine(HasRubysGlimmer) > 0 && b.IsReady(SearingFlash))
            return new(SearingFlash, "Follows Searing Light");

        var flow = b.Count(Gauge.Aetherflow);
        var drain = aimed == Aimed.Group && b.Knows(EnergySiphon) && b.Hits(EnergySiphon) > 2 ? EnergySiphon : EnergyDrain;
        if (flow <= 0 && b.IsReady(drain))
            return new(drain, "Brings Aetherflow");
        // They are saved for the burst, if nothing is lost by it.
        if (flow > 0 && (light > 0 || untilLight > b.Wait(EnergyDrain) - 2 * b.Turn || left < untilLight + 3 || left < 10))
        {
            var fester = b.Now(Fester);
            var spread = b.Knows(Painflare) && b.Hits(Painflare) > (fester == Necrotize ? 2 : 1) ? Painflare : fester;
            if (b.IsReady(spread))
                return new(spread, "Uses up Aetherflow");
        }

        return b.IsReady(Role.LucidDreaming) && b.Mana < 7000 ? new(Role.LucidDreaming, "Mana is getting low") : Choice.None;
    }
}
