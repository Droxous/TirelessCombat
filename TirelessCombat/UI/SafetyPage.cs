using Dalamud.Interface.Utility.Raii;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using Genesis;
using System.Linq;
using TirelessCombat.Control;
using TirelessCombat.Core;
using WrathCombo.AutoRotation;
using WrathCombo.Extensions;
using WrathCombo.Services;

namespace TirelessCombat.UI;

/// <summary>What keeps the character and the group alive.</summary>
internal static class SafetyPage
{
    public static void Draw()
    {
        var config = Service.Configuration.RotationConfig;
        var changed = false;
        DrawState();

        Widgets.Section("Care");
        var care = (int)config.Care;
        Widgets.Segments("care", ["When needed", "Always careful", "Never"], ref care);
        if (care != (int)config.Care)
        {
            config.Care = (CareMode)care;
            changed = true;
        }

        Widgets.TextWrapped(config.Care switch
        {
            CareMode.Always => "Heals come earlier, defensive skills are used sooner, and no further enemies are pulled during a fight.",
            CareMode.Never => "It never becomes more careful, however hard the fights were.",
            _ => "It becomes careful where your group had a hard time lately: earlier heals, more defence, and no further enemies during a fight.",
        }, Theme.Colors.Muted);
        changed |= Widgets.CheckRow("Check pulls", ref config.ChecksPulls, "During a fight it doesn't pull further enemies if your group could die from it. It has to know these enemies from earlier fights.");
        changed |= Widgets.CheckRow("Change places with the other tank", ref config.SwapsTanks, "Takes the boss when hits have made the other tank weak, and gives it away when you are the weak one. Needs your tank stance, and it has to fight for you. Off at first, because other players may have agreed on something else. With /tcombat swap you do it once, whenever you want.");

        Widgets.Section("Plan");
        changed |= Widgets.CheckRow("Save the burst for the right moment", ref config.PlansFights, "It waits a little when the enemy is about to go away or to become weak, or when your group bursts soon. It never waits so long that a use is lost.");
        changed |= Widgets.CheckRow("Learn from fights", ref config.Learns, "How hard enemies hit, how long they live, when bosses go away, and how your group does. It stays on this computer and contains no names of players.");
        using (ImRaii.Disabled(Notes.Learned.Enemies.Count == 0 && Notes.Learned.Places.Count == 0))
        {
            if (ImGui.Button("Forget what it learned"))
                ImGui.OpenPopup("forget");
        }

        using (var popup = ImRaii.Popup("forget"))
        {
            if (popup)
            {
                ImGui.TextUnformatted($"It knows {Notes.Learned.Enemies.Count} enemies and {Notes.Learned.Places.Count} places. This can't be undone.");
                if (Widgets.DangerButton("Forget all of it"))
                {
                    Notes.Forget();
                    ImGui.CloseCurrentPopup();
                }
            }
        }

        changed |= DrawSupplies(config);
        changed |= DrawSpared(config);
        if (changed)
            Service.Configuration.Save();
    }

    private static void DrawState()
    {
        using var card = Widgets.Card(null, Extras.IsEmergency);
        ImGui.TextUnformatted(Extras.IsEmergency ? "Emergency" : Notes.IsWeak ? "Careful" : "Normal");
        Widgets.TextWrapped(Extras.IsEmergency
            ? "It uses everything that keeps you and your group alive."
            : Notes.IsWeak ? "Earlier heals and more defence." : "Heals and defence as usual.", Theme.Colors.Muted);
        if (PullText() is { } pull)
            Widgets.TextWrapped(pull, Fight.NextPull.Verdict == PullVerdict.Dangerous ? Theme.Warning : Theme.Colors.Muted);
        if (Extras.IsEmergency)
        {
            if (ImGui.Button("Stop"))
                Extras.StopEmergency();
        }
        else if (Widgets.PrimaryButton("Emergency"))
            Extras.CallEmergency();
        Widgets.Tooltip("For eight seconds it uses all heals and defensive skills it would otherwise save. It also works while you press the buttons yourself. Put /tcombat save into a macro to have it on your hotbar.");
    }

    /// <summary>What is known about the closest enemies that don't fight yet. Null if there are none.</summary>
    public static string? PullText()
    {
        var (next, size) = (Fight.NextPull, Fight.NextPullSize);
        if (size == 0)
            return null;
        var what = size == 1 ? "The next enemy" : $"The next {size} enemies";
        return next.Verdict switch
        {
            PullVerdict.Safe => $"{what}: safe. About {next.Seconds:0} s.{Most(next.Most)}",
            PullVerdict.Tight => $"{what}: tight. About {next.Lowest:P0} health left at the worst moment.{Most(next.Most)}",
            PullVerdict.Dangerous => $"{what}: dangerous.{Most(next.Most)}",
            _ => null,
        };
    }

    private static string Most(int most) => most switch
    {
        0 => "",
        >= 15 => "",
        _ => $" Up to {most} like these should work.",
    };

    private static bool DrawSupplies(AutoRotationConfig config)
    {
        Widgets.Section("Food, potions and limit break");
        Widgets.TextWrapped("Only when it fights for you. All of it is off until you turn it on.", Theme.Colors.Muted);
        var changed = Widgets.CheckRow("Eat before fights in a duty", ref config.EatsFood, "When no meal is active, or it ends within a few minutes.");
        if (config.EatsFood)
        {
            Widgets.ComboRow("Meal", config.Food == 0 ? "Choose one" : $"{Extras.NameOf(config.Food)} ({Extras.CountOf(config.Food)})", () =>
            {
                foreach (var meal in Extras.Meals().ToArray())
                {
                    if (!ImGui.Selectable($"{Extras.NameOf(meal)} ({Extras.CountOf(meal)})###{meal}", meal == config.Food))
                        continue;
                    config.Food = meal;
                    changed = true;
                }
            }, "The meals in your bags.");
            if (config.Food != 0 && Extras.CountOf(config.Food) == 0)
                Widgets.TextWrapped("There is none left.", Theme.Warning);
        }

        changed |= Widgets.CheckRow("Drink healing potions", ref config.UsesPotions, "When your health is low and nobody heals you in time.");
        changed |= Widgets.CheckRow("Drink potions that make you stronger", ref config.UsesStrengthPotions, "The best one in your bags, in the burst against a boss.");
        var use = (int)config.LimitBreak;
        ImGui.TextUnformatted("Limit break");
        Widgets.Segments("limitbreak", ["Never", "Without other players", "Always"], ref use);
        if (use != (int)config.LimitBreak)
        {
            config.LimitBreak = (LimitBreakUse)use;
            changed = true;
        }

        return changed;
    }

    /// <summary>Some quests want an enemy to be weakened, not killed.</summary>
    private static bool DrawSpared(AutoRotationConfig config)
    {
        using var pushed = ImRaii.PushId("spared");
        Widgets.Section("Only weaken");
        Widgets.TextWrapped("For quests in which an enemy must not die. It stops at the health you set here. Damage over time that is already on the enemy goes on.", Theme.Colors.Muted);
        var changed = false;
        uint? removed = null;
        foreach (var kind in config.Spared.Keys.ToArray())
        {
            using var row = ImRaii.PushId((int)kind);
            var percent = config.Spared[kind];
            if (Widgets.NumberRow(TargetsPage.NameOfKind(kind), ref percent, 1, 99, 1, "%d%% health"))
            {
                config.Spared[kind] = percent;
                changed = true;
            }

            if (ImGui.Button("Remove"))
                removed = kind;
        }

        if (removed is { } gone)
            changed |= config.Spared.Remove(gone);
        var target = Svc.Targets.Target;
        var isGood = target is not null && target.IsHostile() && !config.Spared.ContainsKey(target.BaseId);
        using (ImRaii.Disabled(!isGood))
        {
            if (ImGui.Button(isGood ? $"Add {target!.Name.TextValue}###add" : "Select an enemy to add it###add") && isGood)
            {
                config.Spared[target!.BaseId] = 30;
                changed = true;
            }
        }

        return changed;
    }
}
