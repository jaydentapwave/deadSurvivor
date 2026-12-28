using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class SaveData
{
    public int version;
    public int bagShapeRevision;
    public int passiveSeed;
    public FreeChoiceState choice;
    public FreeSettlement settlement;
    public int soulStones;
    public int nextUid;
    // 기존 저장 키를 유지한다. 공용 인벤토리에는 보조품도 보관한다.
    public List<SavedItem> waitingWeapons = new();
    public List<HeroSaveData> heroes = new();
    public List<string> lastSquadIdList = new();
    public List<string> clearedStageIdList = new();
    public SaveData Copy() => JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(this));
}

[Serializable]
public sealed class HeroSaveData
{
    public string characterId;
    public int level;
    public int exp;
    public List<string> activeCards = new();
    public List<PassiveRank> passives = new();
    public List<SavedItem> items = new();
    public List<SavedItem> bagOverflow = new();
}

[Serializable]
public sealed class SavedItem
{
    public int uid;
    public string itemId;
    public int grade;
    public int exp;
    public int rotation;
    public int x;
    public int y;
    public BagItem ToBagItem() => new(uid, itemId, grade, rotation, x, y)
    {
        Exp = exp
    };
    public static SavedItem From(BagItem item) => new()
    {
        uid = item.Uid,
        itemId = item.ItemId,
        grade = item.Grade,
        exp = item.Exp,
        rotation = item.Rotation,
        x = item.X,
        y = item.Y
    };
}

[Serializable]
public sealed class PassiveRank
{
    public string id;
    public int rank;
}

[Serializable]
public sealed class FreeChoiceState
{
    public int buildVersion;
    public int serial, abandonedAfterFirstChoice;
    public bool personalExpApplied;
    public List<FreeSkillGrant> grants = new();
    public FreeOffer pending;
    public List<FreeReservation> reservations = new();
    public string lootKey;
    public bool bossLoot;
    public List<SavedItem> loot = new();
    public bool NeedsRecovery => !string.IsNullOrEmpty(lootKey) || !string.IsNullOrEmpty(pending?.key)
        || grants.Exists(g => g.key.StartsWith("reselect/", StringComparison.Ordinal));
    public string displayKey;
    public string[] displayedWeapons;
}

[Serializable]
public sealed class FreeSkillGrant
{
    public string key, heroId;
    public int level;
}

[Serializable]
public sealed class FreeOffer
{
    public string key, heroId;
    public int level;
    public string[] candidateIds, offerIds;
}

[Serializable]
public sealed class FreeReservation { public string key, itemId; public bool opening; }

[Serializable]
public sealed class FreeSettlement
{
    public string runId, lastAppliedKey;
    public List<string> clearedZoneIds = new();
}
