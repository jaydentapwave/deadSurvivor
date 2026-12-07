using System;
using UnityEngine;

[Serializable]
public class SpawnRulesData
{
    [SerializeField] private float spawnMargin, fieldEdgeMargin, initialAttackDelay, entryInterval, entryDepthMargin;
    public float SpawnMargin => spawnMargin;
    public float FieldEdgeMargin => fieldEdgeMargin;
    public float InitialAttackDelay => initialAttackDelay;
    public float EntryInterval => entryInterval;
    public float EntryDepthMargin => entryDepthMargin;
}
