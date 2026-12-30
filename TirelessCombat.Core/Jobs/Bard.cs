namespace TirelessCombat.Core.Jobs;

/// <summary>Archer and Bard, from level 1 to 100. Where it comes from: <see cref="Sources"/>.</summary>
public sealed partial class Bard : IRotation
{
    public (uint Job, uint Class) Numbers => (23, 5);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? HeavyShot : QuickNock];

    /// <summary>The last chance for Repertoire comes this many seconds before a song ends.</summary>
    private const float SongIsOver = 3;

    private const int EnoughSoul = 80;

    public int GroupFrom(IBattle b) => b.Knows(QuickNock) ? 2 : int.MaxValue;

    public Choice Next(IBattle b, Aimed aimed)
    {
        var turn = this.NextTurn(b, aimed);
        var ability = Between(b, aimed);
        return ability.IsNone ? turn : ability;
    }

    public Choice Defend(IBattle b, Threat threat)
    {
        if (threat.HitForAllIn >= 5 || !b.Fits() || b.Mine(HasTroubadour) > 0 || b.Mine(HasNaturesMinne) > 0)
            return Choice.None;
        if (b.IsReady(Troubadour))
            return new(Troubadour, "A hit for everybody is coming");
        return b.IsReady(NaturesMinne) ? new(NaturesMinne, "The healing after the hit does more") : Choice.None;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        var next = b.TurnLeft + b.Turn;
        // With the first shot nobody knows how long the enemy lives, and Raging Strikes isn't there yet.
        var life = b.FightTime < 0.5f ? 0 : b.TargetLife;
        var raging = b.Mine(HasRagingStrikes);
        var isGroup = aimed == Aimed.Group && b.Hits(b.Now(QuickNock)) >= 2;

        if (b.Mine(HasBlastArrowReady) > 0)
            return new(BlastArrow, "Follows Apex Arrow");

        var bites = Bites(b);
        var renews = b.Knows(IronJaws) && bites is [{ Left: > 0 }, { Left: > 0 }];
        if (renews && bites.Min(x => x.Left) < next && life > b.TurnLeft + Pays(b, isGroup, 100, bites.Sum(x => x.Tick)))
            return new(IronJaws, "Renews both bites before they run out");

        foreach (var bite in bites)
        {
            if (bite.Left < (renews ? 0.01f : b.TurnLeft + 0.5f) && life > b.TurnLeft + Pays(b, isGroup, bite.First, bite.Tick) && b.Mine(HasBarrage) is <= 0 or > 5)
                return new(bite.Skill, "Damage over time");
        }

        if (b.Mine(HasBarrage) > 0)
            return b.Knows(WideVolley) && b.Hits(b.Now(WideVolley)) >= 3 ? new(b.Now(WideVolley), "Barrage makes it stronger") : new(b.Now(StraightShot), "Hits three times with Barrage");
        if (b.Mine(HasRadiantEncoreReady) is > 0 and var encore && (raging > b.TurnLeft || encore < 2 * b.Turn || b.Wait(RagingStrikes) > encore || b.FightLeft < 5))
            return new(RadiantEncore, "Follows Radiant Finale");
        if (WantsApex(b, raging))
            return new(ApexArrow, "The Soul Voice is full enough");
        if (b.Mine(HasResonantArrowReady) > 0)
            return new(ResonantArrow, "Follows Barrage");

        // The bites keep the strength of the moment, so the end of the burst is the best one to renew them.
        if (renews && raging > b.TurnLeft && raging <= next && bites.Min(x => x.Left) < 40 && life > 35)
            return new(IronJaws, "The bites keep the strength of the burst");

        foreach (var bite in bites)
        {
            if (bite.Left > 0 && b.CanSpread(bite.Skill, bite.Effect, b.TurnLeft + Pays(b, isGroup, bite.First, bite.Tick)))
                return new(bite.Skill, "Damage over time", bite.Effect);
        }

        if (b.Mine(HasHawksEye) > b.TurnLeft)
            return b.Knows(WideVolley) && b.Hits(b.Now(WideVolley)) >= 2 ? new(b.Now(WideVolley), "Hawk's Eye allows it") : new(b.Now(StraightShot), "Hawk's Eye allows it");
        // From level 76 to 81 the shot for one enemy brings Hawk's Eye so much more often that it is better against two.
        if (isGroup && (!b.Knows(BurstShot) || b.Knows(Ladonsbite) || b.Hits(QuickNock) >= 3))
            return new(b.Now(QuickNock), "Hits all of them");
        return new(b.Now(HeavyShot), "May bring Hawk's Eye");
    }

    private readonly record struct Bite(uint Skill, uint Effect, float Left, int First, int Tick);

    private static Bite[] Bites(IBattle b)
    {
        var isStrong = b.Knows(CausticBite);
        Bite venom = isStrong ? new(CausticBite, HasCausticBite, b.OnTarget(HasCausticBite), 150, 20) : new(VenomousBite, HasVenomousBite, b.OnTarget(HasVenomousBite), 100, 15);
        Bite wind = isStrong ? new(Stormbite, HasStormbite, b.OnTarget(HasStormbite), 100, 25) : new(Windbite, HasWindbite, b.OnTarget(HasWindbite), 60, 20);
        return !b.Knows(VenomousBite) ? [] : b.Knows(Windbite) ? [wind, venom] : [venom];
    }

    /// <summary>How long an enemy has to live until damage over time has done more than another shot.</summary>
    /// <param name="first">What it does at once.</param>
    /// <param name="tick">What it does every three seconds.</param>
    private static float Pays(IBattle b, bool isGroup, int first, int tick)
    {
        // With what Hawk's Eye brings on average.
        var shot = !b.Knows(BurstShot) ? 170 : b.Level >= 94 ? 240 : 220;
        if (isGroup)
            shot = Math.Max(shot, (b.Knows(Ladonsbite) ? 160 : 115) * b.Hits(b.Now(QuickNock)));
        var pays = (float)(shot - first) / tick * 3 + 1.5f;
        // After that time it is over.
        return pays > 42 ? float.PositiveInfinity : pays;
    }

    private static bool WantsApex(IBattle b, float raging)
    {
        var soul = b.Count(Gauge.SoulVoice);
        if (!b.Knows(ApexArrow) || soul < EnoughSoul)
            return false;
        if (raging > b.TurnLeft)
            return true;
        // The gauge stays for the next fight, where it hits more than the last enemy of this one. After a boss there is no next one.
        if (b.FightLeft < 8)
            return b.FightTime > 90;
        // In the middle between two bursts, so that enough is there again for the next one.
        return b.Wait(RagingStrikes) is > 40 and < 65;
    }

    private static Choice Between(IBattle b, Aimed aimed)
    {
        if (!b.Fits() || !b.InFight || !b.HasTarget || !b.InReach(HeavyShot))
            return Choice.None;

        var left = b.FightLeft;
        var raging = b.Mine(HasRagingStrikes);
        var untilRaging = b.Knows(RagingStrikes) ? b.Wait(RagingStrikes) : float.PositiveInfinity;
        var isBurst = raging > 0;
        var song = (int)b.Count(Gauge.Song);
        var songLeft = b.Count(Gauge.SongLeft);
        var stacks = song == Minuet ? b.Count(Gauge.Repertoire) : 0;

        if (stacks >= 3)
            return new(PitchPerfect, "Three stacks are the most");

        var sing = NextSong(b, song, songLeft);
        // The next chance to use them would come too late.
        var isLast = !sing.IsNone || left < b.TurnLeft + b.Turn && (songLeft < 15 || b.FightTime > 90) || isBurst && raging < b.TurnLeft + 0.7f;
        if (stacks > 0 && isLast && b.IsReady(PitchPerfect))
            return new(PitchPerfect, "Before the stacks are lost");
        if (!sing.IsNone && left > 5)
            return sing;

        if (left > 8 && untilRaging <= 0)
        {
            if (b.IsReady(RadiantFinale) && b.Count(Gauge.Coda) > 0)
                return new(RadiantFinale, "Burst together with the group");
            return new(RagingStrikes, "Starts the burst");
        }

        if (b.IsReady(BattleVoice) && left > 8 && (isBurst || untilRaging > 15))
            return new(BattleVoice, "Burst together with the group");
        if (b.IsReady(Barrage) && (isBurst || untilRaging > 15) && b.Mine(HasResonantArrowReady) <= 0)
            return new(Barrage, "The next strong shot hits three times");

        if (b.IsReady(EmpyrealArrow) && (untilRaging > 2 || !b.Knows(BattleVoice)))
            return new(EmpyrealArrow, "Ready again");
        if (b.IsReady(Sidewinder) && (isBurst || untilRaging > 10 || left < 10))
            return new(Sidewinder, "Ready again");

        if (b.IsReady(Bloodletter) && WantsBloodletter(b, isBurst, untilRaging, song))
            return b.Knows(RainOfDeath) && b.Hits(RainOfDeath) >= 2 ? new(RainOfDeath, "Hits all of them") : new(b.Now(Bloodletter), "A charge is ready");

        return Choice.None;
    }

    private static Choice NextSong(IBattle b, int song, float left)
    {
        if (song == Minuet && left > SongIsOver)
            return Choice.None;
        if (b.IsReady(WanderersMinuet) && song != Minuet)
            return new(WanderersMinuet, "The strongest song");
        if (song != NoSong && left > SongIsOver)
            return Choice.None;
        if (b.IsReady(MagesBallad) && song != Ballad)
            return new(MagesBallad, "The next song");
        return b.IsReady(ArmysPaeon) && song != Paeon ? new(ArmysPaeon, "The next song") : Choice.None;
    }

    private static bool WantsBloodletter(IBattle b, bool isBurst, float untilRaging, int song)
    {
        if (isBurst || b.FightLeft < untilRaging)
            return true;
        var full = b.WaitForAll(Bloodletter);
        // The ballad brings one after the other, so there has to be room.
        if (song == Ballad && full < 15)
            return true;
        // Otherwise only what is back in time for the burst.
        return full < b.TurnLeft + b.Turn || full + 15 < untilRaging;
    }
}
