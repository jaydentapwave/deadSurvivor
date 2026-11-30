public static class MonsterTargetRule
{
    public static PartyMember Pick(Monster monster, PartyModel party)
    {
        int index = monster.AggroMember;
        if (index >= 0 && index < party.MemberList.Count && party.MemberList[index].IsAlive)
            return party.MemberList[index];
        return PartyService.FindNearestAlive(monster.Position, party);
    }
}
