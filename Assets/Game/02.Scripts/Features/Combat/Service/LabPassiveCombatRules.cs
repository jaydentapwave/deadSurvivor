using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum IncomingHit { Other, Contact, Charge, Bomb, Shot }
public enum HealSource { Bag, Basic, Skill, Shared }

public sealed class LabPassiveCombatRules
{
    private sealed class Status
    {
        internal float next, end;
    }
    private readonly PartyModel party;
    private readonly MonsterModel monsters;
    private readonly float unitScale;
    private readonly Dictionary<(PartyMember, string), float> values = new();
    private readonly Dictionary<PartyMember, int> ownerOrder = new();
    private readonly Dictionary<PartyMember, int> hits = new();
    private readonly Dictionary<PartyMember, float> hasteEnd = new(), counterReady = new();
    private readonly Dictionary<(PartyMember, Monster), int> bleedHits = new();
    private readonly Dictionary<(PartyMember owner, Monster target, string id), Status> statuses = new();
    private float clock, nextShield;
    private MonsterService damage;
    private PartyService health;
    private LabCatalog catalog;

    public LabPassiveCombatRules(PartyModel party, MonsterModel monsters, RunRulesData rules)
    {
        this.party = party;
        this.monsters = monsters;
        unitScale = rules.UnitScale;
    }

    internal void Connect(MonsterService damage, PartyService health)
    {
        this.damage = damage;
        this.health = health;
        damage.Passives = this;
    }

    public void Clear()
    {
        foreach (var member in party.MemberList)
        {
            member.SkillShield = 0;
            member.PassiveNotice = null;
        }
        foreach (var target in monsters.MonsterList) target.BurningOwners = target.BleedingOwners = 0;
        statuses.Clear();
        values.Clear();
        hits.Clear();
        ownerOrder.Clear();
        bleedHits.Clear();
        hasteEnd.Clear();
        counterReady.Clear();
        clock = 0;
        nextShield = 8;
    }

    public void Begin(ProgressService progress)
    {
        Clear();
        catalog = progress.Lab;
        if (catalog == null) return;
        foreach (var member in party.MemberList)
        {
            ownerOrder[member] = ownerOrder.Count;
            var hero = progress.SetLabHero(member.CharacterId);
            foreach (var rank in hero.passives.Where(p => hero.activeCards.Contains(p.id)))
                values[(member, rank.id)] = catalog.Cards[rank.id].values[rank.rank - 1];
            Protect(member);
        }
    }

    private float Value(PartyMember member, string id) => values.GetValueOrDefault((member, id));
    private float Scale(PartyMember member) => HeroStatMath.Expedition(catalog.Rules, member.Level).atk;
    private void Protect(PartyMember member) =>
        member.SkillShield = Mathf.Max(member.SkillShield, member.MaxHp * Value(member, "instinct") * .01f);
    internal void GrantBlessing(PartyMember healer, PartyMember target, float restored) =>
        target.SkillShield = Mathf.Max(target.SkillShield, restored * Value(healer, "steel") * .01f);
    internal float Speed(PartyMember member) => clock < hasteEnd.GetValueOrDefault(member) ? Value(member, "haste") * .01f : 0;

    internal void Counter(PartyMember member, Monster attacker)
    {
        float amount = Value(member, "counter");
        if (attacker == null || !attacker.CanBeTargeted || amount <= 0 || clock < counterReady.GetValueOrDefault(member)) return;
        counterReady[member] = clock + 1;
        Extra(member, attacker, amount * Scale(member), "counter");
    }

    public void Tick(float deltaSeconds)
    {
        if (values.Count == 0) return;
        clock += deltaSeconds;
        if (clock + .0001f >= nextShield)
        {
            nextShield += 8;
            foreach (var member in party.MemberList.Where(m => m.IsAlive)) Protect(member);
        }
        foreach (var member in party.MemberList)
            if (clock >= member.PassiveNoticeEnd) member.PassiveNotice = null;
        if (statuses.Count == 0) return;
        foreach (var entry in statuses.Where(p => p.Value.next <= clock + .0001f || p.Value.end <= clock + .0001f)
                     .OrderBy(p => p.Value.next).ThenBy(p => ownerOrder[p.Key.owner]).ThenBy(p => p.Key.target.Id).ToArray())
        {
            var (owner, target, id) = entry.Key;
            var status = entry.Value;
            if (!statuses.TryGetValue(entry.Key, out var current) || current != status) continue;
            while (target.IsAlive && status.next <= clock + .0001f && status.next <= status.end + .0001f)
            {
                status.next += 1;
                Extra(owner, target, Value(owner, id) * Scale(owner), id);
            }
            if ((!target.IsAlive || clock + .0001f >= status.end) && statuses.TryGetValue(entry.Key, out current) && current == status)
                RemoveStatus(owner, target, id);
        }
    }

    private void ApplyStatus(PartyMember owner, Monster target, string id)
    {
        var key = (owner, target, id);
        if (!statuses.TryGetValue(key, out var status))
        {
            statuses[key] = status = new Status { next = clock + 1 };
            if (id == "ignite") target.BurningOwners++;
            else target.BleedingOwners++;
        }
        status.end = clock + 3;
    }

    private bool RemoveStatus(PartyMember owner, Monster target, string id)
    {
        if (!statuses.Remove((owner, target, id))) return false;
        if (id == "ignite") target.BurningOwners--;
        else target.BleedingOwners--;
        return true;
    }

    private IEnumerable<Monster> Nearby(Monster center, float radius, int count, bool unburnedOnly = false) =>
        monsters.MonsterList.Where(m => m != center && m.CanBeTargeted &&
            Vector2.Distance(m.Position, center.Position) * unitScale <= radius &&
            (!unburnedOnly || m.BurningOwners == 0))
            .OrderBy(m => (m.Position - center.Position).sqrMagnitude).ThenBy(m => m.Id).Take(count).ToArray();

    internal void Died(Monster target)
    {
        foreach (var owner in party.MemberList)
        {
            int count = (int)Value(owner, "spread");
            if (RemoveStatus(owner, target, "ignite") && count > 0)
                foreach (var other in Nearby(target, 2, count, unburnedOnly: true)) ApplyStatus(owner, other, "ignite");
            RemoveStatus(owner, target, "bleed");
            bleedHits.Remove((owner, target));
        }
    }

    private void Extra(PartyMember member, Monster target, float amount, string id)
    {
        if (amount <= 0 || !target.CanBeTargeted) return;
        damage.ApplyDamage(target, amount, -1, false);
        Notify(member, id);
    }

    private void Notify(PartyMember member, string id)
    {
        member.PassiveNotice = catalog.Text(id + ".name");
        member.PassiveNoticeEnd = clock + .8f;
    }

    internal void Hit(PartyMember owner, Monster target, PendingCombatAction action, float power, bool taunt, Vector2 direction)
    {
        if (target == null || !target.CanBeTargeted) return;
        action.PassiveTargets ??= new HashSet<int>();
        bool unique = action.PassiveTargets.Add(target.Id);
        bool first = !action.HasWeaponHit;
        action.HasWeaponHit = true;
        bool burning = statuses.ContainsKey((owner, target, "ignite"));
        bool siphon = unique && !action.Siphoned && (burning || statuses.ContainsKey((owner, target, "bleed"))) && Value(owner,"siphon") > 0;
        bool detonate = unique && burning && !action.Detonated && Value(owner,"detonate") > 0;
        if (detonate)
        {
            action.Detonated = true;
            RemoveStatus(owner, target, "ignite");
        }
        bool shielded = owner.SkillShield > 0;
        if (target.Hp <= target.MaxHp * .3f)
            power += action.UnmodifiedPower * Value(owner, "execute") * .01f;
        damage.ApplyDamage(target, power, action.OwnerMember, taunt, action.Weapon.Item.Id, owner.CharacterId, direction);
        bool killed = !target.IsAlive;
        float scale = Scale(owner);
        float radius = 2 + Value(owner, "blastRadius");
        if (first)
        {
            int count = hits[owner] = hits.GetValueOrDefault(owner) + 1;
            if (count % 4 == 0)
            {
                Extra(owner, target, Value(owner, "combo") * scale, "combo");
                if (Value(owner, "haste") > 0) { hasteEnd[owner] = clock + 3; Notify(owner, "haste"); }
            }
            if (shielded) Extra(owner, target, Value(owner, "bash") * scale, "bash");
            if (action.Weapon.Basic.Power >= 14 && Value(owner, "shock") > 0)
                foreach (var other in Nearby(target, radius, 3))
                    Extra(owner, other, power * Value(owner, "shock") * .01f, "shock");
        }
        if (siphon)
        {
            action.Siphoned = true;
            health.Heal(owner, Value(owner, "siphon"));
            Notify(owner, "siphon");
        }
        if (killed && !action.Slaughtered && Value(owner, "slaughter") > 0)
        {
            action.Slaughtered = true;
            foreach (var other in Nearby(target, radius, 3))
                Extra(owner, other, Value(owner, "slaughter") * scale, "slaughter");
        }
        if (detonate)
        {
            Extra(owner, target, Value(owner, "detonate") * scale, "detonate");
            foreach (var other in Nearby(target, radius, 3))
                Extra(owner, other, Value(owner, "detonate") * scale, "detonate");
        }
        if (!unique || !target.IsAlive) return;
        if (!detonate && Value(owner, "ignite") > 0) ApplyStatus(owner, target, "ignite");
        if (Value(owner, "bleed") > 0)
        {
            int count = bleedHits[(owner, target)] = (bleedHits.GetValueOrDefault((owner, target)) + 1) % 3;
            if (count == 0) ApplyStatus(owner, target, "bleed");
        }
    }
}
