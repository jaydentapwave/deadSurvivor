using UnityEngine;

// 투사체(기획서 A절): range × approachRatio보다 멀면 다가가고 range × retreatRatio보다 가까우면 같은 속도로 물러난다.
// range 안이고 대기가 끝났으면 표적 쪽 투사체 하나, 대기 = projectile.interval. 접촉 공격 없음.
public class ProjectileBehavior : IMonsterBehavior
{
    private readonly ZoneTravelService _zones;
    private readonly EventBus _eventBus;
    private readonly MonsterModel _monsterModel;

    // 판이 바뀌어도 이어서 늘린다(적 번호와 같은 이유: 그림 등록부에 지난 판 그림이 남아 있을 수 있다)
    private int _nextShotId;

    public ProjectileBehavior(MonsterModel monsterModel, ZoneTravelService zones, EventBus eventBus = null)
    {
        _monsterModel = monsterModel;
        _zones = zones;
        _eventBus = eventBus;
    }

    public bool CanHandle(MonsterBehavior behavior) => behavior == MonsterBehavior.Projectile;

    public void Tick(Monster monster, PartyMember target, float deltaSeconds)
    {
        var data = monster.Data;
        var projectile = data.Projectile;
        var toTarget = target.Position - monster.Position;
        var distance = toTarget.magnitude;
        // 방향은 움직이기 전 표적 쪽(예전 규칙). 대원이 몬스터 자리에 겹쳐 서면 거리 0이라 오른쪽으로 둔다(0으로 나누지 않게)
        var direction = distance > 0f ? toTarget / distance : Vector2.right;
        var bounds = _zones.FloorBounds;
        var entry = StageLaneMath.ClampToLane(monster.Position, bounds);
        if (!entry.Equals(monster.Position))
        {
            // 양옆에서 등장한 적은 구역 안에 들어온 뒤 사거리를 유지한다.
            monster.Position = Vector2.MoveTowards(monster.Position, entry, data.Speed * deltaSeconds);
        }
        else if (distance > projectile.Range * projectile.ApproachRatio)
        {
            monster.Position += direction * data.Speed * deltaSeconds;
        }
        else if (distance < projectile.Range * projectile.RetreatRatio)
        {
            var retreat = -direction;
            var step = data.Speed * deltaSeconds;
            // 후퇴선이 처음 만나는 경계까지만 움직인다. 경계에서도 아래 발사 대기는 계속 돈다.
            if (retreat.x != 0f)
            {
                var edge = retreat.x > 0f ? bounds.xMax : bounds.xMin;
                step = Mathf.Min(step, (edge - monster.Position.x) / retreat.x);
            }
            if (retreat.y != 0f)
            {
                var edge = retreat.y > 0f ? bounds.yMax : bounds.yMin;
                step = Mathf.Min(step, (edge - monster.Position.y) / retreat.y);
            }
            monster.Position = StageLaneMath.ClampToLane(monster.Position + retreat * step, bounds);
        }

        if (distance >= projectile.Range)
        {
            monster.CancelAttackWindup();
            return;
        }
        if (monster.CanReleaseAttack(target, deltaSeconds))
        {
            _nextShotId++;
            _monsterModel.AddEnemyShot(new EnemyShot(_nextShotId, monster.Position, direction, projectile.ShotSpeed, monster.Damage,
                projectile.Range * projectile.ShotTravelScale, projectile.ShotHitRadius, projectile.ShotColor, projectile.ShotSprite) { Source = monster });
            monster.AttackClock = projectile.Interval;
            _eventBus?.Publish(new GameEvent.MonsterAttackEvent { MonsterId = monster.Id, Direction = direction });
        }
    }
}
