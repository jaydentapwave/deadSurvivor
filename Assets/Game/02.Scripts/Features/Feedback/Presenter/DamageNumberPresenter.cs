using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using VContainer.Unity;

// 몬스터 피해 기록 → 피해 숫자(F6 기획서 B절). 모든 걸음이 끝난 뒤(LateTick) 이번 프레임 기록을 몬스터별로 합쳐 하나씩 내고 비운다.
// 몬스터 기록을 비우는 쪽은 여기뿐이다. 전투를 벗어나거나 새 판이 시작되면 모두 거둔다(A절 지우기).
public class DamageNumberPresenter : IInitializable, ILateTickable, IDisposable
{
    // H1 대원 그림의 머리 위 기준은 MemberView.InitializeH1의 막대 높이와 같다.
    private const float H1MemberHeadHeight = 1.63f;
    private readonly bool _isH1;
    private readonly PartyModel _partyModel;
    private readonly Dictionary<int, (Vector2 Position, float Amount)> _memberLossDict = new();
    private readonly List<Rect> _monsterBoundsList = new();
    private readonly Dictionary<int, Rect> _memberBoundsDict = new();
    private readonly RunModel _runModel;
    private readonly CombatFeedbackModel _combatFeedbackModel;
    private readonly DamageNumberRulesData _rules;
    private readonly RunRulesData _runRules;
    private readonly ViewRulesData _viewRules;
    private readonly TerrainHeightGrid _terrain;
    private readonly DamageNumberViewFactory _damageNumberViewFactory;
    private readonly DamageNumberViewRegistry _damageNumberViewRegistry;
    private readonly MonsterViewFactory _monsterViewFactory;
    private readonly CompositeDisposable _disposables = new();

    private readonly List<MonsterHitRecord> _mergedHitList = new(256);
    private readonly Dictionary<(int, string), int> _mergeIndexDict = new(256);

    public DamageNumberPresenter(RunModel runModel, CombatFeedbackModel combatFeedbackModel,
        FeedbackRulesRepository feedbackRulesRepository, RunRulesData runRules, DamageNumberViewFactory damageNumberViewFactory,
        DamageNumberViewRegistry damageNumberViewRegistry, MonsterViewFactory monsterViewFactory, ViewRulesData viewRules, TerrainHeightGrid terrain,
        PartyModel partyModel, StageData stage)
    {
        _partyModel = partyModel;
        _isH1 = stage.MapStageId == "stage_1_1";
        _runModel = runModel;
        _combatFeedbackModel = combatFeedbackModel;
        _rules = feedbackRulesRepository.Rules.DamageNumber;
        _runRules = runRules;
        _viewRules = viewRules;
        _terrain = terrain;
        _damageNumberViewFactory = damageNumberViewFactory;
        _damageNumberViewRegistry = damageNumberViewRegistry;
        _monsterViewFactory = monsterViewFactory;
    }

    public void Initialize()
    {
        if (_isH1)
        {
            _combatFeedbackModel.MemberHpLost += OnMemberHpLost;
        }
        _runModel.Phase.Where(phase => phase != RunPhase.Battle).Subscribe(_ => OnBattleLeft()).AddTo(_disposables);
        _runModel.RunCount.Skip(1).Subscribe(_ => OnRunStarted()).AddTo(_disposables);
    }

    public void Dispose()
    {
        _combatFeedbackModel.MemberHpLost -= OnMemberHpLost;
        _disposables.Dispose();
    }

    private void OnMemberHpLost(MemberHitRecord hit)
    {
        var members = _partyModel.MemberList;
        if (_runModel.Phase.CurrentValue != RunPhase.Battle || hit.MemberIndex < 0 || hit.MemberIndex >= members.Count)
        {
            return;
        }

        float loss = hit.HpBefore - hit.HpAfter;
        if (_memberLossDict.TryGetValue(hit.MemberIndex, out var first))
        {
            _memberLossDict[hit.MemberIndex] = (first.Position, first.Amount + loss);
        }
        else
        {
            _memberLossDict.Add(hit.MemberIndex, (members[hit.MemberIndex].Position, loss));
        }
    }

    public void LateTick()
    {
        if (_runModel.Phase.CurrentValue != RunPhase.Battle)
        {
            return;
        }

        var deltaSeconds = _runModel.IsPaused.CurrentValue ? 0f : Time.deltaTime;
        AgeNumbers(deltaSeconds);
        ShowNewHits();
        UpdateViews();
    }

    private void OnBattleLeft()
    {
        ReleaseAll();
        _memberLossDict.Clear();
        _combatFeedbackModel.ClearMonsterHits();
        _combatFeedbackModel.ClearHeals();
    }

    private void OnRunStarted()
    {
        ReleaseAll();
        _memberLossDict.Clear();
        _combatFeedbackModel.ClearMonsterHits();
        _combatFeedbackModel.ClearHeals();
        _combatFeedbackModel.ResetDamageNumberCounts();
    }

    // 나이를 더하고 수명이 끝난 숫자를 거둔다(뒤에서부터 빼야 앞 위치가 그대로다)
    private void AgeNumbers(float deltaSeconds)
    {
        var entryList = _damageNumberViewRegistry.EntryList;
        for (var i = entryList.Count - 1; i >= 0; i--)
        {
            entryList[i].Age += deltaSeconds;
            if (entryList[i].Age >= _rules.Lifetime)
            {
                _damageNumberViewFactory.Release(i);
            }
        }
    }

    // 같은 몬스터 기록을 합쳐 숫자 하나씩. 꽉 차면 가장 오래된 숫자를 거두고 새 숫자에 자리를 준다
    private void ShowNewHits()
    {
        DamageNumberMotion.Merge(_combatFeedbackModel.MonsterHitList, _mergedHitList, _mergeIndexDict);
        _combatFeedbackModel.ClearMonsterHits();
        foreach (var hit in _mergedHitList)
        {
            ShowNumber(hit.Amount, hit.Position, hit.MonsterId, _monsterViewFactory.GetHeadHeight(hit.Data, hit.MonsterId),
                hit.SkillId == null ? null : hit.CharacterId, DamageNumberKind.MonsterHit);
        }

        float memberHeight = _isH1 ? H1MemberHeadHeight : 1f;
        var heals = _combatFeedbackModel.HealList;
        foreach (var heal in heals)
        {
            // -1은 대상 없는 숫자. 대원 번호는 몬스터 번호와 별도로 쌓는다.
            ShowNumber(heal.Amount, heal.Position, -2 - heal.MemberIndex, memberHeight, null, DamageNumberKind.Heal);
        }

        foreach (var loss in _memberLossDict)
        {
            ShowNumber(loss.Value.Amount, loss.Value.Position, -2 - loss.Key, memberHeight, null, DamageNumberKind.MemberHit);
        }

        _combatFeedbackModel.AddDamageNumbersShown(_mergedHitList.Count + heals.Count + _memberLossDict.Count, _damageNumberViewRegistry.Count);
        _memberLossDict.Clear();
        _combatFeedbackModel.ClearHeals();
    }

    private void ShowNumber(float amount, Vector2 floor, int targetId, float height, string characterId, DamageNumberKind kind)
    {
        var evictCount = DamageNumberMotion.GetEvictCount(_damageNumberViewRegistry.Count, _rules.MaxActive);
        for (var i = 0; i < evictCount; i++) _damageNumberViewFactory.Release(0);
        var foot = IsoProjection.FloorToWorldSnapped(floor, _runRules.UnitScale, _viewRules.SinTilt, _terrain);
        var start = _viewRules.IndicatorPosition(foot, height, _rules.OffsetPx);
        _damageNumberViewFactory.Create(DamageNumberMotion.GetValue(amount), start, foot, targetId, height, characterId, kind);
    }

    private void UpdateViews()
    {
        var entryList = _damageNumberViewRegistry.EntryList;
        bool hasMemberNumber = false;
        // 겹친 숫자는 가장 최근 피격의 시작 자리를 공유한다. 최신 항목부터 현재 화면에 투영한다.
        for (var i = entryList.Count - 1; i >= 0; i--)
        {
            var entry = entryList[i];
            hasMemberNumber |= entry.MonsterId < -1;
            entry.StartPosition = _viewRules.IndicatorPosition(entry.AnchorPosition, entry.HeadHeight, _rules.OffsetPx);
            var origin = DamageNumberMotion.GetStackOrigin(entryList, i);
            float projectedFontPx = _rules.FontSizePx;
            if (_viewRules.HasFrame)
            {
                var upright = TiltedViewMath.UprightOffset(_rules.FontSizePx / Const.PixelsPerUnit, _viewRules.TiltDegrees);
                projectedFontPx = _viewRules.Frame.Direction(origin, upright).y * 540f / _viewRules.Frame.Height;
            }
            var stack = DamageNumberMotion.GetStackOffsetPx(entryList, i, _rules.FontSizePx, projectedFontPx);
            var rise = DamageNumberMotion.GetRisePx(entry.Age, _rules) + stack.y;
            var offset = _viewRules.IndicatorOffset(origin, new Vector2(stack.x, rise));
            entry.View.UpdateView(origin + offset, DamageNumberMotion.GetAlpha(entry.Age, _rules), entry.Age);
        }

        if (hasMemberNumber && _isH1 && _viewRules.HasFrame)
        {
            SeparateMemberColumns(entryList);
        }
    }

    private void SeparateMemberColumns(IReadOnlyList<DamageNumberEntry> entries)
    {
        var frame = _viewRules.Frame;
        _monsterBoundsList.Clear();
        _memberBoundsDict.Clear();
        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var bounds = entry.View.ScreenBounds(frame);
            if (entry.MonsterId >= 0)
            {
                _monsterBoundsList.Add(bounds);
            }
            else if (entry.MonsterId < -1)
            {
                if (_memberBoundsDict.TryGetValue(entry.MonsterId, out var column))
                {
                    bounds.min = Vector2.Min(column.min, bounds.min);
                    bounds.max = Vector2.Max(column.max, bounds.max);
                }
                _memberBoundsDict[entry.MonsterId] = bounds;
            }
        }

        foreach (var member in _memberBoundsDict)
        {
            float shift = DamageNumberMotion.GetMemberColumnOffset(member.Value, _monsterBoundsList,
                frame.Height * frame.Aspect, 5f * frame.Height / 540f);
            if (shift == 0f)
            {
                continue;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].MonsterId == member.Key)
                {
                    var label = entries[i].View.transform;
                    label.position += frame.PixelOffset(label.position, Vector2.right * shift);
                }
            }
        }
    }

    private void ReleaseAll()
    {
        for (var i = _damageNumberViewRegistry.Count - 1; i >= 0; i--)
        {
            _damageNumberViewFactory.Release(i);
        }
    }
}
