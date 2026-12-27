using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum IncomingHit { Other, Contact, Charge, Bomb, Shot }
public enum HealSource { Bag, Basic, Skill, Shared }

public sealed class LabPassiveCombatRules
{
    private readonly PartyModel party;
    private readonly MonsterModel monsters;
    private LabCatalog catalog;
    private float clock;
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

    public LabPassiveCombatRules(PartyModel party, MonsterModel monsters, RunRulesData rules)
    {
        this.party = party;
        this.monsters = monsters;
    }

    public void Clear()
    {
        freeCounts.Clear();
        freeValues.Clear();
        freeBlessings.Clear();
        clock = 0;
    }

    public void Tick(float deltaSeconds) => clock += deltaSeconds;

    public void Begin(ProgressService progress)
    {
        Clear();
        catalog = progress.Lab;
        if (catalog == null) return;
        foreach (var member in party.MemberList)
        {
            foreach (var rank in progress.SetLabHero(member.CharacterId).passives)
            {
                var row = progress.Lab.PassivesByOrder.First(p => p.id == rank.id);
                freeValues[(member, row.id)] = row.values[rank.rank - 1] * .01f;
            }
        }
    }

    public float Reduce(PartyMember member, int index, float received)
    {
        if (LabProfile.Free && freeValues.TryGetValue((member, "freeWall"), out float reduction) &&
            monsters.MonsterList.Count(m => m.CanBeTargeted && MonsterTargetRule.Pick(m, party) == member) >= catalog.PassivesByOrder.First(p => p.id == "freeWall").threshold)
            return received * (1 - reduction);
        return received;
    }
}
