namespace ECommons.Hooks.ActionEffectTypes;

/// <summary>
///     What one part of an action does to its target. Replaces the list ECommons ships, which has another license.
///     Only the kinds Tireless Combat reads are named. The full list is in <c>WrathCombo.Data.ActionEffectType</c>.
/// </summary>
public enum ActionEffectType : byte
{
    Nothing = 0,
    Miss = 1,
    Damage = 3,
    Heal = 4,
    BlockedDamage = 5,
    ParriedDamage = 6,
}
