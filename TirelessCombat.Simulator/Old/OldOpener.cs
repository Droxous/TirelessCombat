using System.Runtime.CompilerServices;
using TirelessCombat.Simulator;
using WrathCombo.Combos.PvE;
using WrathCombo.CustomComboNS.Functions;

namespace WrathCombo.CustomComboNS;

/// <summary>
/// What Wrath Combo does with an opener, for Blue Mage only. This job has no simple mode there, just buttons with options,
/// and its opener is one of them. It follows WrathOpener.cs step by step, without the messages and the countdown.
/// </summary>
internal static class OldOpener
{
    /// <summary>Seconds without any skill until it gives up, as it comes after installing.</summary>
    private const double Timeout = 4;

    private const double LongestSkip = 20;

    private static readonly ConditionalWeakTable<World, State> States = [];

    /// <summary>With it Wrath Combo is stronger on average, although not against groups. To compare: set BLU_OPENER to 0.</summary>
    private static readonly bool IsUsed = System.Environment.GetEnvironmentVariable("BLU_OPENER") is not "0";

    /// <summary>
    /// All options of Blue Mage are off after installing, and then its buttons do next to nothing. So all are on here, but for one:
    /// with Gobskin for the group it does nothing else anymore, because it doesn't look whether the barrier is still there.
    /// </summary>
    public static bool IsOn(Preset preset) => preset == Preset.BLU_ST_DPS_Opener ? IsUsed
        : preset != Preset.BLU_AoE_Heal_Gobskin && preset.ToString() is var name && (name.StartsWith("BLU_ST", StringComparison.Ordinal) || name.StartsWith("BLU_AoE", StringComparison.Ordinal));

    /// <summary>A skill was really used.</summary>
    public static void Go(World w, uint skill)
    {
        if (!States.TryGetValue(w, out var state) || state.Opener is not { } opener || state.Step == 0)
            return;
        state.Last = w.Now;
        if (skill != state.Skill && !(opener.AllowUpgradeSteps.Contains(state.Step) && CustomComboFunctions.OriginalHook(state.Skill) == skill))
            return;
        if (++state.Step > opener.OpenerActions.Count)
            state.Reset();
        else
            state.Expect(opener.OpenerActions[state.Step - 1]());
    }

    public static bool Play(WrathOpener opener, ref uint skill)
    {
        var w = Seam.World;
        // As it comes, only against a boss.
        if (!opener.LevelChecked || opener.OpenerActions.Count == 0 || !w.IsBoss)
            return false;
        var state = States.GetOrCreateValue(w);
        state.Opener = opener;
        if (state.Step == 0)
        {
            if (!opener.HasCooldowns() || w.InFight && !opener.AllowReopener)
                return false;
            state.Step = 1;
            state.Last = w.Now;
            state.Expect(opener.OpenerActions[0]());
        }

        if (state.Step == 1 && !opener.HasCooldowns())
        {
            state.Reset();
            return false;
        }

        if (state.Step > 1)
        {
            var isSkipped = opener.SkipSteps.FirstOrDefault(x => x.Steps.Contains(state.Step - 1)) is { Condition: { } skips } && skips();
            if (isSkipped && state.Skipping != state.Step)
                (state.Skipping, state.SkipsUntil) = (state.Step, w.Now + LongestSkip);
            if (state.Skipping != state.Step)
                state.Skipping = 0;
            if (state.Skipping != 0 && w.Now > state.SkipsUntil || !isSkipped && w.Now - state.Last >= Timeout)
            {
                state.Reset();
                return false;
            }
        }

        if (state.Step > opener.OpenerActions.Count)
            return false;
        skill = opener.OpenerActions[state.Step - 1]();
        if (opener.AllowUpgradeSteps.Contains(state.Step))
            skill = CustomComboFunctions.OriginalHook(skill);
        state.Expect(skill);
        if (!opener.SkipSteps.Any(x => x.Steps.Contains(state.Step) && x.Condition()))
            return true;
        state.Step++;
        return false;
    }

    private sealed class State
    {
        public WrathOpener? Opener;
        public int Step;
        public uint Skill;
        public double Last;
        public int Skipping;
        public double SkipsUntil;

        public void Expect(uint skill)
        {
            if (skill != All.Cease)
                this.Skill = skill;
        }

        public void Reset() => (this.Step, this.Skill, this.Skipping) = (0, 0, 0);
    }
}
