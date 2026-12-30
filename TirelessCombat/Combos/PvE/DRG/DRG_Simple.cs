using TirelessCombat.Control;
using TirelessCombat.Core.Jobs;
using WrathCombo.CustomComboNS;
using WrathCombo.Native;
namespace WrathCombo.Combos.PvE;

internal partial class DRG
{
    internal class DRG_ST_SimpleMode : CustomCombo
    {
        protected internal override Preset Preset => Preset.DRG_ST_SimpleMode;

        protected override uint Invoke(uint actionID)
        {
            if (!CustomActionHelper.OneButtonRotationChecker(actionID, CustomActionType.SingleTargetDPS, TrueThrust))
                return actionID;

            ReportDRGPositionalHints();

            if (ContentSpecificActions.TryGet(ref actionID, out uint contentAction))
                return contentAction;

            if (OwnRotation.TakeDragoon(Aimed.Single, ref actionID))
                return actionID;

            if (CanWeaveOgcds())
            {
                if (CanDRGWeave())
                {
                    if (UseBattleLitany())
                        return BattleLitany;

                    if (UseLanceCharge())
                        return LanceCharge;

                    if (UseLifeSurge())
                        return LifeSurge;

                    if (UseMirageDive(ignoreDoubleMirageHold: true))
                        return MirageDive;

                    if (UseGeirskogul())
                        return Geirskogul;

                    if (UseWyrmwind())
                        return WyrmwindThrust;

                    if (UseStarcross())
                        return Starcross;

                    if (UseRiseOfTheDragon())
                        return RiseOfTheDragon;

                    if (UseNastrond())
                        return Nastrond;

                    if (Role.CanFeint() && GroupDamageIncoming())
                        return Role.Feint;

                    if (Role.CanSecondWind(40))
                        return Role.SecondWind;

                    if (Role.CanBloodBath(30))
                        return Role.Bloodbath;

                    if (RoleActions.Melee.CanLegSweep())
                        return Role.LegSweep;
                }

                if (CanDRGWeave(0.8f))
                {
                    if (UseHighJump(allowDoubleMirageHold: false))
                        return OriginalHook(Jump);

                    if (UseDragonfireDive())
                        return DragonfireDive;
                }

                if (UseStardiver() && CanDRGWeave(1.5f, true))
                    return Stardiver;
            }

            return !InMeleeRange() && HasBattleTarget()
                ? OutsideOfMelee(actionID, OutsideOfMeleeOptions.SimpleSt)
                : DoBasicCombo(useTrueNorth: true);
        }
    }

    internal class DRG_AoE_SimpleMode : CustomCombo
    {
        protected internal override Preset Preset => Preset.DRG_AoE_SimpleMode;

        protected override uint Invoke(uint actionID)
        {
            if (!CustomActionHelper.OneButtonRotationChecker(actionID, CustomActionType.AoEDPS, DoomSpike))
                return actionID;

            if (ContentSpecificActions.TryGet(ref actionID, out uint contentAction))
                return contentAction;

            if (OwnRotation.TakeDragoon(Aimed.Group, ref actionID))
                return actionID;

            if (CanWeaveOgcds())
            {
                if (CanDRGWeave())
                {
                    if (UseBattleLitany())
                        return BattleLitany;

                    if (UseLanceCharge())
                        return LanceCharge;

                    if (UseLifeSurge(true))
                        return LifeSurge;

                    if (UseMirageDive(true, true))
                        return MirageDive;

                    if (UseGeirskogul())
                        return Geirskogul;

                    if (UseWyrmwind())
                        return WyrmwindThrust;

                    if (UseStarcross())
                        return Starcross;

                    if (UseRiseOfTheDragon())
                        return RiseOfTheDragon;

                    if (UseNastrond())
                        return Nastrond;

                    if (Role.CanSecondWind(40))
                        return Role.SecondWind;

                    if (Role.CanBloodBath(30))
                        return Role.Bloodbath;

                    if (RoleActions.Melee.CanLegSweep())
                        return Role.LegSweep;
                }

                if (CanDRGWeave(0.8f))
                {
                    if (UseHighJump(true))
                        return OriginalHook(Jump);

                    if (UseDragonfireDive())
                        return DragonfireDive;
                }

                if (UseStardiver() && CanDRGWeave(1.5f, true))
                    return Stardiver;
            }

            return !InActionRange(DoomSpike) && HasBattleTarget()
                ? OutsideOfMelee(actionID, OutsideOfMeleeOptions.SimpleAoE)
                : DoBasicCombo(onAoE: true, includeDisembowel: true);
        }
    }
}
