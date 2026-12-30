using System.Reflection;
using TirelessCombat.Core.Jobs;
using WrathCombo.Combos.PvE;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;

namespace TirelessCombat.Simulator;

/// <summary>
/// The fixed openers that Wrath Combo has for its detailed mode, most of them from The Balance. Here our own rotation starts with one of them,
/// to see whether that is better than how it starts by itself.
/// </summary>
public static class Openers
{
    /// <summary>The burst of the others: from second 7 on for 20 seconds, and again every two minutes.</summary>
    public const double BuffedFrom = FightPlan.FirstGroupBurst, BuffedFor = 20, BuffedEvery = 120;

    /// <summary>Longer than any opener needs until the first hit.</summary>
    internal const double Countdown = 20;

    internal static WrathOpener[] Of(Played job, int level) =>
    [
        .. Entry.All[job].Old().Single.GetType().DeclaringType!.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)
            // The others are for one single fight.
            .Where(x => !x.IsAbstract && typeof(WrathOpener).IsAssignableFrom(x) && !x.Name.Contains("FRU") && !x.Name.Contains("DMU"))
            .Select(x => (WrathOpener)Activator.CreateInstance(x, true)!).Where(x => x.MinOpenerLevel <= level && level <= x.MaxOpenerLevel),
    ];

    /// <summary>Damage against one boss that lives forever.</summary>
    /// <param name="isTold">Our rotation knows when the others start.</param>
    /// <param name="buff">What the burst of the others does to every hit, 1 for nothing.</param>
    public static (double Power, World World) Run(Played job, int level, double seconds, double buff, int luck, Func<SimPlayer> player, bool isTold = false, bool countsDown = false)
    {
        var w = new World(Arena.RulesOf(job), level, luck) { IsBoss = true, HasGroup = true };
        // A fight begins with the first hit. Whoever has to cast before it does so during the countdown.
        var pull = double.PositiveInfinity;
        var done = double.NaN;
        var who = player();
        var counts = countsDown;
        var start = double.NaN;
        w.Happens = x =>
        {
            if (counts)
            {
                if (double.IsNaN(start))
                    start = x.Now;
                // The fight itself only begins after the countdown, or with a hit that came too early.
                counts = x.Damage <= 0 && x.Now < start + Countdown;
                x.InFight = !counts;
                x.PullIn = counts ? start + Countdown - x.Now : 0;
                if (!counts)
                    x.FightStart = x.Now;
            }

            if (double.IsInfinity(pull) && x.Damage > 0)
                (pull, x.FirstHit) = (x.Now, x.Now - start - Countdown);
            if (double.IsNaN(done) && x.Now >= pull + seconds)
                done = x.Damage;
            x.Weakness = x.Now >= pull + BuffedFrom && (x.Now - pull - BuffedFrom) % BuffedEvery < BuffedFor ? buff : 1;
        };
        if (isTold)
            w.Outlook = () => Outlook.Unknown with { GroupIn = w.Now < pull ? float.PositiveInfinity : w.Now - pull is var at && at < BuffedFrom ? (float)(BuffedFrom - at) : (float)(BuffedEvery - (at - BuffedFrom) % BuffedEvery) };
        Arena.Play(w, who, [[1e9]], 0, false, seconds + Countdown + 10);
        return (done / seconds, w);
    }
}

/// <summary>Follows an opener step by step, and goes on with our own rotation.</summary>
internal sealed class OpenerPlayer(Played job, WrathOpener opener) : SimPlayer
{
    /// <summary>As in Wrath Combo.</summary>
    private const double Timeout = 4;

    private readonly SimPlayer own = Arena.Own(job);
    private int step, delayed;
    private double last, delayedUntil;

    /// <summary>Where it stopped. 0 if it went to the end.</summary>
    public int StoppedAt { get; private set; }

    public string StoppedWith { get; private set; } = "";

    /// <summary>The old code asks one world for all.</summary>
    public override object Gate => typeof(Openers);

    public override void Start(World w)
    {
        this.own.Start(w);
        (this.step, this.last, this.StoppedAt, this.delayed) = (0, double.NaN, 0, -1);
    }

    /// <summary>What Wrath Combo does between the steps of an opener, because it depends on luck. Taken from BRD.cs and MNK.cs.</summary>
    private uint Between(World w, uint next)
    {
        if (!CustomComboFunctions.CanWeave())
            return 0;
        var songs = CustomComboFunctions.GetJobGauge<Dalamud.Game.ClientState.JobGauge.Types.BRDGauge>();
        return job switch
        {
            Played.Bard when w.Fact(next)!.Kind != SkillKind.Ability && w.Has(Bard.HasRagingStrikes) =>
                songs.Repertoire == 3 || songs.Repertoire == 2 && CustomComboFunctions.GetCooldownRemainingTime(Bard.EmpyrealArrow) < 2 ? Bard.PitchPerfect
                : CustomComboFunctions.ActionReady(Bard.HeartbreakShot) ? Bard.HeartbreakShot : 0,
            Played.Monk when this.step + 1 > 12 && CustomComboFunctions.ActionReady(Monk.TheForbiddenChakra) => Monk.TheForbiddenChakra,
            _ => 0,
        };
    }

    public override void Play(World w)
    {
        // The openers have their own mudras.
        if (w.Target is null && job == Played.Ninja)
            return;
        if (w.Target is null || this.StoppedAt != 0 || this.step >= opener.OpenerActions.Count)
        {
            this.own.Play(w);
            return;
        }

        Seam.World = w;
        if (double.IsNaN(this.last))
        {
            Seam.PullAt = w.Now + Openers.Countdown;
            // The simulator has no True North, and what a samurai needs is always there.
            if (job != Played.Samurai && !opener.HasCooldowns())
            {
                (this.StoppedAt, this.StoppedWith) = (1, "what it needs isn't there");
                return;
            }
        }

        // The time counts from the end of the last cast, as in Wrath Combo.
        if (double.IsNaN(this.last) || w.Now < w.CastEnd || !w.InFight)
            this.last = w.Now;
        if (this.step == 0 && w.Now < Seam.PullAt - 0.05 && opener.PrepullDelays.Count == 0)
            return;
        while (this.step < opener.OpenerActions.Count)
        {
            var skill = opener.OpenerActions[this.step]();
            if (this.delayed != this.step)
            {
                this.delayed = this.step;
                // A little early, as our own rotation does it.
                this.delayedUntil = w.Now - Core.Jobs.Countdown.Early + opener.PrepullDelays.Where(x => x.Steps.Contains(this.step + 1)).Select(x => x.HoldDelay()).DefaultIfEmpty(0).Max();
            }

            if (w.Now < this.delayedUntil)
            {
                this.last = w.Now;
                return;
            }

            // Potions aren't part of the comparison, and nobody counts down here.
            var isSkipped = w.Fact(skill) is null || opener.SkipSteps.Any(x => x.Steps.Contains(this.step + 1) && x.Condition());
            if (!isSkipped)
            {
                if (this.Between(w, skill) is not 0 and var extra && w.Use(extra, w.Target))
                {
                    this.last = w.Now;
                    return;
                }

                if (opener.AllowUpgradeSteps.Contains(this.step + 1))
                    skill = CustomComboFunctions.OriginalHook(skill);
                if (w.Use(skill, w.Target))
                {
                    this.last = w.Now;
                    this.step++;
                }
                else if (w.Now - this.last > Timeout)
                {
                    this.StoppedAt = this.step + 1;
                    this.StoppedWith = w.Fact(skill)!.Name;
                }

                return;
            }

            this.step++;
        }
    }
}
