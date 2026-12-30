using Dalamud.Game;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.ExcelServices;
using ECommons.GameFunctions;
using ECommons.GameHelpers;
using ECommons.Throttlers;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Lumina.Excel.Sheets;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;
using WrathCombo.Combos.PvE;
using WrathCombo.Combos.PvE.ALL;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Extensions;
using WrathCombo.Services;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

namespace TirelessCombat.Control;

/// <summary>What isn't part of a rotation: the emergency button, changing places with another tank, food, potions and the limit break.</summary>
internal static unsafe class Extras
{
    private const uint WellFed = 48, Medicated = 49;

    /// <summary>For so long the other tank counts as somebody who has just taken the enemy.</summary>
    private const double JustNow = 6;

    private static readonly Emergency Emergency = new();
    private static double swapUntil;
    private static double hadItAt = double.NegativeInfinity;

    private static double Clock => Environment.TickCount64 / 1000.0;

    public static bool IsEmergency => Emergency.IsOn(Clock);

    /// <summary>What was done here last, for the player.</summary>
    public static (string What, long At) Last { get; private set; }

    /// <summary>Hits make whoever has it weaker. The game has many of them with the same names.</summary>
    private static readonly Lazy<HashSet<uint>> Weaknesses = new(() =>
        [.. Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.Status>(ClientLanguage.English).Where(x => x.Name.ExtractText() is "Vulnerability Up" or "Physical Vulnerability Up" or "Magic Vulnerability Up").Select(x => x.RowId)]);

    private static readonly Lazy<Item[]> HealingPotions = new(() =>
    {
        string[] names = ["Potion", "Hi-Potion", "Mega-Potion", "X-Potion", "Max-Potion", "Super-Potion", "Hyper-Potion"];
        return [.. Svc.Data.GetExcelSheet<Item>(ClientLanguage.English).Where(x => x.ItemUICategory.RowId == 44 && names.Contains(x.Name.ExtractText())).OrderByDescending(x => Array.IndexOf(names, x.Name.ExtractText()))];
    });

    public static void CallEmergency() => Emergency.Call(Clock);

    public static void StopEmergency() => Emergency.Stop();

    /// <summary>The player wants to change places with the other tank.</summary>
    public static void WantSwap() => swapUntil = Clock + 5;

    /// <summary>To be called with every frame. True if it has pressed something, or if nothing else should be pressed now.</summary>
    public static bool Update()
    {
        if (!Player.Available || Player.Object is not { IsDead: false } me || Svc.ClientState.IsPvP || Guard.Rival is not null || IsOccupied() || Player.Mounted || !EzThrottler.Throttle("Extras", 100))
            return false;
        if (ActionManager.Instance()->QueuedActionId > 0 || AnimationLock > 0.1f || me.IsCasting)
            return false;
        // These two were asked for, so they also work while the player presses the buttons.
        if (IsEmergency && Rescue(me) || Swap(me))
            return true;
        if (!Fight.Presses)
            return false;
        return Consume(me) || LimitBreak(me);
    }

    private static bool Rescue(IBattleChara me)
    {
        if (OwnRotation.Rescue() is { } help && OwnRotation.Press(help.Skill, help.Target))
            return Say($"{help.Skill.ActionName()}: emergency");
        return me.MaxHp > 0 && Service.Configuration.RotationConfig.UsesPotions && (float)me.CurrentHp / me.MaxHp < 0.6f && DrinkHealing();
    }

    private static bool Swap(IBattleChara me)
    {
        var now = Clock;
        var isWanted = now < swapUntil;
        if (Fight.Rules.Role != FightRole.Tank || Fight.Target is not { } target || !InCombat() || !isWanted && !Fight.Presses)
            return false;
        var other = GetPartyMembers().Select(x => x.BattleChara).OfType<IBattleChara>().FirstOrDefault(x => x.GameObjectId != me.GameObjectId && !x.IsDead && x.GetRole() == CombatRole.Tank);
        var aim = target.TargetObjectId == me.GameObjectId ? Aim.Me : target.TargetObjectId == other?.GameObjectId ? Aim.Tank : Fight.AimOf(target.GameObjectId);
        if (aim == Aim.Me)
            hadItAt = now;
        var (step, why) = TankSwap.Next(new SwapInput
        {
            IsReady = PlayerHasTankStance(),
            MaySwap = Service.Configuration.RotationConfig.SwapsTanks,
            IsBoss = InBossEncounter(),
            HasOther = other is not null,
            Aim = aim,
            MyStacks = StacksOf(me),
            OtherStacks = StacksOf(other),
            OtherTookIt = now - hadItAt < JustNow,
            IsWanted = isWanted,
            OtherHasStance = Fight.OtherTankHasStance,
        });
        var (skill, on) = step switch
        {
            SwapStep.Provoke => (RoleActions.Tank.Provoke, target),
            SwapStep.Shirk when other is not null => (RoleActions.Tank.Shirk, other),
            _ => (0u, target),
        };
        if (skill == 0 || !ActionReady(skill) || !InActionRange(skill, on) || !OwnRotation.Press(skill, on.GameObjectId))
            return false;
        swapUntil = 0;
        return Say($"{skill.ActionName()}: {why.ToLowerInvariant()}");
    }

    private static int StacksOf(IBattleChara? who) => who?.StatusList.Where(x => Weaknesses.Value.Contains(x.StatusId)).Select(x => Math.Max(1, (int)x.Param)).DefaultIfEmpty(0).Max() ?? 0;

    private static bool Consume(IBattleChara me)
    {
        var config = Service.Configuration.RotationConfig;
        var fed = me.StatusList.FirstOrDefault(x => x.StatusId == WellFed)?.RemainingTime ?? 0;
        if (config.Food != 0 && Supplies.WantsFood(config.EatsFood, Fight.InDuty, InCombat(), IsMoving(), fed) && EzThrottler.Throttle("Food", 5000) && UseItem(config.Food))
            return Say($"Eats {NameOf(config.Food)}");
        if (Supplies.WantsHealing(config.UsesPotions, InCombat(), Fight.Threat.Health, Fight.Threat.Loss, Fight.HasHealer || Fight.Rules.Role == FightRole.Healer) && DrinkHealing())
            return true;
        // It holds the character for longer than a skill, so it goes into the biggest gap there is.
        if (!Supplies.WantsStrength(config.UsesStrengthPotions, InBossEncounter(), OwnRotation.BurstLeft, Fight.Lives.FightLeft) || RemainingGCD < 1.2f || me.StatusList.Any(x => x.StatusId == Medicated))
            return false;
        var potion = Items.GetStrongestPotionRow(Player.Job switch
        {
            Job.CNJ or Job.WHM or Job.SCH or Job.AST or Job.SGE => Items.PotionType.Mind,
            Job.THM or Job.BLM or Job.ACN or Job.SMN or Job.RDM or Job.PCT or Job.BLU => Items.PotionType.Int,
            Job.ROG or Job.NIN or Job.VPR or Job.ARC or Job.BRD or Job.MCH or Job.DNC => Items.PotionType.Dex,
            _ => Items.PotionType.Strength,
        });
        return potion != All.Items && UseItem(potion) && Say($"Drinks {NameOf(potion)}");
    }

    private static bool DrinkHealing() => HealingPotions.Value.Select(x => x.RowId).FirstOrDefault(x => CountOf(x) > 0 && UseItem(x)) is > 0 and var potion && Say($"Drinks {NameOf(potion)}");

    private static bool LimitBreak(IBattleChara me)
    {
        var config = Service.Configuration.RotationConfig;
        if (config.LimitBreak == LimitBreakUse.Off || !InCombat() || Fight.Target is not { } target)
            return false;
        var controller = LimitBreakController.Instance();
        var party = GetPartyMembers().Select(x => x.BattleChara).OfType<IBattleChara>().ToArray();
        var isMage = Player.Job is Job.THM or Job.BLM or Job.ACN or Job.SMN or Job.RDM or Job.PCT;
        var isWanted = Supplies.WantsLimitBreak(new LimitBreakInput
        {
            Setting = config.LimitBreak,
            Role = Fight.Rules.Role,
            IsMage = isMage,
            Bars = LimitBreakLevel,
            MostBars = controller->BarCount,
            HasPlayers = Notes.HasPlayers,
            IsBoss = InBossEncounter(),
            HasMelee = party.Any(x => !x.IsDead && x.GameObjectId != me.GameObjectId && x.GetRole() == CombatRole.DPS && ((Job)x.ClassJob.RowId).IsMeleeDps()),
            Enemies = Fight.Attackable.Count(x => Fight.IsFighting(x.GameObjectId) && Vector3.Distance(x.Position, target.Position) < 6),
            FightLeft = Fight.Lives.FightLeft,
            Group = party.Length,
            Dead = party.Count(x => x.IsDead),
            HitForAllIn = Fight.Threat.HitForAllIn,
            AverageHealth = party.Where(x => !x.IsDead && x.MaxHp > 0).Select(x => (float)x.CurrentHp / x.MaxHp).DefaultIfEmpty(1).Average(),
            IsMoving = IsMoving(),
        });
        var skill = LimitBreakAction;
        if (!isWanted || skill == 0 || RemainingGCD > 0.1f || !EzThrottler.Throttle("LimitBreak", 1500))
            return false;
        if (Fight.Rules.Role is FightRole.Tank or FightRole.Healer)
            return ActionManager.Instance()->UseAction(ActionType.Action, skill, me.GameObjectId) && Say("Limit break");
        // Mages choose a place on the ground.
        var place = target.Position;
        var isDone = isMage
            ? ActionManager.Instance()->UseActionLocation(ActionType.Action, skill, me.GameObjectId, &place)
            : ActionManager.Instance()->UseAction(ActionType.Action, skill, target.GameObjectId);
        return isDone && Say("Limit break");
    }

    public static int CountOf(uint item) => InventoryManager.Instance()->GetInventoryItemCount(item) + InventoryManager.Instance()->GetInventoryItemCount(item, true);

    public static string NameOf(uint item) => Svc.Data.GetExcelSheet<Item>().TryGetRow(item, out var row) ? row.Name.ExtractText() : "";

    /// <summary>Meals that the character carries, the best first.</summary>
    public static IEnumerable<uint> Meals() => Svc.Data.GetExcelSheet<Item>().Where(x => x.ItemUICategory.RowId == 46 && CountOf(x.RowId) > 0).OrderByDescending(x => x.LevelItem.RowId).Select(x => x.RowId);

    private static bool UseItem(uint item)
    {
        var id = InventoryManager.Instance()->GetInventoryItemCount(item, true) > 0 ? item + 1_000_000 : item;
        return ActionManager.Instance()->GetActionStatus(ActionType.Item, id) == 0 && ActionManager.Instance()->UseAction(ActionType.Item, id, extraParam: 65535);
    }

    private static bool Say(string what)
    {
        Last = (what, Environment.TickCount64);
        return true;
    }
}
