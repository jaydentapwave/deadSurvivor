using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class RunRulesData
{
    [SerializeField] private float simStep;
    [SerializeField] private float waveGapSeconds;
    [SerializeField] private float[] speedOptions;
    [SerializeField] private int defaultSeed;
    [SerializeField] private float defaultEnemyCountScale;
    [SerializeField] private float unitScale;
    [SerializeField] private int fieldCells;

    [SerializeField] private string stageId;
    [SerializeField] private float zoneTravelSpeed;
    [SerializeField] private int replayExpPercent;
    [SerializeField] private int squadMinSize;
    [SerializeField] private int squadMaxSize;
    public int SquadMinSize => squadMinSize;
    public int SquadMaxSize => squadMaxSize;
    public int ReplayExpPercent => replayExpPercent;
    public string StageId => stageId;
    public float ZoneTravelSpeed => zoneTravelSpeed;

    public float SimStep => simStep;
    public int IntervalSteps(float seconds) => Mathf.Max(1, Mathf.RoundToInt(seconds * Mathf.Round(1 / simStep)));
    public float WaveGapSeconds => waveGapSeconds;
    public IReadOnlyList<float> SpeedOptions => speedOptions;
    public int DefaultSeed => defaultSeed;
    public float DefaultEnemyCountScale => defaultEnemyCountScale;
    public float UnitScale => unitScale;
    public int FieldCells => fieldCells;
}
