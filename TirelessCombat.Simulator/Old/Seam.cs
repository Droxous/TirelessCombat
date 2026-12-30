// The simulated world in the shape that the code of Wrath Combo expects from the game,
// so that its rotations can be played without changing a letter of them.
#pragma warning disable IDE1006, CA2211
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Statuses;
using TirelessCombat.Core.Jobs;
using TirelessCombat.Simulator;
using WrathCombo.Combos.PvE;
using WrathCombo.CustomComboNS;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.ExcelServices;
using WrathCombo.Extensions;

namespace TirelessCombat.Simulator
{
    internal static class Seam
    {
        [ThreadStatic]
        public static World World = null!;

        /// <summary>When a countdown ends.</summary>
        public static double PullAt { get; set; } = double.NegativeInfinity;
    }
}

namespace Dalamud.Game.ClientState.Statuses
{
    internal interface IStatus
    {
        uint StatusId { get; }

        float RemainingTime { get; }

        ushort Param { get; }

        IGameObject SourceObject { get; }
    }

    internal sealed record SimStatus(uint StatusId, float RemainingTime, ushort Param) : IStatus
    {
        public IGameObject SourceObject => CustomComboFunctions.LocalPlayer;
    }

}

namespace Dalamud.Game.ClientState.Conditions
{
    internal enum ConditionFlag
    {
        BetweenAreas,
        Unconscious,
        BoundByDuty,
    }
}

namespace Dalamud.Game.ClientState.Objects.SubKinds
{
    internal interface IPlayerCharacter
    {
        ECommonsRow OnlineStatus { get; }
    }

    internal sealed record ECommonsRow(uint RowId);
}

namespace Dalamud.Bindings.ImPlot
{
    internal static class NothingHere;
}

namespace Dalamud.Game.ClientState.Objects.Types
{
    /// <summary>Somebody in the simulated world: the character itself, a friend or an enemy.</summary>
    internal class IGameObject(Dummy? enemy, Friend? friend)
    {
        public Dummy? Enemy => enemy;

        public Friend? Friend => friend;

        public ulong GameObjectId => enemy is not null ? 1000 + (ulong)Seam.World.Enemies.IndexOf(enemy) : friend is not null ? 10 + (ulong)Seam.World.Friends.IndexOf(friend) : 1;

        public bool IsTargetable => true;

        /// <summary>Whoever is in front of the enemies here is attacked by them.</summary>
        public ulong TargetObjectId => 1;

        public bool IsDead => enemy is { IsAlive: false } || friend is { IsAlive: false };

        public override bool Equals(object? other) => other is IGameObject x && x.GameObjectId == this.GameObjectId;

        public override int GetHashCode() => (int)this.GameObjectId;
    }

    internal sealed class IBattleChara(Dummy? enemy, Friend? friend = null) : IGameObject(enemy, friend)
    {
        public uint CurrentMp => (uint)Seam.World.Mana;

        public uint MaxMp => 10000;

        public uint MaxHp => 100000;

        public uint CurrentHp => (uint)(this.Share * this.MaxHp);

        public bool IsCasting => Seam.World.CastEnd > Seam.World.Now;

        public Lumina.Excel.Sheets.ClassJob ClassJob => new(this.Friend?.Job ?? Seam.World.Rules.Job);

        public List<IStatus> StatusList => [];

        public double Share => this.Enemy is { } enemy ? enemy.Health / enemy.MaxHealth : this.Friend is { } friend ? friend.Health : Seam.World.HealthShare;
    }
}

namespace FFXIVClientStructs.FFXIV.Client.Game
{
    internal enum ActionType
    {
        Action,
    }

    internal unsafe struct ActionManager
    {
        public struct ComboDetail
        {
            public float Timer;
            public uint Action;
        }

        [ThreadStatic]
        private static ActionManager* only;

        public ComboDetail Combo;

        public static ActionManager* Instance()
        {
            if (only == null)
                only = (ActionManager*)System.Runtime.InteropServices.NativeMemory.AllocZeroed((nuint)sizeof(ActionManager));
            only->Combo.Timer = CustomComboFunctions.ComboTimer;
            only->Combo.Action = CustomComboFunctions.ComboAction;
            return only;
        }

        public static int GetAdjustedRecastTime(ActionType type, uint skill) => (int)(Seam.World.RecastOf(skill) * 1000);
    }
}

namespace FFXIVClientStructs.FFXIV.Client.Game.Gauge
{
    internal static class NothingHere;
}

namespace Lumina.Excel.Sheets
{
    /// <summary>A row of the list of jobs.</summary>
    internal sealed record ClassJob(Job Job)
    {
        public uint RowId => (uint)this.Job;

        public ClassJob Value => this;

        public byte Role => this.Job switch
        {
            Job.PLD or Job.WAR or Job.DRK or Job.GNB => 1,
            Job.MNK or Job.DRG or Job.NIN or Job.SAM or Job.RPR or Job.VPR => 2,
            Job.WHM or Job.SCH or Job.AST or Job.SGE => 4,
            _ => 3,
        };

        public Job GetJob() => this.Job;
    }
}

namespace ECommons
{
    internal static class NothingHere;
}

namespace ECommons.MathHelpers
{
    internal static class NothingHere;
}

namespace ECommons.GameFunctions
{
    internal static class NothingHere;
}

namespace ECommons.ExcelServices
{
    internal static class JobTools
    {
        public static Job GetUpgradedJob(this Job job) => job;
    }
}

namespace ECommons.GameHelpers
{
    internal static unsafe class Player
    {
        public struct Mana
        {
            public uint MaxMana;
            public uint Now;
        }

        public static bool Available => true;

        public static IBattleChara Object => CustomComboFunctions.LocalPlayer;

        public static Job Job => Seam.World.Rules.Job;

        [ThreadStatic]
        private static Body* only;

        public static Body* Character
        {
            get
            {
                if (only == null)
                    only = (Body*)System.Runtime.InteropServices.NativeMemory.AllocZeroed((nuint)sizeof(Body));
                only->MaxMana = 10000;
                only->Mana = (uint)Seam.World.Mana;
                return only;
            }
        }

        public struct Body
        {
            public uint MaxMana;
            public uint Mana;
        }
    }
}

namespace ECommons.Throttlers
{
    /// <summary>Everything is looked at anew each time. What was remembered would belong to another world.</summary>
    internal static class EzThrottler
    {
        public static bool Throttle(string name, TimeSpan time) => true;
    }
}

namespace ECommons.DalamudServices
{
    internal static partial class Svc
    {
        public static class ClientState
        {
            public static uint TerritoryType => 0;
        }

        public static class PlayerState
        {
            public static int EffectiveLevel => Seam.World.Level;
        }

        public static class Log
        {
            public static void Debug(string text)
            {
            }
        }

        public static class Buddies
        {
            public static class PetBuddy
            {
                public static IGameObject GameObject => CustomComboFunctions.LocalPlayer;
            }
        }

        public static Conditions Condition { get; } = new();

        public static IEnumerable<IGameObject> Objects => [CustomComboFunctions.LocalPlayer, .. Seam.World.Friends.Select(x => new IBattleChara(null, x)), .. Seam.World.Enemies.Select(x => new IBattleChara(x))];

        public sealed class Conditions
        {
            public bool this[global::Dalamud.Game.ClientState.Conditions.ConditionFlag flag] => false;
        }
    }
}

namespace WrathCombo
{
    internal static class WrathCombo
    {
        public static class P
        {
            public static class UIHelper
            {
                public static (string Owner, bool enabled)? PresetControlled(Preset preset) => null;
            }

            public static class IPC
            {
                public static bool GetAutoRotationState() => true;

                public static Dictionary<string, bool> GetComboState(string name) => [];
            }
        }
    }
}

namespace WrathCombo.AutoRotation
{
    internal static class AutoRotationController
    {
        public static class DPSTargeting
        {
            public static IEnumerable<IGameObject> BaseSelection => SimpleTarget.Enemies;
        }
    }
}

namespace WrathCombo.Core
{
    internal static class ActionRetargeting
    {
        [AttributeUsage(AttributeTargets.All)]
        public sealed class TargetResolver : Attribute;
    }
}

namespace WrathCombo.Services
{
    internal static class Service
    {
        public static class Configuration
        {
            public static uint[] DancerDanceCompatActionIDs => [];

            public static bool RetargetHealingActionsToStack => true;
        }
    }
}

namespace WrathCombo.Combos.PvE.Enums
{
    internal enum OpenerState
    {
        OpenerNotReady,
        OpenerReady,
        InOpener,
        OpenerFinished,
        FailedOpener,
    }
}

namespace WrathCombo.Native
{
    internal enum CustomActionType
    {
        None,
        SingleTargetDPS,
        AoEDPS,
        SingleTargetHeals,
        AoEHeals,
    }

    internal static class CustomActionHelper
    {
        public static bool OneButtonRotationChecker(uint action, CustomActionType type, params uint[] originals) => true;

        public static bool CustomActionEnabled(CustomActionType type) => false;
    }
}

namespace WrathCombo.Data
{
    internal static class ContentCheck
    {
        public enum ListSet
        {
            Halved,
            CasualVSHard,
            Cored,
            BossOnly,
        }

        public static class UltimateTerritoryIDs
        {
            public const uint FRU = 1238, DMU = 1;
        }

        public static bool IsInConfiguredContent(object? a, object? b) => true;

        public static bool IsInSavagePlusContent => false;

        public static bool IsInBottomHalfContent() => true;

        public static bool IsInBossOnlyContent() => Seam.World.IsBoss;
    }

    internal static class ActionWatching
    {
        public enum ActionAttackType
        {
            Unknown,
            Weaponskill,
            Spell,
            Ability,
        }

        public static uint LastAction => Seam.World.Log.Count > 0 ? Seam.World.Log[^1].Skill : 0;

        public static int NumberOfGcdsUsed => Seam.World.Turns;

        public static IEnumerable<(uint ActionID, SkillKind ActionType)> CombatActions => Seam.World.InThisFight.Select(x => (x.Skill, Seam.World.Fact(x.Skill)!.Kind));

        public static ActionAttackType GetAttackType(uint skill) => Seam.World.Fact(skill)?.Kind switch
        {
            SkillKind.Ability => ActionAttackType.Ability,
            SkillKind.Weaponskill => ActionAttackType.Weaponskill,
            SkillKind.Spell => ActionAttackType.Spell,
            _ => ActionAttackType.Unknown,
        };
    }

    internal sealed class CooldownData(uint skill)
    {
        public bool IsCooldown => this.CooldownRemaining > 0;

        public float CooldownRemaining => CustomComboFunctions.GetCooldownRemainingTime(skill);

        public float CooldownTotal => (float)Seam.World.RecastOf(skill) * Seam.World.MaxCharges(skill);

        public float CooldownElapsed => this.CooldownRemaining <= 0 ? 0 : this.CooldownTotal - this.CooldownRemaining;
    }
}

namespace WrathCombo.CustomComboNS
{
    /// <summary>Openers are part of the detailed mode, which isn't played here.</summary>
    internal abstract class WrathOpener
    {
        public static readonly WrathOpener Dummy = new NoOpener();

        public virtual int MinOpenerLevel => 0;
        public virtual int MaxOpenerLevel => 0;
        public virtual Preset Preset => default;
        internal virtual UserData? ContentCheckConfig => null;
        internal virtual bool IncludePot => false;
        public virtual List<Func<uint>> OpenerActions { get; set; } = [];
        public virtual List<int> DelayedWeaveSteps { get; set; } = [];
        public virtual List<int> VeryDelayedWeaveSteps { get; set; } = [];
        public virtual List<(int[] Steps, Func<bool> Condition)> SkipSteps { get; set; } = [];
        public virtual List<(int[] Steps, Func<float> HoldDelay)> PrepullDelays { get; set; } = [];
        public virtual List<int> AllowUpgradeSteps { get; set; } = [];
        public virtual bool AllowReopener { get; set; }
        public virtual bool HasCooldowns() => false;

        /// <summary>Only Blue Mage has no simple mode, so its opener belongs to what is played here.</summary>
        private static bool IsPlayed => Seam.World.Rules.Job == Job.BLU;

        public static WrathOpener? CurrentOpener => null;
        public bool LevelChecked => IsPlayed && Seam.World.Level >= this.MinOpenerLevel && Seam.World.Level <= this.MaxOpenerLevel;
        public int OpenerStep => 0;
        public uint CurrentOpenerAction => 0;
        public Combos.PvE.Enums.OpenerState CurrentState => default;

        public bool FullOpener(ref uint skill) => IsPlayed && OldOpener.Play(this, ref skill);

        private sealed class NoOpener : WrathOpener;
    }

    internal abstract class CustomCombo : CustomComboFunctions
    {
        protected internal abstract Preset Preset { get; }

        protected abstract uint Invoke(uint actionID);

        public uint Play(uint button) => this.Invoke(button);
    }

    internal static class SimpleTarget
    {
        public static IEnumerable<IBattleChara> Enemies => Seam.World.Alive.Select(x => new IBattleChara(x));

        public static IEnumerable<IBattleChara> Allies => [Self, .. Seam.World.Friends.Where(x => x.IsAlive).Select(x => new IBattleChara(null, x))];

        public static IBattleChara Self => CustomComboFunctions.LocalPlayer;

        public static IGameObject? HardTarget => CustomComboFunctions.CurrentTarget;

        public static IGameObject? LastHostileHardTarget => HardTarget;

        public static IGameObject? UIMouseOverTarget => null;

        public static IGameObject? ModelMouseOverTarget => null;

        public static IGameObject? FocusTarget => null;

        public static IGameObject? TargetsTarget => AnyTank;

        public static IGameObject? Chocobo => null;

        public static IGameObject? AnyEnemy => Enemies.FirstOrDefault();

        public static IGameObject? StunnableEnemy(int locked = 3) => null;

        public static IGameObject? NearestEnemyOver5YalmsAway => null;

        public static IGameObject? NearestEnemyOver5YalmsAwayNotTargetingPlayer => null;

        public static IGameObject? FurthestEnemyOver5YalmsAway => null;

        public static IGameObject? FurthestEnemyOver5YalmsAwayNotTargetingPlayer => null;

        public static IGameObject? NearestEnemyToTarget(params object?[] how) => HardTarget;

        public static IGameObject? LowestHPPAlly => Allies.MinBy(x => x.Share);

        public static IGameObject? LowestHPAlly => LowestHPPAlly;

        public static IGameObject? LowestHPPAllyIfMissingHP => LowestHPPAlly.IfMissingHP();

        public static IGameObject? AnyTank => Of(x => x.Role == CombatRole.Tank);

        public static IGameObject? AnyLivingTank => AnyTank;

        public static IGameObject? AnyDPS => Of(x => x.Role == CombatRole.DPS);

        public static IGameObject? AnyMeleeDPS => Of(x => x.Friend?.Job is Job.DRG or Job.MNK or Job.NIN or Job.SAM or Job.RPR or Job.VPR);

        public static IGameObject? AnySelfishDPS => Of(x => x.Friend?.Job is Job.SAM or Job.BLM or Job.VPR or Job.MCH);

        public static IBattleChara? DottableEnemy(uint skill, ushort effect, int health = 10, float refresh = 1, int maxNumberOfEnemiesInRange = 3) => DottableEnemy(skill, effect, _ => health, refresh, maxNumberOfEnemiesInRange);

        public static IBattleChara? DottableEnemy(uint skill, ushort effect, Func<IBattleChara?, int> health, float refresh = 1, int maxNumberOfEnemiesInRange = 3)
        {
            var near = Enemies.Where(x => Seam.World.IsInReach(skill, x.Enemy)).ToArray();
            return near.Length > maxNumberOfEnemiesInRange ? null : near
                .Where(x => x.HPP > health(x) && !CustomComboFunctions.JustUsedOn(skill, x) && x.Left(effect) <= refresh)
                .OrderBy(x => x.Left(effect)).ThenByDescending(x => x.HPP).FirstOrDefault();
        }

        public static IBattleChara? BardRefreshableEnemy(uint skill, ushort a, ushort b, int health = 10, float refresh = 1, int maxNumberOfEnemiesInRange = 3) => BardRefreshableEnemy(skill, a, b, _ => health, refresh, maxNumberOfEnemiesInRange);

        public static IBattleChara? BardRefreshableEnemy(uint skill, ushort a, ushort b, Func<IBattleChara?, int> health, float refresh = 1, int maxNumberOfEnemiesInRange = 3)
        {
            var near = Enemies.Where(x => Seam.World.IsInReach(skill, x.Enemy)).ToArray();
            return near.Length > maxNumberOfEnemiesInRange ? null : near
                .Where(x => x.HPP > health(x) && x.HasStatus(a) && x.HasStatus(b) && (x.Left(a) <= refresh || x.Left(b) <= refresh))
                .OrderBy(x => x.Left(a)).ThenByDescending(x => x.HPP).FirstOrDefault();
        }

        public static IBattleChara? TargetWithDoTLowestRemainingTimer(uint skill, ushort effect) =>
            Enemies.Where(x => Seam.World.IsInReach(skill, x.Enemy) && x.HasStatus(effect)).MinBy(x => x.Left(effect));

        private static IGameObject? Of(Func<IBattleChara, bool> which) => Allies.FirstOrDefault(x => x.Friend is not null && which(x));

        public static class Stack
        {
            public static IGameObject? MouseOver => null;

            public static IGameObject? AllyToHeal => LowestHPPAlly;

            public static IGameObject? OneButtonHealLogic => LowestHPPAlly;

            public static IGameObject? AllyToEsuna => null;

            public static IGameObject? AllyToRaise => null;

            public static IGameObject? Allies => LowestHPPAlly;
        }
    }
}

namespace WrathCombo.Extensions
{
    internal enum CombatRole
    {
        NonCombat,
        Tank,
        Healer,
        DPS,
    }

    internal static class SimExtensions
    {
        public static double Left(this IGameObject x, uint status) =>
            x.Enemy is { } enemy ? Math.Max(0, enemy.Effects.GetValueOrDefault(status) - Seam.World.Now)
            : x.Friend is { } friend ? Math.Max(0, friend.Effects.GetValueOrDefault(status) - Seam.World.Now)
            : Seam.World.Left(status);

        public static IStatus? Status(this IGameObject? x, uint status, bool any = false) => x is not null && x.Left(status) > 0
            ? new SimStatus(status, (float)x.Left(status), (ushort)(x is { Enemy: null, Friend: null } ? Seam.World.Stacks(status) : 1)) : null;

        public static bool HasStatus(this IGameObject? x, uint status, bool any = false) => x is not null && x.Left(status) > 0;

        public static bool HasStatus(this IGameObject? x, uint status, out IStatus? found, bool any = false)
        {
            found = x.Status(status, any);
            return found is not null;
        }

        public static bool HasStatusEffects(this IGameObject? x, uint[] all, bool any = false, bool matchAll = false) =>
            matchAll ? all.All(y => x.HasStatus(y)) : all.Any(y => x.HasStatus(y));

        public static bool HasStatusEffects(this IGameObject? x, ushort[] all, bool any = false, bool matchAll = false) =>
            matchAll ? all.All(y => x.HasStatus(y)) : all.Any(y => x.HasStatus(y));

        public static bool CanApplyStatus(this IGameObject? x, uint status) => x is not null;

        public static bool CanApplyStatus(this IGameObject? x, uint[] all) => x is not null;

        public static bool CanApplyStatus(this IGameObject? x, ushort[] all) => x is not null;

        extension(IStatus? status)
        {
            public ushort Stacks => status?.Param ?? 0;

            public float RemainingTimeOrZero() => status?.RemainingTime ?? 0;

            public float RemainingTimeOrNaN() => status?.RemainingTime ?? float.NaN;
        }

        extension(IGameObject? x)
        {
            public float HPP => x switch
            {
                null => 0,
                IBattleChara chara => (float)(chara.Share * 100),
                _ => 100,
            };

            public CombatRole Role => (x?.Friend?.Job ?? Seam.World.Rules.Job) switch
            {
                Job.PLD or Job.WAR or Job.DRK or Job.GNB => CombatRole.Tank,
                Job.WHM or Job.SCH or Job.AST or Job.SGE => CombatRole.Healer,
                _ => CombatRole.DPS,
            };

            public bool HasDamageDown => false;

            public bool HasCleansableDebuff => false;

            public IBattleChara? BattleChara => x as IBattleChara;

            public IGameObject? IfFriendly() => x is { Enemy: null } ? x : null;

            public IGameObject? IfInParty() => x.IfFriendly();

            public IGameObject? IfHostile() => x is { Enemy: not null } ? x : null;

            public IGameObject? IfNotThePlayer() => x.IsNotThePlayer() ? x : null;

            public IGameObject? IfWithinRange(float range = 25) => x;

            public IGameObject? IfWithinActionRange(uint skill) => x;

            public IGameObject? IfMissingHP(float health = 99) => x is not null && x.HPP <= health ? x : null;

            public IGameObject? IfAlive() => x is { IsDead: false } ? x : null;

            public IGameObject? IfCanUseOn(uint skill) => x;

            public bool CanUseOn(uint skill) => x is not null;

            public bool IsNotThePlayer() => x is { Enemy: null, Friend: null } == false;

            public bool IsFriendly() => x is { Enemy: null };

            public bool IsWithinRange(float range = 25) => true;

            public bool HasShield() => false;

            public bool IsInParty() => x is { Enemy: null };

            public bool IsBoss() => x is { Enemy: not null } && Seam.World.IsBoss;

            public bool IsHostile() => x is { Enemy: not null };

            public bool IsCleansable() => false;

            public bool HasRezWeakness(bool weakness = true) => false;
        }

        public static IBattleChara? GetObject(this ulong id) => (IBattleChara?)ECommons.DalamudServices.Svc.Objects.FirstOrDefault(x => x.GameObjectId == id);

        public static IBattleChara? GetObject(this ulong? id) => id is { } known ? known.GetObject() : null;

        public static bool InRange(this float x, float from, float to) => x >= from && x <= to;

        public static bool TraitLevelChecked(this uint trait) => CustomComboFunctions.TraitLevelChecked(trait);

        public static bool LevelChecked(this uint skill) => CustomComboFunctions.ActionLearned(skill);

        public static float ActionRange(this uint skill) => Seam.World.Fact(skill)?.Range ?? 0;

        public static string ActionName(this uint skill) => Seam.World.Fact(skill)?.Name ?? "";

        /// <summary>The skill stays the same. Who gets it is written down for the player.</summary>
        public static uint Retarget(this uint skill, uint[] instead, params object?[] what) => skill.Retarget(what);

        public static uint Retarget(this uint skill, params object?[] what)
        {
            var target = what.Select(x => x is Func<IGameObject?> ask ? ask() : x as IGameObject).FirstOrDefault(x => x is not null);
            Seam.World.Other = target is null ? null : (skill, target.Enemy, target.Friend, target is { Enemy: null, Friend: null });
            return skill;
        }

        public static uint RetargetIfEnabled(this uint skill, IGameObject? target = null, params object?[] replaced) => skill.Retarget(target ?? SimpleTarget.LowestHPPAlly);

        public static uint RetargetIfEnabled(this uint skill, uint[] replaced, IGameObject? target = null) => skill.Retarget(target ?? SimpleTarget.LowestHPPAlly);

        public static uint RetargetIfEnabled(this uint skill, uint replaced) => skill.Retarget(SimpleTarget.LowestHPPAlly);
    }
}

namespace WrathCombo.CustomComboNS.Functions
{
    internal class UserData;

    internal sealed class UserInt(int value = 0) : UserData
    {
        public int Value => value;

        public static implicit operator int(UserInt x) => x.Value;
    }

    internal sealed class UserFloat(float value = 0) : UserData
    {
        public float Value => value;

        public static implicit operator float(UserFloat x) => x.Value;
    }

    internal sealed class UserBool(bool value = false) : UserData
    {
        public bool Value => value;

        public static implicit operator bool(UserBool x) => x.Value;
    }

    internal sealed class UserBoolArray(bool[]? values = null) : UserData
    {
        public int Count => values?.Length ?? 0;

        public bool this[int i] => values is not null && i < values.Length && values[i];

        public bool All(Func<bool, bool> which) => (values ?? []).All(which);

        public bool Any(Func<bool, bool> which) => (values ?? []).Any(which);

        public bool[] ToArray() => values ?? [];

        public static implicit operator bool[](UserBoolArray x) => x.ToArray();
    }

    internal sealed class UserIntArray(int[]? values = null) : UserData
    {
        public int Count => values?.Length ?? 0;

        public int this[int i] => values is not null && i < values.Length ? values[i] : 0;

        public int IndexOf(int x) => Array.IndexOf(values ?? [], x);

        public bool Any(Func<int, bool> which) => (values ?? []).Any(which);

        public IEnumerable<int> OrderBy<T>(Func<int, T> by) => (values ?? []).OrderBy(by);
    }

    internal sealed class WrathPartyMember(IBattleChara who)
    {
        public ulong GameObjectId => who.GameObjectId;

        public Lumina.Excel.Sheets.ClassJob? RealJob => who.ClassJob;

        public IBattleChara? BattleChara => who;

        public IGameObject? GameObject => who;

        public uint CurrentHP => who.CurrentHp;

        public uint CurrentMP => who.CurrentMp;

        public bool IsOutOfPartyNPC => false;

        public CombatRole GetRole() => who.Role;

        public float TimeSinceBuffApplied(ushort buff) => (float)Seam.World.Since(buff);
    }

    internal class CustomComboFunctions
    {
        private static World W => Seam.World;

        public const float BaseActionQueue = 0.5f;
        public const float BaseAnimationLock = 0.6f;

        public enum WeaveTypes
        {
            None,
            Weave,
            DelayWeave,
        }

        public static IBattleChara LocalPlayer { get; } = new(null);

        public static IBattleChara? CurrentTarget => W.Target is { } target ? new(target) : null;

        public static float ComboTimer => (float)(W.Combo == 0 ? 0 : W.ComboEnd - W.Now);

        public static uint ComboAction => W.Combo;

        public static float RemainingGCD => (float)W.TurnLeft;

        public static float GCDTotal => (float)W.TurnLength;

        public static float ElapsedGCD => (float)(W.TurnLeft <= 0 ? 0 : W.TurnLength - W.TurnLeft);

        public static float AnimationLock => (float)Math.Max(0, W.LockEnd - W.Now);

        public static bool CountdownActive => CountdownRemaining > 0;

        public static float CountdownRemaining => (float)Math.Max(0, Seam.PullAt - Seam.World.Now);

        public static TimeSpan TimeStoodStill => W.IsMoving ? TimeSpan.Zero : TimeSpan.FromSeconds(10);

        public static TimeSpan TimeMoving => W.IsMoving ? TimeSpan.FromSeconds(1) : TimeSpan.Zero;

        /// <summary>After installing nothing else is on.</summary>
        public static bool IsEnabled(Preset preset) => preset.ToString().Contains("Simple") || OldOpener.IsOn(preset);

        public static bool IsNotEnabled(Preset preset) => !IsEnabled(preset);

        public static bool ActionLearned(uint skill) => W.Knows(skill);

        /// <summary>Learned and in the active set of a Blue Mage.</summary>
        public static bool IsSpellActive(uint skill) => W.Knows(skill);

        /// <summary>Never alone in a duty for several.</summary>
        public static bool HasCondition(global::Dalamud.Game.ClientState.Conditions.ConditionFlag flag) => false;

        public static bool LevelChecked(uint skill) => W.Knows(skill);

        public static bool TraitLevelChecked(uint trait) => Traits.Levels.TryGetValue(trait, out var level) && W.Level >= level;

        public delegate void OnStatusChangedDelegate(uint status, bool gained);

        // Handlers of an object belong to the world of its thread. The others stay for good.
        [ThreadStatic]
        private static OnStatusChangedDelegate? changed;

        private static OnStatusChangedDelegate? changedForAll;

        public static event OnStatusChangedDelegate? OnStatusChanged
        {
            add
            {
                if (value?.Target is null || value.Target.GetType().Name.StartsWith('<'))
                    changedForAll += value;
                else
                    changed += value;
            }

            remove => changed -= value;
        }

        public static void ForgetHandlers() => changed = null;

        public static void TellHandlers(uint status, bool gained)
        {
            changedForAll?.Invoke(status, gained);
            changed?.Invoke(status, gained);
        }

        public static class StatusManager
        {
            public static void ExecuteStatusOff(uint status) => W.Take(status);
        }

        public static class JobRoles
        {
            public static readonly HashSet<uint> Tank = [19, 21, 32, 37], Healer = [24, 28, 33, 40], Melee = [20, 22, 30, 34, 39, 41], Ranged = [23, 25, 27, 31, 35, 38, 42];
        }

        public struct SelfCircle;

        public static int NumberOfObjectsInRange<T>(float range) => W.Alive.Count(x => x.Distance <= range);

        public static bool IsOccupied() => false;

        public static bool ActionsReady(uint[] skills) => skills.All(x => ActionReady(x));

        public static bool HasStatusEffect(uint status, IGameObject? target = null, bool any = false) => (target ?? LocalPlayer).HasStatus(status);

        public static uint OriginalHook(uint skill) => W.Rules.Now(W, skill);

        public static bool IsOriginal(uint skill) => OriginalHook(skill) == skill;

        public static bool ActionReady(uint skill, bool recast = false, bool cast = false)
        {
            // One that isn't learned yet is never ready, even where the skill it comes from is.
            if (!W.Knows(skill))
                return false;
            skill = OriginalHook(skill);
            return W.Knows(skill) && (W.Fact(skill)!.Kind == SkillKind.Ability ? W.Charges(skill) > 0 : W.Wait(skill) <= W.TurnLeft + BaseActionQueue) &&
                W.Rules.IsAllowed(W, skill) && W.Mana >= W.ManaFor(skill);
        }

        public static bool HasCharges(uint skill) => GetRemainingCharges(skill) > 0;

        public static uint GetRemainingCharges(uint skill) => W.Knows(skill) ? (uint)Math.Max(0, W.Charges(skill)) : 0;

        public static ushort GetMaxCharges(uint skill) => (ushort)(W.Knows(skill) ? W.MaxCharges(skill) : 0);

        public static CooldownData GetCooldown(uint skill) => new(skill);

        public static float GetCooldownRemainingTime(uint skill) => (float)W.WaitForAll(skill);

        public static float GetCooldownChargeRemainingTime(uint skill) => W.Fact(skill) is null ? 0 : (float)(W.WaitForAll(skill) % W.RecastOf(skill));

        public static float GetCooldownElapsed(uint skill) => GetCooldown(skill).CooldownElapsed;

        public static bool IsOnCooldown(uint skill) => W.WaitForAll(skill) > 0;

        public static bool IsOffCooldown(uint skill) => !IsOnCooldown(skill);

        public static int GetResourceCost(uint skill) => W.ManaFor(skill);

        public static float GetActionCastTime(uint skill) => (float)(W.Fact(skill) is null ? 0 : W.Rules.CastOf(W, skill));

        public static float GetActionRange(uint skill) => W.Fact(skill)?.Range ?? 0;

        public static bool JustUsed(uint skill, float variance = 3f) => W.Used.TryGetValue(skill, out var at) && W.Now - at <= variance;

        public static bool JustUsedOn(uint skill, IGameObject? target, float variance = 3f) => JustUsed(skill, variance) && (target?.Enemy is not { } enemy || W.UsedOn.GetValueOrDefault(skill) == enemy);

        public static float TimeSinceActionUsed(uint skill) => W.Used.TryGetValue(skill, out var at) ? (float)(W.Now - at) : float.MaxValue;

        public static bool WasLastAction(uint skill) => ActionWatching.LastAction == skill;

        public static bool WasLastWeaponskill(uint skill) => W.Last(SkillKind.Weaponskill) == skill;

        public static bool WasLastSpell(uint skill) => W.Last(SkillKind.Spell) == skill;

        public static bool WasLastAbility(uint skill) => W.Last(SkillKind.Ability) == skill;

        public static int ActionCount(uint skill) => W.InThisFight.Count(x => x.Skill == OriginalHook(skill));

        public static int TimesUsedSinceOtherAction(uint other, uint skill)
        {
            var count = 0;
            foreach (var (_, used) in W.InThisFight.Reverse())
            {
                if (used == other)
                    break;
                if (used == skill)
                    count++;
            }

            return count;
        }

        public static uint WhichActionWasLast(params uint[] skills) => W.InThisFight.LastOrDefault(x => skills.Contains(x.Skill)).Skill;

        public static uint CalcBestAction(uint original, params uint[] skills) => skills.MinBy(GetCooldownRemainingTime);

        public static bool HasWeaved(int amount = 1) => W.Woven.Count >= amount;

        public static bool HasWeavedAction(uint skill) => W.Woven.Contains(skill);

        public static bool CanWeave(float time = BaseAnimationLock, int? max = null)
        {
            // While casting there is no lock, but the rest of the cast.
            var cast = Math.Max(0, W.CastEnd - W.Now);
            var locked = Math.Max(0, W.LockEnd - W.Now);
            return W.Woven.Count < (max ?? 2) && locked <= BaseAnimationLock && cast <= BaseActionQueue && W.TurnLeft > cast + time + locked;
        }

        public static bool CanDelayedWeave(float start = 1.25f, float end = BaseAnimationLock, int? max = null)
        {
            var locked = Math.Max(0, W.LockEnd - W.Now);
            return W.Woven.Count < (max ?? 2) && locked <= BaseActionQueue && W.TurnLeft > end + locked && W.TurnLeft <= Math.Min(start, W.TurnLength / 2);
        }

        public static bool CheckWeave(WeaveTypes weave) => weave switch
        {
            WeaveTypes.Weave => CanWeave(),
            WeaveTypes.DelayWeave => CanDelayedWeave(),
            _ => true,
        };

        public static bool HasBattleTarget() => W.Target is { IsAlive: true };

        public static bool HasTarget() => HasBattleTarget();

        public static bool InCombat() => W.InFight;

        public static bool PartyInCombat() => W.InFight;

        public static bool InDuty() => W.HasGroup;

        public static bool InPvP() => false;

        public static bool InFATE() => false;

        public static TimeSpan CombatEngageDuration() => W.InFight ? TimeSpan.FromSeconds(W.Now - W.FightStart) : TimeSpan.Zero;

        public static bool InMeleeRange(IGameObject? target = null) => (target?.Enemy ?? W.Target) is { Distance: <= 3 };

        public static bool InActionRange(uint skill, IGameObject? target = null) => W.IsInReach(skill, target?.Enemy ?? W.Target);

        public static bool IsInRange(IGameObject? target = null, float range = 25f) => (target?.Enemy ?? W.Target) is { } enemy && enemy.Distance <= range;

        public static float GetTargetDistance(IGameObject? target = null, IGameObject? source = null) => (float)((target?.Enemy ?? W.Target)?.Distance ?? 0);

        public static int NumberOfEnemiesInRange(uint skill, IGameObject? target = null, bool check = false) => W.HitBy(skill, target?.Enemy ?? W.Target).Count();

        public static int NumberOfEnemiesInRange(float range, IGameObject? target = null, bool check = false) => W.Alive.Count(x => x.Distance <= range);

        public static IEnumerable<IGameObject> EnemiesInRange(uint skill, IGameObject? target = null, bool check = false) => W.HitBy(skill, target?.Enemy ?? W.Target).Select(x => new IBattleChara(x));

        public static int NumberOfAlliesInRange(uint skill, IGameObject? target = null, bool check = false) => SimpleTarget.Allies.Count();

        public static int NumberOfAlliesInRange(float range, IGameObject? target = null, bool check = false) => SimpleTarget.Allies.Count();

        public static List<WrathPartyMember> GetPartyMembers(bool cache = true) => [new(LocalPlayer), .. W.Friends.Select(x => new WrathPartyMember(new IBattleChara(null, x)))];

        public static float GetPartyAvgHPPercent() => (float)SimpleTarget.Allies.Average(x => x.Share * 100);

        public static float GetPartyBuffPercent(ushort buff) => (float)SimpleTarget.Allies.Count(x => x.HasStatus(buff)) / SimpleTarget.Allies.Count() * 100;

        public static bool IsMoving(bool ignore = false) => W.IsMoving;

        public static bool OnTargetsRear() => true;

        public static bool OnTargetsFlank() => true;

        public static bool OnTargetsFront() => false;

        public static bool TargetNeedsPositionals(IGameObject? target = null) => false;

        public static float GetTargetHPPercent(IGameObject? target = null, bool shield = false, bool pending = false) => target is not null ? target.HPP : W.Target is { } x ? (float)(x.Health / x.MaxHealth * 100) : 0;

        public static uint GetTargetMaxHP(IGameObject? target = null) => 1_000_000;

        public static float GetAvgEnemyHPPercentInRange(float range) => (float)W.Alive.Where(x => x.Distance <= range).Select(x => x.Health / x.MaxHealth * 100).DefaultIfEmpty(0).Average();

        public static float PlayerHealthPercentageHp() => (float)(W.HealthShare * 100);

        public static bool InBossEncounter() => W.IsBoss;

        public static bool TargetIsBoss(IGameObject? target = null) => W.IsBoss;

        public static bool TargetIsFriendly(IGameObject? target = null) => false;

        public static bool TargetIsCasting(float part = 0) => false;

        public static bool IsInParty(int size = 2) => W.HasGroup;

        public static bool IsPlayerTargeted() => true;

        public static bool PlayerHasAggro => true;

        public static bool HasPetPresent() => W.Rules.HasPet;

        public static bool HasCompanionPresent() => false;

        public static bool CanInterruptEnemy(float? part = null, IGameObject? target = null) => false;

        public static bool CanStunToInterruptEnemy(float? part = null, IGameObject? target = null) => false;

        public static bool GroupDamageIncoming(float? time = null) => W.BigHitIn is > 0 and < 6 && W.BigHitIsForAll;

        public static bool RaidwideCasting(float? time = null) => GroupDamageIncoming(time);

        public static bool HasIncomingTankBusterEffect(IGameObject? target = null) => W.BigHitIn is > 0 and < 4 && !W.BigHitIsForAll;

        public static bool HasIncomingTankBusterEffect(out float age, IGameObject? target = null)
        {
            age = (float)Math.Max(0, 4 - W.BigHitIn);
            return HasIncomingTankBusterEffect();
        }

        public static bool IsBoss(IGameObject? target) => W.IsBoss;

        /// <summary>As in the game, it always shows what the gauge holds at the moment, even if somebody keeps it.</summary>
        public static T GetJobGauge<T>() where T : class, new() =>
            (T)Activator.CreateInstance(typeof(T), new Func<T>(() => W.Rules.Gauge(W) as T ?? new T()))!;
    }

    internal static class Traits
    {
        public static readonly Dictionary<uint, int> Levels = new() { [157] = 66, [163] = 70, [178] = 70, [218] = 70, [249] = 35, [250] = 76, [257] = 30, [258] = 52, [259] = 80, [265] = 54, [266] = 60, [267] = 72, [268] = 74, [269] = 78, [292] = 74, [295] = 58, [297] = 80, [318] = 1, [320] = 1, [370] = 45, [373] = 66, [375] = 78, [376] = 82, [417] = 76, [418] = 82, [419] = 82, [420] = 84, [421] = 88, [424] = 82, [425] = 84, [426] = 86, [427] = 88, [443] = 76, [445] = 84, [459] = 35, [460] = 56, [461] = 80, [463] = 84, [476] = 72, [490] = 88, [505] = 84, [507] = 84, [530] = 88, [533] = 96, [534] = 100, [567] = 92, [568] = 96, [569] = 100, [570] = 68, [572] = 96, [573] = 100, [574] = 92, [575] = 96, [576] = 100, [585] = 66, [591] = 94, [593] = 100, [605] = 94, [615] = 98, [616] = 100, [619] = 100, [620] = 92, [622] = 100, [624] = 96, [625] = 98, [639] = 94, [640] = 98, [654] = 94, [690] = 4, [691] = 8, [692] = 18, [693] = 40, [694] = 28, [749] = 44, [750] = 46, [751] = 36, [752] = 38, [754] = 30, [755] = 34, [756] = 42, [757] = 48, [758] = 50 };
    }
}
