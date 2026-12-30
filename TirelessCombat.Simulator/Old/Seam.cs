// The simulated world in the shape that the code of Wrath Combo expects from the game,
// so that its rotations can be played without changing a letter of them.
#pragma warning disable IDE1006, CA2211
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Statuses;
using TirelessCombat.Core.Jobs;
using TirelessCombat.Simulator;
using TirelessCombat.Simulator.Jobs;
using WrathCombo.Combos.PvE;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;

namespace TirelessCombat.Simulator
{
    internal static class Seam
    {
        [ThreadStatic]
        public static World World = null!;
    }
}

namespace Dalamud.Game.ClientState.Statuses
{
    internal interface IStatus
    {
        float RemainingTime { get; }
    }

    internal sealed record SimStatus(float RemainingTime) : IStatus;
}

namespace Dalamud.Game.ClientState.JobGauge.Types
{
    internal sealed class DRGGauge
    {
        private static DragoonRules Rules => (DragoonRules)Seam.World.Rules;

        public bool IsLOTDActive => Rules.DragonEnd > Seam.World.Now;

        public short LOTDTimer => (short)(Math.Max(0, Rules.DragonEnd - Seam.World.Now) * 1000);

        public byte FirstmindsFocusCount => (byte)Rules.Focus;
    }

    internal sealed class PLDGauge
    {
        public byte OathGauge => (byte)((PaladinRules)Seam.World.Rules).Oath;
    }
}

namespace ECommons.DalamudServices
{
    internal static class Svc
    {
        public static class ClientState
        {
            public static uint TerritoryType => 0;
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
        }
    }
}

namespace WrathCombo.Native
{
    internal enum CustomActionType
    {
        SingleTargetDPS,
        AoEDPS,
    }

    internal static class CustomActionHelper
    {
        public static bool OneButtonRotationChecker(uint action, CustomActionType type, params uint[] originals) => true;
    }
}

namespace WrathCombo.Data
{
    internal static class ContentCheck
    {
        public static class UltimateTerritoryIDs
        {
            public const uint FRU = 1238, DMU = 1;
        }

        public static bool IsInConfiguredContent(object a, object b) => true;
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
        public virtual List<(int[] Steps, Func<bool> Condition)> SkipSteps { get; set; } = [];
        public virtual List<(int[] Steps, Func<float> HoldDelay)> PrepullDelays { get; set; } = [];
        public virtual List<int> AllowUpgradeSteps { get; set; } = [];
        public virtual bool HasCooldowns() => false;
        public bool LevelChecked => false;

        private sealed class NoOpener : WrathOpener;
    }

    internal abstract class CustomCombo : CustomComboFunctions
    {
        protected internal abstract Preset Preset { get; }

        protected abstract uint Invoke(uint actionID);

        public uint Play(uint button) => this.Invoke(button);
    }
}

namespace WrathCombo.Extensions
{
    /// <summary>Somebody with effects: the character or the enemy.</summary>
    internal sealed class SimObject(Dummy? enemy)
    {
        public Dummy? Enemy => enemy;

        public uint CurrentMp => (uint)Seam.World.Mana;

        public double Left(uint status) => enemy is null ? Seam.World.Left(status) : Math.Max(0, enemy.Effects.GetValueOrDefault(status) - Seam.World.Now);
    }

    internal static class SimExtensions
    {
        public static IStatus? Status(this SimObject? x, uint status) => x is not null && x.Left(status) > 0 ? new SimStatus((float)x.Left(status)) : null;

        public static bool HasStatus(this SimObject? x, uint status, bool any = false) => x is not null && x.Left(status) > 0;

        public static bool CanApplyStatus(this SimObject? x, uint status) => x is not null;

        public static float RemainingTimeOrZero(this IStatus? x) => x?.RemainingTime ?? 0;
    }
}

namespace WrathCombo.CustomComboNS.Functions
{
    internal sealed class UserData;

    internal sealed class UserBoolArray
    {
        public int Count => 0;

        public bool this[int i] => false;
    }

    internal class CustomComboFunctions
    {
        private static World W => Seam.World;

        public const float BaseActionQueue = 0.5f;
        public const float BaseAnimationLock = 0.6f;

        public static SimObject LocalPlayer { get; } = new(null);

        public static SimObject? CurrentTarget => W.Target is { } target ? new SimObject(target) : null;

        public static float ComboTimer => (float)(W.Combo == 0 ? 0 : W.ComboEnd - W.Now);

        public static uint ComboAction => W.Combo;

        public static float RemainingGCD => (float)W.TurnLeft;

        public static bool CountdownActive => false;

        public static float CountdownRemaining => 0;

        public static TimeSpan TimeStoodStill => W.IsMoving ? TimeSpan.Zero : TimeSpan.FromSeconds(10);

        public static bool IsEnabled(Preset preset) => preset is not Preset.PLD_BlockForWings;

        public static bool IsNotEnabled(Preset preset) => !IsEnabled(preset);

        public static bool ActionLearned(uint skill) => W.Knows(skill);

        public static uint OriginalHook(uint skill) => W.Rules.Now(W, skill);

        public static bool IsOriginal(uint skill) => OriginalHook(skill) == skill;

        public static bool ActionReady(uint skill, bool recast = false, bool cast = false) =>
            W.Knows(skill) && (W.Charges(skill) > 0 || W.Fact(skill)!.Kind != SkillKind.Ability && W.Wait(skill) <= W.TurnLeft + BaseActionQueue) &&
            W.Rules.IsAllowed(W, skill) && W.Mana >= W.Rules.ManaFor(skill);

        public static bool HasCharges(uint skill) => GetRemainingCharges(skill) > 0;

        public static uint GetRemainingCharges(uint skill) => W.Knows(skill) ? (uint)Math.Max(0, W.Charges(skill)) : 0;

        public static float GetCooldownRemainingTime(uint skill) => (float)W.WaitForAll(skill);

        public static bool IsOnCooldown(uint skill) => W.WaitForAll(skill) > 0;

        public static bool IsOffCooldown(uint skill) => !IsOnCooldown(skill);

        public static int GetResourceCost(uint skill) => W.Rules.ManaFor(skill);

        public static bool JustUsed(uint skill, float variance = 3f) => W.Used.TryGetValue(skill, out var at) && W.Now - at <= variance;

        public static bool JustUsedOn(uint skill, SimObject? target, float variance = 3f) => JustUsed(skill, variance);

        public static bool HasWeaved(int amount = 1) => W.Woven.Count >= amount;

        public static bool HasWeavedAction(uint skill) => W.Woven.Contains(skill);

        public static bool CanWeave(float time = BaseAnimationLock, int? max = null)
        {
            // While casting there is no lock, but the rest of the cast.
            var cast = Math.Max(0, W.CastEnd - W.Now);
            var locked = Math.Max(0, W.LockEnd - W.Now);
            return W.Woven.Count < (max ?? 2) && locked <= BaseAnimationLock && cast <= BaseActionQueue && W.TurnLeft > cast + time + locked;
        }

        public static bool HasBattleTarget() => W.Target is { IsAlive: true };

        public static bool HasTarget() => HasBattleTarget();

        public static bool InCombat() => W.InFight;

        public static TimeSpan CombatEngageDuration() => TimeSpan.FromSeconds(W.Now - W.FightStart);

        public static bool InMeleeRange() => W.Target is { Distance: <= 3 };

        public static bool InActionRange(uint skill, SimObject? target = null) => W.IsInReach(skill, W.Target);

        public static float GetTargetDistance(SimObject? target = null) => (float)(W.Target?.Distance ?? 0);

        public static int NumberOfEnemiesInRange(uint skill, SimObject? target = null, bool check = false) => W.HitBy(skill, W.Target).Count();

        public static bool IsMoving() => W.IsMoving;

        public static bool OnTargetsRear() => true;

        public static bool OnTargetsFlank() => true;

        public static float GetTargetHPPercent() => W.Target is { } target ? (float)(target.Health / target.MaxHealth * 100) : 0;

        public static float GetAvgEnemyHPPercentInRange(float range) => (float)W.Alive.Where(x => x.Distance <= range).Select(x => x.Health / x.MaxHealth * 100).DefaultIfEmpty(0).Average();

        public static float PlayerHealthPercentageHp() => (float)(W.Rules is PaladinRules ? W.HealthShare * 100 : 100);

        public static bool InBossEncounter() => W.IsBoss;

        public static bool TargetIsBoss() => W.IsBoss;

        public static bool IsInParty() => W.HasGroup;

        public static bool IsPlayerTargeted() => true;

        public static bool CanStunToInterruptEnemy() => false;

        public static bool GroupDamageIncoming(float? time = null) => W.BigHitIn is > 0 and < 6 && W.BigHitIsForAll;

        public static bool HasIncomingTankBusterEffect() => W.BigHitIn is > 0 and < 4 && !W.BigHitIsForAll;

        public static bool HasIncomingTankBusterEffect(out float age)
        {
            age = (float)Math.Max(0, 4 - W.BigHitIn);
            return HasIncomingTankBusterEffect();
        }

        public static T GetJobGauge<T>() where T : new() => new();
    }
}

namespace TirelessCombat.Control
{
    /// <summary>The old player always plays the rotation of Wrath Combo.</summary>
    internal static class OwnRotation
    {
        public static bool TakeDragoon(Aimed aimed, ref uint skill) => false;

        public static bool TakePaladin(Aimed aimed, ref uint skill) => false;
    }
}
