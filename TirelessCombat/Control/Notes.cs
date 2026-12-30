using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.GameHelpers;
using ECommons.Logging;
using Lumina.Excel.Sheets;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;
using TirelessCombat.UI;
using WrathCombo.AutoRotation;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Services;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

namespace TirelessCombat.Control;

/// <summary>Writes the fights down: a report for the player, and what the plugin learns for the next ones. All of it stays on this computer.</summary>
internal static class Notes
{
    /// <summary>So many reports are kept until the plugin is closed.</summary>
    private const int Most = 20;

    /// <summary>A shorter fight has nothing to tell.</summary>
    private const double ShortFight = 10;

    /// <summary>What others give to everybody in their burst: Battle Litany, Brotherhood, Arcane Circle, Embolden, Searing Light, Starry Muse, Technical Finish, Battle Voice, Radiant Finale, Divination.</summary>
    private static readonly uint[] GroupBuffs = [786, 1185, 2599, 1297, 2703, 3685, 1822, 141, 2964, 1878];

    private static readonly FightRecorder Recorder = new();
    private static readonly HitWatch Hits = new();
    private static readonly GroupBurst Others = new();
    private static readonly List<FightReport> All = [];
   
    private static ulong front;
    private static bool wasFighting;
    private static int deaths;

    // The boss of this fight, and how often it was away.
    private static (ulong Id, uint Kind) boss;
    private static int timesAway;
    private static (double At, double Health)? away;
    private static double pulledAt;

    private static double Clock => Environment.TickCount64 / 1000.0;

    private static string FilePath => Path.Combine(Svc.PluginInterface.GetPluginConfigDirectory(), "learned.json");

    /// <summary>The newest first.</summary>
    public static IReadOnlyList<FightReport> Reports => All;

    public static Learned Learned { get; private set; } = new();

    /// <summary>Who stands in front of the enemies: the character, or the tank of the group.</summary>
    public static string Front { get; private set; } = "";

    public static string Place => $"{Svc.ClientState.TerritoryType}/{(HasPlayers ? "players" : Fight.Allies.Count > 0 ? "allies" : "alone")}";

    public static bool HasPlayers => GetPartyMembers().Any(x => x.BattleChara is IPlayerCharacter other && other.GameObjectId != Player.Object?.GameObjectId);

    /// <summary>The group had a hard time here lately, or the player wants it to be careful.</summary>
    public static bool IsWeak => Service.Configuration.RotationConfig.Care switch
    {
        CareMode.Always => true,
        CareMode.Never => false,
        _ => Learned.IsWeak(Place),
    };

    /// <summary>Seconds until the others of the group make everybody stronger.</summary>
    public static float GroupBurstIn => Others.In(Clock);

    public static void Start()
    {
        try
        {
            Learned = Learned.Load(File.Exists(FilePath) ? File.ReadAllText(FilePath) : null);
        }
        catch (IOException e)
        {
            PluginLog.Warning($"What was learned can't be read: {e.Message}");
        }
    }

    public static void Forget()
    {
        Learned = new();
        Service.Configuration.RotationConfig.UsualPower.Clear();
        Service.Configuration.Save();
        Save();
    }

    /// <summary>To be called with every look at the fight.</summary>
    public static void Look()
    {
        var isFighting = Fight.State == FightState.Fighting;
        if (isFighting && !wasFighting)
            Begin();
        wasFighting = isFighting;
        if (!isFighting || Player.Object is not { } me)
            return;

        var now = Clock;
        var party = GetPartyMembers().Select(x => x.BattleChara).OfType<IBattleChara>().Where(x => x.GameObjectId != me.GameObjectId).ToArray();
        Others.Look(now, party.Length > 0 && me.StatusList.Any(x => GroupBuffs.Contains(x.StatusId) && x.SourceId != me.EntityId));
        LookAtFront(now, me, party);
        LookAtBoss(now, party);

        var rotation = OwnRotation.Current;
        var canAsk = OwnRotation.IsPlaying && rotation is not null;
        var b = canAsk ? OwnRotation.Battle : null;
        var isHeld = Fight.Presses && Guard.Boss == Partnership.Agreed && BossCalls.IsInDanger;
        var hasEnemy = Fight.Target is not null || CurrentTarget is IBattleChara { IsDead: false } selected && selected.IsHostile();
        Recorder.Look(new Moment
        {
            At = now,
            IsAlive = !me.IsDead,
            HasEnemy = hasEnemy && !IsOccupied(),
            InReach = b is null || CurrentTarget is null || rotation!.Buttons(Aimed.Single).Concat(rotation.Buttons(Aimed.Group)).Any(x => InActionRange(x)),
            IsBusy = me.IsCasting || RemainingGCD > 0,
            IsHeld = isHeld,
            Health = me.MaxHp == 0 ? 1 : (float)me.CurrentHp / me.MaxHp,
            FightLeft = Fight.Lives.FightLeft,
            // Only somebody who chooses the skills can choose the wrong ones.
            Wanted = b is null || Fight.Presses || !b.HasTarget ? 0 : rotation!.NextTurn(b, IsForGroup(rotation, b) ? Aimed.Group : Aimed.Single).Skill,
            Full = b is null ? null : GaugeLimits.Full(rotation!, b),
            Unused = b is null || OwnRotation.Holds is not null ? null : [.. Bursts.Of(rotation!).Where(x => b.Knows(x) && b.Now(x) == x && b.WaitForAll(x) <= 0)],
        });
        foreach (var friend in party)
            Recorder.LookAt(friend.Name.TextValue, friend.MaxHp == 0 ? 1 : (float)friend.CurrentHp / friend.MaxHp, !friend.IsDead);
        deaths = Math.Max(deaths, party.Count(x => x.IsDead) + (me.IsDead ? 1 : 0));
    }

    /// <summary>A skill of the character was sent to the game.</summary>
    public static void Used(uint skill)
    {
        if (!wasFighting || !ActionWatching.ActionSheet.TryGetValue(skill, out var sheet))
            return;
        var isTurn = sheet.ActionCategory.RowId is 2 or 3;
        Recorder.Used(skill, isTurn, !isTurn && OwnRotation.IsGuard(skill));
    }

    /// <summary>The fight is over.</summary>
    public static void End()
    {
        // It may end before the next look.
        wasFighting = false;
        var length = Fight.Length.TotalSeconds;
        var now = DateTime.Now;
        if (length >= ShortFight)
        {
            All.Insert(0, Recorder.End(Fight.State, length) with
            {
                When = now,
                Job = $"{Player.Job.Name()} {Player.Level}",
                Place = Svc.Data.GetExcelSheet<TerritoryType>().TryGetRow(Svc.ClientState.TerritoryType, out var place) ? place.PlaceName.Value.Name.ExtractText() : "",
                ByHand = !Fight.Presses,
            });
            if (All.Count > Most)
                All.RemoveAt(All.Count - 1);
            if (Service.Configuration.RotationConfig.TellsReport && ReportsPage.Short(All[0]) is { } tip)
                Svc.Chat.Print($"{tip} More with /tcombat report.", "Tireless Combat");
        }

        if (length < 5 || !Service.Configuration.RotationConfig.Learns)
            return;
        Hits.Teach(Learned, Front, now);
        Learned.NotePlace(Place, Hits.Heals, Hits.Lowest, deaths, now);
        Save();
    }

    /// <summary>When the boss will go away, from the fights before. Null if nobody knows.</summary>
    public static (float In, float Length)? NextAway()
    {
        if (away is not null || boss.Id == 0 || ((ulong?)boss.Id).GetObject() is not IBattleChara { MaxHp: > 0 } it)
            return null;
        var health = (double)it.CurrentHp / it.MaxHp;
        var life = Fight.Lives.LifeOf(boss.Id);
        return Learned.NextAway(boss.Kind, timesAway, Clock - pulledAt, health, life > 0 && !float.IsInfinity(life) ? health / life : 0);
    }

    private static void Begin()
    {
        Recorder.Begin();
        Hits.Begin();
        Others.Forget();
        deaths = timesAway = 0;
        boss = default;
        away = null;
        pulledAt = Clock;
        front = 0;
    }

    private static bool IsForGroup(IRotation rotation, IBattle b) => b.Hits(rotation.Buttons(Aimed.Group)[0]) is var hits && hits > 1 && hits >= rotation.GroupFrom(b);

    private static void LookAtFront(double now, IBattleChara me, IBattleChara[] party)
    {
        var tank = Fight.Rules.Role == FightRole.Tank ? null : party.FirstOrDefault(x => !x.IsDead && x.GetRole() == CombatRole.Tank);
        var who = tank ?? me;
        Front = tank is null ? Player.Job.Shorthand() : "other";
        if (who.GameObjectId != front)
            Hits.Change();
        front = who.GameObjectId;
        Hits.Look(now, who.CurrentHp, who.MaxHp, Fight.AttackersOf(front));
    }

    /// <summary>Some bosses go away for a while. Next time that is known before.</summary>
    private static void LookAtBoss(double now, IBattleChara[] party)
    {
        if (boss.Id == 0)
        {
            if (InBossEncounter() && Fight.Target is { } target && target.MaxHp > Player.Object!.MaxHp * 10)
            {
                boss = (target.GameObjectId, target.BaseId);
                if (party.Any(x => x is IPlayerCharacter { IsDead: false } && Bursts.HelpsGroup(x.ClassJob.RowId, x.Level)))
                    Others.Expect(pulledAt + FightPlan.FirstGroupBurst);
            }

            return;
        }

        if (((ulong?)boss.Id).GetObject() is not IBattleChara it || it.IsDead)
            return;
        if (!it.IsTargetable)
        {
            away ??= (now, it.MaxHp == 0 ? 0 : (double)it.CurrentHp / it.MaxHp);
            return;
        }

        if (away is not { } gone)
            return;
        away = null;
        if (now - gone.At < 3)
            return;
        if (Service.Configuration.RotationConfig.Learns)
            Learned.NoteAway(boss.Kind, timesAway, gone.At - pulledAt, gone.Health, now - gone.At);
        timesAway++;
    }

    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            // First next to it, so that a crash can't leave half a file.
            File.WriteAllText(FilePath + ".new", Learned.Save());
            File.Move(FilePath + ".new", FilePath, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            PluginLog.Warning($"What was learned can't be saved: {e.Message}");
        }
    }
}
