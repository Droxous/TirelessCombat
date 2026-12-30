using TirelessCombat.Control;
using TirelessCombat.Core.Jobs;
using WrathCombo.CustomComboNS;
using WrathCombo.Extensions;
using WrathCombo.Native;
using static WrathCombo.Combos.PvE.PLD.Config;
namespace WrathCombo.Combos.PvE;

internal partial class PLD
{
    internal class PLD_ST_SimpleMode : CustomCombo
    {
        protected internal override Preset Preset => Preset.PLD_ST_SimpleMode;

        protected override uint Invoke(uint actionID)
        {
            if (!CustomActionHelper.OneButtonRotationChecker(actionID, CustomActionType.SingleTargetDPS, FastBlade)) return actionID;

            const Combo comboFlags = Combo.ST | Combo.Simple;

            if (IsEnabled(Preset.PLD_BlockForWings) &&
                (LocalPlayer.HasStatus(Buffs.PassageOfArms) || JustUsed(PassageOfArms)))
                return All.Cease;

            if (ContentSpecificActions.TryGet(ref actionID, out uint contentAction))
                return contentAction;

            if (OwnRotation.TakePaladin(Aimed.Single, ref actionID))
                return actionID;

            if (PLD_ST_MitOptions != 1 || P.UIHelper.PresetControlled(Preset)?.enabled == true)
            {
                if (TryUseMits(RotationMode.Simple, ref actionID))
                    return actionID;
            }
            
            if (TryOGCDAttacks(comboFlags, ref actionID))
                return actionID;
            
            if (TryGCDAttacks(comboFlags, ref actionID))
                return actionID;

            return STCombo;
        }
    }

    internal class PLD_AoE_SimpleMode : CustomCombo
    {
        protected internal override Preset Preset => Preset.PLD_AoE_SimpleMode;

        protected override uint Invoke(uint actionID)
        {
            if (!CustomActionHelper.OneButtonRotationChecker(actionID, CustomActionType.AoEDPS, TotalEclipse)) return actionID;

            const Combo comboFlags = Combo.AoE | Combo.Simple;

            if (IsEnabled(Preset.PLD_BlockForWings) &&
                (LocalPlayer.HasStatus(Buffs.PassageOfArms) || JustUsed(PassageOfArms, 0.5f)))
                return All.Cease;


            if (ContentSpecificActions.TryGet(ref actionID, out uint contentAction))
                return contentAction;

            if (OwnRotation.TakePaladin(Aimed.Group, ref actionID))
                return actionID;

            if (PLD_AoE_MitOptions != 1 || P.UIHelper.PresetControlled(Preset)?.enabled == true)
            {
                if (TryUseMits(RotationMode.Simple, ref actionID))
                    return actionID;
            }
            if (TryOGCDAttacks(comboFlags, ref actionID))
                return actionID;
            
            if (TryGCDAttacks(comboFlags, ref actionID))
                return actionID;

            return AoECombo;
        }
    }
}
