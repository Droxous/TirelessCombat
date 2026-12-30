using FFXIVClientStructs.FFXIV.Client.Game;
using System.Linq;
using WrathCombo.CustomComboNS.Functions;
using static WrathCombo.Data.ActionWatching;
using static WrathCombo.Window.Text;

namespace WrathCombo.Extensions;

internal static class UIntExtensions
{
    internal static bool LevelChecked(this uint value) => CustomComboFunctions.ActionLearned(value);

    internal static bool TraitLevelChecked(this uint value) => CustomComboFunctions.TraitLevelChecked(value);

    internal static string ActionName(this uint value) => ActionAndStatusLocalization.GetActionName(value);

    internal static string ItemName(this uint value) => ActionAndStatusLocalization.GetItemName(value);

    internal static ActionAttackType ActionAttackType(this uint value) => (ActionAttackType)(ActionSheet.TryGetValue(value, out var actSheet) ? actSheet.ActionCategory.RowId : 0);

    /// <summary>The recast time that weaponskills and spells share.</summary>
    private const byte SharedRecast = 58;

    /// <summary>It fits in between two turns. Besides abilities these are a few weaponskills and spells that only have a recast time of their own, for example the axes of a Beastmaster.</summary>
    internal static bool GoesBetween(this uint value) =>
        ActionSheet.TryGetValue(value, out var x) && ((ActionAttackType)x.ActionCategory.RowId is Data.ActionWatching.ActionAttackType.Ability
        || x.ClassJobLevel > 0 && x.CooldownGroup is not (0 or SharedRecast) && x.AdditionalCooldownGroup != SharedRecast && (ActionAttackType)x.ActionCategory.RowId is Data.ActionWatching.ActionAttackType.Weaponskill or Data.ActionWatching.ActionAttackType.Spell);

    internal static float ActionRange(this uint value) =>
        ActionManager.GetActionRange(value);

    internal static bool IsGroundTargeted(this uint value) =>
        ActionSheet.FirstOrDefault(x => x.Value.RowId == value).Value.TargetArea;

    internal static bool IsEnemyTargetable(this uint value) =>
        ActionSheet.FirstOrDefault(x => x.Value.RowId == value).Value.CanTargetHostile;

    internal static bool IsFriendlyTargetable(this uint value) =>
        ActionSheet.FirstOrDefault(x => x.Value.RowId == value).Value.CanTargetAlly;

    internal static string TraitName(this uint value) => ActionAndStatusLocalization.GetTraitName(value);
}

internal static class UShortExtensions
{
    internal static string StatusName(this ushort value) => ActionAndStatusLocalization.GetStatusName(value);

    internal static string TraitName(this ushort value) => ActionAndStatusLocalization.GetTraitName(value);
}