using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using System;
using System.Collections.Generic;
using System.Linq;
using TirelessCombat.Core.Jobs;
using WrathCombo.AutoRotation;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Services;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using GameActions = FFXIVClientStructs.FFXIV.Client.Game.ActionManager;

namespace TirelessCombat.Control;

/// <summary>Shows the real fight to the rotations.</summary>
internal sealed unsafe class LiveBattle(uint first) : IBattle
{
    /// <summary>Which enemies a skill reaches doesn't change within a picture, and is asked several times.</summary>
    private readonly Dictionary<(uint Skill, ulong Target), int> hits = [];
    private ulong frame;

    public int Level => Player.Level;

    public bool InFight => InCombat();

    public bool Knows(uint skill) => ActionLearned(skill) && GetActionLevel(skill) <= this.Level;

    public uint Now(uint skill) => OriginalHook(skill);

    public float Wait(uint skill)
    {
        var cooldown = GetCooldown(skill);
        var wait = cooldown.HasCharges ? cooldown.RemainingCharges > 0 ? 0 : cooldown.ChargeCooldownRemaining : cooldown.CooldownRemaining;
        // Weaponskills and spells wait for the next turn anyway.
        return Math.Max(0, skill.ActionAttackType() is ActionWatching.ActionAttackType.Ability ? wait : wait - this.TurnLeft);
    }

    public float WaitForAll(uint skill) => Math.Max(0, GetCooldown(skill).CooldownRemaining);

    public int Charges(uint skill) => (int)GetCooldown(skill).RemainingCharges;

    public float TurnLeft => Math.Max(0, RemainingGCD);

    public float Turn => GameActions.GetAdjustedRecastTime(FFXIVClientStructs.FFXIV.Client.Game.ActionType.Action, first) is > 0 and var time ? time / 1000f : 2.5f;

    public float Locked
    {
        get
        {
            var cast = LocalPlayer is { IsCasting: true } me ? me.TotalCastTime - me.CurrentCastTime : 0;
            return Math.Max(cast, GameActions.Instance()->AnimationLock);
        }
    }

    public int Woven => ActionWatching.WeaveActions.Count;

    public int MaxWoven => Service.Configuration.MaximumWeavesPerWindow;

    public bool HasWoven(uint skill) => HasWeavedAction(skill);

    public uint Combo => ComboTimer > 0 ? ComboAction : 0;

    public float Mine(uint status) => LocalPlayer.Status(status).RemainingTimeOrZero();

    public int Stacks(uint status) => LocalPlayer.Status(status).Stacks;

    // Reprisal doesn't add up, so it doesn't matter who used it.
    public float OnTarget(uint status) => CurrentTarget.Status(status, status == Role.HasReprisal).RemainingTimeOrZero();

    public float Count(Gauge gauge) => gauge switch
    {
        Gauge.Focus => GetJobGauge<DRGGauge>().FirstmindsFocusCount,
        Gauge.Dragon => GetJobGauge<DRGGauge>().LOTDTimer / 1000f,
        Gauge.Oath => GetJobGauge<PLDGauge>().OathGauge,
        Gauge.Beast => GetJobGauge<WARGauge>().BeastGauge,
        Gauge.Blood => GetJobGauge<DRKGauge>().Blood,
        Gauge.Darkside => GetJobGauge<DRKGauge>().DarksideTimeRemaining / 1000f,
        Gauge.DarkArts => GetJobGauge<DRKGauge>().HasDarkArts ? 1 : 0,
        Gauge.Cartridges => GetJobGauge<GNBGauge>().Ammo,
        _ => 0,
    };

    public int Mana => (int)(LocalPlayer?.CurrentMp ?? 0);

    public int ManaFor(uint skill) => GetResourceCost(skill);

    public bool HasTarget => HasBattleTarget() && !TargetIsDead();

    public bool InReach(uint skill) => InActionRange(skill) && !this.WouldPull(skill);

    public int Hits(uint skill)
    {
        if (!ActionWatching.ActionSheet.TryGetValue(skill, out var sheet) || this.WouldPull(skill))
            return 0;
        if (sheet.CastType == 1)
            return InActionRange(skill) ? 1 : 0;
        return this.Remember(skill, false, () => EnemiesInRange(skill, CurrentTarget).Count(x => !x.IsDead));
    }

    public bool IsMoving => TimeMoving > TimeSpan.Zero;

    public float FightTime => (float)CombatEngageDuration().TotalSeconds;

    public float TargetLife => CurrentTarget is { } target ? Fight.Lives.LifeOf(target.GameObjectId) : float.PositiveInfinity;

    public float FightLeft => Fight.Lives.FightLeft;

    public bool CanSpread(uint skill, uint status, float life) => this.Spread(skill, status, life) is not null;

    /// <summary>Another enemy for this skill. Only while the plugin does the choosing: whoever presses the buttons wants to hit what is selected.</summary>
    public IBattleChara? Spread(uint skill, uint status, float life) => !Fight.Presses
        ? null
        : Fight.Attackable.FirstOrDefault(x => x.GameObjectId != CurrentTarget?.GameObjectId && Fight.IsFighting(x.GameObjectId) && InActionRange(skill, x)
            && IsInLineOfSight(x) && !x.HasStatus(status) && Fight.Lives.LifeOf(x.GameObjectId) > life);

    /// <summary>Who presses the buttons may pull. The plugin only if it is allowed.</summary>
    private bool WouldPull(uint skill) =>
        Fight.Presses && ActionWatching.ActionSheet.TryGetValue(skill, out var sheet) && sheet.CastType > 1
        && this.Remember(skill, true, () => Fight.WouldPull(skill, CurrentTarget) ? 1 : 0) == 1;

    private int Remember(uint skill, bool isPull, Func<int> look)
    {
        var current = Svc.PluginInterface.UiBuilder.FrameCount;
        if (current != this.frame)
        {
            this.frame = current;
            this.hits.Clear();
        }

        // The highest bit keeps both questions apart.
        var key = (isPull ? skill | 0x80000000 : skill, CurrentTarget?.GameObjectId ?? 0);
        if (!this.hits.TryGetValue(key, out var known))
            this.hits[key] = known = look();
        return known;
    }
}
