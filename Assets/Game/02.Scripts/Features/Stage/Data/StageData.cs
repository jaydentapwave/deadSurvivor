using System;

[Serializable]
public class StageData
{
    public string id, label, region, bossKind, shopTable, heightFile, layoutFile, startZone;
    public bool isTrial;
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
