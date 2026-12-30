using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.ExcelServices;
using ECommons.GameFunctions;
using ECommons.GameHelpers;
using ECommons.Logging;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using TirelessCombat.Core;
using WrathCombo.AutoRotation;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Extensions;
using WrathCombo.Services;
using WrathCombo.Services.IPC;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

namespace TirelessCombat.Control;

/// <summary>Reads the fight from the game, and lets the logic in TirelessCombat.Core decide whom to attack and where to go.</summary>
internal static unsafe class Fight
{
    /// <summary>Often enough to react at once, and cheap enough for many enemies.</summary>
    private static readonly TimeSpan Every = TimeSpan.FromMilliseconds(100);

    /// <summary>The sign of the game at each place of its list: attack 1 to 5, bind 1 to 3, ignore 1 and 2, four shapes, attack 6 to 8.</summary>
    private static readonly int[] Signs = [1, 2, 3, 4, 5, 0, 0, 0, -1, -1, 0, 0, 0, 0, 6, 7, 8];

    private static readonly Selection Selection = new();
    private static readonly Approach Approach = new();
    private static readonly FightWatch Watch = new();

    private static Dictionary<ulong, Enemy> enemies = [];
    private static DateTime looked;
    private static bool isSafe = true;
    private static bool bossMoves;
    private static bool canWalk;
    private static bool othersWalk;

    public static TargetRules Rules { get; private set; } = new();

    public static TargetChoice Choice { get; private set; }

    public static Walk Walk => Approach.State;

    public static FightState State => Watch.State;

    public static int FightsEnded => Watch.Ended;

    public static TimeSpan Length => Watch.Length;

    public static IBattleChara? Target => Choice.Id.GetObject() as IBattleChara;

    /// <summary>An ally in a story fight is attacked. That is reason enough to join in.</summary>
    public static bool AlliesNeedHelp { get; private set; }

    /// <summary>Everything that may be attacked now.</summary>
    public static IEnumerable<IBattleChara> Attackable =>
        enemies.Values.Where(x => TargetPicker.MayAttack(x, Rules)).Select(x => ((ulong?)x.Id).GetObject()).OfType<IBattleChara>().Where(x => !x.IsDead);

    /// <summary>To be called with every frame while the player is there.</summary>
    public static void Update(AutoRotationConfigIPCWrapper settings, bool presses)
    {
        var now = DateTime.Now;
        Selection.Update(Svc.Targets.Target?.GameObjectId);
        // A dead target is noticed at once, everything else with the next look.
        var lostTarget = Choice.Id is not null && Target is null or { IsDead: true } or { IsTargetable: false };
        if (now - looked < Every && now >= looked && !lostTarget)
            return;
        looked = now;

        Look(settings);
        Choice = TargetPicker.Pick(enemies.Values, Rules);
        if (presses)
            Select(settings);
        Move(settings, presses, now);
        Notice(now);
    }

    public static void Stop()
    {
        Walker.Stop();
        Choice = TargetChoice.None;
        enemies = [];
    }

    /// <summary>Another place: all that was known is gone.</summary>
    public static void Leave()
    {
        Stop();
        if (Watch.Leave())
            Tell();
    }

    /// <summary>To be used instead of setting the target of the game, so that it isn't taken for a choice of the player.</summary>
    public static void Select(IGameObject? target)
    {
        if (target is null || Svc.Targets.Target?.GameObjectId == target.GameObjectId)
            return;
        Selection.SetHere(target.GameObjectId);
        Svc.Targets.Target = target;
    }

    /// <summary>A skill that hits several enemies would also hit one that doesn't fight yet, and that isn't allowed.</summary>
    public static bool WouldPull(uint skill, IGameObject? target) =>
        !Rules.MayPull && EnemiesInRange(skill, target).Any(x =>
            enemies.TryGetValue(x.GameObjectId, out var enemy) && !enemy.IsFighting && enemy.Id != Rules.Chosen && !IsDummy(x));

    /// <summary>Whether a skill for the way to the enemy is worth a turn.</summary>
    public static bool IsFillerWorthIt(IGameObject target, float turn) =>
        RangedFiller.IsWorthIt(Approach.State == Walk.Walks || IsMoving(), GetTargetDistance(target), Rules.Reach, turn);

    private static void Look(AutoRotationConfigIPCWrapper settings)
    {
        var me = Player.Object!;
        var role = RoleOf(Player.Job, me);
        var reach = role is FightRole.Tank or FightRole.Melee ? 3f + Service.Configuration.MeleeOffset : 25f;
        var party = GetPartyMembers().Select(x => x.BattleChara).OfType<IBattleChara>().Where(x => x.GameObjectId != me.GameObjectId).ToArray();
        var tank = party.FirstOrDefault(x => !x.IsDead && x.GetRole() == CombatRole.Tank);
        var friends = party.Select(x => x.GameObjectId).ToHashSet();
        var inDuty = Svc.Condition[ConditionFlag.BoundByDuty] || Svc.Condition[ConditionFlag.BoundByDuty56] || Svc.Condition[ConditionFlag.BoundByDuty95];
        var inFate = InFATE();
        var isBoss = InBossEncounter() && settings.DPSSettings.IgnoreRangeInBoss;
        var limit = isBoss ? 50f : settings.DPSSettings.MaxDistance;
        var hating = EnmityEnemies ?? [];

        canWalk = settings.WalksToEnemies && Walker.CanWalk;
        othersWalk = Walker.IsUsedByOthers;
        bossMoves = BossCalls.MovesAlone;
        isSafe = !BossCalls.IsInDanger;

        Dictionary<ulong, Enemy> found = [];
        foreach (var chara in Svc.Objects.OfType<IBattleChara>())
        {
            if (chara.IsDead || chara.CurrentHp == 0 || !chara.IsTargetable || !chara.IsHostile() || !IsInRange(chara, limit))
                continue;
            var aim = AimOf(chara, me, friends, tank, inDuty);
            var inSight = IsInLineOfSight(chara);
            var distance = GetTargetDistance(chara);
            found[chara.GameObjectId] = new Enemy(chara.GameObjectId)
            {
                Kind = chara.BaseId,
                // Around a corner: as good as out of reach.
                Distance = inSight ? distance : Math.Max(distance, reach + 10),
                Health = chara.CurrentHp,
                MaxHealth = chara.MaxHp,
                CanBeHit = (inSight || canWalk || bossMoves) && !chara.IsInvincible,
                IsFighting = chara.Struct()->InCombat &&
                             (inDuty || hating.ContainsKey(chara.EntityId) || aim is Aim.Me or Aim.Tank or Aim.Friend || inFate && chara.Struct()->FateId != 0),
                Aim = aim,
                IsForQuest = IsQuestMob(chara),
                IsForFate = inFate && chara.Struct()->FateId != 0,
                HuntOrder = GetTreasureHuntOrder(chara),
                Sign = SignOf(chara.GameObjectId),
                Urgency = BossCalls.UrgencyOf(chara.GameObjectId),
            };
        }

        enemies = found;
        AlliesNeedHelp = inDuty && party.Length == 0 && found.Values.Any(x => x is { IsFighting: true, Aim: Aim.Friend });
        var selected = Svc.Targets.Target;
        var demanded = BossCalls.DemandedTarget;
        Rules = new TargetRules
        {
            Mode = settings.DPSRotationMode,
            Role = role,
            Reach = reach,
            First = Service.Configuration.FirstNPCs.Keys,
            Never = Service.Configuration.IgnoredNPCs.Keys,
            MayPull = !settings.DPSSettings.OnlyAttackInCombat && settings.DPSRotationMode != DPSRotationMode.Manual,
            PrefersNew = settings.DPSSettings.PreferNonCombat,
            QuestFirst = settings.DPSSettings.QuestPriority,
            FateFirst = settings.DPSSettings.FATEPriority,
            HuntFirst = settings.DPSSettings.TreasureHuntPriority,
            // While somebody else leads, everything that is selected counts as chosen.
            Chosen = settings.DPSRotationMode == DPSRotationMode.Manual && Choice.Reason != TargetReason.FightsBack ? selected?.GameObjectId : Selection.Chosen,
            HasSelection = selected is IBattleChara { IsDead: false } && (Selection.Chosen is not null || Choice.Reason != TargetReason.FightsBack),
            Current = Choice.Id,
            Demanded = demanded == 0 ? null : demanded,
            TargetOfTank = tank?.TargetObjectId,
            HasTank = tank is not null,
            CanWalk = canWalk || bossMoves,
            FightsBack = settings.FightsBack,
        };
    }

    private static Aim AimOf(IBattleChara enemy, IBattleChara me, HashSet<ulong> friends, IBattleChara? tank, bool inDuty)
    {
        var id = enemy.TargetObjectId;
        if (id is 0 or 0xE0000000)
            return Aim.Nobody;
        if (id == me.GameObjectId)
            return Aim.Me;
        if (id == tank?.GameObjectId)
            return Aim.Tank;
        if (friends.Contains(id))
            return Aim.Friend;
        // The people who fight along in the story aren't in the group.
        return enemy.TargetObject switch
        {
            IBattleNpc npc when npc.OwnerId == me.EntityId => Aim.Me,
            IBattleNpc npc when inDuty && !npc.IsHostile() => Aim.Friend,
            _ => Aim.Stranger,
        };
    }

    private static int SignOf(ulong id)
    {
        var markers = MarkingController.Instance()->Markers;
        for (var i = 0; i < Signs.Length && i < markers.Length; i++)
        {
            if ((ulong)markers[i] == id)
                return Signs[i];
        }

        return 0;
    }

    private static FightRole RoleOf(Job job, IBattleChara me) => me.GetRole() switch
    {
        CombatRole.Tank => FightRole.Tank,
        CombatRole.Healer => FightRole.Healer,
        _ => job is Job.PGL or Job.MNK or Job.LNC or Job.DRG or Job.ROG or Job.NIN or Job.SAM or Job.RPR or Job.VPR or Job.BST ? FightRole.Melee : FightRole.Ranged,
    };

    private static bool IsDummy(IGameObject x) => x is IBattleChara { NameId: 541 };

    /// <summary>What is attacked is also selected, so that the player sees it and Tireless Boss walks there.</summary>
    private static void Select(AutoRotationConfigIPCWrapper settings)
    {
        if (Target is not { } target || Choice.Reason == TargetReason.Chosen)
            return;
        var isOwnRule = settings.DPSRotationMode == DPSRotationMode.Smart || Choice.Reason == TargetReason.FightsBack;
        if (!isOwnRule && !settings.DPSSettings.DPSAlwaysHardTarget && Guard.Boss != Partnership.Agreed)
            return;
        // Before a fight nothing is selected, and a friend whom the player has selected stays selected.
        if (!InCombat() && !AlliesNeedHelp && settings.InCombatOnly)
            return;
        if (Selection.Chosen is not null && Svc.Targets.Target is IBattleChara { IsDead: false } selected && !selected.IsHostile())
            return;
        Select(target);
    }

    private static void Move(AutoRotationConfigIPCWrapper settings, bool presses, DateTime now)
    {
        var target = Target;
        var mayFight = InCombat() || AlliesNeedHelp || !settings.InCombatOnly && Choice.Reason != TargetReason.Nothing;
        var state = Approach.Update(new ApproachInput
        {
            IsWanted = presses && settings.WalksToEnemies && mayFight && target is not null && !Svc.Condition[ConditionFlag.Mounted],
            Target = target?.GameObjectId,
            Distance = target is null ? 0 : GetTargetDistance(target),
            Reach = Rules.Reach,
            InSight = target is null || IsInLineOfSight(target),
            IsMoving = IsMoving(),
            IsCasting = Player.Object!.IsCasting,
            BossPluginMoves = bossMoves,
            HasBossPlugin = Guard.Boss == Partnership.Agreed,
            OthersWalk = othersWalk,
            IsSafe = isSafe,
            CanWalk = canWalk,
        }, now);

        if (state == Walk.Walks && target is not null)
            Walker.WalkTo(target.GameObjectId, Rules.Reach - Approach.Margin + target.HitboxRadius + Player.Object.HitboxRadius);
        else
            Walker.Stop();
    }

    private static void Notice(DateTime now)
    {
        var fighting = enemies.Values.Where(x => x.IsFighting && x.Aim is Aim.Me or Aim.Tank or Aim.Friend).Select(x => x.Id).ToArray();
        var isOver = Watch.Update(new FightInput
        {
            InCombat = InCombat(),
            IsDead = Player.IsDead,
            Enemies = fighting,
            IsAlive = x => ((ulong?)x).GetObject() is IBattleChara { IsDead: false, CurrentHp: > 0 },
        }, now);
        if (isOver)
            Tell();
    }

    private static void Tell()
    {
        PluginLog.Debug($"Fight over after {Watch.Length.TotalSeconds:0} s: {Watch.State}");
        try
        {
            Svc.PluginInterface.GetIpcProvider<int, float, object>("TirelessCombat.FightOver").SendMessage((int)Watch.State, (float)Watch.Length.TotalSeconds);
        }
        catch (Exception e)
        {
            // Somebody who listens has failed. That is their problem.
            PluginLog.Verbose($"FightOver: {e.Message}");
        }
    }

    /// <summary>Tells Tireless Boss which side of the enemy the next attack wants.</summary>
    public static void TellSide()
    {
        if (Guard.Boss != Partnership.Agreed)
            return;
        var hint = UpcomingPositionalHintService.Current;
        var side = hint.Direction switch { PositionalDirection.Flank => 1, PositionalDirection.Rear => 2, _ => 0 };
        BossCalls.SetSide(BossPartner.Owner, side, hint.GcdsUntil <= 1);
    }
}
