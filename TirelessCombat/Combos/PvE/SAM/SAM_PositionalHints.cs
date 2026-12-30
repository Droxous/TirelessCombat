using TirelessCombat.Control;
using TirelessCombat.Core;
using TirelessCombat.Core.Jobs;
using WrathCombo.Extensions;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;

namespace WrathCombo.Combos.PvE;

internal partial class SAM
{
    internal static void TickPositionalHints()
    {
        if (IsEnabled(Preset.SAM_ST_SimpleMode))
            ReportSAMPositionalHints(true, true);
        else if (IsEnabled(Preset.SAM_ST_AdvancedMode))
            ReportSAMPositionalHints(
                IsEnabled(Preset.SAM_ST_Adv_Gekko),
                IsEnabled(Preset.SAM_ST_Adv_Kasha));
    }

    private static void ReportSAMPositionalHints(bool useGekko, bool useKasha)
    {
        if (!CanReportPositionalHints())
            return;

        if (TryReportOpenerPositionalHint(Opener(), TryReportSAMActionPositional))
            return;

        if (OwnRotation.IsPlaying)
        {
            ReportOwnHints();
            return;
        }

        if (LocalPlayer.HasStatus(Buffs.MeikyoShisui))
        {
            ReportSAMMeikyoHints(useGekko, useKasha);
            return;
        }

        switch (ComboAction)
        {
            case Jinpu when useGekko && ActionLearned(Gekko):
                ReportUpcomingPositional(PositionalDirection.Rear, Gekko, 1);
                break;

            case Shifu when useKasha && ActionLearned(Kasha):
                ReportUpcomingPositional(PositionalDirection.Flank, Kasha, 1);
                break;

            case Hakaze or Gyofu:
                ReportSAMFinisherPath(useGekko, useKasha, 2);
                break;

            default:
                ReportSAMFinisherPath(useGekko, useKasha, 3);
                break;
        }
    }

    /// <summary>The own rotation goes other ways after Hakaze.</summary>
    private static void ReportOwnHints()
    {
        var next = OwnRotation.Current!.NextTurn(OwnRotation.Battle, Aimed.Single).Skill;
        // Until the last hit of the combo.
        var (hit, turns) = next switch
        {
            Gekko or Kasha => (next, 1),
            Jinpu => (Gekko, 2),
            Shifu => (Kasha, 2),
            Hakaze or Gyofu => (Samurai.WayOf(OwnRotation.Battle) switch { Jinpu => Gekko, Shifu => Kasha, _ => 0u }, 3),
            _ => (0u, 0),
        };
        if (hit == 0 || !ActionLearned(hit))
            ClearUpcomingPositional();
        else
            ReportUpcomingPositional(hit == Gekko ? PositionalDirection.Rear : PositionalDirection.Flank, hit, turns);
    }

    private static void ReportSAMMeikyoHints(bool useGekko, bool useKasha)
    {
        if (useGekko && ActionLearned(Gekko) && (!HasGetsu || !LocalPlayer.HasStatus(Buffs.Fugetsu)))
            ReportUpcomingPositional(PositionalDirection.Rear, Gekko, 1);
        else if (useKasha && ActionLearned(Kasha) && (!HasKa || !LocalPlayer.HasStatus(Buffs.Fuka)))
            ReportUpcomingPositional(PositionalDirection.Flank, Kasha, 1);
        else if (SenCount is 3)
        {
            // Burst Meikyo: Iaijutsu this GCD, then Gekko/Kasha. Publish that positional now.
            if (useGekko && ActionLearned(Gekko))
                ReportUpcomingPositional(PositionalDirection.Rear, Gekko, 2);
            else if (useKasha && ActionLearned(Kasha))
                ReportUpcomingPositional(PositionalDirection.Flank, Kasha, 2);
            else
                ClearUpcomingPositional();
        }
        else
            ClearUpcomingPositional();
    }

    // Same order as DoBasicCombo Hakaze branch: Yukikaze → Kasha → Gekko.
    private static void ReportSAMFinisherPath(bool useGekko, bool useKasha, int gcdsUntil)
    {
        float fugetsuRemaining = LocalPlayer.Status(Buffs.Fugetsu).RemainingTimeOrZero();
        float fukaRemaining = LocalPlayer.Status(Buffs.Fuka).RemainingTimeOrZero();
        bool refreshFugetsu = fugetsuRemaining <= fukaRemaining;
        bool refreshFuka = fukaRemaining <= fugetsuRemaining;

        if (ActionLearned(Yukikaze) && !HasSetsu &&
            (!useGekko || !ActionLearned(Gekko) || fugetsuRemaining > 7) &&
            (!useKasha || !ActionLearned(Kasha) || fukaRemaining > 7))
        {
            ClearUpcomingPositional();
            return;
        }

        if (useKasha &&
            ActionLearned(Shifu) &&
            ((OnTargetsFlank() || OnTargetsFront()) && !HasKa && ActionLearned(Kasha) ||
             OnTargetsRear() && HasGetsu && ActionLearned(Kasha) ||
             !LocalPlayer.HasStatus(Buffs.Fuka) ||
             SenCount is 3 && refreshFuka ||
             !ActionLearned(Gekko)))
        {
            ReportUpcomingPositional(PositionalDirection.Flank, Kasha, gcdsUntil);
            return;
        }

        if (useGekko &&
            ActionLearned(Jinpu) &&
            (!ActionLearned(Kasha) && ActionLearned(Gekko) ||
             (OnTargetsRear() || OnTargetsFront()) && !HasGetsu && ActionLearned(Gekko) ||
             OnTargetsFlank() && HasKa && ActionLearned(Gekko) ||
             !LocalPlayer.HasStatus(Buffs.Fugetsu) ||
             SenCount is 3 && refreshFugetsu))
        {
            ReportUpcomingPositional(PositionalDirection.Rear, Gekko, gcdsUntil);
            return;
        }

        ClearUpcomingPositional();
    }

    private static bool TryReportSAMActionPositional(uint action, int gcdsUntil)
    {
        switch (action)
        {
            case Gekko:
                ReportUpcomingPositional(PositionalDirection.Rear, Gekko, gcdsUntil);
                return true;

            case Kasha:
                ReportUpcomingPositional(PositionalDirection.Flank, Kasha, gcdsUntil);
                return true;

            default:
                return false;
        }
    }
}
