#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

public partial class WorldPresenter
{
    private const int HitRecordLimit = 512;
    private readonly List<string> _dqHitRows = new();
    private readonly Queue<string> _dqHitAudit = new();
    public string DQHitAudit => string.Join("\n", _dqHitAudit);
    public string DQHitObservations => string.Join("\n", _dqHitRows);

    partial void ObserveHit(int memberIndex, DQHitRecord hit)
    {
        if (_dqHitRows.Count < HitRecordLimit)
            _dqHitRows.Add($"receive,{Time.frameCount},{memberIndex},{hit.AttackId},{hit.Step},{hit.Facing.Label}");
    }

    partial void ObserveRender(int memberIndex, long attackId)
    {
        if (_dqHitRows.Count < HitRecordLimit)
            _dqHitRows.Add($"render,{Time.frameCount},{memberIndex},{attackId},{_memberViewList[memberIndex].DQFrame},{_memberViewList[memberIndex].Facing.Label}");
    }

    partial void ObserveBuffer(int memberIndex, DQHitBuffer buffer)
    {
        buffer.Recorded += entry =>
        {
            if (_dqHitAudit.Count == HitRecordLimit)
                _dqHitAudit.Dequeue();
            _dqHitAudit.Enqueue($"{Time.frameCount},{memberIndex},{entry.Hit.AttackId},{entry.Hit.Step},{entry.Hit.Facing.Label},{entry.Batch},{entry.AppliedAttackId},{entry.Reason}");
        };
    }
}
#endif
