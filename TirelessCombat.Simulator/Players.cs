using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;
using TirelessCombat.Simulator.Jobs;
using WrathCombo.Combos.PvE;
using WrathCombo.CustomComboNS;

namespace TirelessCombat.Simulator;

public enum Played
{
    Dragoon,
    Paladin,
}

/// <summary>Presses the buttons in the simulated world.</summary>
public abstract class SimPlayer
{
    public abstract void Start(World w);

    public abstract void Play(World w);
}

/// <summary>Our own rotation.</summary>
public sealed class OwnPlayer(IRotation rotation) : SimPlayer
{
    private readonly HealthWatch health = new();
    private SimBattle battle = null!;
    private double looked;

    /// <summary>Skills that were chosen although they can't be used, not even with the next turn.</summary>
    public HashSet<uint> Refused { get; } = [];

    public override void Start(World w)
    {
        this.battle = new SimBattle(w);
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

        if (!w.InFight || w.Target is null)
            return;
        if (rotation is Paladin && w.EnemyHit > 0)
        {
            var defence = Paladin.Defend(this.battle, new Threat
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

        var count = w.Alive.Count(x => x.Distance <= 5);
        var choice = rotation.Next(this.battle, count >= rotation.GroupFrom(this.battle) ? Aimed.Group : Aimed.Single);
        var target = w.Target;
        if (choice.OnOther && choice.Skill is Dragoon.ChaosThrust or Dragoon.ChaoticSpring)
            target = this.battle.Spread(choice.Skill, choice.Skill == Dragoon.ChaosThrust ? Dragoon.HasChaosThrust : Dragoon.HasChaoticSpring) ?? target;
        // A weaponskill may be chosen early. An ability has to work at once.
        if (!w.Use(choice.Skill, target) && w.Now >= w.LockEnd && w.Now >= w.CastEnd && (w.TurnLeft <= 0 || w.Fact(choice.Skill) is { Kind: SkillKind.Ability }))
            this.Refused.Add(choice.Skill);
    }
}

/// <summary>The simple mode of Wrath Combo, in its own code.</summary>
public sealed class OldPlayer(Played job) : SimPlayer
{
    /// <summary>From how many enemies on Wrath Combo uses its mode for groups, as it comes.</summary>
    private const int GroupFrom = 3;

    private CustomCombo single = null!;
    private CustomCombo group = null!;

    public override void Start(World w)
    {
        (this.single, this.group) = job switch
        {
            Played.Dragoon => ((CustomCombo)new DRG.DRG_ST_SimpleMode(), (CustomCombo)new DRG.DRG_AoE_SimpleMode()),
            _ => (new PLD.PLD_ST_SimpleMode(), new PLD.PLD_AoE_SimpleMode()),
        };
    }

    public override void Play(World w)
    {
        if (!w.InFight || w.Target is null)
            return;
        Seam.World = w;
        var needed = job == Played.Dragoon ? DRG.DoomSpike : PLD.TotalEclipse;
        var isGroup = w.Knows(needed) && w.HitBy(needed, w.Target).Count() >= GroupFrom;
        w.Use(isGroup ? this.group.Play(needed) : this.single.Play(job == Played.Dragoon ? DRG.TrueThrust : PLD.FastBlade), w.Target);
    }
}
