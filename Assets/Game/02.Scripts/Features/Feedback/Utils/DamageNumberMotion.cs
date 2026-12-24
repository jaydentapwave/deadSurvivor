using System.Collections.Generic;
using UnityEngine;

// 피해 숫자 순수 계산(F6 기획서 B절): 한 프레임 합치기, 표시 값, 나이에 따른 올라감·투명도, 상한 교체 수
public static class DamageNumberMotion
{
    public static Color SkillColor(string characterId, Color fallback) => characterId switch
    {
        "bruno" => new Color32(255, 205, 98, 255),
        "lena" => new Color32(191, 249, 104, 255),
        "mira" => new Color32(231, 158, 255, 255),
        "bolt" => new Color32(134, 239, 252, 255),
        _ => fallback
    };

    // 같은 적에게 같은 무기로 가한 피해만 한 숫자로 합친다. 자리는 첫 기록을 따른다.
    public static void Merge(IReadOnlyList<MonsterHitRecord> recordList, List<MonsterHitRecord> resultList,
        Dictionary<(int, string), int> indexDict)
    {
        resultList.Clear();
        indexDict.Clear();
        foreach (var record in recordList)
        {
            var key = (record.MonsterId, record.SkillId);
            if (indexDict.TryGetValue(key, out var index))
            {
                var first = resultList[index];
                resultList[index] = new MonsterHitRecord(first.MonsterId, first.Amount + record.Amount, first.Position, first.Data,
                    first.SkillId, first.CharacterId, first.Direction);
                continue;
            }

            indexDict.Add(key, resultList.Count);
            resultList.Add(record);
        }
    }

    // max(1, 반올림(합)). 반올림은 0.5에서 올린다
    public static int GetValue(float sum) => Mathf.Max(1, Mathf.FloorToInt(sum + 0.5f));

    // 시작 자리에서 위로 올라간 거리(가상 해상도 픽셀)
    public static float GetRisePx(float age, DamageNumberRulesData rules) =>
        rules.RisePx * Mathf.Clamp01(age / rules.Lifetime);

    // fadeStartRatio 전에는 1, 그 뒤 lifetime에서 0이 되게 줄어든다
    public static float GetAlpha(float age, DamageNumberRulesData rules)
    {
        var fadeStart = rules.Lifetime * rules.FadeStartRatio;
        if (age < fadeStart)
        {
            return 1f;
        }

        var fadeSeconds = rules.Lifetime - fadeStart;
        return fadeSeconds > 0f ? Mathf.Clamp01(1f - (age - fadeStart) / fadeSeconds) : 0f;
    }

    public static float Scale(bool emphasized, float age)
    {
        if (!emphasized) return 1f;
        float punch = Mathf.Clamp01(1f - age / .17f);
        return 1.12f + .4f * punch * punch;
    }

    // 숫자의 피벗은 아래 가운데다. 두 줄의 기준선 거리는 아래쪽 글자의 높이와 빈칸의 합이다.
    public static Vector2 GetStackOffsetPx(IReadOnlyList<DamageNumberEntry> entryList, int index,
        float fontSizePx, float projectedFontPx = 0f)
    {
        var above = entryList[index];
        if (above.MonsterId == -1) return Vector2.zero;
        if (projectedFontPx <= 0f) projectedFontPx = fontSizePx;

        int rank = 0;
        float height = 0f;
        for (var i = index + 1; i < entryList.Count; i++)
        {
            var below = entryList[i];
            if (below.MonsterId != above.MonsterId) continue;
            height += above.Emphasized || below.Emphasized
                ? Mathf.Ceil(projectedFontPx * Scale(below.Emphasized, below.Age)) + 2f
                : Mathf.Ceil(fontSizePx) + 2f;
            above = below;
            rank++;
        }

        var horizontal = rank == 0 ? 0 : rank % 2 == 1 ? 3 : -3;
        return new Vector2(horizontal, height);
    }

    // 이동 중인 대상도 한 열을 공유해야 이전 발 위치 차이로 줄 간격이 사라지지 않는다.
    public static Vector3 GetStackOrigin(IReadOnlyList<DamageNumberEntry> entryList, int index)
    {
        var entry = entryList[index];
        if (entry.MonsterId != -1)
        {
            for (var i = entryList.Count - 1; i > index; i--)
            {
                if (entryList[i].MonsterId == entry.MonsterId)
                {
                    return entryList[i].StartPosition;
                }
            }
        }

        return entry.StartPosition;
    }

    // 대원의 회복·피격 숫자 전체를 한 열로 옮긴다. 같은 높이의 적 숫자가 이어지면 그 바깥까지 이동한다.
    public static float GetMemberColumnOffset(Rect column, IReadOnlyList<Rect> monsterBounds, float screenWidth, float gap)
    {
        bool moveRight = column.center.x < screenWidth * .5f;
        float shift = 0f;
        for (int pass = 0; pass < monsterBounds.Count; pass++)
        {
            float before = shift;
            for (int i = 0; i < monsterBounds.Count; i++)
            {
                var enemy = monsterBounds[i];
                if (column.yMin >= enemy.yMax || column.yMax <= enemy.yMin ||
                    column.xMin + shift >= enemy.xMax + gap || column.xMax + shift <= enemy.xMin - gap)
                {
                    continue;
                }
                shift = moveRight ? enemy.xMax + gap - column.xMin : enemy.xMin - gap - column.xMax;
            }
            if (shift == before)
            {
                break;
            }
        }
        return shift;
    }

    // 새 숫자 하나를 내기 전 거둘 가장 오래된 숫자 수
    public static int GetEvictCount(int activeCount, int maxActive) => activeCount >= maxActive ? activeCount - maxActive + 1 : 0;
}
