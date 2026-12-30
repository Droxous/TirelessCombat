using TirelessCombat.Core.Jobs;

namespace TirelessCombat.Simulator;

/// <summary>What is fought. The length is what the old rotation needs for it, roughly.</summary>
/// <param name="Enemies">In each wave.</param>
/// <param name="Seconds">That a wave takes.</param>
/// <param name="Friends">What the others do, compared with the character. 0 is alone.</param>
/// <param name="Walks">Every 15 seconds the character has to walk for three of them, but stays close enough to hit.</param>
public sealed record Fight(string Name, int Enemies, double Seconds, int Waves = 1, double Friends = 0, bool Walks = false)
{
    /// <summary>Wrath Combo plays some jobs differently against a boss.</summary>
    public bool IsBoss => this.Enemies == 1 && this.Seconds >= 120;

    public static readonly Fight[] All =
    [
        new("Weak enemies, one by one", 1, 12, 5),
        new("One enemy, 45 s", 1, 45),
        new("Boss, 3 min", 1, 180, 1, 3),
        new("Boss, 7 min", 1, 420, 1, 3),
        new("Groups of 2", 2, 25, 4, 1.5),
        new("Groups of 3", 3, 25, 4, 1.5),
        new("Groups of 5", 5, 30, 4, 1.5),
        new("Boss that makes you walk, 3 min", 1, 180, 1, 3, true),
    ];
}

/// <summary>A fight in which the enemies hit back.</summary>
/// <param name="Hit">What one hit costs without any defence, as a part of all health.</param>
/// <param name="Healing">What the others heal in a second.</param>
public sealed record Pull(Fight Fight, double Hit, double Healing)
{
    public static readonly Pull[] All = [new(Fight.All[1], 0.12, 0.02), new(Fight.All[4], 0.075, 0.03), new(Fight.All[5], 0.06, 0.04), new(Fight.All[6], 0.045, 0.05)];
}

/// <param name="Time">Seconds of fighting until all are dead.</param>
/// <param name="Power">Own damage in a second of fighting.</param>
/// <param name="Idle">Seconds in which a weaponskill could have been used, but wasn't.</param>
public readonly record struct Result(double Time, double Power, double Idle, double Lowest, double Suffered, int Deaths);

/// <summary>A boss that can't be attacked for a while, or takes more damage for a while.</summary>
/// <param name="First">Seconds after the pull.</param>
/// <param name="Every">Seconds until it happens again.</param>
/// <param name="Damage">What a hit does then. 0 if it can't be attacked.</param>
public sealed record Phase(string Name, double First, double Every, double Length, double Damage)
{
    public static readonly Phase[] All =
    [
        new("Away for 10 s", 65, 75, 10, 0), new("Away for 20 s", 64, 100, 20, 0), new("Away for 40 s", 90, 130, 40, 0),
        new("Takes 50 % more for 15 s", 70, 90, 15, 1.5), new("Takes twice as much for 10 s", 128, 125, 10, 2),
    ];

    /// <summary>Moves the world to this moment of the phase.</summary>
    public void Play(World w)
    {
        var at = w.Now - w.FightStart - w.PhaseShift;
        var isOn = w.InFight && at >= this.First && (at - this.First) % this.Every < this.Length;
        if (this.Damage > 0)
        {
            w.Weakness = isOn ? this.Damage : 1;
            return;
        }

        foreach (var enemy in w.Enemies)
            enemy.IsGone = isOn;
        w.Target = isOn ? null : w.Alive.FirstOrDefault();
    }

    public Outlook Tell(World w)
    {
        if (!w.InFight)
            return Outlook.Unknown;
        var at = w.Now - w.FightStart - w.PhaseShift;
        var next = at < this.First ? this.First - at : (at - this.First) % this.Every is var over && over < this.Length ? 0 : this.Every - over;
        return this.Damage > 0 ? Outlook.Unknown with { WeakIn = (float)next } : Outlook.Unknown with { GoneIn = (float)next, GoneFor = (float)this.Length };
    }
}

/// <summary>How a fight goes. This part needs nothing of Wrath Combo, so the plugin has it too.</summary>
public static partial class Arena
{
    /// <summary>How long the way to the next enemies takes.</summary>
    private const double Way = 8;

    /// <summary>To get ready before the first enemy.</summary>
    private const double Before = 10;

    /// <summary>The health of all enemies. To hit them all at once is worth less for each.</summary>
    public static double[][] Waves(Fight fight, double strength, int luck)
    {
        var random = new Random(luck);
        var each = fight.Seconds * strength * (1 + fight.Friends) / fight.Enemies * (1 + 0.35 * (fight.Enemies - 1));
        return [.. Enumerable.Range(0, fight.Waves).Select(_ => Enumerable.Range(0, fight.Enemies).Select(_ => each * (0.85 + 0.3 * random.NextDouble())).ToArray())];
    }

    /// <summary>Plays until all are dead and gives back how long there was somebody to fight.</summary>
    public static double Play(World w, SimPlayer player, double[][] waves, double friends, bool friendsHitAll, double limit, bool walks = false)
    {
        lock (player.Gate)
            return PlayAlone(w, player, waves, friends, friendsHitAll, limit, walks);
    }

    private static double PlayAlone(World w, SimPlayer player, double[][] waves, double friends, bool friendsHitAll, double limit, bool walks = false)
    {
        // Whoever fights a tank hits it. Some of its skills count on that, for example a barrier that has to break.
        if (w.EnemyHit <= 0 && w.Fact(Role.Rampart) is not null)
            (w.EnemyHit, w.Healing) = waves[0].Length == 1 ? (0.15, 0.1) : (0.07, 0.15);
        w.IsAlone = friends <= 0 && !w.HasGroup;
        player.Start(w);
        // Nobody is there yet.
        for (var t = 0.0; t < Before; t += World.Step)
        {
            player.Play(w);
            w.Move(0, false);
        }

        var time = 0.0;
        foreach (var wave in waves)
        {
            // Stagger their hits, as in the game.
            var i = 0;
            foreach (var health in wave)
                w.Enemies.Add(new Dummy(health) { Distance = 2, NextHit = 1 + 0.4 * i++ });
            w.InFight = true;
            w.FightStart = w.Now;
            w.Turns = 0;
            while (w.Enemies.Any(x => x.IsAlive) && time < limit)
            {
                w.Happens?.Invoke(w);
                if (w.Target is not { IsAlive: true })
                    w.Target = w.Alive.MinBy(x => x.Distance);
                w.Walk(walks && (w.Now - w.FightStart) % 15 > 12);
                player.Play(w);
                w.Move(friends, friendsHitAll);
                time += World.Step;
            }

            w.InFight = false;
            w.Target = null;
            w.IsWalking = true;
            for (var t = 0.0; t < Way; t += World.Step)
            {
                player.Play(w);
                w.Move(0, false);
            }

            w.IsWalking = false;
        }

        return time;
    }
}
