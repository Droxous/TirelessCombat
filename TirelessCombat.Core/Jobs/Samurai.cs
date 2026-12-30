namespace TirelessCombat.Core.Jobs;

/// <summary>Samurai, from level 1 to 100. Where it comes from: <see cref="Sources"/>.</summary>
public sealed partial class Samurai : IRotation
{
    public (uint Job, uint Class) Numbers => (34, 0);

    public SkillFact[] Skills => Facts;

    public Sources About => Sources;

    public uint[] Buttons(Aimed aimed) => [aimed == Aimed.Single ? Hakaze : Fuga];

    public int SideOf(uint skill) => skill switch
    {
        Gekko => 2,
        Kasha => 1,
        _ => 0,
    };

    public int GroupFrom(IBattle b) => b.Knows(Fuga) ? 3 : int.MaxValue;

    public Choice Next(IBattle b, Aimed aimed)
    {
        var turn = NextTurn(b, aimed);
        var ability = Between(b, aimed);
        return ability.IsNone ? turn : ability;
    }

    public Choice NextTurn(IBattle b, Aimed aimed)
    {
        var isGroup = aimed == Aimed.Group && b.Knows(Fuga) && b.InReach(b.Now(Fuga));
        if (Sword(b, isGroup) is { IsNone: false } sword)
            return sword;
        if (isGroup)
            return Group(b);
        if (!b.InReach(Hakaze) && b.HasTarget && b.Knows(Enpi))
            return new(Enpi, "Out of reach for anything else");
        return Single(b);
    }

    private static int SenOf(IBattle b) => (int)(b.Count(Gauge.Setsu) + b.Count(Gauge.Getsu) + b.Count(Gauge.Ka));

    /// <summary>An enemy that dies earlier isn't worth the damage over time. Later on the same Sen brings more elsewhere.</summary>
    private static float DotPays(IBattle b) => b.Knows(TsubameGaeshi) ? 33 : b.Knows(MidareSetsugekka) ? 20 : b.Knows(TenkaGoken) ? 5 : 12;

    /// <summary>Whether a first or a new Higanbana is worth its Sen.</summary>
    private static bool WantsHiganbana(IBattle b, float life, float left)
    {
        if (!b.Knows(Higanbana) || life < DotPays(b))
            return false;
        // The next chance for it comes after all three Sen are used. In the middle between too early and too late.
        return left < (b.Knows(MidareSetsugekka) ? 10 : b.Knows(TenkaGoken) ? 6 : b.TurnLeft + b.Turn);
    }

    /// <summary>What doesn't belong to a combo, and doesn't break it.</summary>
    private static Choice Sword(IBattle b, bool isGroup)
    {
        if (!b.HasTarget)
            return Choice.None;

        var ogi = b.Now(OgiNamikiri);
        if (b.Knows(OgiNamikiri) && ogi == KaeshiNamikiri && b.InReach(ogi))
            return new(ogi, "Repeats Ogi Namikiri");
        var again = b.Now(TsubameGaeshi);
        if (b.Knows(TsubameGaeshi) && again != TsubameGaeshi && (b.InReach(again) && b.Hits(again) > 0))
            return new(again, "Repeats the last Iaijutsu");

        // The rest has to be cast.
        if (b.IsMoving)
            return Choice.None;

        var sen = SenOf(b);
        var draw = b.Now(Iaijutsu);
        var canDraw = b.Knows(Iaijutsu) && draw != Iaijutsu && b.Hits(draw) > 0;
        var hasBuff = b.Mine(HasFugetsu) > b.TurnLeft;
        if (canDraw && sen == 1 && !isGroup && hasBuff)
        {
            var left = b.OnTarget(HasHiganbana);
            if (WantsHiganbana(b, b.TargetLife, left))
                return new(draw, "Damage over time");
            if (left > 0 && b.CanSpread(draw, HasHiganbana, DotPays(b)))
                return new(draw, "Damage over time", HasHiganbana);
        }

        if (ogi == OgiNamikiri && b.Knows(OgiNamikiri) && b.Mine(HasOgiNamikiri) > b.TurnLeft && b.InReach(ogi) && (hasBuff || b.Mine(HasOgiNamikiri) < 5))
            return new(ogi, "Strong, and can be repeated");

        if (canDraw && sen == 3)
            return new(draw, "All three Sen are there");
        if (canDraw && sen == 2 && (isGroup || !b.Knows(MidareSetsugekka)))
            return new(draw, isGroup ? "Hits all of them" : "Two Sen are there");
        return Choice.None;
    }

    private static Choice Single(IBattle b)
    {
        if (b.Mine(HasMeikyoShisui) > b.TurnLeft)
            return Finish(b);

        return b.Combo switch
        {
            Hakaze or Gyofu when b.Knows(Jinpu) => WayOf(b) switch
            {
                Yukikaze => new(Yukikaze, "Brings Setsu"),
                Shifu => new(Shifu, "Makes you faster"),
                _ => new(Jinpu, "Makes you stronger"),
            },
            Jinpu when b.Knows(Gekko) => new(Gekko, "Brings Getsu"),
            Shifu when b.Knows(Kasha) => new(Kasha, "Brings Ka"),
            _ => new(b.Now(Hakaze), "Starts the combo"),
        };
    }

    /// <summary>Where the combo goes after its first hit.</summary>
    public static uint WayOf(IBattle b)
    {
        if (!b.Knows(Shifu))
            return Jinpu;

        var (strong, fast) = (b.Mine(HasFugetsu), b.Mine(HasFuka));
        var lower = fast <= strong ? Shifu : Jinpu;
        if (!b.Knows(Gekko))
            return lower;

        // Until the effect could be renewed after the other way.
        var later = b.TurnLeft + 5 * b.Turn;
        if (!b.Knows(Kasha))
            return fast < later && strong > 0 && b.FightLeft > 8 ? Shifu : Jinpu;
        if (Math.Min(strong, fast) < later)
            return lower;

        var (getsu, ka) = (b.Count(Gauge.Getsu) > 0, b.Count(Gauge.Ka) > 0);
        if (b.Knows(Yukikaze) && b.Count(Gauge.Setsu) <= 0)
            return Yukikaze;
        return getsu == ka ? lower : getsu ? Shifu : Jinpu;
    }

    /// <summary>With Meikyo Shisui the last hit of each combo works at once.</summary>
    private static Choice Finish(IBattle b)
    {
        const string why = "Works without the hits before it";
        var (strong, fast) = (b.Mine(HasFugetsu) > b.TurnLeft, b.Mine(HasFuka) > b.TurnLeft);
        var (getsu, ka) = (b.Count(Gauge.Getsu) > 0, b.Count(Gauge.Ka) > 0);
        if (!strong || !getsu && fast)
            return new(Gekko, why);
        if (!fast || !ka)
            return new(Kasha, why);
        if (b.Count(Gauge.Setsu) <= 0)
            return new(Yukikaze, why);
        return b.Mine(HasFuka) < b.Mine(HasFugetsu) ? new(Kasha, why) : new(Gekko, why);
    }

    private static Choice Group(IBattle b)
    {
        var isFree = b.Mine(HasMeikyoShisui) > b.TurnLeft;
        var (strong, fast) = (b.Mine(HasFugetsu), b.Mine(HasFuka));
        var (getsu, ka) = (b.Count(Gauge.Getsu) > 0, b.Count(Gauge.Ka) > 0);
        if (b.Combo is Fuga or Fuko || isFree)
        {
            var isFast = b.Knows(Oka) && (strong > 0 || !b.Knows(Mangetsu)) && (fast <= 0 || (getsu == ka ? fast < strong : getsu));
            if (isFast)
                return new(Oka, "Brings Ka, and makes you faster");
            if (b.Knows(Mangetsu) && (b.Knows(Oka) || !isFree))
                return new(Mangetsu, "Brings Getsu, and makes you stronger");
        }

        // Before Oka only the combos for one enemy bring what is missing.
        if (!b.Knows(Oka) && b.InReach(Hakaze) && b.Knows(Shifu))
        {
            switch (b.Combo)
            {
                case Hakaze:
                    return new(b.Knows(Mangetsu) || strong > fast ? Shifu : Jinpu, "Brings back what makes you better");
                case Shifu when b.Knows(Kasha) && !ka:
                    return new(Kasha, "Brings Ka for Tenka Goken");
                case Jinpu when b.Knows(Gekko) && !b.Knows(Mangetsu) && b.Hits(Fuga) < 4:
                    return new(Gekko, "Next hit of the combo");
            }

            var isMissing = fast < b.Turn || !b.Knows(Mangetsu) && strong < b.Turn;
            if (isMissing && b.FightLeft > 10 || b.Knows(Kasha) && !ka && b.FightLeft > 5 * b.Turn)
                return new(Hakaze, "On the way to what makes you better");
        }

        return new(b.Now(Fuga), "Hits all of them");
    }

    private static Choice Between(IBattle b, Aimed aimed)
    {
        if (!b.HasTarget)
            return Choice.None;

        // Before the first hit there is nothing to wait for.
        var isStart = b.TurnLeft <= 0 && b.Locked <= 0 && b.Combo == 0 && b.Mine(HasFugetsu) <= 0 && b.Woven == 0;
        if ((b.Fits() || isStart) && WantsMeikyo(b, aimed))
            return new(MeikyoShisui, "The last hits work without a combo");
        if (!b.Fits() || !b.InFight)
            return Choice.None;

        var left = b.FightLeft;
        var kenki = b.Count(Gauge.Kenki);
        var hasBuff = b.Mine(HasFugetsu) > 0 || left < 8;
        if (!hasBuff)
            return Choice.None;

        var zanshin = b.Mine(HasZanshin);
        if (b.IsReady(Ikishoten) && kenki <= 50 && left > 4)
            return new(Ikishoten, "Brings Kenki");
        if (kenki >= 25)
        {
            var isMany = b.Knows(Guren) && b.Hits(Guren) > 2;
            if (b.IsReady(Senei) && b.InReach(Senei) && !isMany)
                return new(Senei, "Strongest use of Kenki");
            if (b.IsReady(Guren) && b.InReach(Guren) && (isMany || !b.Knows(Senei)))
                return new(Guren, "Strongest use of Kenki");
        }

        if (zanshin > 0 && kenki >= 50 && b.IsReady(Zanshin) && b.InReach(Zanshin))
            return new(Zanshin, "Strong use of Kenki");
        if (b.Count(Gauge.Meditation) >= 3 && b.IsReady(Shoha) && b.InReach(Shoha))
            return new(Shoha, "Three stacks are full");

        // What has to be there for the stronger ones.
        var keep = zanshin > 0 && left > 3 ? 50 : 0;
        if (b.Knows(Guren) && b.Wait(Guren) < 10 && left > b.Wait(Guren) + 1)
            keep += 25;
        // Ikishoten needs room.
        var isFull = kenki >= 85 || b.Knows(Ikishoten) && b.Wait(Ikishoten) < 5 && kenki > 50;
        if (kenki >= 25 + keep || kenki >= 25 && isFull)
        {
            if (b.IsReady(Kyuten) && b.Hits(Kyuten) > 2)
                return new(Kyuten, "Hits all of them");
            if (b.IsReady(Shinten) && b.InReach(Shinten))
                return new(Shinten, "Uses Kenki");
        }

        return Choice.None;
    }

    private static bool WantsMeikyo(IBattle b, Aimed aimed)
    {
        // It would break a combo that has begun.
        if (!b.IsReady(MeikyoShisui) || b.Mine(HasMeikyoShisui) > 0 || b.Mine(HasTendo) > 0 || b.Combo != 0)
            return false;
        return b.FightLeft > 3 * b.Turn && (b.InReach(Hakaze) || aimed == Aimed.Group && b.Hits(Mangetsu) > 0);
    }

    public Choice BeforePull(IBattle b, float left) =>
        // It lasts 20 seconds, and the next one is ready earlier.
        left < 11 && b.IsReady(MeikyoShisui) && b.Mine(HasMeikyoShisui) <= 0 ? new(MeikyoShisui, "The first hits work without a combo") : Countdown.Usual(this, b, left);

    public Choice Defend(IBattle b, Threat threat)
    {
        var eye = b.Now(ThirdEye);
        if (b.Fits() && b.IsReady(eye) && (threat.BigHitIn < 3 || threat.HitForAllIn < 3 || threat.Attackers > 0 && threat.Loss > 0))
            return new(eye, "Takes something off the next hit");
        return Choice.None;
    }
}
