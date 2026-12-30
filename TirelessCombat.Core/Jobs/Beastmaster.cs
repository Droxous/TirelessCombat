namespace TirelessCombat.Core.Jobs;

/// <summary>Beastmaster, from level 1 to 50. It works with any beast. Where it comes from: <see cref="Sources"/>.</summary>
/// <remarks>Capture is never used. Which beasts to catch is for the player to decide.</remarks>
public sealed partial class Beastmaster : IRotation
{
    /// <summary>What an axe or Trick needs at least. All TP that is there goes with it, and each bit of it counts the same.</summary>
    private const int Enough = 100;

    private const int Full = 250;

    /// <summary>With this much it is used alone rather than let it run over.</summary>
    private const int NearlyFull = 235;

    /// <summary>Seven seconds are left for the next one after each axe or Trick.</summary>
    private const int LongestPlan = 6;

    private static readonly uint[]
        Horns = [FirstBattlehorn, SecondBattlehorn, ThirdBattlehorn],
        // In the order of the circle: each of them right after the one before makes the stronger kind of combo.
        Axes = [GaleAxe, AvalancheAxe, MistralAxe, SpinningAxe],
        States = [HasVolantHeart, HasRampantHeart, HasDurantHeart, HasEldritchHeart, HasSunstrider, HasMoonstalker];

    public (uint Job, uint Class) Numbers => (43, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [SmashAxe];

    /// <summary>There is no combo for groups. What hits all of them is used in any case.</summary>
    public int GroupFrom(IBattle b) => int.MaxValue;

    public Choice Next(IBattle b, Aimed aimed)
    {
        var ability = Between(b);
        return ability.IsNone ? NextTurn(b, aimed) : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        // Only if the player has borrowed it.
        if (b.HasTarget && !b.InReach(SmashAxe) && b.Now(BeastMode) == QuellingWave && b.InReach(QuellingWave))
            return new(QuellingWave, "Out of reach for anything else");
        return b.Combo switch
        {
            SmashAxe when b.Knows(AxebladeBite) => new(AxebladeBite, "Next hit of the combo"),
            AxebladeBite when b.Knows(Shieldsplitter) => new(Shieldsplitter, "Strongest hit of the combo"),
            _ => new(SmashAxe, "Starts the combo"),
        };
    }

    /// <summary>A beast lends something only once for each call, instead of its own strong skill. So this has to be worth it.</summary>
    public Choice Defend(IBattle b, Threat threat)
    {
        var isComing = threat.BigHitIn < 4 || threat.HitForAllIn < 4;
        if (!Fits(b) || !isComing && !(threat.Health < 0.5f && threat.Loss > 0 && b.FightLeft > 4))
            return Choice.None;

        var mode = b.Now(BeastMode);
        if (mode is Beastskin or Vileskin or Scaleskin || mode == Seedsower && b.Hits(Seedsower) > 0)
            return b.IsReady(mode) ? new(mode, isComing ? "A big hit is coming" : "You are losing health") : Choice.None;
        var borrow = b.Now(Borrow);
        if (mode == BeastMode && Obeys(b) && borrow is BorrowBeast or BorrowVile or BorrowSeed or BorrowScale && b.IsReady(borrow) && b.Mine(HasOneWithNature) > 0)
            return new(borrow, "Your beast can protect you");
        return Choice.None;
    }

    private static Choice Between(IBattle b)
    {
        // Calling takes a second. That fits between two hits, but not into a walk.
        if (b.Count(Gauge.HasBeast) <= 0 && NextHorn(b) is var horn and not 0 && !b.IsMoving && (Fits(b, 1.1f) || !b.InFight && b.Locked <= 0))
            return new(horn, "Calls the next beast");
        if (!b.InFight || !b.HasTarget || !Fits(b))
            return Choice.None;
        if (Instinct(b) is { IsNone: false } instinct)
            return instinct;

        var obeys = Obeys(b);
        if (obeys && b.IsReady(TemperedRelease) && b.Mine(HasOneWithNature) > 0 && b.Count(Gauge.DeadlyRelease) <= 0 && b.TargetLife > 1.5f)
            return new(TemperedRelease, "Once for each beast you call");
        if (obeys && b.IsReady(PartingBlow) && b.InReach(PartingBlow) && b.TargetLife > 1 && WantsParting(b))
            return new(PartingBlow, NextHorn(b) != 0 ? "Another beast is ready to come" : "The fight is almost over");
        if (b.IsReady(ShieldCharge) && b.InReach(ShieldCharge) && b.TargetLife > 1 && Fits(b, 1.1f))
            return new(ShieldCharge, "Ready again");
        return Choice.None;
    }

    /// <summary>Whoever is out of reach has time for everything.</summary>
    private static bool Fits(IBattle b, float length = 0.6f) => b.Fits(length) || b.HasTarget && !b.InReach(SmashAxe) && b.Locked <= 0;

    /// <summary>After Parting Blow the beast is still there for a moment, but doesn't listen any more.</summary>
    private static bool Obeys(IBattle b) => b.Count(Gauge.HasBeast) > 0 && b.WaitForAll(PartingBlow) <= 5;

    /// <summary>A horn that can call another beast now, 0 if there is none.</summary>
    private static uint NextHorn(IBattle b)
    {
        for (var i = 0; i < Horns.Length; i++)
        {
            if (((int)b.Count(Gauge.Beasts) >> i & 1) != 0 && i + 1 != (int)b.Count(Gauge.Horn) && b.IsReady(Horns[i]))
                return Horns[i];
        }

        return 0;
    }

    /// <summary>It is the strongest skill there is, but the beast can't come back for a minute and a half.</summary>
    private static bool WantsParting(IBattle b)
    {
        // Tempered Release comes first. It can only be used once, and makes this stronger.
        if (b.Mine(HasOneWithNature) > 0 && b.Knows(TemperedRelease) && b.Count(Gauge.DeadlyRelease) <= 0)
            return false;
        // Nobody needs the last one any more when a long fight ends.
        return NextHorn(b) != 0 || b.FightTime > 60 && b.FightLeft < 3;
    }

    /// <summary>Everything that has to do with TP: the axes, Trick, and what fills both up again.</summary>
    private static Choice Instinct(IBattle b)
    {
        var now = Look(b);
        var isOpen = now.State != 0;
        if (!isOpen && !Starts(b, now))
            return Choice.None;

        // The game counts axes as weaponskills, but they don't wait for a turn. They only have a recast time that they share.
        switch (Best(b, now, 0).First)
        {
            case Trick when b.IsReady(Trick) && b.InReach(Trick):
                return new(Trick, isOpen ? "Completes a combo with your axe" : "Your axe makes a combo of it");
            case Rally:
                return new(Rally, "TP for one more hit of the combo");
            case RallyingCheer:
                return new(RallyingCheer, "TP for one more hit of your beast");
            case var axe and not (0 or Trick) when b.WaitForAll(AvalancheAxe) <= 0 && b.InReach(axe):
                return new(axe, isOpen ? "Completes a combo with your beast" : b.Knows(Trick) && now.HasBeast ? "Your beast makes a combo of it" : "There is enough TP");
            default:
                return Choice.None;
        }
    }

    /// <summary>Two hits are always better than one, so whoever has TP waits for the other one.</summary>
    private static bool Starts(IBattle b, Plan now)
    {
        if (b.TargetLife < 1)
            return false;
        if (!b.Knows(Trick))
            return now.Own >= Enough;
        return now.HasBeast && now.Own >= Enough && now.Beast >= Enough || now.Own >= NearlyFull || now.HasBeast && now.Beast >= NearlyFull;
    }

    /// <summary>How it stands, or how it would stand after a few more hits.</summary>
    /// <param name="State">The last affinity, 1 to 4 on the circle, 5 for Sunstrider and 6 for Moonstalker. 0 if nothing can be completed.</param>
    /// <param name="Count">Combos in a row. The more, the stronger is the next one.</param>
    private readonly record struct Plan(int State, int Count, int Own, int Beast, int Mastered, int Natural, bool HasRally, bool HasCheer, bool HasBeast, int Affinity)
    {
        /// <summary>What is left isn't lost. Rally and Rallying Cheer are worth most in the middle of a chain, and one more stack of Mastered Instinct comes with it.</summary>
        public float Rest => 6 * this.Own + 8 * this.Beast + 1300 * Math.Min(2, this.Mastered) + 500 * this.Natural + (this.HasRally ? 500 : 0) + (this.HasCheer ? 2000 : 0);
    }

    private static Plan Look(IBattle b)
    {
        var state = 0;
        for (var i = 0; i < States.Length; i++)
        {
            if (b.Mine(States[i]) > 0)
                state = i + 1;
        }

        return new(state, state == 0 ? 0 : (int)b.Count(Gauge.ComboChain), (int)b.Count(Gauge.PlayerPower), (int)b.Count(Gauge.BeastPower), (int)b.Count(Gauge.MasterInstinct),
            (int)b.Count(Gauge.PetInstinct), b.IsReady(Rally), b.IsReady(RallyingCheer), Obeys(b), (int)b.Count(Gauge.BeastAffinity));
    }

    /// <summary>Tries everything that could follow, and gives back what the best way is worth and how it begins. There are never more than a few.</summary>
    private static (float Worth, uint First) Best(IBattle b, Plan x, int depth)
    {
        // Whoever has decided to start doesn't ask again whether to wait.
        var best = (Worth: x.State == 0 && depth == 0 ? 0 : x.Rest, First: 0u);
        if (depth >= LongestPlan)
            return best;

        if (x.HasBeast && x.Beast >= Enough && b.Knows(Trick))
            Hit(Trick, 5 * x.Beast, x.Affinity);
        if (x.Own >= Full && b.Knows(RisenFall))
        {
            // Two others do the same, but they jump at the enemy.
            Hit(RisenFall, 1200, 5);
            Hit(b.InReach(Calamity) && b.Hits(Calamity) >= b.Hits(HawkishTalons) ? Calamity : HawkishTalons, 1200, 6);
        }
        else if (x.Own >= Enough)
        {
            for (var i = 0; i < Axes.Length; i++)
            {
                if (b.Knows(Axes[i]))
                    Hit(Axes[i], 4 * x.Own, i + 1);
            }
        }

        if (x.State == 0)
            return best;
        if (x is { HasRally: true, Mastered: > 0, Own: < Enough })
            Compare(Rally, Best(b, x with { HasRally = false, Mastered = 0, Own = Math.Min(Full, x.Own + 40 + 70 * x.Mastered) }, depth + 1).Worth);
        if (x is { HasCheer: true, Natural: > 0, Beast: < Enough, HasBeast: true })
            Compare(RallyingCheer, Best(b, x with { HasCheer = false, Natural = 0, Beast = Math.Min(Full, x.Beast + 30 + 70 * x.Natural) }, depth + 1).Worth);
        return best;

        void Hit(uint skill, float strength, int affinity)
        {
            var isTrick = skill == Trick;
            var next = isTrick ? x with { Beast = 0 } : x with { Own = 0 };
            if (x.State == 0)
            {
                next = next with { State = affinity };
            }
            else
            {
                // The three kinds of combos: Universality, one step further on the circle, and any other.
                var isUniversal = affinity > 4 && x.State > 4 && affinity != x.State;
                var isNext = affinity > 4 ? affinity != x.State : x.State <= 4 && affinity == x.State % 4 + 1;
                strength *= 1 + (isUniversal ? 2 : isNext ? 1.5f : 1.2f) * Math.Min(3, 1 + 0.5f * x.Count);
                next = next with
                {
                    Count = isUniversal ? 0 : x.Count + 1,
                    State = isUniversal ? 0 : isNext && affinity <= 4 ? affinity is 2 or 4 ? 5 : 6 : affinity,
                    Mastered = !isTrick && b.Knows(Rally) ? Math.Min(3, x.Mastered + 1) : x.Mastered,
                    Natural = isTrick && b.Knows(RallyingCheer) ? Math.Min(3, x.Natural + 1) : x.Natural,
                };
            }

            Compare(skill, strength + Best(b, next, depth + 1).Worth);
        }

        void Compare(uint skill, float worth)
        {
            if (worth > best.Worth)
                best = (worth, skill);
        }
    }
}
