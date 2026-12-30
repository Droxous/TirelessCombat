using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;
using TirelessCombat.Simulator.Jobs;
using WrathCombo.Combos.PvE;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;

namespace TirelessCombat.Simulator;

public enum Played
{
    Paladin,
    Dragoon,
}

/// <summary>What the simulator needs to play a job on both sides.</summary>
/// <param name="Old">The simple mode for one enemy, and the one for groups.</param>
internal sealed record Entry(IRotation Own, Func<JobRules> Rules, Func<(CustomCombo Single, CustomCombo Group)> Old)
{
    public static readonly Dictionary<Played, Entry> All = new()
    {
        [Played.Paladin] = new(new Paladin(), () => new PaladinRules(), () => (new PLD.PLD_ST_SimpleMode(), new PLD.PLD_AoE_SimpleMode())),
        [Played.Dragoon] = new(new Dragoon(), () => new DragoonRules(), () => (new DRG.DRG_ST_SimpleMode(), new DRG.DRG_AoE_SimpleMode())),
    };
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

        var count = w.Alive.Count(x => x.Distance <= 5);
        var choice = rotation.Next(this.battle, count >= rotation.GroupFrom(this.battle) ? Aimed.Group : Aimed.Single);
        var target = choice.Spreads != 0 ? this.battle.Spread(choice.Skill, choice.Spreads) ?? w.Target : w.Target;
        // A weaponskill may be chosen early. An ability has to work at once.
        if (!w.Use(choice.Skill, target) && w.InFight && target is not null && w.Now >= w.LockEnd && w.Now >= w.CastEnd && (w.TurnLeft <= 0 || w.Fact(choice.Skill) is { Kind: SkillKind.Ability }))
            this.Refused.Add(choice.Skill);
    }
}

/// <summary>The simple mode of Wrath Combo, in its own code.</summary>
public sealed class OldPlayer(Played job) : SimPlayer
{
    /// <summary>From how many enemies on Wrath Combo uses its mode for groups, as it comes.</summary>
    private const int GroupFrom = 3;

    private readonly uint single = Entry.All[job].Own.Buttons(Aimed.Single)[0];
    private readonly uint group = Entry.All[job].Own.Buttons(Aimed.Group)[0];
    private (CustomCombo Single, CustomCombo Group) modes;

    public override void Start(World w)
    {
        Seam.World = w;
        CustomComboFunctions.ForgetHandlers();
        this.modes = Entry.All[job].Old();
        w.Changed = CustomComboFunctions.TellHandlers;
    }

    public override void Play(World w)
    {
        Seam.World = w;
        w.Other = null;
        var button = w.Rules.Now(w, this.group);
        var isGroup = w.Knows(this.group) && w.HitBy(w.Knows(button) ? button : this.group, w.Target).Count() >= GroupFrom;
        var skill = isGroup ? this.modes.Group.Play(this.group) : this.modes.Single.Play(this.single);
        w.Use(skill, w.Other is { Enemy: { } other } instead && instead.Skill == skill ? other : w.Target);
    }
}
