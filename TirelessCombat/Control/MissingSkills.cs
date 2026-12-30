using ECommons.DalamudServices;
using ECommons.ExcelServices;
using ECommons.GameHelpers;
using ECommons.Throttlers;
using Lumina.Excel.Sheets;
using System.Collections.Generic;
using System.Linq;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;
using WrathCombo.Extensions;

namespace TirelessCombat.Control;

/// <param name="Quest">Empty if the game doesn't say where it comes from.</param>
/// <param name="Place">Where the quest begins.</param>
internal sealed record MissingSkill(uint Id, string Name, int Level, string Quest, string Place);

/// <summary>Skills that the character could have at this level, but hasn't unlocked.</summary>
internal static class MissingSkills
{
    private static MissingSkill[] all = [];
    private static (uint Job, int Level) of;

    public static IReadOnlyList<MissingSkill> All
    {
        get
        {
            if (!Player.Available)
                return [];
            // Quests get done, so it looks again from time to time.
            var now = ((uint)Player.Job, Svc.PlayerState.Level);
            if (of != now || EzThrottler.Throttle("MissingSkills", 5000))
                (of, all) = (now, Find(now.Level));
            return all;
        }
    }

    private static MissingSkill[] Find(int level) =>
    [
        // Spells of a Blue Mage are learned from enemies, not from quests.
        .. (Player.Job is Job.BLU ? [] : OwnRotation.Current?.Skills ?? [])
            .Select(x => ActionWatching.ActionSheet.GetValueOrDefault(x.Id))
            // Without a link it comes on its own with the level, or with another skill.
            .Where(x => x.RowId != 0 && x.UnlockLink.RowId != 0 && x.ClassJobLevel > 0 && x.ClassJobLevel <= level && !CustomComboFunctions.IsActionUnlocked(x.RowId))
            .OrderBy(x => x.ClassJobLevel)
            .Select(x =>
            {
                var quest = Svc.Data.GetExcelSheet<Quest>().TryGetRow(x.UnlockLink.RowId, out var row) ? row : default(Quest?);
                return new MissingSkill(x.RowId, x.Name.ExtractText(), x.ClassJobLevel, quest?.Name.ExtractText().Trim() ?? "",
                    quest?.IssuerLocation.ValueNullable?.Territory.ValueNullable?.PlaceName.ValueNullable?.Name.ExtractText() ?? "");
            }),
    ];
}
