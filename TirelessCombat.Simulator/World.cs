using ECommons.ExcelServices;
using TirelessCombat.Core.Jobs;

namespace TirelessCombat.Simulator;

/// <summary>An enemy made of numbers. Health is counted in potency, the strength that the texts of the skills name.</summary>
public sealed class Dummy(double health)
{
    public double Health = health;
    public double MaxHealth = health;

    /// <summary>In yalms, from edge to edge.</summary>
    public double Distance;

    /// <summary>Seconds until it hits the character again.</summary>
    public double NextHit = 1;

    /// <summary>When the own effects on it end.</summary>
    public readonly Dictionary<uint, double> Effects = [];

    /// <summary>What they do every three seconds.</summary>
    public readonly Dictionary<uint, double> Burning = [];

    public bool IsAlive => this.Health > 0;

    /// <summary>It can't be attacked for a while.</summary>
    public bool IsGone;
}

/// <summary>Somebody who fights along.</summary>
public sealed class Friend(Job job)
{
    public Job Job => job;

    /// <summary>0 to 1.</summary>
    public double Health = 1;

    /// <summary>When the own effects on this one end.</summary>
    public readonly Dictionary<uint, double> Effects = [];

    /// <summary>What comes back every three seconds, as a part of all health, and until when.</summary>
    public readonly Dictionary<uint, (double Part, double End)> Growing = [];

    /// <summary>What barriers still take, as a part of all health, and until when.</summary>
    public readonly Dictionary<uint, (double Part, double End)> Shields = [];

    public bool IsAlive => this.Health > 0;

    public bool IsTank => job is Job.PLD or Job.WAR or Job.DRK or Job.GNB;
}

/// <summary>The clock, the character and the enemies. It knows the rules of the game that are the same for all jobs.</summary>
public sealed class World
{
    public const double Step = 0.05;

    /// <summary>What the way to the server adds to each skill.</summary>
    private const double Delay = 0.04;

    private const double Speed = 6;

    public readonly JobRules Rules;
    public int Level { get; private set; }
    public readonly List<Dummy> Enemies = [];
    public readonly List<Friend> Friends = [];

    /// <summary>For what the game leaves to luck.</summary>
    public readonly Random Luck;

    public readonly Dictionary<uint, double> Used = [];
    public readonly Dictionary<uint, Dummy?> UsedOn = [];
    public readonly List<uint> Woven = [];
    public readonly List<(double At, uint Skill)> Log = [];

    /// <summary>The health at each skill in <see cref="Log"/>.</summary>
    public readonly List<double> HealthLog = [];
    private readonly Dictionary<uint, double> fullAt = [];
    private readonly Dictionary<uint, double> effects = [];
    private readonly Dictionary<uint, double> givenAt = [];
    private readonly Dictionary<uint, int> stacks = [];
    private readonly HashSet<uint> learned;
    private readonly HashSet<uint> missing = [];

    public double Now;
    public double TurnEnd;

    /// <summary>Of the last weaponskill or spell.</summary>
    public double TurnLength = 2.5;

    /// <summary>Weaponskills and spells in this fight.</summary>
    public int Turns;

    /// <summary>Somebody else than the target should get a skill.</summary>
    internal (uint Skill, Dummy? Enemy, Friend? Friend, bool Self)? Other;

    public double LockEnd;
    public double CastEnd;
    public uint Combo;
    public double ComboEnd;
    public int Mana = 10000;
    public Dummy? Target;
    public bool InFight;
    public double FightStart;
    public double Damage;

    /// <summary>Which of the last weaponskills were pressed later than possible.</summary>
    public double Idle;

    /// <summary>The part of it in which an ability still held the character. That was a choice, not standing around.</summary>
    public double Late;

    /// <summary>Of the character, 0 to 1.</summary>
    public double HealthShare = 1;

    /// <summary>What one hit of an enemy costs without any defence, as a part of all health.</summary>
    public double EnemyHit;

    /// <summary>What the others heal in a second, as a part of all health.</summary>
    public double Healing;

    public double LowestHealth = 1;
    public double Suffered;
    public int Deaths;
    public bool IsBoss;
    public bool HasGroup;

    /// <summary>Nobody else fights, so the enemies attack the character.</summary>
    public bool IsAlone;

    /// <summary>Seconds until a big hit, 0 if none is announced.</summary>
    public double BigHitIn;

    public bool BigHitIsForAll;

    /// <summary>An effect on the character comes or goes.</summary>
    public Action<uint, bool>? Changed;

    /// <summary>What grows and protects on the character itself.</summary>
    public readonly Friend Me;

    /// <summary>What the boss does. It is asked with every step.</summary>
    public Action<World>? Happens;

    /// <summary>So much later than usual, in seconds. No two fights are the same.</summary>
    public readonly double PhaseShift;

    /// <summary>What happens to the group. It is asked with every step.</summary>
    public Action? Story;

    /// <summary>Who gets the skill that is applied now. Null is the character.</summary>
    public Friend? Patient;

    private (uint Skill, Dummy? Target, Friend? Patient)? casting;
    private double nextAuto;
    private double nextTick = 3;

    public World(JobRules rules, int level, int luck = 0)
    {
        this.Luck = new Random(1000 + luck);
        this.PhaseShift = new Random(5000 + luck).NextDouble() * 60 - 30;
        this.Rules = rules;
        this.Level = level;
        this.Me = new Friend(rules.Job);
        this.learned = [.. rules.Facts.Where(x => rules.IsLearned(x, level)).Select(x => x.Id)];
        rules.Start(this);
    }

    public IEnumerable<Dummy> Alive => this.Enemies.Where(x => x is { IsAlive: true, IsGone: false });

    /// <summary>More than 1 while the enemies take more damage.</summary>
    public double Weakness = 1;

    /// <summary>What the rotation is told about the next moments. Null if it has to do without.</summary>
    public Func<Outlook>? Outlook;

    /// <summary>Seconds until the end of the countdown, 0 if nobody counts.</summary>
    public double PullIn;

    /// <summary>How long after the end of the countdown the first hit came. Below 0 if it was too early.</summary>
    public double FirstHit = double.NaN;

    public double TurnLeft => Math.Max(0, this.TurnEnd - this.Now);

    public double Locked => Math.Max(0, Math.Max(this.LockEnd, this.CastEnd) - this.Now);

    public bool IsMoving => this.IsWalking || this.Target is { } target && target.Distance > this.Rules.AutoRange;

    /// <summary>On the way to the next enemies, or away from danger.</summary>
    public bool IsWalking;

    /// <summary>Whoever starts to walk loses the spell, unless it is almost done.</summary>
    public void Walk(bool walks)
    {
        if (walks && !this.IsWalking && this.casting is { } cast && this.CastEnd - this.Now > 0.5)
        {
            this.casting = null;
            this.CastEnd = this.Now;
            if (this.GoesBetween(this.Fact(cast.Skill)!))
                this.Shorten(cast.Skill, this.WaitForAll(cast.Skill));
            else
                this.TurnEnd = this.Now;
        }

        this.IsWalking = walks;
    }

    public IEnumerable<(double At, uint Skill)> InThisFight => this.Log.Where(x => x.At >= this.FightStart);

    public uint Last(SkillKind kind) => this.Log.LastOrDefault(x => this.Fact(x.Skill)!.Kind == kind).Skill;

    public double Since(uint effect) => this.Has(effect) ? this.Now - this.givenAt.GetValueOrDefault(effect) : 0;

    public double RecastOf(uint skill) => this.Fact(skill) is null ? 2.5 : HasOwnRecast(this.Fact(skill)!) ? this.Rules.RecastOf(this, skill) : this.Rules.TurnOf(this, skill);

    public int ManaFor(uint skill) => this.Rules.ManaFor(this, skill);

    /// <summary>Weaponskills and spells may have a recast time of their own, on top of the one they all share.</summary>
    private bool HasOwnRecast(SkillFact fact) => fact.Kind == SkillKind.Ability || fact.Recast > 6 || this.Rules.IsFree(fact.Id);

    /// <summary>It fits in between two weaponskills.</summary>
    private bool GoesBetween(SkillFact fact) => fact.Kind == SkillKind.Ability || this.Rules.IsFree(fact.Id);

    public bool Knows(uint skill) => this.learned.Contains(skill);

    /// <summary>The character has never got these skills.</summary>
    public void Unlearn(IEnumerable<uint> skills)
    {
        foreach (var skill in skills)
        {
            this.learned.Remove(skill);
            this.missing.Add(skill);
        }
    }

    /// <summary>What the button is at the moment. If the character doesn't have that yet, it is what it was before that level.</summary>
    public uint ButtonOf(uint skill)
    {
        var level = this.Level;
        var now = this.Rules.Now(this, skill);
        while (this.missing.Contains(now) && now != skill && this.Fact(now) is { Level: > 1 } fact && fact.Level <= this.Level)
        {
            this.Level = fact.Level - 1;
            now = this.Rules.Now(this, skill);
        }

        this.Level = level;
        return this.missing.Contains(now) ? skill : now;
    }

    public SkillFact? Fact(uint skill) => this.Rules.FactOf(skill);

    public bool Has(uint effect) => this.Left(effect) > 0;

    public double Left(uint effect) => Math.Max(0, this.effects.GetValueOrDefault(effect) - this.Now);

    public int Stacks(uint effect) => this.Has(effect) ? this.stacks.GetValueOrDefault(effect, 1) : 0;

    public void Give(uint effect, double length, int count = 1)
    {
        this.effects[effect] = this.Now + length;
        this.stacks[effect] = count;
        this.givenAt[effect] = this.Now;
        this.Changed?.Invoke(effect, true);
    }

    public void Take(uint effect)
    {
        if (this.effects.Remove(effect))
            this.Changed?.Invoke(effect, false);
    }

    public void TakeOne(uint effect)
    {
        if (!this.Has(effect))
            return;
        if (--this.stacks[effect] <= 0)
            this.Take(effect);
    }

    public int MaxCharges(uint skill) => this.Rules.Charges(skill, this.Level);

    public double WaitForAll(uint skill) => Math.Max(0, this.fullAt.GetValueOrDefault(this.Rules.CooldownOf(skill)) - this.Now);

    public int Charges(uint skill)
    {
        var fact = this.Fact(skill);
        if (fact is null || !HasOwnRecast(fact))
            return this.TurnLeft <= 0 ? 1 : 0;
        return this.MaxCharges(skill) - (int)Math.Ceiling(this.WaitForAll(skill) / this.RecastOf(skill) - 1e-9);
    }

    public double Wait(uint skill)
    {
        var fact = this.Fact(skill);
        if (fact is null || !HasOwnRecast(fact))
            return this.TurnLeft;
        var own = Math.Max(0, this.WaitForAll(skill) - this.RecastOf(skill) * (this.MaxCharges(skill) - 1));
        return this.GoesBetween(fact) ? own : Math.Max(own, this.TurnLeft);
    }

    /// <summary>It is ready again earlier.</summary>
    public void Shorten(uint skill, double seconds)
    {
        var group = this.Rules.CooldownOf(skill);
        if (this.fullAt.TryGetValue(group, out var at))
            this.fullAt[group] = at - seconds;
    }

    public bool IsInReach(uint skill, Dummy? enemy) =>
        this.Fact(skill) is { } fact && (fact.Range == 0 ? fact.Radius == 0 || enemy is null || enemy.Distance <= fact.Radius : enemy is not null && enemy.Distance <= fact.Range);

    public IEnumerable<Dummy> HitBy(uint skill, Dummy? target)
    {
        if (this.Fact(skill) is not { } fact)
            return [];
        if (fact.Shape == SkillShape.One)
            return target is { IsAlive: true } ? [target] : [];
        return this.Alive.Where(x => fact.Range == 0 ? x.Distance <= fact.Radius : target is not null && Math.Abs(x.Distance - target.Distance) <= fact.Radius);
    }

    /// <summary>What the rotation wants. True if the game would have done it.</summary>
    /// <param name="isForAlly">Not at an enemy. Without a <paramref name="patient"/> it is for the character itself.</param>
    public bool Use(uint skill, Dummy? target, Friend? patient = null, bool isForAlly = false)
    {
        if (skill == 0 || !this.Knows(skill) || this.Fact(skill) is not { } fact || this.Now < this.LockEnd || this.Now < this.CastEnd)
            return false;
        if (this.ButtonOf(skill) != skill || !this.Rules.IsAllowed(this, skill) || this.Mana < this.ManaFor(skill))
            return false;
        if (!isForAlly && fact.Range > 0 && (target is not { IsAlive: true } || target.Distance > fact.Range))
            return false;

        if (this.GoesBetween(fact))
        {
            if (this.Charges(skill) < 1 || this.TurnLeft > 0 && this.Rules.TakesTurn(skill))
                return false;
            var length = this.Rules.CastOf(this, skill);
            if (length > 0 && this.IsMoving)
                return false;
            this.StartRecast(skill);
            this.Woven.Add(skill);
            if (length > 0)
            {
                this.CastEnd = this.Now + length;
                this.casting = (skill, target, patient);
                return true;
            }

            this.LockEnd = this.Now + this.Rules.LockOf(skill) + Delay;
            this.Patient = patient;
            this.Apply(skill, target);
            return true;
        }

        if (this.TurnLeft > 0 || HasOwnRecast(fact) && this.Charges(skill) < 1)
            return false;
        var cast = this.Rules.CastOf(this, skill);
        if (cast > 0 && this.IsMoving)
            return false;
        if (this.InFight)
        {
            var ready = Math.Max(this.TurnEnd, this.FightStart);
            this.Idle += Math.Max(0, this.Now - ready);
            if (this.Woven.Count > 0)
                this.Late += Math.Clamp(this.Now - ready, 0, Math.Max(0, this.LockEnd - ready));
        }

        if (this.InFight)
            this.Turns++;
        this.Woven.Clear();
        this.TurnLength = this.Rules.TurnOf(this, skill);
        this.TurnEnd = this.Now + this.TurnLength;
        if (HasOwnRecast(fact))
            this.StartRecast(skill);
        if (cast > 0)
        {
            this.CastEnd = this.Now + cast;
            this.casting = (skill, target, patient);
        }
        else
        {
            this.LockEnd = this.Now + this.Rules.LockOf(skill) + Delay;
            this.Patient = patient;
            this.Apply(skill, target);
        }

        return true;
    }

    internal void StartRecast(uint skill)
    {
        var group = this.Rules.CooldownOf(skill);
        this.fullAt[group] = Math.Max(this.Now, this.fullAt.GetValueOrDefault(group)) + this.RecastOf(skill);
    }

    /// <summary>Hits everything the skill reaches.</summary>
    /// <param name="others">What part of it the enemies behind the first one get.</param>
    public void Hit(uint skill, Dummy? target, double potency, double others = 1, double factor = 1)
    {
        foreach (var enemy in this.HitBy(skill, target).ToArray())
            this.Hurt(enemy, (enemy == target || target is null || !this.HitBy(skill, target).Contains(target) ? potency : potency * others) * this.Rules.Power(this) * factor);
    }

    /// <summary>Somebody else hits for the character, for example a pet. The own buffs don't count.</summary>
    public void Strike(Dummy enemy, double potency)
    {
        if (enemy.IsAlive)
            this.Hurt(enemy, potency * (1 + JobRules.CriticalRate(this.Level) * (JobRules.CriticalStrength(this.Level) - 1)));
    }

    /// <summary>With a potency that already counts everything that makes the character stronger.</summary>
    public void Harm(Dummy enemy, double potency)
    {
        if (enemy.IsAlive)
            this.Hurt(enemy, potency);
    }

    public void Burn(uint effect, Dummy? target, double potency, double length)
    {
        if (target is not { IsAlive: true })
            return;
        target.Effects[effect] = this.Now + length;
        target.Burning[effect] = potency * this.Rules.Power(this);
    }

    /// <summary>One step of the clock.</summary>
    /// <param name="friends">What the others in the group do in a second.</param>
    /// <param name="friendsHitAll">They hit everything, not only the target.</param>
    public void Move(double friends, bool friendsHitAll)
    {
        this.Now += Step;
        if (this.casting is { } cast && this.Now >= this.CastEnd)
        {
            this.casting = null;
            this.LockEnd = this.Now + 0.1;
            this.Patient = cast.Patient;
            this.Apply(cast.Skill, cast.Target);
        }

        foreach (var (effect, _) in this.effects.Where(x => x.Value <= this.Now).ToArray())
            this.Take(effect);
        if (this.Now >= this.ComboEnd)
            this.Combo = 0;
        this.Rules.Pass(this);
        foreach (var enemy in this.Alive.Where(x => x.Distance > 2))
            enemy.Distance = Math.Max(2, enemy.Distance - Speed * Step);

        if (this.Now >= this.nextTick)
        {
            this.nextTick += 3;
            this.Grow();
            this.Mana = Math.Min(10000, this.Mana + this.Rules.ManaBack(this));
            foreach (var enemy in this.Alive.ToArray())
            {
                foreach (var (effect, potency) in enemy.Burning)
                {
                    if (enemy.Effects[effect] >= this.Now)
                        this.Hurt(enemy, potency);
                }
            }
        }

        this.Story?.Invoke();
        this.Suffer();
        if (this.InFight && this.Target is { IsAlive: true } target && target.Distance <= this.Rules.AutoRange)
        {
            if (this.Now >= this.nextAuto && this.casting is null)
            {
                this.nextAuto = this.Now + this.Rules.AutoDelay * this.Rules.Haste(this);
                this.Hurt(target, this.Rules.AutoPotency * this.Rules.AutoDelay / 3 * this.Rules.Power(this));
                this.Rules.OnAuto(this);
            }

            if (friends > 0)
            {
                var hit = friendsHitAll ? this.Alive.ToArray() : [target];
                foreach (var enemy in hit)
                    enemy.Health -= friends * Step / hit.Length;
            }
        }
    }

    /// <summary>The enemies hit back, one after the other, each of them every three seconds.</summary>
    private void Suffer()
    {
        this.HealthShare = Math.Min(1, this.HealthShare + this.Healing * Step);
        if (this.EnemyHit <= 0)
            return;
        foreach (var enemy in this.Alive.Where(x => x.Distance <= 3))
        {
            enemy.NextHit -= Step * (this.Rules.Slows(this) ? 1 / 1.2 : 1);
            if (enemy.NextHit > 0)
                continue;
            enemy.NextHit += 3;
            var part = this.EnemyHit * this.Rules.Weakened(this, enemy);
            this.Take(part);
            this.Rules.OnStruck(this, enemy, part);
        }
    }

    /// <summary>Takes hits instead of the health, as a part of all health.</summary>
    private double barrier;

    private double barrierEnd;

    public void Guard(double part, double length)
    {
        this.barrier = part;
        this.barrierEnd = this.Now + length;
    }

    public void Heal(double part) => this.HealthShare = Math.Min(1, this.HealthShare + part);

    /// <summary>Everybody who can be healed. Null is the character.</summary>
    public IEnumerable<Friend?> Everybody => [null, .. this.Friends];

    private Friend BodyOf(Friend? who) => who ?? this.Me;

    public double HealthOf(Friend? who) => who?.Health ?? this.HealthShare;

    /// <summary>The part of all health that 100 potency bring back.</summary>
    public double CureStrength(Friend? who) => Core.Jobs.Healing.UsualStrength(this.Level) * (who is { IsTank: true } ? Core.Jobs.Healing.TankShare : 1);

    public double ShieldOf(Friend? who) => this.BodyOf(who).Shields.Values.Where(x => x.End > this.Now).Sum(x => x.Part);

    public double LeftOn(Friend? who, uint effect) => who is null ? this.Left(effect) : Math.Max(0, who.Effects.GetValueOrDefault(effect) - this.Now);

    /// <summary>Gives an effect to somebody of the group.</summary>
    public void Bless(Friend? who, uint effect, double length)
    {
        if (who is null)
            this.Give(effect, length);
        else
            who.Effects[effect] = this.Now + length;
    }

    public void Cure(Friend? who, double potency) => this.Restore(who, potency / 100 * this.CureStrength(who) * this.Rules.CureBonus(this, who));

    /// <param name="part">Of all health.</param>
    public void Restore(Friend? who, double part)
    {
        if (who is null)
            this.Heal(part);
        else
            who.Health = Math.Min(1, who.Health + part);
    }

    public void Regrow(Friend? who, uint effect, double potency, double length)
    {
        this.Bless(who, effect, length);
        this.BodyOf(who).Growing[effect] = (potency / 100 * this.CureStrength(who) * this.Rules.CureBonus(this, who), this.Now + length + 0.1);
    }

    /// <param name="factor">Barriers aren't always made stronger by what makes healing stronger.</param>
    public void Shield(Friend? who, uint effect, double potency, double length, double factor = 1)
    {
        this.Bless(who, effect, length);
        this.BodyOf(who).Shields[effect] = (potency / 100 * this.CureStrength(who) * factor, this.Now + length);
    }

    private void Grow()
    {
        foreach (var who in this.Everybody)
        {
            foreach (var x in this.BodyOf(who).Growing.Values.Where(x => x.End >= this.Now))
                this.Restore(who, x.Part);
        }
    }

    /// <summary>Somebody of the group is hit.</summary>
    /// <param name="part">Of all health, before what the character does against it.</param>
    public void Wound(Friend? who, double part)
    {
        part *= this.Rules.Warded(this, who);
        var body = this.BodyOf(who);
        foreach (var (effect, shield) in body.Shields.Where(x => x.Value.End > this.Now).ToArray())
        {
            var held = Math.Min(shield.Part, part);
            part -= held;
            if (shield.Part - held > 1e-9)
            {
                body.Shields[effect] = (shield.Part - held, shield.End);
                continue;
            }

            body.Shields.Remove(effect);
            this.Bless(who, effect, 0);
            this.Rules.OnShieldGone(this, who, effect);
        }

        this.Suffered += part;
        var left = this.HealthOf(who) - part;
        this.LowestHealth = Math.Min(this.LowestHealth, Math.Max(0, left));
        if (left <= 0)
        {
            this.Deaths++;
            left = 1;
        }

        if (who is null)
            this.HealthShare = left;
        else
            who.Health = left;
        this.Rules.OnWound(this, who);
    }

    /// <summary>The character loses health.</summary>
    /// <param name="part">Of all health, before the own defence.</param>
    public void Take(double part)
    {
        part *= this.Rules.Defence(this);
        if (this.barrier > 0 && this.barrierEnd > this.Now)
        {
            var held = Math.Min(this.barrier, part);
            this.barrier -= held;
            part -= held;
            if (this.barrier <= 0)
                this.Rules.OnBroken(this);
        }

        this.Suffered += part;
        this.HealthShare -= part;
        if (this.HealthShare <= 0.001 && this.Rules.CannotDie(this))
            this.HealthShare = 0.001;
        this.LowestHealth = Math.Min(this.LowestHealth, this.HealthShare);
        this.Rules.OnHurt(this);
        if (this.HealthShare > 0)
            return;
        this.Deaths++;
        this.HealthShare = 1;
    }

    private void Hurt(Dummy enemy, double potency)
    {
        potency *= this.Weakness;
        // What goes beyond the last bit of health is no gain.
        this.Damage += Math.Min(Math.Max(0, enemy.Health), potency);
        enemy.Health -= potency;
    }

    private void Apply(uint skill, Dummy? target)
    {
        this.Used[skill] = this.Now;
        this.UsedOn[skill] = target;
        this.Log.Add((this.Now, skill));
        this.HealthLog.Add(this.Friends.Select(x => x.Health).Append(this.HealthShare).Min());
        this.Mana -= this.ManaFor(skill);
        this.Rules.Apply(this, skill, target);
    }

    public void SetCombo(uint skill)
    {
        this.Combo = skill;
        this.ComboEnd = this.Now + 30;
    }
}

/// <summary>What the skills of one job do.</summary>
public abstract class JobRules(SkillFact[] facts)
{
    private readonly Dictionary<uint, SkillFact> byId = facts.ToDictionary(x => x.Id);

    public SkillFact[] Facts => facts;

    public abstract Job Job { get; }

    /// <summary>Limited jobs end earlier than the others.</summary>
    public virtual int MaxLevel => 100;

    /// <summary>Whether it can be used at this level.</summary>
    public virtual bool IsLearned(SkillFact skill, int level) => skill.Level <= level;

    /// <summary>Between two hits of the weapon.</summary>
    public abstract double AutoDelay { get; }

    /// <summary>For three seconds.</summary>
    public virtual double AutoPotency => 90;

    public virtual double AutoRange => 3;

    /// <summary>What the player sees of it, in the shape of the game.</summary>
    public virtual object? Gauge(World w) => null;

    /// <summary>The number behind a gauge that our rotations ask for.</summary>
    public virtual double Count(World w, Gauge gauge) => 0;

    public virtual bool HasPet => false;

    /// <summary>Less than 1 is faster.</summary>
    public virtual double Haste(World w) => 1;

    /// <summary>How long a weaponskill or spell holds up the next one.</summary>
    public virtual double TurnOf(World w, uint skill) => (this.byId[skill].Recast is > 0 and <= 6 and var own ? own : 2.5) * this.Haste(w);

    /// <summary>Traits make some of them shorter.</summary>
    public virtual double RecastOf(World w, uint skill) => skill == Role.Swiftcast && w.Level >= 94 ? 40 : this.byId[skill].Recast;

    public SkillFact? FactOf(uint skill) => this.byId.GetValueOrDefault(skill);

    public virtual void Start(World w)
    {
    }

    public virtual int Charges(uint skill, int level) => this.byId[skill].Charges;

    /// <summary>Skills that share a recast time.</summary>
    public virtual uint CooldownOf(uint skill) => skill;

    public virtual uint Now(World w, uint skill) => skill;

    public virtual bool IsAllowed(World w, uint skill) => true;

    public virtual int ManaFor(World w, uint skill) => 0;

    /// <summary>Every three seconds.</summary>
    public virtual int ManaBack(World w) => w.Has(Role.HasLucidDreaming) ? 750 : 200;

    public virtual double CastOf(World w, uint skill) => this.byId[skill].Cast;

    public virtual double LockOf(uint skill) => 0.6;

    /// <summary>The game calls it a weaponskill, but it neither waits for the next turn nor takes one, like an ability.</summary>
    public virtual bool IsFree(uint skill) => false;

    /// <summary>What the game does if the old rotation presses this. Most buttons only work by the name they have at the moment.</summary>
    public virtual uint Pressed(World w, uint skill) => skill;

    /// <summary>The game calls it an ability, but it waits for the next turn like a weaponskill.</summary>
    public virtual bool TakesTurn(uint skill) => false;

    public abstract double Buffs(World w);

    /// <summary>Part of all hits that are critical, without buffs.</summary>
    public static double CriticalRate(int level) => 0.05 + 0.15 * level / 100;

    public static double CriticalStrength(int level) => 1.4 + 0.2 * level / 100;

    public virtual double CriticalBonus(World w) => 0;

    /// <summary>How much one potency does now, with the average luck.</summary>
    public double Power(World w) => this.Buffs(w) * (1 + (CriticalRate(w.Level) + this.CriticalBonus(w)) * (CriticalStrength(w.Level) - 1));

    /// <summary>Which part of a hit gets through.</summary>
    public virtual double Defence(World w) => 1;

    public virtual bool CannotDie(World w) => false;

    /// <summary>The own barrier is used up.</summary>
    public virtual void OnBroken(World w)
    {
    }

    public virtual void OnHurt(World w)
    {
    }

    /// <param name="part">Of all health, before the own defence.</param>
    public virtual void OnStruck(World w, Dummy enemy, double part)
    {
    }

    /// <summary>How much more a hit does that is always critical and direct, compared with one of average luck.</summary>
    public double Certain(World w) => CriticalStrength(w.Level) * 1.25 / (1 + (CriticalRate(w.Level) + this.CriticalBonus(w)) * (CriticalStrength(w.Level) - 1));

    public virtual double Weakened(World w, Dummy enemy) => 1;

    /// <summary>More than 1 if healing is stronger at the moment.</summary>
    public virtual double CureBonus(World w, Friend? who) => 1;

    /// <summary>Which part of a hit gets through to somebody of the group.</summary>
    public virtual double Warded(World w, Friend? who) => 1;

    public virtual void OnWound(World w, Friend? who)
    {
    }

    public virtual void OnShieldGone(World w, Friend? who, uint effect)
    {
    }

    public virtual bool Slows(World w) => false;

    public virtual void OnAuto(World w)
    {
    }

    public virtual void Pass(World w)
    {
    }

    public abstract void Apply(World w, uint skill, Dummy? target);
}
