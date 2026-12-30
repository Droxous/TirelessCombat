using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.DarkKnight;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Dark Knight in patch 7.58.</summary>
public sealed class DarkKnightRules() : TankRules(DarkKnight.Facts)
{
    private int blood;
    private double darksideEnd;
    private bool hasDarkArts;
    private uint delirium = ScarletDelirium;

    /// <summary>What the Living Shadow is still going to do.</summary>
    private readonly Queue<(double At, int Potency, double Others)> shadow = [];

    private double shadowEnd;

    /// <summary>Healed while walking dead, as a part of all health.</summary>
    private double revived;

    private bool wasWalking;

    public override Job Job => Job.DRK;

    public override double AutoDelay => 2.96;

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Blood => this.blood,
        Core.Jobs.Gauge.Darkside => Math.Max(0, this.darksideEnd - w.Now),
        Core.Jobs.Gauge.DarkArts => this.hasDarkArts ? 1 : 0,
        _ => 0,
    };

    public override object Gauge(World w) => new DRKGauge
    {
        Blood = (byte)this.blood,
        DarksideTimeRemaining = (ushort)(Math.Max(0, this.darksideEnd - w.Now) * 1000),
        ShadowTimeRemaining = (ushort)(Math.Max(0, this.shadowEnd - w.Now) * 1000),
        HasDarkArts = this.hasDarkArts,
        DeliriumComboStep = this.delirium switch { Comeuppance => (DeliriumStep)1, Torcleaver => (DeliriumStep)2, _ => 0 },
    };

    public override uint CooldownOf(uint skill) => skill switch
    {
        Delirium => BloodWeapon,
        ShadowedVigil => ShadowWall,
        CarveAndSpit => AbyssalDrain,
        FloodOfShadow or EdgeOfDarkness or EdgeOfShadow => FloodOfDarkness,
        _ => skill,
    };

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        return skill switch
        {
            FloodOfDarkness or FloodOfShadow => level >= 74 ? FloodOfShadow : FloodOfDarkness,
            EdgeOfDarkness or EdgeOfShadow => level >= 74 ? EdgeOfShadow : EdgeOfDarkness,
            BloodWeapon or Delirium => level >= 68 ? Delirium : BloodWeapon,
            ShadowWall or ShadowedVigil => level >= 92 ? ShadowedVigil : ShadowWall,
            Bloodspiller or ScarletDelirium or Comeuppance or Torcleaver => w.Has(HasStrongDelirium) ? this.delirium : Bloodspiller,
            Quietus or Impalement => w.Has(HasStrongDelirium) ? Impalement : Quietus,
            // It is on the same button only if the player wants it so.
            _ => skill,
        };
    }

    public override int ManaFor(World w, uint skill) => skill switch
    {
        FloodOfDarkness or FloodOfShadow or EdgeOfDarkness or EdgeOfShadow => this.hasDarkArts ? 0 : 3000,
        TheBlackestNight => 3000,
        _ => 0,
    };

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        Bloodspiller or Quietus => this.blood >= 50 || w.Has(HasDelirium),
        SaltAndDarkness => w.Has(HasSaltedEarth),
        Shadowbringer => this.darksideEnd > w.Now,
        Disesteem => w.Has(HasScorn),
        _ => true,
    };

    public override double Buffs(World w) => this.darksideEnd > w.Now ? 1.1 : 1;

    protected override double Guarded(World w)
    {
        var part = 1.0;
        part *= w.Has(HasShadowWall) ? 0.7 : 1;
        part *= w.Has(HasShadowedVigil) ? 0.6 : 1;
        // Half of all hits are taken to be magic.
        part *= w.Has(HasDarkMind) ? 0.85 : 1;
        part *= w.Has(HasDarkMissionary) ? 0.925 : 1;
        part *= w.Has(HasOblation) ? 0.9 : 1;
        return part;
    }

    public override bool CannotDie(World w) => w.Has(HasLivingDead) || w.Has(HasWalkingDead) || w.Has(HasUndeadRebirth);

    public override void OnBroken(World w)
    {
        if (!w.Has(HasBlackestNight))
            return;
        w.Take(HasBlackestNight);
        this.hasDarkArts = true;
    }

    public override void OnHurt(World w)
    {
        if (w.HealthShare <= 0.001 && w.Has(HasLivingDead))
        {
            w.Take(HasLivingDead);
            w.Give(HasWalkingDead, 10);
            this.revived = 0;
            this.wasWalking = true;
        }

        if (w.HealthShare < 0.5 && w.Has(HasVigilant))
        {
            w.Take(HasVigilant);
            w.Heal(Cured(1200));
        }
    }

    public override void Pass(World w)
    {
        while (this.shadow.TryPeek(out var next) && next.At <= w.Now)
        {
            this.shadow.Dequeue();
            if (w.Target is not { IsAlive: true } target)
                continue;
            foreach (var enemy in w.Alive.Where(x => x == target || next.Others > 0).ToArray())
                w.Strike(enemy, next.Potency * 0.9 * (enemy == target ? 1 : next.Others));
        }

        if (this.wasWalking && !w.Has(HasWalkingDead) && !w.Has(HasUndeadRebirth))
        {
            this.wasWalking = false;
            if (this.revived < 1)
                w.HealthShare = 0;
        }
    }

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var level = w.Level;
        var last = w.Combo;
        var first = level >= 84;
        var second = level >= 94;
        var kind = this.FactOf(skill)!.Kind;
        var isTurn = kind != SkillKind.Ability;
        if (isTurn && w.Has(HasBloodWeapon))
        {
            w.TakeOne(HasBloodWeapon);
            AddMana(600);
            if (level >= 66)
                AddBlood(10);
        }

        switch (skill)
        {
            case HardSlash:
                w.Hit(skill, target, second ? 300 : first ? 180 : 150);
                w.SetCombo(skill);
                break;
            case SyphonStrike:
                Step(last == HardSlash, second ? 240 : first ? 120 : 100, second ? 380 : first ? 260 : 240);
                if (last == HardSlash)
                    AddMana(600);
                break;
            case Souleater:
                Step(last == SyphonStrike, second ? 260 : first ? 140 : 100, second ? 480 : first ? 360 : 320);
                if (last == SyphonStrike)
                {
                    w.Heal(Cured(300));
                    if (level >= 62)
                        AddBlood(20);
                }

                break;
            case Unleash:
                w.Hit(skill, target, 120);
                w.SetCombo(skill);
                break;
            case StalwartSoul:
                Step(last == Unleash, second ? 120 : 100, second ? 160 : 140);
                if (last == Unleash)
                {
                    AddMana(600);
                    if (level >= 62)
                        AddBlood(20);
                }

                break;
            case Unmend:
                w.Hit(skill, target, 150);
                break;
            case FloodOfDarkness or FloodOfShadow or EdgeOfDarkness or EdgeOfShadow:
                this.hasDarkArts = false;
                this.darksideEnd = Math.Min(w.Now + 60, Math.Max(w.Now, this.darksideEnd) + 30);
                w.Hit(skill, target, skill switch { FloodOfDarkness => 100, FloodOfShadow => 160, EdgeOfDarkness => 300, _ => 460 });
                break;
            case BloodWeapon:
                w.Give(HasBloodWeapon, 15, 3);
                break;
            case Delirium:
                w.Give(HasBloodWeapon, 15, 3);
                w.Give(level >= 96 ? HasStrongDelirium : HasDelirium, 15, 3);
                this.delirium = ScarletDelirium;
                break;
            case Bloodspiller or Quietus:
                if (w.Has(HasDelirium))
                {
                    w.TakeOne(HasDelirium);
                    AddMana(200);
                }
                else
                {
                    this.blood -= 50;
                }

                w.Hit(skill, target, skill == Bloodspiller ? second ? 600 : 500 : second ? 240 : 200);
                break;
            case ScarletDelirium or Comeuppance or Torcleaver:
                w.TakeOne(HasStrongDelirium);
                AddMana(200);
                w.Hit(skill, target, skill switch { ScarletDelirium => 620, Comeuppance => 720, _ => 820 });
                this.delirium = skill == ScarletDelirium ? Comeuppance : skill == Comeuppance ? Torcleaver : ScarletDelirium;
                break;
            case Impalement:
                w.TakeOne(HasStrongDelirium);
                AddMana(200);
                w.Hit(skill, target, 300);
                break;
            case Disesteem:
                w.Take(HasScorn);
                w.Hit(skill, target, 1000, 0.75);
                break;
            case SaltedEarth:
                w.Give(HasSaltedEarth, 15);
                foreach (var enemy in w.HitBy(skill, null))
                    w.Burn(SaltedEarth, enemy, 50, 15);
                break;
            case SaltAndDarkness:
                w.Hit(SaltedEarth, target, 500, 0.75);
                break;
            case AbyssalDrain:
                w.Hit(skill, target, 240);
                w.Heal(Cured(500));
                AddMana(600);
                break;
            case CarveAndSpit:
                w.Hit(skill, target, second ? 540 : 510);
                w.Heal(Cured(500));
                AddMana(600);
                break;
            case Shadowbringer:
                w.Hit(skill, target, 600, 0.75);
                break;
            case LivingShadow:
                Conjure();
                break;
            case TheBlackestNight:
                w.Give(HasBlackestNight, 7);
                w.Guard(0.25, 7);
                break;
            case ShadowWall:
                w.Give(HasShadowWall, 15);
                break;
            case ShadowedVigil:
                w.Give(HasShadowedVigil, 15);
                w.Give(HasVigilant, 20);
                break;
            case DarkMind:
                w.Give(HasDarkMind, 10);
                break;
            case DarkMissionary:
                w.Give(HasDarkMissionary, 15);
                break;
            case Oblation:
                w.Give(HasOblation, 10);
                break;
            case LivingDead:
                w.Give(HasLivingDead, 10);
                break;
            default:
                ApplyRole(w, skill);
                break;
        }

        if (isTurn && (w.Has(HasLivingDead) || w.Has(HasWalkingDead)))
        {
            w.Heal(Cured(1500));
            this.revived += Cured(1500) + w.Healing * 2.5;
            if (this.revived >= 1 && w.Has(HasWalkingDead))
            {
                w.Give(HasUndeadRebirth, w.Left(HasWalkingDead));
                w.Take(HasWalkingDead);
            }
        }

        void AddMana(int mana) => w.Mana = Math.Min(10000, w.Mana + mana);

        void AddBlood(int more) => this.blood = Math.Min(100, this.blood + more);

        void Step(bool isRight, int alone, int after)
        {
            w.Hit(skill, target, isRight ? after : alone);
            if (isRight)
                w.SetCombo(skill);
            else
                w.Combo = 0;
        }

        void Conjure()
        {
            var usual = level >= 88 ? 420 : 280;
            (int, double)[] hits =
            [
                (usual, 1), (level >= 90 ? 570 : usual, level >= 90 ? 0.75 : 1), (usual, 0), (usual, 0), level >= 100 ? (620, 0.75) : (usual, 0),
            ];
            this.shadow.Clear();
            for (var i = 0; i < hits.Length; i++)
                this.shadow.Enqueue((w.Now + 7 + 2.3 * i, hits[i].Item1, hits[i].Item2));
            this.shadowEnd = w.Now + 22;
            if (level >= 100)
                w.Give(HasScorn, 30);
        }
    }
}
