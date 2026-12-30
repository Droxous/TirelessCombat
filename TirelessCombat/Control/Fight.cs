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
using TirelessCombat.Core.Jobs;
using WrathCombo.AutoRotation;
using WrathCombo.Combos.PvE;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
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

    private static readonly uint[] Stances = [PLD.Buffs.IronWill, WAR.Buffs.Defiance, DRK.Buffs.Grit, GNB.Buffs.RoyalGuard];

    private static readonly Selection Selection = new();
    private static readonly Approach Approach = new();
    private static readonly FightWatch Watch = new();

    private static Dictionary<ulong, Enemy> enemies = [];
    private static DateTime looked;
    private static bool isSafe = true;
    private static bool bossMoves;
    private static bool canWalk;
    private static bool othersWalk;
    private static uint powerKey;
    private static readonly HealthWatch MyHealth = new();
    private static readonly Dictionary<ulong, HealthWatch> TheirHealth = [];

    /// <summary>They come from the faerie, not from the character.</summary>
    private static readonly uint[] FromPets = [Scholar.HasWhisperingDawn, Scholar.HasFeyIllumination, Scholar.HasFeyUnion, Scholar.HasSeraphicVeil];

    /// <summary>How long everybody will live.</summary>
    public static LifeWatch Lives { get; } = new();

    /// <summary>What the character has to expect.</summary>
    public static Threat Threat { get; private set; } = new() { Health = 1, BigHitIn = float.PositiveInfinity, HitForAllIn = float.PositiveInfinity };

    /// <summary>The group, and the people of the story who are attacked.</summary>
    public static IReadOnlyList<Ally> Allies { get; private set; } = [];

    public static bool HasHealer { get; private set; }

    public static bool HasDead { get; private set; }

    /// <summary>Everybody whom the character can heal from where it stands.</summary>
    public static Ward Ward
    {
        get
        {
            // It holds on to the game's own characters, so it must not live longer than one frame.
            var frame = Svc.PluginInterface.UiBuilder.FrameCount;
            if (field is null || wardOf != frame)
                (field, wardOf) = (LookAtAll(), frame);
            return field;
        }
    }

    private static ulong wardOf;

    private static Ward LookAtAll()
    {
        var me = Player.Object!;
        var settings = AutoRotationController.cfg.HealerSettings;
        // The boss plugin knows more and earlier, but signs and casts of the enemies can be seen without it.
        var bigHitAt = settings.HandleTankbusters && TryGetTankBusterTarget(out var target) ? target : null;
        var isForAll = settings.HandleRaidwides && GroupDamageIncoming(4f);
        return new Ward([.. Allies.Select(x => ((ulong?)x.Id).GetObject()).OfType<IBattleChara>().Prepend(me)
            .Where(x => x.GameObjectId == me.GameObjectId || !x.IsDead && x.IsTargetable && IsInRange(x, 30) && IsInLineOfSight(x))
            .Where(x => x.MaxHp > 0 && !StatusCache.HasStatusInCacheList(StatusCache.DoNotHealStatuses, x)).Select(PatientOf)])
        {
            HitForAllIn = !settings.HandleRaidwides ? float.PositiveInfinity : isForAll ? Math.Min(Threat.HitForAllIn, 3) : Threat.HitForAllIn,
            BigHitIn = !settings.HandleTankbusters ? float.PositiveInfinity : bigHitAt is not null ? Math.Min(Threat.BigHitIn, 3) : Threat.BigHitIn,
            BigHitAt = bigHitAt?.GameObjectId ?? 0,
            HasDead = HasDead,
            IsWeak = Notes.IsWeak,
        };
    }

    public static Patient PatientOf(IBattleChara who)
    {
        var isMe = who.GameObjectId == Player.Object!.GameObjectId;
        var isTank = who.GetRole() == CombatRole.Tank;
        var strength = Healing.UsualStrength(Player.Level);
        return new Patient(who.GameObjectId, GetTargetHPPercent(who, forceUsePending: true) / 100, isMe ? MyHealth.Loss : TheirHealth.GetValueOrDefault(who.GameObjectId)?.Loss ?? 0, who.ShieldPercentage / 100f,
            isTank ? strength * Healing.TankShare : strength, isTank, isMe, isMe || IsInRange(who, 18), status => LiveBattle.LeftOf(who.Status(status, FromPets.Contains(status))));
    }

    public static bool OtherTankHasStance { get; private set; }

    public static bool InDuty { get; private set; }

    /// <summary>The plugin presses the buttons itself.</summary>
    public static bool Presses { get; private set; }

    public static TargetRules Rules { get; private set; } = new();

    public static TargetChoice Choice { get; private set; }

    public static Walk Walk => Approach.State;

    public static FightState State => Watch.State;

    public static int FightsEnded => Watch.Ended;

    public static TimeSpan Length => Watch.Length;

    public static IBattleChara? Target => Choice.Id.GetObject() as IBattleChara;

    /// <summary>An ally in a story fight is attacked. That is reason enough to join in.</summary>
    public static bool AlliesNeedHelp { get; private set; }

    /// <summary>Seconds until the countdown of the group ends. Null if nobody counts, or if no enemy is selected.</summary>
    public static float? PullIn { get; private set; }

    private static readonly PullClock Pull = new();

    /// <summary>To be called with every frame, so that the first hit comes in time.</summary>
    private static void LookAtCountdown()
    {
        var left = Pull.Look(Environment.TickCount64 / 1000.0, CountdownActive ? CountdownRemaining : null, InCombat());
        // Only the player says whom to attack, or whether to attack at all.
        PullIn = Service.Configuration.RotationConfig.StartsWithCountdown && Svc.Targets.Target is IBattleChara { IsDead: false } enemy && enemy.IsHostile() ? left : null;
    }

    /// <summary>Everything that may be attacked now.</summary>
    public static IEnumerable<IBattleChara> Attackable =>
        enemies.Values.Where(x => TargetPicker.MayAttack(x, Rules)).Select(x => ((ulong?)x.Id).GetObject()).OfType<IBattleChara>().Where(x => !x.IsDead);

    /// <summary>To be called with every frame while the player is there.</summary>
    public static void Update(AutoRotationConfigIPCWrapper settings, bool presses)
    {
        var now = DateTime.Now;
        Selection.Update(Svc.Targets.Target?.GameObjectId);
        LookAtCountdown();
        // A dead target is noticed at once, everything else with the next look.
        var lostTarget = Choice.Id is not null && Target is null or { IsDead: true } or { IsTargetable: false };
        if (now - looked < Every && now >= looked && !lostTarget)
            return;
        looked = now;
        Presses = presses;

        Look(settings);
        Measure();
        Choice = TargetPicker.Pick(enemies.Values, Rules);
        if (presses)
            Select(settings);
        Move(settings, presses, now);
        Notice(now);
        Notes.Look();
        Foresee();
        Trouble = SelfCheck.Explain(CheckNow(settings));
    }

    public static void Stop()
    {
        Presses = false;
        PullIn = null;
        Pull.Forget();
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

    /// <summary>It already fights with the player, the group or an ally.</summary>
    public static bool IsFighting(ulong enemy) => enemies.TryGetValue(enemy, out var known) && known.IsFighting;

    /// <summary>A skill that hits several enemies would also hit one that doesn't fight yet, and that isn't allowed.</summary>
    public static bool WouldPull(uint skill, IGameObject? target) =>
        EnemiesInRange(skill, target).Any(x => enemies.TryGetValue(x.GameObjectId, out var enemy) &&
            (enemy.IsSpared || !Rules.MayPull && !enemy.IsFighting && enemy.Id != Rules.Chosen && !IsDummy(x)));

    /// <summary>Kinds that another plugin wants to be weakened only, and the percent of health at which it stops.</summary>
    public static Dictionary<uint, int> SparedByOthers { get; } = [];

    /// <summary>The target should stay alive, so nothing may go on hurting it later.</summary>
    public static bool IsSparing => Choice.Id is { } id && enemies.TryGetValue(id, out var enemy) && enemy.SpareAt > 0;

    public static Aim AimOf(ulong enemy) => enemies.TryGetValue(enemy, out var known) ? known.Aim : Aim.Nobody;

    /// <summary>The kind and the full health of everything that hits this one.</summary>
    public static IReadOnlyCollection<(uint, double)> AttackersOf(ulong who) =>
        [.. enemies.Values.Where(x => x.IsFighting && (((ulong?)x.Id).GetObject() as IBattleChara)?.TargetObjectId == who).Select(x => (x.Kind, (double)x.MaxHealth))];

    /// <summary>What is known about the next moments. The rotations plan with it.</summary>
    public static Outlook Outlook { get; private set; } = Outlook.Unknown;

    /// <summary>Whether the group can survive the closest enemies that don't fight yet, together with those that do.</summary>
    public static PullEstimate NextPull { get; private set; }

    /// <summary>How many enemies this counts.</summary>
    public static int NextPullSize { get; private set; }

    /// <summary>Why nothing happens. Null if everything is as it should be.</summary>
    public static string? Trouble { get; private set; }

    /// <summary>Whether a skill for the way to the enemy is worth a turn.</summary>
    public static bool IsFillerWorthIt(IGameObject target, float turn) =>
        RangedFiller.IsWorthIt(Approach.State == Walk.Walks || IsMoving(), GetTargetDistance(target), Rules.Reach, turn);

    private static void Look(AutoRotationConfigIPCWrapper settings)
    {
        var me = Player.Object!;
        var role = RoleOf(Player.Job, me);
        // Many spells of a Blue Mage only reach what is close, but some reach far if nobody can walk there.
        var reach = role is FightRole.Tank or FightRole.Melee ? 3f + Service.Configuration.MeleeOffset : Player.Job is Job.BLU && settings.WalksToEnemies && Walker.CanWalk ? 5f : 25f;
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
                SpareAt = (SparedByOthers.TryGetValue(chara.BaseId, out var spared) ? spared : Service.Configuration.RotationConfig.Spared.GetValueOrDefault(chara.BaseId)) / 100f,
            };
        }

        enemies = found;
        InDuty = inDuty;
        HasHealer = party.Any(x => !x.IsDead && x.GetRole() == CombatRole.Healer);
        HasDead = party.Any(x => x.IsDead);
        OtherTankHasStance = party.Any(x => !x.IsDead && Stances.Any(stance => x.HasStatus(stance, true)));
        Allies = AlliesOf(party, found, me);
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
            MayPull = !settings.DPSSettings.OnlyAttackInCombat && settings.DPSRotationMode != DPSRotationMode.Manual && !IsPullTooBig(),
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

    private static Ally[] AlliesOf(IBattleChara[] party, Dictionary<ulong, Enemy> found, IBattleChara me)
    {
        // Whoever is attacked and isn't an enemy belongs to us, also when it is somebody of the story outside of the group.
        var attacked = found.Values.Where(x => x is { IsFighting: true, Aim: Aim.Friend or Aim.Tank })
            .Select(x => (((ulong?)x.Id).GetObject() as IBattleChara)?.TargetObject).OfType<IBattleChara>().Where(x => x.GameObjectId != me.GameObjectId)
            .DistinctBy(x => x.GameObjectId).ToDictionary(x => x.GameObjectId);
        return [.. party.Concat(attacked.Values).DistinctBy(x => x.GameObjectId).Where(x => !x.IsDead && x.MaxHp > 0)
            .Select(x => new Ally(x.GameObjectId, (float)x.CurrentHp / x.MaxHp, attacked.ContainsKey(x.GameObjectId)))];
    }

    /// <summary>How fast everybody loses health.</summary>
    private static void Measure()
    {
        var at = Environment.TickCount64 / 1000.0;
        var me = Player.Object!;
        MyHealth.Look(at, me.MaxHp == 0 ? 1 : (double)me.CurrentHp / me.MaxHp);
        foreach (var ally in Allies)
        {
            if (!TheirHealth.TryGetValue(ally.Id, out var watch))
                TheirHealth[ally.Id] = watch = new HealthWatch();
            watch.Look(at, ally.Health);
        }

        foreach (var gone in TheirHealth.Keys.Where(x => Allies.All(y => y.Id != x)).ToArray())
            TheirHealth.Remove(gone);
        var hasBoss = Guard.Boss == Partnership.Agreed;
        var bigHit = hasBoss ? BossCalls.BigHitIn : float.PositiveInfinity;
        var hitForAll = hasBoss ? BossCalls.HitForAllIn : float.PositiveInfinity;
        // Without Tireless Boss only what can be seen in the game.
        if (bigHit > 3 && HasIncomingTankBusterEffect())
            bigHit = 2;
        if (hitForAll > 3 && GroupDamageIncoming())
            hitForAll = 2;
        Threat = new Threat
        {
            Health = me.MaxHp == 0 ? 1 : (float)me.CurrentHp / me.MaxHp,
            Loss = MyHealth.Loss,
            Attackers = enemies.Values.Count(x => x is { IsFighting: true, Aim: Aim.Me }),
            BigHitIn = bigHit,
            HitForAllIn = hitForAll,
            IsWeak = Notes.IsWeak,
        };

        // How strong the group is depends on who is there.
        var key = (uint)Player.Job * 10000 + (uint)Player.Level / 10 * 100 + (uint)Math.Min(Allies.Count, 99);
        var usual = Service.Configuration.RotationConfig.UsualPower;
        if (key != powerKey && Watch.State != FightState.Fighting)
        {
            powerKey = key;
            Lives.Usual = usual.GetValueOrDefault(key);
        }

        var before = Lives.Usual;
        // A training dummy doesn't die.
        Lives.Look(at, enemies.Values.Where(x => x.IsFighting && x.Aim is Aim.Me or Aim.Tank or Aim.Friend && ((ulong?)x.Id).GetObject() is { } enemy && !IsDummy(enemy)).Select(x => (x.Id, (double)x.Health)),
            // Many enemies only leave for a while, and that isn't our work.
            x => ((ulong?)x).GetObject() is IBattleChara { IsDead: true } or IBattleChara { CurrentHp: 0 });
        if (Lives.Usual == before)
            return;
        usual[powerKey] = Lives.Usual;
        Service.Configuration.Save();
    }

    /// <summary>Only while a fight goes on. Whether to begin one is up to the player, or to the plugin that leads.</summary>
    private static bool IsPullTooBig() =>
        Service.Configuration.RotationConfig.ChecksPulls && Watch.State == FightState.Fighting && (NextPull.Verdict == PullVerdict.Dangerous || Notes.IsWeak);

    private static void Foresee()
    {
        var (goneIn, backIn) = Guard.Boss == Partnership.Agreed ? BossCalls.NextBreak : (float.PositiveInfinity, float.PositiveInfinity);
        var next = Outlook.Unknown with { GroupIn = Notes.GroupBurstIn, WeakIn = Guard.Boss == Partnership.Agreed ? BossCalls.WeakIn : float.PositiveInfinity };
        if (goneIn < 600)
            next = next with { GoneIn = goneIn, GoneFor = backIn > goneIn && backIn < 600 ? backIn - goneIn : 0 };
        else if (Notes.NextAway() is { } away)
            next = next with { GoneIn = away.In, GoneFor = away.Length };
        Outlook = IsSparing ? next with { GoneIn = Math.Min(next.GoneIn, 4) } : next;

        // The closest that doesn't fight yet, and all that stand around it.
        var idle = enemies.Values.Where(x => !x.IsFighting && x is { Sign: >= 0, IsSpared: false } && !Rules.Never.Contains(x.Kind)).OrderBy(x => x.Distance).ToArray();
        var first = idle.Length > 0 ? ((ulong?)idle[0].Id).GetObject() : null;
        var fighting = enemies.Values.Where(x => x.IsFighting && x.Aim is Aim.Me or Aim.Tank or Aim.Friend);
        var pull = first is null || IsDummy(first) ? [] : idle.Where(x => ((ulong?)x.Id).GetObject() is { } it && System.Numerics.Vector3.Distance(it.Position, first.Position) < 12).Concat(fighting)
            .Select(x => (x.Kind, (double)x.Health)).ToArray();
        NextPullSize = pull.Length;
        var me = Player.Object!;
        var front = Rules.Role == FightRole.Tank ? me : GetPartyMembers().Select(x => x.BattleChara).OfType<IBattleChara>().FirstOrDefault(x => !x.IsDead && x.GetRole() == CombatRole.Tank) ?? me;
        var name = front.GameObjectId == me.GameObjectId ? Player.Job.Shorthand() : "other";
        NextPull = PullCheck.Look(Notes.Learned, name, pull, front.CurrentHp, front.MaxHp, Lives.Usual, Notes.Learned.Places.GetValueOrDefault(Notes.Place)?.Heals ?? 0);
    }

    private static CheckInput CheckNow(AutoRotationConfigIPCWrapper settings) => new()
    {
        Hold = Guard.Check(P.IPC.GetAutoRotationState()),
        Rival = Guard.Rival?.Name,
        IsDead = Player.IsDead,
        IsMounted = Player.Mounted,
        IsOccupied = IsOccupied(),
        IsPaused = AutoRotationController.Paused,
        HasPenalty = settings.DPSSettings.UnTargetAndDisableForPenalty && PlayerHasActionPenalty(true),
        HasFeatures = P.IPC.IsCurrentJobAutoRotationReady(),
        InCombat = InCombat(),
        WaitsForFight = settings.InCombatOnly && !AlliesNeedHelp && PullIn is null,
        NeedsSelection = settings.DPSRotationMode == DPSRotationMode.Manual && Svc.Targets.Target is null,
        HasTarget = Target is not null,
        NotFighting = enemies.Values.Count(x => !x.IsFighting),
        OnNeverList = enemies.Values.Count(x => Rules.Never.Contains(x.Kind)),
        Spared = enemies.Values.Count(x => x.IsSpared),
        BehindWalls = enemies.Values.Count(x => x.IsFighting && ((ulong?)x.Id).GetObject() is { } it && !IsInLineOfSight(it)),
        Invincible = enemies.Values.Count(x => x.IsFighting && ((ulong?)x.Id).GetObject() is IBattleChara { IsInvincible: true }),
        InReach = Target is not { } target || GetTargetDistance(target) <= Rules.Reach,
        Walk = Approach.State,
        IsHeldByBoss = Guard.Boss == Partnership.Agreed && BossCalls.IsInDanger && ActionWatching.TimeSinceLastAction.TotalSeconds > 1.5,
        HasSkill = Environment.TickCount64 - AutoRotationController.Suggestion.At < 1000,
        Quiet = ActionWatching.TimeSinceLastAction.TotalSeconds,
    };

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
        _ when job is Job.BLU => BLU.HasTankMimicry ? FightRole.Tank : BLU.HasHealerMimicry ? FightRole.Healer : FightRole.Ranged,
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
            // A channel ends with the first step too.
            IsCasting = Player.Object!.IsCasting || Player.Job is Job.BLU && OwnRotation.IsPlaying && OwnRotation.Current!.IsBusy(OwnRotation.Battle),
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
        Notes.End();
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
