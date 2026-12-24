using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum IncomingHit { Other, Contact, Charge, Bomb, Shot }
public enum HealSource { Bag, Basic, Skill, Shared }

public sealed class LabPassiveCombatRules
{
    private readonly PartyModel party;
    private readonly MonsterModel monsters;
    private readonly RunRulesData rules;
    private readonly Dictionary<string, (LabPassive row, float value)> skills = new();
    private readonly Dictionary<PartyMember, float> blessings = new();
    private readonly Dictionary<Monster, float> marks = new();
    private readonly Dictionary<PartyMember, int> attacks = new();
    private readonly Queue<(Vector2 origin, Monster target, float power)> counters = new();
    private readonly List<Monster> expiredBurns = new();
    private readonly Dictionary<Monster, Burn> burns = new();
    private sealed class Burn { public float power, elapsed, duration; public int ticks; }
    private LabCatalog catalog;
    private float clock, cryEnd, huntEnd, counterReady, still;
    private int surge, consecutiveHits, markVersion;
    private Monster markTarget;
    private float cryReady, barrierReady;
    private bool usedDefiance, ironWallShown;
    private Vector2 lastPosition;
    public CombatModel Visuals { get; set; }
    private readonly Dictionary<(PartyMember, string), int> freeCounts = new();
    private readonly Dictionary<(PartyMember, string), float> freeValues = new();
    private readonly Dictionary<PartyMember, (float strength, float end)> freeBlessings = new();
    public bool CountHit(PartyMember member, LabPassive skill)
    {
        freeCounts.TryGetValue((member, skill.id), out int count);
        freeCounts[(member, skill.id)] = count + 1;
        return (count + 1) % skill.everyCount == 0;
    }
    public float Blessing(PartyMember target) => freeBlessings.TryGetValue(target, out var current) && clock < current.end ? current.strength : 0;
    public void GrantBlessing(PartyMember healer, PartyMember target)
    {
        if (freeValues.TryGetValue((healer, "freeBless"), out float amount) && amount >= Blessing(target))
            freeBlessings[target] = (amount, clock + catalog.PassivesByOrder.First(p => p.id == "freeBless").seconds);
    }
    public bool Active => skills.Count > 0;

    public LabPassiveCombatRules(PartyModel party, MonsterModel monsters, RunRulesData rules)
    {
        this.party = party;
        this.monsters = monsters;
        this.rules = rules;
    }

    public void Clear()
    {
        freeCounts.Clear();
        freeValues.Clear();
        freeBlessings.Clear();
        skills.Clear();
        blessings.Clear();
        marks.Clear();
        attacks.Clear();
        counters.Clear();
        burns.Clear();
        foreach (var member in party.MemberList)
        {
            member.SkillShield = member.OverflowShield = 0;
            member.PassiveNotice = null;
        }
        clock = cryEnd = huntEnd = counterReady = still = 0;
        usedDefiance = ironWallShown = false;
        surge = consecutiveHits = 0;
        markTarget = null;
        cryReady = barrierReady = 0;
    }

    public void Begin(ProgressService progress)
    {
        Clear();
        catalog = progress.Lab;
        if (catalog == null) return;
        foreach (var member in party.MemberList)
        {
            if (member.CharacterId == "lena") lastPosition = member.Position;
            foreach (var rank in progress.SetLabHero(member.CharacterId).passives)
            {
                var row = progress.Lab.PassivesByOrder.First(p => p.id == rank.id);
                if (catalog.Free) { freeValues[(member, row.id)] = row.values[rank.rank - 1] * .01f; continue; }
                skills.Add(row.id, (row, row.values[rank.rank - 1]));
            }
        }
        if (Value("protectionPrayer") <= 0) return;
        foreach (var member in party.MemberList)
        {
            if (!member.IsAlive) continue;
            member.SkillShield += member.MaxHp * Fraction("protectionPrayer");
            MemberCue("protectionPrayer", member);
        }
    }

    private void MemberCue(string id, PartyMember recipient, int index = 0, float duration = .42f)
    {
        Visuals?.Cue(SkillCueKind.Passive, id, recipient.Position, recipient.Position,
            index: index, member: recipient, duration: duration);
    }

    private void TargetCue(string id, Vector2 origin, Monster target, float duration = .42f)
    {
        Visuals?.Cue(SkillCueKind.Passive, id, origin, target.Position, target: target, duration: duration);
    }

    private void ShowSurge(PartyMember member)
    {
        MemberCue("manaSurge", member, surge, surge > 0 ? float.MaxValue : .35f);
    }

    public void Show(PartyMember member, string id)
    {
        member.PassiveNotice = catalog.Text(id + ".name");
        member.PassiveNoticeEnd = clock + 1;
    }

    public float Value(string id) => skills.TryGetValue(id, out var skill) ? skill.value : 0;
    public float Fraction(string id) => Value(id) * .01f;
    private LabPassive Row(string id) => skills[id].row;
    public PartyMember Owner(string id) => party.MemberList.FirstOrDefault(m => m.CharacterId == id);
    public float Sniper(PartyMember member) => member.CharacterId == "lena" && Value("sniperStance") > 0
        && still + .0001f >= Row("sniperStance").seconds ? Fraction("sniperStance") : 0;
    public float Range(PartyMember member, float range) => range * (1 + Sniper(member));
    public float Period(PartyMember member, float period)
    {
        if (member.CharacterId == "mira" && surge > 0) return period * .5f;
        return member.CharacterId == "lena" && clock < huntEnd ? period / (1 + Fraction("huntMomentum")) : period;
    }

    public float ReservePeriod(PartyMember member, float period)
    {
        float next = Period(member, period);
        if (member.CharacterId == "mira" && surge > 0)
        {
            --surge;
            ShowSurge(member);
        }
        return next;
    }

    public void Tick(float dt, System.Action<Monster,float> burnHit)
    {
        clock += dt;
        if (!Active) return;
        foreach (var member in party.MemberList)
            if (member.PassiveNoticeEnd <= clock) member.PassiveNotice = null;
        var lena = Owner("lena");
        if (lena != null)
        {
            bool ready = Sniper(lena) > 0;
            still = lastPosition.Equals(lena.Position) ? still + dt : 0;
            lastPosition = lena.Position;
            if (!ready && lena.IsAlive && Sniper(lena) > 0) MemberCue("sniperStance", lena);
        }
        expiredBurns.Clear();
        foreach (var pair in burns)
        {
            var b = pair.Value;
            b.elapsed += dt;
            while (pair.Key.CanBeTargeted && b.ticks < b.duration && b.elapsed + .0001f >= Mathf.Min(b.ticks + 1, b.duration))
            {
                TargetCue("burn", pair.Key.Position, pair.Key);
                burnHit(pair.Key, b.power * Mathf.Min(1, b.duration - b.ticks) / b.duration);
                b.ticks++;
            }
            if (!pair.Key.CanBeTargeted || b.ticks >= b.duration) expiredBurns.Add(pair.Key);
        }
        foreach (var target in expiredBurns) burns.Remove(target);
    }

    public int Fire(PartyMember member)
    {
        attacks.TryGetValue(member, out int previous);
        int count = previous + 1;
        attacks[member] = count;
        if (member.CharacterId == "mira" && Every("manaSurge", count))
        {
            surge = (int)Value("manaSurge");
            ShowSurge(member);
        }
        return count;
    }

    public void LostHealth(PartyMember damaged)
    {
        if (Value("manaBarrier") <= 0 || clock < barrierReady ||
            !AtOrBelow(damaged.Hp, damaged.MaxHp, Threshold("manaBarrier")))
        {
            return;
        }
        var mira = Owner("mira");
        if (mira == null || !mira.IsAlive)
        {
            return;
        }
        barrierReady = clock + Row("manaBarrier").retriggerSeconds;
        var other = party.MemberList.Where(m => m != mira && m.IsAlive).OrderBy(m => m.Hp / m.MaxHp).FirstOrDefault();
        mira.SkillShield += mira.MaxHp * Fraction("manaBarrier");
        MemberCue("manaBarrier", mira);
        if (other != null)
        {
            other.SkillShield += other.MaxHp * Fraction("manaBarrier");
            MemberCue("manaBarrier", other);
        }
    }

    public bool Every(string id, int n) => Value(id) > 0 && n > 0 && n % Row(id).everyCount == 0;
    public float Radius(string id) => Row(id).radiusMeters / rules.UnitScale;
    public float Damage(PartyMember owner, Monster target, float power)
    {
        float bonus = Sniper(owner);
        if (clock < cryEnd) bonus += Fraction("battleCry");
        if (blessings.TryGetValue(owner, out float end) && clock < end) bonus += Fraction("blessing");
        if (marks.TryGetValue(target, out end) && clock < end) bonus += Fraction("markPrey");
        if (owner.CharacterId == "lena" && Value("weakSpot") > 0 && AtOrBelow(target.Hp, target.MaxHp, Threshold("weakSpot")))
        {
            bonus += Fraction("weakSpot");
            if (power > 0 && target.CanBeTargeted) TargetCue("weakSpot", owner.Position, target);
        }
        return power * (1 + bonus);
    }

    public void WeaponHit(PartyMember owner, Monster target, float basicPower)
    {
        if (owner.CharacterId == "bruno" && Value("battleCry") > 0 && clock >= cryReady &&
            monsters.MonsterList.Count(m => m.CanBeTargeted && MonsterTargetRule.Pick(m, party) == owner) >= Threshold("battleCry"))
        {
            cryEnd = clock + Row("battleCry").seconds;
            cryReady = clock + Row("battleCry").retriggerSeconds;
            Show(owner, "battleCry");
            foreach (var ally in party.MemberList)
            {
                if (ally.IsAlive)
                {
                    MemberCue("battleCry", ally);
                }
            }
        }
        if (owner.CharacterId == "lena" && Value("markPrey") > 0)
        {
            if (markTarget != target || markVersion != target.PlacementVersion)
            {
                markTarget = target;
                markVersion = target.PlacementVersion;
                consecutiveHits = 0;
            }
            if (Every("markPrey", ++consecutiveHits) && target.CanBeTargeted)
            {
                float seconds = Row("markPrey").seconds;
                marks[target] = clock + seconds;
                TargetCue("markPrey", owner.Position, target, seconds);
            }
        }
        if (owner.CharacterId == "mira" && Value("burn") > 0 && target.IsAlive && !burns.ContainsKey(target))
        {
            burns[target] = new Burn { power = basicPower * Fraction("burn"), duration = Row("burn").seconds };
        }
    }

    public void Kill(PartyMember member)
    {
        if (member.CharacterId == "lena" && Value("huntMomentum") > 0)
        {
            huntEnd = clock + Row("huntMomentum").seconds;
            MemberCue("huntMomentum", member);
        }
    }

    private static bool AtOrBelow(float hp, float maxHp, float threshold) => hp / maxHp <= threshold || Mathf.Approximately(hp, maxHp * threshold);

    public float Threshold(string id) => Row(id).threshold;
    public PartyMember Guard(PartyMember target, float damage = 0f)
    {
        var bruno = Owner("bruno");
        if (Value("intercept") <= 0 || bruno == null || !bruno.IsAlive || target == bruno ||
            Vector2.Distance(target.Position, bruno.Position) > Radius("intercept")) return null;
        if (damage > 0)
            Visuals?.Cue(SkillCueKind.Passive, "intercept", target.Position, bruno.Position, member: bruno);
        return bruno;
    }

    public float Reduce(PartyMember member, int index, float received)
    {
        if (LabProfile.Free && freeValues.TryGetValue((member, "freeWall"), out float reduction) &&
            monsters.MonsterList.Count(m => m.CanBeTargeted && MonsterTargetRule.Pick(m, party) == member) >= catalog.PassivesByOrder.First(p => p.id == "freeWall").threshold)
            return received * (1 - reduction);
        if (member.CharacterId != "bruno" || Value("ironWall") <= 0) return received;
        if (monsters.MonsterList.Count(m => m.CanBeTargeted && MonsterTargetRule.Pick(m, party) == member) >= Threshold("ironWall"))
        {
            if (received > 0 && !ironWallShown) MemberCue("ironWall", member);
            ironWallShown |= received > 0;
            received *= 1 - Fraction("ironWall");
        }
        else ironWallShown = false;
        return received;
    }

    public void AfterHit(PartyMember member, Monster source, IncomingHit kind, float basicPower)
    {
        if (!member.IsAlive || member.CharacterId != "bruno") return;
        if (!usedDefiance && Value("defiance") > 0 && AtOrBelow(member.Hp, member.MaxHp, Threshold("defiance")))
        {
            usedDefiance = true;
            MemberCue("defiance", member);
            member.SkillShield += member.MaxHp * Fraction("defiance");
        }
        if (source != null && (kind == IncomingHit.Contact || kind == IncomingHit.Charge) && Value("counter") > 0 && clock + .0001f >= counterReady)
        {
            counters.Enqueue((member.Position, source, basicPower * Fraction("counter")));
            counterReady = clock + Row("counter").seconds;
        }
    }

    public bool Drain(System.Action<Monster,float> hit)
    {
        bool fired = counters.Count > 0;
        while (counters.Count > 0)
        {
            var (origin, target, power) = counters.Dequeue();
            if (target.CanBeTargeted)
            {
                TargetCue("counter", origin, target);
                hit(target,power);
            }
        }
        return fired;
    }

    public float Heal(PartyMember target, float power, HealSource source)
    {
        if (Value("firstAid") > 0 && AtOrBelow(target.Hp, target.MaxHp, Threshold("firstAid")))
        {
            power *= 1 + Fraction("firstAid");
            if (power > 0) MemberCue("firstAid", target);
        }
        if (Value("overflow") > 0)
        {
            float extra = Mathf.Max(0, target.Hp + power - target.MaxHp) * Fraction("overflow");
            float grant = Mathf.Min(extra, Mathf.Max(0, target.MaxHp * Threshold("overflow") - target.OverflowShield));
            target.OverflowShield += grant;
            target.SkillShield += grant;
            if (grant > 0) MemberCue("overflow", target);
        }
        if (source == HealSource.Basic && target.Hp < target.MaxHp && power > 0 && Value("blessing") > 0)
        {
            blessings[target] = clock + Row("blessing").seconds;
            MemberCue("blessing", target);
        }
        return power;
    }
}
