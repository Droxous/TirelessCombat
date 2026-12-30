using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using System;
using System.Collections.Generic;
using System.Linq;
using TirelessCombat.Core.Jobs;
using WrathCombo.AutoRotation;
using WrathCombo.Combos.PvE;
using WrathCombo.Data;
using WrathCombo.Extensions;
using WrathCombo.Services;
using static WrathCombo.CustomComboNS.Functions.CustomComboFunctions;
using GameActions = FFXIVClientStructs.FFXIV.Client.Game.ActionManager;

namespace TirelessCombat.Control;

/// <summary>Shows the real fight to the rotations.</summary>
internal sealed unsafe class LiveBattle(uint first) : IBattle
{
    /// <summary>Which enemies a skill reaches doesn't change within a picture, and is asked several times.</summary>
    private readonly Dictionary<(uint Skill, ulong Target), int> hits = [];
    private ulong frame;

    public int Level => Player.Level;

    public bool InFight => InCombat();

    /// <summary>A Blue Mage can only use the spells that are in the active set.</summary>
    public bool Knows(uint skill) => ActionLearned(skill) && GetActionLevel(skill) <= this.Level && (!IsBlueMageSpellbookAction(skill) || IsSpellActive(skill));

    public uint Now(uint skill) => OriginalHook(skill);

    public float Wait(uint skill)
    {
        var cooldown = GetCooldown(skill);
        var wait = cooldown.HasCharges ? cooldown.RemainingCharges > 0 ? 0 : cooldown.ChargeCooldownRemaining : cooldown.CooldownRemaining;
        // Weaponskills and spells wait for the next turn anyway.
        return Math.Max(0, skill.GoesBetween() ? wait : wait - this.TurnLeft);
    }

    public float WaitForAll(uint skill) => Math.Max(0, GetCooldown(skill).CooldownRemaining);

    public int Charges(uint skill) => (int)GetCooldown(skill).RemainingCharges;

    public float TurnLeft => Math.Max(0, RemainingGCD);

    public float Turn => GameActions.GetAdjustedRecastTime(FFXIVClientStructs.FFXIV.Client.Game.ActionType.Action, first) is > 0 and var time ? time / 1000f : 2.5f;

    public float Locked
    {
        get
        {
            var cast = LocalPlayer is { IsCasting: true } me ? me.TotalCastTime - me.CurrentCastTime : 0;
            return Math.Max(cast, GameActions.Instance()->AnimationLock);
        }
    }

    public int Woven => ActionWatching.WeaveActions.Count;

    public int MaxWoven => Service.Configuration.MaximumWeavesPerWindow;

    public bool HasWoven(uint skill) => HasWeavedAction(skill);

    public uint Combo => ComboTimer > 0 ? ComboAction : 0;

    public float Mine(uint status) => LeftOf(LocalPlayer.Status(status));

    /// <summary>Some effects stay until they are taken away, and the game shows 0 for them.</summary>
    public static float LeftOf(Dalamud.Game.ClientState.Statuses.IStatus? status) => status switch
    {
        null => 0,
        { RemainingTime: 0 } => 9999,
        _ => status.RemainingTimeOrZero(),
    };

    public int Stacks(uint status) => LocalPlayer.Status(status).Stacks;

    // Reprisal doesn't add up, so it doesn't matter who used it.
    public float OnTarget(uint status) => CurrentTarget.Status(status, status == Role.HasReprisal).RemainingTimeOrZero();

    public float Count(Gauge gauge) => gauge switch
    {
        Gauge.Focus => GetJobGauge<DRGGauge>().FirstmindsFocusCount,
        Gauge.Dragon => GetJobGauge<DRGGauge>().LOTDTimer / 1000f,
        Gauge.Oath => GetJobGauge<PLDGauge>().OathGauge,
        Gauge.Beast => GetJobGauge<WARGauge>().BeastGauge,
        Gauge.Blood => GetJobGauge<DRKGauge>().Blood,
        Gauge.Darkside => GetJobGauge<DRKGauge>().DarksideTimeRemaining / 1000f,
        Gauge.DarkArts => GetJobGauge<DRKGauge>().HasDarkArts ? 1 : 0,
        Gauge.Cartridges => GetJobGauge<GNBGauge>().Ammo,
        Gauge.Lilies => GetJobGauge<WHMGauge>().Lily,
        Gauge.BloodLilies => GetJobGauge<WHMGauge>().BloodLily,
        Gauge.NextLily => Math.Max(0, 20 - GetJobGauge<WHMGauge>().LilyTimer / 1000f),
        Gauge.Addersgall => GetJobGauge<SGEGauge>().Addersgall,
        Gauge.NextAddersgall => Math.Max(0, 20 - GetJobGauge<SGEGauge>().AddersgallTimer / 1000f),
        Gauge.Addersting => GetJobGauge<SGEGauge>().Addersting,
        Gauge.DamageCard => GetJobGauge<ASTGauge>().DrawnCards[0] switch { CardType.Balance => 1, CardType.Spear => 2, _ => 0 },
        Gauge.GuardCard => GetJobGauge<ASTGauge>().DrawnCards[1] switch { CardType.Arrow => 1, CardType.Bole => 2, _ => 0 },
        Gauge.HealCard => GetJobGauge<ASTGauge>().DrawnCards[2] switch { CardType.Spire => 1, CardType.Ewer => 2, _ => 0 },
        Gauge.CrownCard => GetJobGauge<ASTGauge>().DrawnCrownCard switch { CardType.Lord => 1, CardType.Lady => 2, _ => 0 },
        Gauge.Flow => GetJobGauge<SCHGauge>().Aetherflow,
        Gauge.Faerie => HasPetPresent() ? 1 : 0,
        Gauge.FaeriePower => GetJobGauge<SCHGauge>().FairyGauge,
        Gauge.Seraph => GetJobGauge<SCHGauge>().SeraphTimer / 1000f,
        Gauge.Soul => GetJobGauge<RPRGauge>().Soul,
        Gauge.Shroud => GetJobGauge<RPRGauge>().Shroud,
        Gauge.Lemure => GetJobGauge<RPRGauge>().LemureShroud,
        Gauge.Void => GetJobGauge<RPRGauge>().VoidShroud,
        Gauge.Coils => GetJobGauge<VPRGauge>().RattlingCoilStacks,
        Gauge.Offerings => GetJobGauge<VPRGauge>().SerpentOffering,
        Gauge.Tribute => GetJobGauge<VPRGauge>().AnguineTribute,
        Gauge.DoubleBlade => (int)GetJobGauge<VPRGauge>().DreadCombo,
        Gauge.WhiteMana => GetJobGauge<RDMGauge>().WhiteMana,
        Gauge.BlackMana => GetJobGauge<RDMGauge>().BlackMana,
        Gauge.ManaStacks => GetJobGauge<RDMGauge>().ManaStacks,
        Gauge.Element => GetJobGauge<BLMGauge>() is { InUmbralIce: true } x ? -x.UmbralIceStacks : GetJobGauge<BLMGauge>().AstralFireStacks,
        Gauge.Hearts => GetJobGauge<BLMGauge>().UmbralHearts,
        Gauge.Souls => GetJobGauge<BLMGauge>().AstralSoulStacks,
        Gauge.Polyglot => GetJobGauge<BLMGauge>().PolyglotStacks,
        Gauge.NextPolyglot => GetJobGauge<BLMGauge>().EnochianTimer / 1000f,
        Gauge.Paradox => GetJobGauge<BLMGauge>().IsParadoxActive ? 1 : 0,
        Gauge.Helper => SMN.NeedToSummon ? 0 : 1,
        Gauge.Trance => GetJobGauge<SMNGauge>() is { AttunementTimerRemaining: 0 } x ? x.SummonTimerRemaining / 1000f : 0,
        Gauge.Aetherflow => GetJobGauge<SMNGauge>().AetherflowStacks,
        Gauge.Attunement => GetJobGauge<SMNGauge>().AttunementCount,
        Gauge.Ruby => GetJobGauge<SMNGauge>().IsIfritReady ? 1 : 0,
        Gauge.Topaz => GetJobGauge<SMNGauge>().IsTitanReady ? 1 : 0,
        Gauge.Emerald => GetJobGauge<SMNGauge>().IsGarudaReady ? 1 : 0,
        Gauge.Palette => GetJobGauge<PCTGauge>().PalleteGauge,
        Gauge.Paint => GetJobGauge<PCTGauge>().Paint,
        Gauge.Creature => GetJobGauge<PCTGauge>().CreatureMotifDrawn ? 1 : 0,
        Gauge.Weapon => GetJobGauge<PCTGauge>().WeaponMotifDrawn ? 1 : 0,
        Gauge.Landscape => GetJobGauge<PCTGauge>().LandscapeMotifDrawn ? 1 : 0,
        Gauge.Portrait => GetJobGauge<PCTGauge>() is { MooglePortraitReady: true } or { MadeenPortraitReady: true } ? 1 : 0,
        Gauge.Chakra => GetJobGauge<MNKGauge>().Chakra,
        Gauge.LunarNadi => GetJobGauge<MNKGauge>().Nadi.HasFlag(Nadi.Lunar) ? 1 : 0,
        Gauge.SolarNadi => GetJobGauge<MNKGauge>().Nadi.HasFlag(Nadi.Solar) ? 1 : 0,
        Gauge.OpoOpoFury => GetJobGauge<MNKGauge>().OpoOpoFury,
        Gauge.RaptorFury => GetJobGauge<MNKGauge>().RaptorFury,
        Gauge.CoeurlFury => GetJobGauge<MNKGauge>().CoeurlFury,
        Gauge.OpoOpoChakra => GetJobGauge<MNKGauge>().BeastChakra.Count(x => x == BeastChakra.OpoOpo),
        Gauge.RaptorChakra => GetJobGauge<MNKGauge>().BeastChakra.Count(x => x == BeastChakra.Raptor),
        Gauge.CoeurlChakra => GetJobGauge<MNKGauge>().BeastChakra.Count(x => x == BeastChakra.Coeurl),
        Gauge.Blitz => GetJobGauge<MNKGauge>().BlitzTimeRemaining / 1000f,
        Gauge.Kenki => GetJobGauge<SAMGauge>().Kenki,
        Gauge.Meditation => GetJobGauge<SAMGauge>().MeditationStacks,
        Gauge.Setsu => GetJobGauge<SAMGauge>().HasSetsu ? 1 : 0,
        Gauge.Getsu => GetJobGauge<SAMGauge>().HasGetsu ? 1 : 0,
        Gauge.Ka => GetJobGauge<SAMGauge>().HasKa ? 1 : 0,
        Gauge.Ninki => GetJobGauge<NINGauge>().Ninki,
        Gauge.Kazematoi => GetJobGauge<NINGauge>().Kazematoi,
        Gauge.Song => (int)GetJobGauge<BRDGauge>().Song,
        Gauge.SongLeft => GetJobGauge<BRDGauge>().SongTimer / 1000f,
        Gauge.Repertoire => GetJobGauge<BRDGauge>().Repertoire,
        Gauge.SoulVoice => GetJobGauge<BRDGauge>().SoulVoice,
        Gauge.Coda => GetJobGauge<BRDGauge>().Coda.Count(x => x != Dalamud.Game.ClientState.JobGauge.Enums.Song.None),
        Gauge.Heat => GetJobGauge<MCHGauge>().Heat,
        Gauge.Battery => GetJobGauge<MCHGauge>().Battery,
        Gauge.Robot => GetJobGauge<MCHGauge>().IsRobotActive ? Math.Max(0.1f, GetJobGauge<MCHGauge>().SummonTimeRemaining / 1000f) : 0,
        Gauge.Feathers => GetJobGauge<DNCGauge>().Feathers,
        Gauge.Esprit => GetJobGauge<DNCGauge>().Esprit,
        Gauge.DanceSteps => GetJobGauge<DNCGauge>().CompletedSteps,
        Gauge.NextStep => GetJobGauge<DNCGauge>().IsDancing ? GetJobGauge<DNCGauge>().NextStep : 0,
        Gauge.Attackers => Fight.Threat.Attackers,
        Gauge.Alone => Fight.InDuty && GetPartyMembers().Count <= 1 && ActionReady(BlueMage.BasicInstinct) ? 1 : 0,
        Gauge.OwnHealth => Fight.Threat.Health,
        Gauge.PlayerPower => BST.JobGauge.PlayerTP,
        Gauge.BeastPower => BST.JobGauge.BeastTP,
        Gauge.MasterInstinct => BST.JobGauge.MasterInstinct,
        Gauge.PetInstinct => BST.JobGauge.PetInstinct,
        Gauge.ComboChain => BST.JobGauge.Chain,
        Gauge.HasBeast => BST.CurrentPetIsBMPet ? 1 : 0,
        Gauge.Horn => BST.JobGauge.BattleHorn,
        Gauge.BeastAffinity => BST.TrickType switch { BST.TrickTypes.Volant => 1, BST.TrickTypes.Rampant => 2, BST.TrickTypes.Durant => 3, BST.TrickTypes.Eldritch => 4, _ => 0 },
        Gauge.DeadlyRelease => BST.CurrentPetReleaseAction == BST.TemperedReleaseActions.Wespe_FinalSting ? 1 : 0,
        Gauge.Beasts => (GameActions.Instance()->BeastmasterPets[0] != 0 ? 1 : 0) + (GameActions.Instance()->BeastmasterPets[1] != 0 ? 2 : 0) + (GameActions.Instance()->BeastmasterPets[2] != 0 ? 4 : 0),
        _ => 0,
    };

    public int Mana => (int)(LocalPlayer?.CurrentMp ?? 0);

    public int ManaFor(uint skill) => GetResourceCost(skill);

    public bool HasTarget => HasBattleTarget() && !TargetIsDead();

    public bool InReach(uint skill) => InActionRange(skill) && !this.WouldPull(skill);

    public int Hits(uint skill)
    {
        if (!ActionWatching.ActionSheet.TryGetValue(skill, out var sheet) || this.WouldPull(skill))
            return 0;
        if (sheet.CastType == 1)
            return InActionRange(skill) ? 1 : 0;
        return this.Remember(skill, false, () => EnemiesInRange(skill, CurrentTarget).Count(x => !x.IsDead));
    }

    public bool IsMoving => TimeMoving > TimeSpan.Zero;

    public float FightTime => (float)CombatEngageDuration().TotalSeconds;

    public float TargetLife => CurrentTarget is { } target ? Fight.Lives.LifeOf(target.GameObjectId) : float.PositiveInfinity;

    public float FightLeft => Fight.Lives.FightLeft;

    public bool CanSpread(uint skill, uint status, float life) => this.Spread(skill, status, life) is not null;

    /// <summary>Another enemy for this skill. Only while the plugin does the choosing: whoever presses the buttons wants to hit what is selected.</summary>
    public IBattleChara? Spread(uint skill, uint status, float life) => !Fight.Presses
        ? null
        : Fight.Attackable.FirstOrDefault(x => x.GameObjectId != CurrentTarget?.GameObjectId && Fight.IsFighting(x.GameObjectId) && InActionRange(skill, x)
            && IsInLineOfSight(x) && !x.HasStatus(status) && Fight.Lives.LifeOf(x.GameObjectId) > life);

    /// <summary>Who presses the buttons may pull. The plugin only if it is allowed.</summary>
    private bool WouldPull(uint skill) =>
        Fight.Presses && ActionWatching.ActionSheet.TryGetValue(skill, out var sheet) && sheet.CastType > 1
        && this.Remember(skill, true, () => Fight.WouldPull(skill, CurrentTarget) ? 1 : 0) == 1;

    private int Remember(uint skill, bool isPull, Func<int> look)
    {
        var current = Svc.PluginInterface.UiBuilder.FrameCount;
        if (current != this.frame)
        {
            this.frame = current;
            this.hits.Clear();
        }

        // The highest bit keeps both questions apart.
        var key = (isPull ? skill | 0x80000000 : skill, CurrentTarget?.GameObjectId ?? 0);
        if (!this.hits.TryGetValue(key, out var known))
            this.hits[key] = known = look();
        return known;
    }
}
