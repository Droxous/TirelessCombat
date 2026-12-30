using System.Collections.Generic;
using System.Linq;
using TirelessCombat.Core.Jobs;
using WrathCombo.Data;
using GameSkill = Lumina.Excel.Sheets.Action;

namespace TirelessCombat.Control;

/// <summary>Finds skills that a patch has changed, before a rotation quietly plays wrong.</summary>
internal static class SkillCheck
{
    private static readonly Dictionary<string, string[]> Known = [];

    /// <summary>The changes for the job of this moment. Empty if everything is as the rotation expects it.</summary>
    public static string[] Changes
    {
        get
        {
            if (OwnRotation.Current is not { About: var sources, Skills: var facts })
                return [];
            if (!Known.TryGetValue(sources.Job, out var changes))
                Known[sources.Job] = changes = [.. facts.SelectMany(x => x.Changes(Read(x.Id)))];
            return changes;
        }
    }

    private static SkillFact? Read(uint id)
    {
        if (!ActionWatching.ActionSheet.TryGetValue(id, out var skill) || skill.ClassJobLevel == 0)
            return null;
        return new SkillFact(id, skill.Name.ExtractText(), skill.ClassJobLevel, KindOf(skill), skill.Recast100ms / 10f,
            // -1 is the reach of the weapon: 25 yalms for a bow, a gun and throwing weapons, 3 for all others.
            skill.Range < 0 ? skill.ClassJobCategory.Value is { BRD: true } or { MCH: true } or { DNC: true } ? 25 : 3 : skill.Range, skill.EffectRange,
            skill.CastType switch { 2 or 5 or 7 => SkillShape.Circle, 3 or 13 => SkillShape.Cone, 4 or 12 => SkillShape.Line, _ => SkillShape.One }, skill.Cast100ms / 10f);
    }

    private static SkillKind KindOf(GameSkill skill) => skill.ActionCategory.RowId switch
    {
        2 => SkillKind.Spell,
        3 => SkillKind.Weaponskill,
        _ => SkillKind.Ability,
    };
}
