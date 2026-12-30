using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.RedMage;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Red Mage in patch 7.58. It always stands close enough for its blade, for both sides.</summary>
public sealed class RedMageRules() : JobRules(RedMage.Facts)
{
    private int white;
    private int black;
    private int stacks;

    public override Job Job => Job.RDM;

    public override double AutoDelay => 3;

    /// <summary>A mage hardly has any strength. At level 1 it is all that the old rotation does.</summary>
    public override double AutoPotency => 3;

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.WhiteMana => this.white,
        Core.Jobs.Gauge.BlackMana => this.black,
        Core.Jobs.Gauge.ManaStacks => this.stacks,
        _ => 0,
    };

    public override object Gauge(World w) => new RDMGauge { WhiteMana = (byte)this.white, BlackMana = (byte)this.black, ManaStacks = (byte)this.stacks };

    public override int Charges(uint skill, int level) => skill == Acceleration ? level >= 88 ? 2 : 1 : base.Charges(skill, level);

    public override double RecastOf(World w, uint skill) => skill == ContreSixte && w.Level >= 74 ? 35 : base.RecastOf(w, skill);

    public override double Buffs(World w) => 1;

    public override int ManaFor(World w, uint skill) => skill switch
    {
        Jolt or JoltII or JoltIII or Verfire or Verstone => 200,
        Verthunder or Veraero or VerthunderIII or VeraeroIII => 300,
        Scatter or Impact or VerthunderII or VeraeroII or Verflare or Verholy or Scorch or Resolution or GrandImpact => 400,
        Vercure => 500,
        _ => 0,
    };

    public override double CastOf(World w, uint skill)
    {
        var cast = base.CastOf(w, skill);
        return cast <= 0 || w.Has(HasDualcast) || w.Has(Role.HasSwiftcast) || w.Has(HasAcceleration) && IsLong(skill) ? 0 : cast;
    }

    private static bool IsLong(uint skill) => skill is Verthunder or Veraero or VerthunderIII or VeraeroIII or Scatter or Impact;

    private bool Has(World w, int price) => w.Has(HasMagickedSwordplay) || Math.Min(this.white, this.black) >= price;

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        var isFar = w.Has(HasManafication);
        var finisher = level >= 90 && w.Combo == Scorch ? Resolution : level >= 80 && w.Combo is Verflare or Verholy ? Scorch : w.Has(HasGrandImpactReady) ? GrandImpact : 0;
        return skill switch
        {
            Riposte when this.Has(w, 20) => isFar ? FarRiposte : EnchantedRiposte,
            Zwerchhau when level >= 35 && this.Has(w, 15) => isFar ? FarZwerchhau : EnchantedZwerchhau,
            Redoublement when level >= 50 && this.Has(w, 15) => isFar ? FarRedoublement : EnchantedRedoublement,
            EnchantedRiposte when isFar => FarRiposte,
            EnchantedZwerchhau when isFar => FarZwerchhau,
            EnchantedRedoublement when isFar => FarRedoublement,
            Moulinet when w.Combo == EnchantedMoulinet && this.Has(w, 15) => EnchantedMoulinetDeux,
            Moulinet when w.Combo == EnchantedMoulinetDeux && this.Has(w, 15) => EnchantedMoulinetTrois,
            Moulinet when this.Has(w, 20) => EnchantedMoulinet,
            Reprise when Math.Min(this.white, this.black) >= 5 => EnchantedReprise,
            Jolt or JoltII or JoltIII or Scatter or Impact when finisher != 0 => finisher,
            Jolt or JoltII => level >= 84 ? JoltIII : level >= 62 ? JoltII : Jolt,
            Scatter when level >= 66 => Impact,
            Verthunder or VerthunderII or VerthunderIII when this.stacks == 3 && level >= 68 => Verflare,
            Veraero or VeraeroII or VeraeroIII when this.stacks == 3 && level >= 70 => Verholy,
            Verthunder when level >= 82 => VerthunderIII,
            Veraero when level >= 82 => VeraeroIII,
            _ => skill,
        };
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        EnchantedRiposte => this.Has(w, 20),
        EnchantedZwerchhau or EnchantedRedoublement => this.Has(w, 15),
        FarRiposte => this.Has(w, 20) && w.Has(HasManafication),
        FarZwerchhau or FarRedoublement => this.Has(w, 15) && w.Has(HasManafication),
        EnchantedMoulinet => this.Has(w, 20),
        EnchantedMoulinetDeux => this.Has(w, 15) && w.Combo == EnchantedMoulinet,
        EnchantedMoulinetTrois => this.Has(w, 15) && w.Combo == EnchantedMoulinetDeux,
        EnchantedReprise => Math.Min(this.white, this.black) >= 5,
        Verfire => w.Has(HasVerfireReady),
        Verstone => w.Has(HasVerstoneReady),
        Verflare or Verholy => this.stacks == 3,
        Scorch => w.Combo is Verflare or Verholy,
        Resolution => w.Combo is Scorch,
        GrandImpact => w.Has(HasGrandImpactReady),
        ViceOfThorns => w.Has(HasThornedFlourish),
        Prefulgence => w.Has(HasPrefulgenceReady),
        Manafication => w.InFight,
        _ => true,
    };

    public override void Apply(World w, uint skill, Dummy? target)
    {
        if (this.FactOf(skill)!.Kind == SkillKind.Ability)
            Between(w, skill, target);
        else
            this.Attack(w, skill, target);
    }

    /// <summary>Magic of the own hand. The abilities with the blade don't count as that.</summary>
    private static void Cast(World w, uint skill, Dummy? target, double potency, double others = 1) =>
        w.Hit(skill, target, potency, others, w.Has(HasEmbolden) ? 1.1 : 1);

    private static void Between(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        switch (skill)
        {
            case CorpsACorps:
                w.Hit(skill, target, 130);
                break;
            case Engagement:
                w.Hit(skill, target, level >= 72 ? 180 : 130);
                break;
            case Fleche:
                w.Hit(skill, target, level >= 94 ? 480 : 460);
                break;
            case ContreSixte:
                w.Hit(skill, target, level >= 94 ? 420 : 380);
                break;
            case Acceleration:
                w.Give(HasAcceleration, 20);
                if (level >= 96)
                    w.Give(HasGrandImpactReady, 30);
                break;
            case Embolden:
                w.Give(HasEmbolden, 20);
                if (level >= 92)
                    w.Give(HasThornedFlourish, 30);
                break;
            case Manafication:
                w.Give(HasManafication, 30);
                w.Give(HasMagickedSwordplay, 30, 3);
                if (level >= 100)
                    w.Give(HasPrefulgenceReady, 30);
                w.Combo = 0;
                break;
            case ViceOfThorns:
                Cast(w, skill, target, 950, 0.45);
                w.Take(HasThornedFlourish);
                break;
            case Prefulgence:
                Cast(w, skill, target, 1200, 0.45);
                w.Take(HasPrefulgenceReady);
                break;
            case MagickBarrier:
                w.Give(HasMagickBarrier, 10);
                break;
            case Role.Swiftcast:
                w.Give(Role.HasSwiftcast, 10);
                break;
            case Role.LucidDreaming:
                w.Give(Role.HasLucidDreaming, 21);
                break;
        }
    }

    private void Attack(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var isLearned = level >= 84;
        var isMaster = level >= 94;
        var isAccelerated = w.Has(HasAcceleration) && IsLong(skill);
        this.UseUp(w, skill, isAccelerated);

        var combo = w.Combo;
        // Only this one leaves a combo as it is.
        if (skill != EnchantedReprise)
            w.Combo = 0;

        switch (skill)
        {
            case Riposte:
                w.Hit(skill, target, 130);
                w.SetCombo(Riposte);
                break;
            case Zwerchhau:
                w.Hit(skill, target, combo == Riposte ? 150 : 100);
                if (combo == Riposte)
                    w.SetCombo(Zwerchhau);
                break;
            case Redoublement:
                w.Hit(skill, target, combo == Zwerchhau ? 230 : 100);
                break;
            case EnchantedRiposte or FarRiposte:
                Cast(w, skill, target, isMaster ? 340 : isLearned ? 280 : 220);
                this.Pay(w, 20);
                w.SetCombo(Riposte);
                break;
            case EnchantedZwerchhau or FarZwerchhau:
                Cast(w, skill, target, combo == Riposte ? isMaster ? 380 : isLearned ? 340 : 290 : isMaster ? 190 : isLearned ? 150 : 100);
                this.Pay(w, 15);
                if (combo == Riposte)
                    w.SetCombo(Zwerchhau);
                break;
            case EnchantedRedoublement or FarRedoublement:
                Cast(w, skill, target, combo == Zwerchhau ? isMaster ? 560 : isLearned ? 500 : 470 : isMaster ? 190 : isLearned ? 130 : 100);
                this.Pay(w, 15);
                break;
            case Moulinet:
                w.Hit(skill, target, 60);
                break;
            case EnchantedMoulinet or EnchantedMoulinetDeux or EnchantedMoulinetTrois:
                Cast(w, skill, target, skill == EnchantedMoulinet ? 130 : skill == EnchantedMoulinetDeux ? 140 : 150);
                this.Pay(w, skill == EnchantedMoulinet ? 20 : 15);
                w.SetCombo(skill);
                break;
            case Reprise:
                w.Hit(skill, target, 100);
                break;
            case EnchantedReprise:
                Cast(w, skill, target, isMaster ? 420 : isLearned ? 340 : 290);
                this.white -= 5;
                this.black -= 5;
                break;
            case Jolt or JoltII or JoltIII:
                Cast(w, skill, target, skill == Jolt ? 170 : skill == JoltII ? 280 : 360);
                this.Gain(2, 2);
                break;
            case Verthunder or VerthunderIII:
                Cast(w, skill, target, skill == VerthunderIII ? isMaster ? 440 : 380 : level >= 62 ? 360 : 300);
                this.Gain(0, 6);
                if (level >= 26 && (isAccelerated || w.Luck.Next(2) == 0))
                    w.Give(HasVerfireReady, 30);
                break;
            case Veraero or VeraeroIII:
                Cast(w, skill, target, skill == VeraeroIII ? isMaster ? 440 : 380 : level >= 62 ? 360 : 300);
                this.Gain(6, 0);
                if (level >= 30 && (isAccelerated || w.Luck.Next(2) == 0))
                    w.Give(HasVerstoneReady, 30);
                break;
            case Verfire or Verstone:
                Cast(w, skill, target, isMaster ? 380 : isLearned ? 340 : level >= 62 ? 300 : 260);
                this.Gain(skill == Verstone ? 5 : 0, skill == Verfire ? 5 : 0);
                w.Take(skill == Verfire ? HasVerfireReady : HasVerstoneReady);
                break;
            case Scatter or Impact:
                Cast(w, skill, target, (skill == Scatter ? 120 : isLearned ? 210 : 200) + (isAccelerated ? 50 : 0));
                this.Gain(3, 3);
                break;
            case VerthunderII or VeraeroII:
                Cast(w, skill, target, isLearned ? 140 : level >= 74 ? 120 : 100);
                this.Gain(skill == VeraeroII ? 7 : 0, skill == VerthunderII ? 7 : 0);
                break;
            case Verflare or Verholy:
                Cast(w, skill, target, isMaster ? 650 : 600, 0.45);
                this.stacks = 0;
                var isLower = skill == Verflare ? this.black < this.white : this.white < this.black;
                this.Gain(skill == Verholy ? 11 : 0, skill == Verflare ? 11 : 0);
                if (isLower || w.Luck.Next(5) == 0)
                    w.Give(skill == Verflare ? HasVerfireReady : HasVerstoneReady, 30);
                w.SetCombo(skill);
                break;
            case Scorch:
                Cast(w, skill, target, isMaster ? 750 : 680, 0.45);
                this.Gain(4, 4);
                w.SetCombo(skill);
                break;
            case Resolution:
                Cast(w, skill, target, isMaster ? 850 : 750, 0.45);
                this.Gain(4, 4);
                break;
            case GrandImpact:
                Cast(w, skill, target, 600, 0.45);
                this.Gain(3, 3);
                w.Take(HasGrandImpactReady);
                break;
            case Vercure:
                w.Heal(0.1);
                break;
        }
    }

    /// <summary>What makes a spell instant is used up in this order. Every other hit ends Dualcast.</summary>
    private void UseUp(World w, uint skill, bool isAccelerated)
    {
        if (skill == GrandImpact)
            return;
        var fact = this.FactOf(skill)!;
        if (isAccelerated)
            w.Take(HasAcceleration);
        else if (fact.Cast <= 0 || w.Has(HasDualcast))
            w.Take(HasDualcast);
        else if (w.Has(Role.HasSwiftcast))
            w.Take(Role.HasSwiftcast);
        else
            w.Give(HasDualcast, 15);
    }

    private void Pay(World w, int price)
    {
        if (w.Has(HasMagickedSwordplay))
        {
            w.TakeOne(HasMagickedSwordplay);
        }
        else
        {
            this.white -= price;
            this.black -= price;
        }

        if (w.Level >= 68)
            this.stacks = Math.Min(3, this.stacks + 1);
    }

    private void Gain(int white, int black)
    {
        // With too big a gap the lower one gets only half.
        var gap = this.white - this.black;
        this.white = Math.Min(100, this.white + (gap < -30 ? white / 2 : white));
        this.black = Math.Min(100, this.black + (gap > 30 ? black / 2 : black));
    }
}
