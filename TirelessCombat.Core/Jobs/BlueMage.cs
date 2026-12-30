namespace TirelessCombat.Core.Jobs;

/// <summary>
/// Blue Mage, up to level 80. It has no fixed order of skills: every spell may be missing, so it always takes the one
/// that brings the most in the time it needs. Where it comes from: <see cref="Sources"/>.
/// </summary>
public sealed partial class BlueMage : IHealer
{
    /// <summary>What a spell does to the enemies. How strong it is at the moment tells <see cref="Now"/>.</summary>
    /// <param name="First">Potency for the first enemy.</param>
    /// <param name="Others">Potency for each of the others.</param>
    /// <param name="Burn">Potency every three seconds.</param>
    /// <param name="Length">How long it burns.</param>
    /// <param name="Status">Shows that it still burns.</param>
    /// <param name="Hits">How many hits there are, each with its part of the potency.</param>
    /// <param name="Mana">What comes back.</param>
    private sealed record Attack(uint Skill, float First, float Others = 0, float Burn = 0, float Length = 0, uint Status = 0, bool IsPhysical = false, int Hits = 1, float Mana = 0, Habit Habit = Habit.None)
    {
        private SkillFact? fact;

        /// <summary>Looked up at the first use, because the facts are filled in after this table.</summary>
        public SkillFact Fact => this.fact ??= Facts.First(x => x.Id == this.Skill);

        public bool IsSpell => this.Fact.Kind != SkillKind.Ability;

        /// <summary>It has a recast time of its own.</summary>
        public bool IsRare => !this.IsSpell || this.Fact.Recast > 6;

        public float Reach => this.Fact.Range;
    }

    /// <summary>What else has to be thought of.</summary>
    private enum Habit
    {
        None,

        /// <summary>The character jumps to the enemy.</summary>
        Jumps,

        /// <summary>Moves enemies away or around. Nobody likes that in a group.</summary>
        Pushes,

        /// <summary>Makes them attack the character.</summary>
        Provokes,
    }

    private const float Second = 1f / 3;

    /// <summary>How long an enemy probably lives when nobody can tell yet.</summary>
    private const float UsualLife = 25;

    /// <summary>What a spell without anything special does. Everything is compared with it when there is nothing else.</summary>
    private const float Plain = 200;

    /// <summary>Waxing Nocturne, and as long as that nothing works afterwards.</summary>
    private const float Song = 15;

    /// <summary>A walk ends a channel, and the game needs a moment to notice the last hit of one.</summary>
    private const float LastMoment = 0.6f;

    private static readonly Attack[] Attacks =
    [
        // One enemy.
        new(WaterCannon, 200),
        new(SonicBoom, 210),
        new(SharpenedKnife, 220, IsPhysical: true),
        new(AbyssalTransfixion, 220, IsPhysical: true),
        new(Reflux, 220),
        new(PerpetualRay, 220),
        new(GoblinPunch, 120, IsPhysical: true),
        new(RevengeBlast, 50, IsPhysical: true),
        new(BloodDrain, 50, Mana: 500),
        new(SongOfTorment, 50, Burn: 50, Length: 30, Status: HasSongOfTorment),
        new(MortalFlame, 0, Burn: 40, Length: 600, Status: HasMortalFlame),
        // All of them.
        new(BreathOfMagic, 0, 0, 120, 60, HasBreathOfMagic),
        new(AetherialSpark, 50, 50, 50, 15, HasSongOfTorment),
        new(AquaBreath, 140, 70, 20, 12, HasDropsy),
        new(PeatPelt, 100, 50, 10, 9, HasBegrimed),
        new(HighVoltage, 180, 90),
        new(FourTonzeWeight, 200, 100, IsPhysical: true),
        new(FlyingFrenzy, 150, 75, IsPhysical: true, Habit: Habit.Jumps),
        new(Plaincracker, 220, 110),
        new(MindBlast, 200, 100),
        new(BombToss, 200, 100),
        new(DrillCannons, 200, 100, IsPhysical: true),
        new(TheLook, 220, 110, Habit: Habit.Provokes),
        new(FlameThrower, 220, 110),
        new(Glower, 220, 110),
        new(TheRamsVoice, 220, 110),
        new(InkJet, 200, 100),
        new(FireAngon, 200, 100, IsPhysical: true),
        new(AlpineDraft, 220, 110),
        new(ProteanWave, 220, 110, Habit: Habit.Pushes),
        new(Northerlies, 220, 110),
        new(Electrogenesis, 220, 110),
        new(Kaltstrahl, 220, 110, IsPhysical: true),
        new(WhiteKnightsTour, 200, 100),
        new(BlackKnightsTour, 200, 100),
        new(TatamiGaeshi, 220, 110),
        new(Tingle, 100, 50),
        new(Stotram, 140, 140),
        new(SaintlyBeam, 100, 100),
        new(FeculentFlood, 220, 110),
        new(Blaze, 220, 110),
        new(MustardBomb, 220, 110),
        new(HydroPull, 220, 110, Habit: Habit.Pushes),
        new(MaledictionOfWater, 200, 100, Habit: Habit.Pushes),
        new(ChocoMeteor, 200, 100),
        // The same as the others, or much more if the enemy can be made dizzy.
        new(PeripheralSynthesis, 222, 111, IsPhysical: true),
        new(RightRound, 110, 110, IsPhysical: true, Habit: Habit.Pushes),
        new(DeepClean, 220, 110, IsPhysical: true),
        new(DivinationRune, 100, 100, Mana: 200),
        new(ConvictionMarcato, 220, 110),
        new(LaserEye, 220, 110, Habit: Habit.Pushes),
        // Ready only now and then.
        new(MagicHammer, 250, 125, Mana: 1000),
        new(CandyCane, 250, 125, Mana: 1000),
        new(Devour, 250),
        new(TheRoseOfDestruction, 400, Habit: Habit.Pushes),
        new(RubyDynamics, 220, 220, IsPhysical: true),
        new(TripleTrident, 450, IsPhysical: true, Hits: 3),
        new(MatraMagic, 400, Hits: 8),
        new(WingedReprobation, 300, 150, IsPhysical: true),
        new(ColdFog, 0),
        new(WhiteDeath, 400),
        new(DivineCataract, 500, 250),
        // Abilities.
        new(FeatherRain, 220, 220, 40, 6, HasWindburn),
        new(Eruption, 300, 300),
        new(MountainBuster, 400, 200, IsPhysical: true),
        new(ShockStrike, 400, 200),
        new(GlassDance, 350, 175),
        new(Quasar, 300, 150),
        new(JKick, 300, 150, IsPhysical: true, Habit: Habit.Jumps),
        new(BothEnds, 600, 600, IsPhysical: true),
        new(Nightbloom, 400, 200, 75, 60, HasSongOfTorment),
        new(SeaShanty, 500, 500),
        new(BeingMortal, 800, 400),
        new(Surpanakha, 1400, 700),
        new(PhantomFlurry, 1600, 1300, IsPhysical: true),
        new(Apokalypsis, 1540),
    ];

    /// <summary>Spells that make another one stronger, and what counters everybody who hits the character.</summary>
    private static readonly (uint Skill, uint Status, float Potency)[] Counters = [(Schiltron, HasSchiltron, 50), (IceSpikes, HasIceSpikes, 40)];

    public (uint Job, uint Class) Numbers => (36, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    /// <summary>Whatever the player has of these on the bar. Water Cannon is the only one that everybody knows.</summary>
    public uint[] Buttons(Aimed aimed) => aimed == Aimed.Single ? [WaterCannon, SonicBoom, GoblinPunch] : [Electrogenesis, Plaincracker, BombToss, RightRound];

    /// <summary>With every spell it is counted what it does to all of them together, so one that hits several is enough.</summary>
    public int GroupFrom(IBattle b) => Attacks.Any(x => x.Others > 0 && x.Skill is not (Tingle or DivineCataract) && b.Knows(x.Skill)) ? 2 : int.MaxValue;

    private static bool IsTank(IBattle b) => b.Mine(HasTankMimicry) > 0;

    private static bool IsHealer(IBattle b) => b.Mine(HasHealerMimicry) > 0;

    private static bool IsAttacked(IBattle b) => b.Count(Gauge.Attackers) >= 1;

    private static float Life(float seconds) => float.IsFinite(seconds) ? seconds : UsualLife;

    /// <summary>The game shows 0 for effects without an end, and also in the last moment of one that ends.</summary>
    private static float Channel(IBattle b, uint status) => b.Mine(status) is var left and < 1000 ? left : 0.01f;

    /// <summary>Everything else would end it.</summary>
    public bool IsBusy(IBattle b) =>
        b.Mine(HasPhantomFlurry) > 0 || b.Mine(HasApokalypsis) > 0 || b.Mine(HasWaningNocturne) > 0 || b.Mine(HasChelonianGate) > 0 || IsStreaming(b);

    /// <summary>In the middle of the four hits of Surpanakha. Each is stronger than the one before, if nothing comes in between.</summary>
    private static bool IsStreaming(IBattle b) => b.Knows(Surpanakha) && b.Charges(Surpanakha) is > 0 and < 4 && (b.Mine(HasSurpanakhasFury) > 0 || b.HasWoven(Surpanakha));

    private static Choice Busy(IBattle b)
    {
        if (b.Mine(HasWaningNocturne) > 0)
            return Choice.None;
        if (b.Mine(HasPhantomFlurry) > 0)
            return Channel(b, HasPhantomFlurry) <= LastMoment ? new(b.Now(PhantomFlurry), "The last hit is the strongest") : Choice.None;
        if (b.Mine(HasApokalypsis) > 0)
            return Choice.None;
        if (b.Mine(HasAuspiciousTrance) > 0)
            return new(DivineCataract, "Gives back what the gate has taken");
        return b.Mine(HasChelonianGate) > 0 ? Choice.None : new(Surpanakha, "Each hit is stronger than the one before");
    }

    public Choice Next(IBattle b, Aimed aimed)
    {
        if (this.IsBusy(b))
            return Busy(b);
        var ability = Between(b, aimed);
        return ability.IsNone ? this.NextTurn(b, aimed) : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        if (this.IsBusy(b))
            return Busy(b);
        var stance = Stance(b);
        if (!stance.IsNone)
            return stance;
        var filler = Filler(b, aimed);
        // A cone would only hit the air when there is nobody yet.
        if (filler is null || !b.HasTarget && filler.Reach < 20)
            return Choice.None;
        if (!b.HasTarget)
            return new(filler.Skill, "The strongest that is always there");

        var usual = Value(b, filler, aimed);
        var burst = BurstIn(b, aimed, usual);
        var isWaxing = b.Mine(HasWaxingNocturne) > 0;
        var best = Best(b, aimed, usual, burst);
        if (burst <= 0 && !isWaxing)
        {
            // For the first one that comes after it.
            var first = Prepare(b, aimed, Best(b, aimed, usual, float.PositiveInfinity), usual);
            return first.IsNone ? new(MoonFlute, "Everything strong is ready. Half as much more for 15 seconds") : first;
        }

        if (isWaxing && b.IsReady(Apokalypsis) && !b.IsMoving && Rest(b) < 2.2f && Rest(b) > 0)
            return new(Apokalypsis, "Goes on when nothing else works anymore");
        if (best is not null)
        {
            var first = isWaxing && Rest(b) < b.Turn * 2 ? Choice.None : Prepare(b, aimed, best, usual);
            return first.IsNone ? new(best.Skill, WhyOf(b, best)) : first;
        }

        var spread = Spread(b, usual);
        return spread.IsNone ? new(filler.Skill, WhyOf(b, filler)) : spread;
    }

    /// <summary>What is left of Waxing Nocturne when the next spell begins.</summary>
    private static float Rest(IBattle b) => b.Mine(HasWaxingNocturne) - Math.Max(b.TurnLeft, b.Locked);

    private static string WhyOf(IBattle b, Attack x) => x switch
    {
        { Skill: BloodDrain or DivinationRune } => "Gives mana back",
        { Skill: WingedReprobation } => "Four times in a row, each time ready again at once",
        { Skill: ConvictionMarcato } when b.Mine(HasWingedRedemption) > 0 => "Twice as strong now",
        { Skill: WhiteDeath } => "Works as long as the frost is there",
        { Skill: ColdFog } => "The next hit freezes the one who strikes",
        { Skill: MustardBomb } when b.OnTarget(HasLightheaded) > 0 => "Burns whoever is dizzy",
        { Burn: > 0 } => "Goes on for a long time",
        { IsRare: true } => "Strong, and ready",
        _ when b.IsMoving && x.Fact.Cast <= 0 => "Works while walking",
        { Others: > 0 } => "The most for all of them together",
        _ => "The strongest that is always there",
    };

    /// <summary>What stays on until it is taken away.</summary>
    private static Choice Stance(IBattle b)
    {
        if (b.IsMoving || b.Mine(HasWaxingNocturne) > 0)
            return Choice.None;
        var isAlone = b.Count(Gauge.Alone) >= 1 && b.Knows(BasicInstinct);
        if (b.Knows(MightyGuard) && b.Mine(HasMightyGuard) <= 0 && (IsTank(b) || isAlone))
            return new(MightyGuard, isAlone ? "Much less gets through, and Basic Instinct makes up for the rest" : "Enemies should attack you, and much less gets through");
        return isAlone && b.Mine(HasBasicInstinct) <= 0 ? new(BasicInstinct, "Twice as strong as long as you are alone") : Choice.None;
    }

    /// <summary>What it does now, with the effects that are there.</summary>
    private static (float First, float Others) Now(IBattle b, Attack x)
    {
        var (first, others) = (x.First, x.Others);
        switch (x.Skill)
        {
            // Nobody tells whether the character stands in front of the enemy. Whoever is attacked does.
            case GoblinPunch:
                first = (b.Mine(HasMightyGuard) > 0 ? 220 : 120) + (IsAttacked(b) ? 100 : 0);
                break;
            case RevengeBlast when b.Count(Gauge.OwnHealth) < 0.2f:
                first = 500;
                break;
            case HighVoltage when b.OnTarget(HasDropsy) > 2:
                first = others = 220;
                others /= 2;
                break;
            case MustardBomb when b.OnTarget(HasLightheaded) > b.TurnLeft + 2:
                (first, others) = (470, 360);
                break;
            case MatraMagic when b.Mine(HasDamageMimicry) > 0:
                first = 800;
                break;
            case WingedReprobation:
                // The whole row, with what comes after it.
                first = b.Knows(ConvictionMarcato) ? 348 : 325;
                first += b.Stacks(HasWingedReprobation) * 40;
                others = first / 2;
                break;
            case ConvictionMarcato when b.Mine(HasWingedRedemption) > b.TurnLeft:
                (first, others) = (440, 220);
                break;
            case ColdFog when IsAttacked(b):
                first = 340;
                break;
            case DivineCataract when IsTank(b):
                (first, others) = (1000, 500);
                break;
        }

        if (!x.IsSpell || x.Skill is ColdFog)
            return (first, others);
        var strength = b.Mine(HasBoost) > b.TurnLeft ? 1.5f : 1;
        if (x.IsPhysical && b.Mine(HasTingling) > b.TurnLeft)
            (first, others) = (first + 100 * x.Hits, others + 50);
        if (x.IsPhysical && b.Mine(HasHarmonized) > b.TurnLeft)
            strength = 1.8f;
        return (first * strength, others * strength);
    }

    private static int Hit(IBattle b, Attack x, Aimed aimed) => aimed == Aimed.Group && x.Fact.Shape != SkillShape.One ? Math.Max(1, b.Hits(x.Skill)) : 1;

    /// <summary>What it does to all enemies together until they are dead.</summary>
    private static float Value(IBattle b, Attack x, Aimed aimed, float later = 0)
    {
        var count = Hit(b, x, aimed);
        var (first, others) = Now(b, x);
        var value = first + others * (count - 1);
        if (x.Burn > 0)
        {
            var burn = x.Burn * Second * (x.IsSpell && b.Mine(HasBoost) > b.TurnLeft ? 1.5f : 1);
            var already = Math.Max(0, b.OnTarget(x.Status) - later);
            float Left(float life) => Math.Max(0, Math.Min(x.Length, Life(life) - later - 1.5f) - already);
            value += burn * (Left(b.TargetLife) + (count - 1) * Left(b.FightLeft));
        }

        // The less mana there is, the more it is worth.
        var need = Math.Clamp((5000 - b.Mana) / 5000f, 0, 1) * 0.4f;
        return value + need * (x.Mana * (x.Skill == DivinationRune ? count : 1) - b.ManaFor(x.Skill));
    }

    /// <summary>It can be used as the next spell, without doing any harm.</summary>
    private static bool IsPossible(IBattle b, Attack x, Aimed aimed)
    {
        if (!b.Knows(x.Skill) || !b.InReach(x.Skill) || b.Mana < b.ManaFor(x.Skill))
            return false;
        if (x.Fact.Cast > 0 && b.IsMoving && b.Mine(Role.HasSwiftcast) <= 0)
            return false;
        // Nothing that ends after Waxing Nocturne is any use.
        if (x.IsSpell && b.Mine(HasWaxingNocturne) > 0 && Rest(b) < CastOf(b, x) + 0.1f)
            return false;
        return x.Skill switch
        {
            WhiteDeath => b.Mine(HasTouchOfFrost) > b.TurnLeft,
            ColdFog => IsAttacked(b) && b.Mine(HasTouchOfFrost) <= 0 && b.Mine(HasColdFog) <= 0,
            DivineCataract => b.Mine(HasAuspiciousTrance) > b.TurnLeft,
            Stotram => !IsHealer(b),
            // The same recast time belongs to something that keeps others alive.
            MatraMagic => !(IsTank(b) && b.Knows(DragonForce)) && !(IsHealer(b) && b.Knows(AngelsSnack)),
            MortalFlame or BreathOfMagic or SongOfTorment => b.InFight,
            _ => x.Habit switch
            {
                Habit.Jumps => IsNear(b),
                Habit.Pushes => aimed == Aimed.Single || x.Others <= 0 || x.Skill == HydroPull,
                Habit.Provokes => IsTank(b) || IsAttacked(b),
                _ => true,
            },
        };
    }

    /// <summary>Close enough for a blade, so that a jump moves the character hardly at all.</summary>
    private static bool IsNear(IBattle b) => b.InReach(SharpenedKnife);

    private static float CastOf(IBattle b, Attack x) => b.Mine(Role.HasSwiftcast) > 0 ? 0 : x.Fact.Cast;

    /// <summary>Turns that it takes.</summary>
    private static float Turns(IBattle b, Attack x) => Math.Max(1, (CastOf(b, x) + 0.1f) / b.Turn);

    /// <summary>The best of the spells that are always ready.</summary>
    private static Attack? Filler(IBattle b, Aimed aimed)
    {
        var plain = Attacks.Where(x => x is { IsSpell: true, IsRare: false } && b.Knows(x.Skill) && x.Burn <= 0 | x.First >= 100 && x.Skill is not (WhiteDeath or DivineCataract)).ToArray();
        // What works between two spells comes for nothing after a short one.
        var isFull = b.HasTarget && Attacks.Any(x => !x.IsSpell && x.Skill != Apokalypsis && b.IsReady(x.Skill));
        float Score(Attack x) => (Value(b, x, aimed) + (isFull && CastOf(b, x) <= 1 ? 25 : 0) + (x.Reach >= 20 ? 0.5f : 0) - CastOf(b, x) * 2) / Turns(b, x);
        return plain.Where(x => IsPossible(b, x, aimed)).MaxBy(Score)
            // It begins at the first moment of standing still.
            ?? plain.Where(x => b.InReach(x.Skill) && b.Mana >= b.ManaFor(x.Skill)).MaxBy(Score) ?? plain.MaxBy(Score);
    }

    /// <summary>A spell that is better than the usual one, because it is only ready now and then or goes on for some time.</summary>
    private static Attack? Best(IBattle b, Aimed aimed, float usual, float burst)
    {
        Attack? best = null;
        var most = 0f;
        foreach (var x in Attacks)
        {
            if (!x.IsSpell || !(x.IsRare || x.Burn > 0 || x.Skill is WhiteDeath or DivineCataract or ConvictionMarcato or MustardBomb) || !IsPossible(b, x, aimed) || b.Wait(x.Skill) > 0)
                continue;
            // As long as it burns there is nothing to gain.
            if (x.Burn > 0 && x.First < 100 && b.OnTarget(x.Status) > b.TurnLeft + CastOf(b, x) + 0.5f || IsKept(b, x, aimed, usual, burst))
                continue;
            var more = Value(b, x, aimed) - usual * Turns(b, x) * 1.03f;
            if (x.Skill == WingedReprobation && b.Stacks(HasWingedReprobation) > 0)
                more += 100;
            // This strength doesn't wait for long.
            if (x.Skill == ConvictionMarcato && b.Mine(HasWingedRedemption) is > 0 and < 6)
                more += 1000;
            if (more <= most)
                continue;
            most = more;
            best = x;
        }

        var hits = Counter(b, usual + most);
        return hits ?? best;
    }

    /// <summary>What gives something back for every hit, if enough of them hit the character.</summary>
    private static Attack? Counter(IBattle b, float usual)
    {
        if (!IsAttacked(b) || b.IsMoving || b.Mine(HasVeilOfTheWhorl) > 1 || Counters.Any(x => b.Mine(x.Status) > b.TurnLeft + 1.5f))
            return null;
        var hits = b.Count(Gauge.Attackers) * MathF.Min(5, Life(b.FightLeft) * Second);
        foreach (var (skill, _, potency) in Counters)
        {
            if (b.Knows(skill) && b.Mana >= b.ManaFor(skill) && hits * potency * (skill == Schiltron && IsTank(b) ? 2 : 1) > usual * 1.1f)
                return new(skill, 0);
        }

        return null;
    }

    /// <summary>What makes the next strong spell stronger, if that is worth a turn.</summary>
    private static Choice Prepare(IBattle b, Aimed aimed, Attack? next, float usual)
    {
        // While walking all of these would have to wait.
        if (b.IsMoving || b.Mine(HasBoost) > 0)
            return Choice.None;
        var trident = Attacks.First(x => x.Skill == TripleTrident);
        // Whistle and Bristle don't go together, so what is begun is finished first.
        var strong = b.Mine(HasHarmonized) > 0 && next is not { Skill: TripleTrident } && b.Knows(TripleTrident) && b.Wait(TripleTrident) <= 0 && IsPossible(b, trident, aimed) ? trident : next;
        if (strong is null || Life(b.TargetLife) < 6)
            return Choice.None;
        var need = usual * 1.12f;
        var value = Value(b, strong, aimed);
        if (strong.IsPhysical)
        {
            if (b.Knows(Whistle) && b.Mine(HasHarmonized) <= 0 && (strong.Skill != WingedReprobation || b.Stacks(HasWingedReprobation) >= 3) && value * 0.8f > need)
                return new(Whistle, "Makes the next one almost twice as strong");
            if (b.Knows(Tingle) && b.InReach(Tingle) && b.Mine(HasTingling) <= 0 && strong.Hits * 100 * (b.Mine(HasHarmonized) > 0 ? 1.8f : 1) + 100 > need)
                return new(Tingle, "Makes every hit of the next one stronger");
        }

        return b.Knows(Bristle) && b.Mine(HasHarmonized) <= 0 && strong.Skill is not (ColdFog or WingedReprobation) && value * 0.5f > need
            ? new(Bristle, "Makes the next one half as strong again") : Choice.None;
    }

    /// <summary>Another enemy burns too, if it lives long enough.</summary>
    private static Choice Spread(IBattle b, float usual)
    {
        if (b.IsMoving)
            return Choice.None;
        foreach (var (skill, status, burn, first) in new[] { (MortalFlame, HasMortalFlame, 40f, 0f), (SongOfTorment, HasSongOfTorment, 50f, 50f) })
        {
            var life = (usual * 1.1f - first) * 3 / burn + 3;
            if (b.Knows(skill) && b.Mana >= 3000 && (skill == MortalFlame || life < 30) && b.FightLeft < 1000 && b.CanSpread(skill, status, life))
                return new(skill, "Another enemy burns too", status);
        }

        return Choice.None;
    }

    /// <summary>It is worth more under Waxing Nocturne, and that will come before it is ready once more.</summary>
    private static bool IsKept(IBattle b, Attack x, Aimed aimed, float usual, float burst)
    {
        // The long row of Winged Reprobation would only take the place of something stronger.
        if (!float.IsFinite(burst) || x.Skill is WingedReprobation or ConvictionMarcato)
            return false;
        var value = Value(b, x, aimed);
        return 0.5f * (value - (x.IsSpell ? usual : 0)) > value * burst / (x.IsRare ? x.Fact.Recast : 60);
    }

    /// <summary>When Moon Flute is worth it: 0 for now, infinite for not at all.</summary>
    private static float BurstIn(IBattle b, Aimed aimed, float usual)
    {
        // Afterwards the character can't do anything for 15 seconds. Nobody who is needed may do that.
        if (!b.Knows(MoonFlute) || b.Mine(HasWaxingNocturne) > 0 || IsTank(b) || IsHealer(b) || IsAttacked(b) || !b.InFight)
            return float.PositiveInfinity;
        var all = Attacks.Where(x => b.Knows(x.Skill) && (x.IsRare || x is { Burn: > 0, Length: > 20 }) && (x.Skill is not (ColdFog or WhiteDeath or JKick) || x.Skill == JKick && IsNear(b))).ToArray();
        var life = float.IsFinite(b.FightLeft) ? b.FightLeft : 60;
        var (best, most) = (float.PositiveInfinity, 250f);
        for (var at = 0; at <= 30; at += 5)
        {
            var part = Math.Clamp((life - at - 3) / Song, 0, 1);
            if (part < 0.5f)
                break;
            var (strong, cost) = (0f, 0f);
            var spells = new List<float>();
            foreach (var x in all)
            {
                var wait = x.Skill == Surpanakha ? b.WaitForAll(x.Skill) : x.IsRare ? b.Wait(x.Skill) + (x.IsSpell ? b.TurnLeft : 0) : b.OnTarget(x.Status);
                if (wait > at + 9 || x.Skill is not (Nightbloom or TripleTrident) && x.IsRare && Shares(b, x))
                    continue;
                var value = Value(b, x, aimed, at) * (x.Skill == TripleTrident && b.Knows(Whistle) && b.Mine(HasHarmonized) <= 0 ? 1.8f : 1);
                if (x.Skill == PhantomFlurry)
                    value *= 0.75f;
                if (x.Burn > 0 && x.IsSpell && b.Knows(Bristle))
                    value *= 1.2f;
                if (wait <= 0)
                    cost += value * at / (x.IsRare ? x.Fact.Recast : 60);
                if (x.IsSpell)
                    spells.Add(value);
                else
                    strong += value;
            }

            // Six spells fit in. What isn't used by strong ones goes to the usual one.
            strong += spells.OrderDescending().Take(6).Sum() + usual * Math.Max(0, 6 - spells.Count);
            // Even if these enemies are dead by then, the next ones aren't far.
            var lost = usual * (1 + 6 * Math.Clamp((life - at - Song - 2) / Song, 0.8f, 1));
            var gain = 0.5f * strong * part - lost - cost;
            if (gain <= most)
                continue;
            (best, most) = (at, gain + 50);
        }

        return best;
    }

    /// <summary>Another spell with the same recast time is known and better.</summary>
    private static bool Shares(IBattle b, Attack x) => x.Skill switch
    {
        BothEnds => b.Knows(Nightbloom),
        Quasar => b.Knows(JKick),
        MountainBuster => b.Knows(ShockStrike),
        FeatherRain => b.Knows(Eruption),
        BeingMortal => b.Knows(Apokalypsis),
        CandyCane => b.Knows(MagicHammer),
        RubyDynamics => b.Knows(TheRoseOfDestruction),
        _ => false,
    };

    /// <summary>What works between two spells.</summary>
    private static Choice Between(IBattle b, Aimed aimed)
    {
        if (!b.HasTarget || !b.InFight || b.Locked > 0.6f)
            return Choice.None;
        var filler = Filler(b, aimed);
        var usual = filler is null ? Plain : Value(b, filler, aimed);
        var isWaxing = b.Mine(HasWaxingNocturne) > 0;
        var burst = BurstIn(b, aimed, usual);
        // Most spells take so long that nothing fits in after them. Then the next one waits a little.
        var late = Math.Max(0, b.Locked + 0.65f - b.TurnLeft);
        if (b.Woven >= b.MaxWoven || late > 0.2f && b.Woven > 0 && !(isWaxing && aimed == Aimed.Single) || late > 0.65f)
            return Choice.None;
        // With a spell first it fits in behind it, and nothing has to wait.
        if (b.TurnLeft <= 0 && !isWaxing && !b.IsMoving && filler is not null && IsPossible(b, filler, aimed))
            return Choice.None;
        var price = late * usual / b.Turn * 1.2f;

        // After a long cast there is always a little delay. Without mana everything stops, which is worse.
        if ((late <= 0 || b.Woven == 0 && b.Mana < 6500) && b.IsReady(Role.LucidDreaming) && b.Mana < 7500 && b.FightLeft > 10)
            return new(Role.LucidDreaming, "Before mana runs out");
        Attack? best = null;
        var most = 0f;
        foreach (var x in Attacks)
        {
            if (x.IsSpell || !b.IsReady(x.Skill) || !IsPossible(b, x, aimed) || IsKept(b, x, aimed, usual, burst))
                continue;
            var value = Value(b, x, aimed);
            switch (x.Skill)
            {
                case Surpanakha when b.Charges(Surpanakha) < 4 || isWaxing && Rest(b) + b.TurnLeft < 2.7f:
                    continue;
                // Four in a row, so the next spell waits for all of them.
                case Surpanakha when !b.IsMoving && b.TurnLeft < 1.2f && (isWaxing ? Rest(b) > 11 : filler is { Fact.Cast: <= 1 }):
                    continue;
                case Surpanakha:
                    // It needs the most time, so it goes before all others.
                    value = value - Math.Max(0, b.Locked + 2.6f - b.TurnLeft) * usual / b.Turn * 1.2f + (b.TurnLeft >= 1.2f ? 5000 : 0);
                    break;
                // They stop everything else, so all others go first.
                case PhantomFlurry when b.IsMoving || Life(b.TargetLife) < 5 || isWaxing && b.Mine(HasWaxingNocturne) is > 1.5f and < 6.5f or > 8.5f:
                    continue;
                case Apokalypsis when b.IsMoving || Life(b.TargetLife) < 8 || isWaxing && b.Mine(HasWaxingNocturne) > 2.2f:
                    continue;
                case PhantomFlurry:
                    value = value * 0.1f;
                    break;
                case Apokalypsis:
                    // Ten seconds without anything else.
                    value = isWaxing ? value : (value - usual * 3.5f) * 0.1f;
                    break;
                // Where both are known, this one is stronger as long as nobody has to walk.
                case BeingMortal when isWaxing && b.Knows(Apokalypsis) && !b.IsMoving && aimed == Aimed.Single:
                    continue;
                // One that is almost dead isn't worth it.
                case Nightbloom or BeingMortal or SeaShanty when b.FightLeft < 3 && aimed == Aimed.Single && b.TargetLife < 3:
                    continue;
            }

            if (value - price <= most)
                continue;
            most = value - price;
            best = x;
        }

        if (best is not null)
            return new(best.Skill, WhyOf(b, best));
        // The time of a cast is time for something else.
        if (late <= 0 && b.IsReady(Role.Swiftcast) && (isWaxing && Rest(b) > 2.5f || b.IsMoving))
            return new(Role.Swiftcast, b.IsMoving ? "The next spell works while walking" : "More fits in under Waxing Nocturne");
        return Choice.None;
    }
}
