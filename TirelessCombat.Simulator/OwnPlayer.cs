using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;

namespace TirelessCombat.Simulator;

/// <summary>Presses the buttons in the simulated world.</summary>
public abstract class SimPlayer
{
    /// <summary>Only one of those that share it plays at a time.</summary>
    public virtual object Gate { get; } = new();

    public abstract void Start(World w);

    public abstract void Play(World w);
}

/// <summary>Our own rotation.</summary>
/// <param name="groupFrom">So many enemies are hit all at once. 0 leaves it to the rotation.</param>
public sealed class OwnPlayer(IRotation rotation, int groupFrom = 0) : SimPlayer
{
    private readonly HealthWatch health = new();
    private SimBattle battle = null!;
    private IBattle seen = null!;
    private double looked;

    /// <summary>Skills that were chosen although they can't be used, not even with the next turn.</summary>
    public HashSet<uint> Refused { get; } = [];

    public override void Start(World w)
    {
        this.battle = new SimBattle(w);
        this.seen = w.Outlook is { } next ? new PlannedBattle(this.battle, rotation, next) : this.battle;
        this.looked = 0;
    }

    public override void Play(World w)
    {
        if (w.Now - this.looked > 0.24)
        {
            this.looked = w.Now;
            this.health.Look(w.Now, w.HealthShare);
            this.battle.Lives.Look(w.Now, w.InFight ? w.Alive.Select(x => ((ulong)w.Enemies.IndexOf(x), x.Health)) : []);
        }

        if (w.InFight && w.EnemyHit > 0)
        {
            var defence = rotation.Defend(this.battle, new Threat
            {
                Health = (float)w.HealthShare,
                Loss = this.health.Loss,
                Attackers = w.Alive.Count(x => x.Distance <= 3),
                BigHitIn = w.BigHitIn > 0 && !w.BigHitIsForAll ? (float)w.BigHitIn : float.PositiveInfinity,
                HitForAllIn = w.BigHitIn > 0 && w.BigHitIsForAll ? (float)w.BigHitIn : float.PositiveInfinity,
            });
            if (!defence.IsNone && w.Use(defence.Skill, w.Target))
                return;
        }

        if (w.PullIn > 0)
        {
            if (Countdown.Next(rotation, this.seen, (float)w.PullIn) is { IsNone: false } early)
                w.Use(early.Skill, w.Target);
            return;
        }

        var count = w.Alive.Count(x => x.Distance <= 5);
        var choice = rotation.Next(this.seen, count >= (groupFrom > 0 ? groupFrom : rotation.GroupFrom(this.seen)) ? Aimed.Group : Aimed.Single);
        var target = choice.Spreads != 0 ? this.battle.Spread(choice.Skill, choice.Spreads) ?? w.Target : w.Target;
        // A weaponskill may be chosen early. An ability has to work at once.
        if (!w.Use(choice.Skill, target) && w.InFight && target is not null && w.Now >= w.LockEnd && w.Now >= w.CastEnd && (w.TurnLeft <= 0 || w.Fact(choice.Skill) is { Kind: SkillKind.Ability } && !w.Rules.TakesTurn(choice.Skill))
            // Without Lucid Dreaming mana runs out in a long fight, whatever is played.
            && (w.Level >= 14 || w.Mana >= w.ManaFor(choice.Skill)))
            this.Refused.Add(choice.Skill);
    }
}
