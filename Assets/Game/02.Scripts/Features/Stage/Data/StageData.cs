using System;

[Serializable]
public class StageData
{
    public string id, label, region, bossKind, shopTable, heightFile, layoutFile, startZone;
    public bool isTrial;
    public string trialOf;
    public int recommendedLevel;
    public string MapStageId => string.IsNullOrEmpty(trialOf) ? id : trialOf;
    public int order, exp;
    public float xMin, xMax, laneZMin, laneZMax;
    public PartySpot[] partySpots;
    public ZoneData[] zones;

    public float LaneCenterZ => (laneZMin + laneZMax) * .5f;
}

[Serializable]
public struct PartySpot
{
    public float x, z;
}
