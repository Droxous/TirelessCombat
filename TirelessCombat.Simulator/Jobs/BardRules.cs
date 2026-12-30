using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;
using static TirelessCombat.Core.Jobs.Bard;

namespace TirelessCombat.Simulator.Jobs;

/// <summary>Archer and Bard in patch 7.58.</summary>
public sealed class BardRules() : JobRules(Bard.Facts)
{
    private int song;
    private double songEnd;
    private double nextRepertoire;
    private int repertoire;
    private int soul;

    /// <summary>One for each of the songs that was sung, since the last Radiant Finale.</summary>
    private readonly bool[] coda = new bool[4];

    /// <summary>That the last Radiant Finale has used up.</summary>
    private int finale;

    /// <summary>Stacks of Army's Paeon that make the next song start faster.</summary>
    private int ethos;

    private int muse;

    public override Job Job => Job.BRD;

    public override double AutoDelay => 3.04;

    public override double AutoPotency => 80;

    public override double AutoRange => 25;

    private int Coda => this.coda.Count(x => x);

    public override double Count(World w, Gauge gauge) => gauge switch
    {
        Core.Jobs.Gauge.Song => this.song,
        Core.Jobs.Gauge.SongLeft => this.SongLeft(w),
        Core.Jobs.Gauge.Repertoire => this.repertoire,
        Core.Jobs.Gauge.SoulVoice => this.soul,
        Core.Jobs.Gauge.Coda => this.Coda,
        _ => 0,
    };

    public override object Gauge(World w) => new BRDGauge
    {
        Song = (Song)this.song,
        SongTimer = (ushort)(this.SongLeft(w) * 1000),
        Repertoire = (byte)this.repertoire,
        SoulVoice = (byte)this.soul,
        Coda = [this.coda[Ballad] ? Song.MagesBallad : Song.None, this.coda[Paeon] ? Song.ArmysPaeon : Song.None, this.coda[Minuet] ? Song.WanderersMinuet : Song.None],
    };

    private double SongLeft(World w) => this.song == NoSong ? 0 : Math.Max(0, this.songEnd - w.Now);

    public override double Haste(World w) =>
        1 - (this.song == Paeon ? 0.04 * this.repertoire : w.Has(HasArmysMuse) ? this.muse switch { 1 => 0.01, 2 => 0.02, 3 => 0.04, _ => 0.12 } : 0);

    public override int Charges(uint skill, int level) => skill is Bloodletter or RainOfDeath or HeartbreakShot ? level >= 84 ? 3 : 2 : 1;

    public override uint CooldownOf(uint skill) => skill is RainOfDeath or HeartbreakShot ? Bloodletter : skill;

    public override double RecastOf(World w, uint skill) => skill == Troubadour && w.Level >= 88 ? 90 : base.RecastOf(w, skill);

    public override uint Now(World w, uint skill)
    {
        var level = w.Level;
        return skill switch
        {
            HeavyShot or BurstShot => level >= 76 ? BurstShot : HeavyShot,
            StraightShot or RefulgentArrow => level >= 70 ? RefulgentArrow : StraightShot,
            VenomousBite or CausticBite => level >= 64 ? CausticBite : VenomousBite,
            Windbite or Stormbite => level >= 64 ? Stormbite : Windbite,
            QuickNock or Ladonsbite => level >= 82 ? Ladonsbite : QuickNock,
            WideVolley or Shadowbite => level >= 72 ? Shadowbite : WideVolley,
            Bloodletter or HeartbreakShot => level >= 92 ? HeartbreakShot : Bloodletter,
            ApexArrow when w.Has(HasBlastArrowReady) => BlastArrow,
            WanderersMinuet when this.song == Minuet => PitchPerfect,
            Barrage when w.Has(HasResonantArrowReady) => ResonantArrow,
            RadiantFinale when w.Has(HasRadiantEncoreReady) => RadiantEncore,
            _ => skill,
        };
    }

    public override bool IsAllowed(World w, uint skill) => skill switch
    {
        StraightShot or RefulgentArrow or WideVolley or Shadowbite => w.Has(HasHawksEye) || w.Has(HasBarrage),
        MagesBallad or ArmysPaeon or WanderersMinuet => w.InFight,
        PitchPerfect => this.song == Minuet && this.repertoire > 0,
        ApexArrow => this.soul >= 20,
        BlastArrow => w.Has(HasBlastArrowReady),
        RadiantFinale => this.Coda > 0,
        ResonantArrow => w.Has(HasResonantArrowReady),
        RadiantEncore => w.Has(HasRadiantEncoreReady),
        _ => true,
    };

    public override double Buffs(World w) =>
        (w.Has(HasRagingStrikes) ? 1.15 : 1) * (w.Has(HasRadiantFinale) ? 1 + 0.02 * this.finale : 1) * (this.song == Ballad ? 1.01 : 1)
        // A direct hit does a quarter more.
        * (1 + 0.25 * ((w.Has(HasBattleVoice) ? 0.2 : 0) + (this.song == Paeon ? 0.03 : 0)));

    public override double CriticalBonus(World w) => this.song == Minuet ? 0.02 : 0;

    public override void Pass(World w)
    {
        if (this.song == NoSong)
            return;
        if (w.Now >= this.nextRepertoire && this.nextRepertoire < this.songEnd)
        {
            this.nextRepertoire += 3;
            if (w.Luck.NextDouble() < 0.8)
                this.GiveRepertoire(w);
        }

        if (w.Now >= this.songEnd)
            this.End(w);
    }

    private void GiveRepertoire(World w)
    {
        if (this.song == NoSong)
            return;
        if (w.Level >= 80)
            this.soul = Math.Min(100, this.soul + 5);
        if (this.song == Ballad)
            w.Shorten(Bloodletter, 7.5);
        else
            this.repertoire = Math.Min(this.song == Minuet ? 3 : 4, this.repertoire + 1);
    }

    private void End(World w)
    {
        if (this.song == Paeon && this.repertoire > 0 && w.Level >= 78)
        {
            this.ethos = this.repertoire;
            w.Give(HasArmysEthos, 30);
        }

        this.song = NoSong;
        this.repertoire = 0;
    }

    private void Sing(World w, int next)
    {
        this.End(w);
        if (next != Paeon && w.Has(HasArmysEthos))
        {
            w.Take(HasArmysEthos);
            this.muse = this.ethos;
            w.Give(HasArmysMuse, 10);
        }

        this.song = next;
        this.songEnd = w.Now + 45;
        this.nextRepertoire = w.Now + 3;
        if (w.Level >= 90)
            this.coda[next] = true;
    }

    public override void Apply(World w, uint skill, Dummy? target)
    {
        var isMaster = w.Level >= 94;
        switch (skill)
        {
            case HeavyShot:
                w.Hit(skill, target, 160);
                if (w.Level >= 2)
                    this.MayGiveEye(w, 0.2);
                break;
            case BurstShot:
                w.Hit(skill, target, isMaster ? 220 : 200);
                this.MayGiveEye(w, 0.35);
                break;
            case QuickNock:
                w.Hit(skill, target, 110);
                if (w.Level >= 25)
                    this.MayGiveEye(w, 0.2);
                break;
            case Ladonsbite:
                w.Hit(skill, target, 140);
                this.MayGiveEye(w, 0.35);
                break;
            case StraightShot or RefulgentArrow:
                w.Hit(skill, target, (skill == StraightShot ? 200 : isMaster ? 280 : 260) * (w.Has(HasBarrage) ? 3 : 1));
                TakeEye(w);
                break;
            case WideVolley or Shadowbite:
                w.Hit(skill, target, skill == WideVolley ? w.Has(HasBarrage) ? 220 : 140 : w.Has(HasBarrage) ? 300 : 200);
                TakeEye(w);
                break;
            case VenomousBite:
                w.Hit(skill, target, 100);
                w.Burn(HasVenomousBite, target, 15, 45);
                break;
            case Windbite:
                w.Hit(skill, target, 60);
                w.Burn(HasWindbite, target, 20, 45);
                break;
            case CausticBite:
                w.Hit(skill, target, 150);
                w.Burn(HasCausticBite, target, 20, 45);
                this.MayGiveEye(w, w.Level >= 76 ? 0.35 : 0);
                break;
            case Stormbite:
                w.Hit(skill, target, 100);
                w.Burn(HasStormbite, target, 25, 45);
                this.MayGiveEye(w, w.Level >= 76 ? 0.35 : 0);
                break;
            case IronJaws:
                w.Hit(skill, target, 100);
                foreach (var (bite, potency) in ((uint, double)[])[(HasVenomousBite, 15), (HasWindbite, 20), (HasCausticBite, 20), (HasStormbite, 25)])
                {
                    if (target is not null && target.Effects.GetValueOrDefault(bite) > w.Now)
                        w.Burn(bite, target, potency, 45);
                }

                this.MayGiveEye(w, w.Level >= 76 ? 0.35 : 0);
                break;
            case ApexArrow:
                // Less gauge, less strength: from a fifth of it to all.
                w.Hit(skill, target, this.soul * (isMaster ? 7 : 5));
                if (this.soul >= 80 && w.Level >= 86)
                    w.Give(HasBlastArrowReady, 10);
                this.soul = 0;
                break;
            case BlastArrow:
                w.Hit(skill, target, isMaster ? 700 : 600, 0.5);
                w.Take(HasBlastArrowReady);
                break;
            case ResonantArrow:
                w.Hit(skill, target, 640, 0.5);
                w.Take(HasResonantArrowReady);
                break;
            case RadiantEncore:
                w.Hit(skill, target, this.finale switch { 1 => 700, 2 => 800, _ => 1100 }, 0.5);
                w.Take(HasRadiantEncoreReady);
                break;

            case RagingStrikes:
                w.Give(HasRagingStrikes, 20);
                break;
            case BattleVoice:
                w.Give(HasBattleVoice, 20);
                break;
            case RadiantFinale:
                this.finale = this.Coda;
                Array.Clear(this.coda);
                w.Give(HasRadiantFinale, 20);
                if (w.Level >= 100)
                    w.Give(HasRadiantEncoreReady, 30);
                break;
            case Barrage:
                w.Give(HasBarrage, 10);
                if (w.Level >= 96)
                    w.Give(HasResonantArrowReady, 30);
                break;
            case MagesBallad:
                this.Sing(w, Ballad);
                break;
            case ArmysPaeon:
                this.Sing(w, Paeon);
                break;
            case WanderersMinuet:
                this.Sing(w, Minuet);
                break;
            case PitchPerfect:
                w.Hit(skill, target, this.repertoire switch { 1 => 100, 2 => 220, _ => 360 }, 0.5);
                this.repertoire = 0;
                break;
            case EmpyrealArrow:
                w.Hit(skill, target, isMaster ? 260 : 240);
                if (w.Level >= 68)
                    this.GiveRepertoire(w);
                break;
            case Bloodletter:
                w.Hit(skill, target, 130);
                break;
            case HeartbreakShot:
                w.Hit(skill, target, 180);
                break;
            case RainOfDeath:
                w.Hit(skill, target, 100);
                break;
            case Sidewinder:
                w.Hit(skill, target, isMaster ? 400 : 320);
                break;
            case Troubadour:
                w.Give(HasTroubadour, 15);
                break;
            case NaturesMinne:
                w.Give(HasNaturesMinne, 15);
                break;
        }
    }

    private void MayGiveEye(World w, double chance)
    {
        if (w.Luck.NextDouble() < chance)
            w.Give(HasHawksEye, 30);
    }

    /// <summary>Barrage goes first, Hawk's Eye stays for the next one.</summary>
    private static void TakeEye(World w) => w.Take(w.Has(HasBarrage) ? HasBarrage : HasHawksEye);
}
