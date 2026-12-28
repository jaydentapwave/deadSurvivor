using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using VContainer.Unity;

// 원정대 피격 → 카메라 정수 픽셀 흔들림·진동(F6 기획서 D절). 피격 깃발을 프레임마다 한 번 읽고, 흔들림과 진동은 각자의 간격으로 따로 판정한다.
// Rig가 초점과 흔들림을 따로 받아 순서에 관계없이 위치를 정한다.
public class HitReactionPresenter : IInitializable, ILateTickable, IDisposable
{
    private const float SkillKickSeconds = .085f;
    private const float SkillKickInterval = .20f;
    private readonly List<MonsterView> _impactedViews = new();
    private readonly MonsterViewRegistry _monsterViews;
    private Vector2 _kickDirection;
    private float _lastKick = float.NegativeInfinity;
    private readonly RunModel _runModel;
    private readonly CombatFeedbackModel _combatFeedbackModel;
    private readonly ViewRulesData _view;
    private readonly ShakeRulesData _rules;
    private readonly HapticService _hapticService;
    private readonly TiltedCameraRig _cameraShakeView;
    private readonly CompositeDisposable _disposables = new();

    // 피드백 시계(전투 중·일시정지 아님일 때만 흐름)
    private float _clock;
    private float _lastShakeStart = float.NegativeInfinity;
    private float _shakeRemaining;
    private int _shakeStep;
    // 마지막으로 얹은 오프셋. 일시정지(시계 0) 중에는 이것을 그대로 다시 얹는다
    private Vector2 _offset;

    // 남은 시간이 있거나 카메라에 아직 오프셋이 얹혀 있다(시간이 다 하는 프레임에 오프셋은 바로 0이 된다)
    public bool IsShaking => _shakeRemaining > 0f || _offset != Vector2.zero;

    public HitReactionPresenter(RunModel runModel, CombatFeedbackModel combatFeedbackModel,
        FeedbackRulesRepository feedbackRulesRepository, HapticService hapticService, TiltedCameraRig cameraShakeView, ViewRulesData view, MonsterViewRegistry monsterViews)
    {
        _monsterViews = monsterViews;
        _view = view;
        _runModel = runModel;
        _combatFeedbackModel = combatFeedbackModel;
        _rules = feedbackRulesRepository.Rules.Shake;
        _hapticService = hapticService;
        _cameraShakeView = cameraShakeView;
    }

    public void Initialize()
    {
        _combatFeedbackModel.MonsterHit += OnMonsterHit;
        _runModel.Phase.Where(phase => phase != RunPhase.Battle).Subscribe(_ => OnBattleLeft()).AddTo(_disposables);
        _runModel.RunCount.Skip(1).Subscribe(_ => OnRunStarted()).AddTo(_disposables);
    }

    public void Dispose()
    {
        _combatFeedbackModel.MonsterHit -= OnMonsterHit;
        StopShake();
        _disposables.Dispose();
    }

    private void OnMonsterHit(MonsterHitRecord hit)
    {
        if (_runModel.Phase.CurrentValue != RunPhase.Battle
            || !_monsterViews.TryGet(hit.MonsterId, out var view)) return;

        view.ReactToForestHit();
        if (string.IsNullOrEmpty(hit.SkillId)) return;

        var direction = (_view.HasFrame ? _view.Direction(hit.Position, hit.Direction) : hit.Direction).normalized;
        if (view.BeginSkillImpact(direction, DamageNumberMotion.SkillColor(hit.CharacterId, Color.white), LabProfile.Free ? hit.SkillId : null) && !_impactedViews.Contains(view))
            _impactedViews.Add(view);

        if (direction == Vector2.zero || _clock - _lastKick < SkillKickInterval) return;
        if (_view.HasFrame)
        {
            var frame = _view.Frame;
            var pixel = frame.Project(view.transform.position);
            if (pixel.z <= frame.Near || pixel.x < 0 || pixel.x > frame.Height * frame.Aspect ||
                pixel.y < 0 || pixel.y > frame.Height) return;
        }
        _lastKick = _clock;
        _kickDirection = direction;
    }

    public void LateTick()
    {
        if (_runModel.Phase.CurrentValue != RunPhase.Battle)
        {
            return;
        }

        var deltaSeconds = _runModel.IsPaused.CurrentValue ? 0f : Time.deltaTime;
        for (int i = _impactedViews.Count - 1; i >= 0; i--)
        {
            if (!_impactedViews[i].AdvanceSkillImpact(deltaSeconds)) _impactedViews.RemoveAt(i);
        }
        if (_combatFeedbackModel.ConsumeHitReaction())
        {
            if (ShakeMath.CanStart(_clock, _lastShakeStart, _rules.MinInterval))
            {
                _lastShakeStart = _clock;
                _shakeRemaining = _rules.Seconds;
                _shakeStep = 0;
                _combatFeedbackModel.AddShake();
            }

            _hapticService.TryPlay(_clock);
        }

        ApplyCamera(deltaSeconds);
        _clock += deltaSeconds;
    }

    // 흔들리는 중이면 기준 + 오프셋, 끝났으면 기준 그대로(오프셋 0). 시계가 멈춘 프레임은 지난 오프셋을 그대로 둔다
    private void ApplyCamera(float deltaSeconds)
    {
        if (deltaSeconds > 0f)
        {
            // 이 프레임에 남은 시간이 다 하면 오프셋 0(seconds 뒤 0, 끝난 흔들림의 오프셋이 일시정지 동안 남지 않게)
            bool isEnding = _shakeRemaining - deltaSeconds <= 0f;
            int height = _view.HasFrame ? _view.Frame.Height : 540;
            Vector2 pixels = isEnding ? Vector2.zero
                : ShakeMath.GetScreenPixels(_shakeRemaining, _rules.Seconds, _rules.AmplitudePx, _shakeStep, height);
            // Party damage takes precedence. Simultaneous crowd hits share one short directional kick.
            float kick = Mathf.Clamp01(1f - (_clock - _lastKick) / SkillKickSeconds);
            if (_shakeRemaining <= 0f && kick > 0f)
                pixels = Vector2Int.RoundToInt(_kickDirection * (3f * height / 540f * kick * kick));
            if (_view.HasFrame)
            {
                var frame = _view.Frame;
                var world = frame.PixelOffset(_cameraShakeView.Focus, pixels);
                _offset = new Vector2(Vector3.Dot(world, frame.Right), Vector3.Dot(world, frame.Up));
            }
            else _offset = pixels / Const.PixelsPerUnit;
            if (_shakeRemaining > 0f)
            {
                _shakeRemaining = Mathf.Max(0f, _shakeRemaining - deltaSeconds);
                _shakeStep++;
            }
        }

        _cameraShakeView.SetShakeOffset(_offset);
    }

    private void OnBattleLeft()
    {
        StopShake();
        _combatFeedbackModel.ConsumeHitReaction();
    }

    private void OnRunStarted()
    {
        StopShake();
        _combatFeedbackModel.ConsumeHitReaction();
        _combatFeedbackModel.ResetShakeCount();
        _hapticService.ResetRun();
        _lastShakeStart = float.NegativeInfinity;
    }

    // 오프셋이 얹혀 있으면 카메라를 기준 위치로 되돌린다
    private void StopShake()
    {
        if (IsShaking)
        {
            _cameraShakeView.SetShakeOffset(Vector2.zero);
        }

        foreach (var view in _impactedViews)
            if (view != null) view.EndSkillImpact();
        _impactedViews.Clear();
        _lastKick = float.NegativeInfinity;
        _shakeRemaining = 0f;
        _offset = Vector2.zero;
    }
}
