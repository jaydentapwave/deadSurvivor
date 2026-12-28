using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer.Unity;

// T1~T3: 기존 풀·등록부로 투사체와 발동 그림을 동기화. 피격 별은 피해 기록 소비 순서와 독립적이다.
public class CombatWorldPresenter : IInitializable, ILateTickable, IDisposable
{
    private const float HitSeconds = 0.15f;
    private const float BodyHeight = 24f / Const.PixelsPerUnit;
    private const float HealHeight = 56f / Const.PixelsPerUnit;
    private readonly CombatModel _combatModel;
    private readonly CombatFeedbackModel _combatFeedbackModel;
    private readonly RunModel _runModel;
    private readonly PartyModel _party;
    private readonly WorldPresenter _world;
    private readonly Dictionary<int, Vector3> _launchPointDict = new();
    private readonly CombatRulesData _combatRules;
    private readonly RunRulesData _runRules;
    private readonly RunService _runService;
    private readonly ViewRulesData _viewRules;
    private readonly TerrainHeightGrid _terrain;
    private readonly CombatEffectData _effectData;
    private readonly EffectSpriteCache _effectSpriteCache;
    private readonly SpriteAtlasService _spriteAtlasService;
    private readonly ProjectileViewFactory _projectileViewFactory;
    private readonly ProjectileViewRegistry _projectileViewRegistry;
    private readonly HashSet<int> _aliveProjectileIdSet = new();
    private readonly HashSet<long> _aliveBurstIdSet = new();
    private readonly List<int> _releaseProjectileIdList = new();
    private readonly List<long> _releaseBurstIdList = new();
    private readonly List<HitEffect> _hitList = new();
    private readonly Dictionary<string, int> _shownCountDict = new();
    private readonly StageData _stage;
    private SkillFxCanvas _skillCanvas;
    private int _nextHitId;
    private readonly Dictionary<string, List<int>> _frameSeenDict = new();
    private readonly Dictionary<string, long> _frameObservedIdDict = new();
    public string GetFrameSequence(string key) => _frameSeenDict.TryGetValue(key, out var frames) ? string.Join(",", frames) : "";

    public CombatWorldPresenter(CombatModel combatModel, CombatFeedbackModel combatFeedbackModel, RunModel runModel,
        RunRulesData runRules, CombatEffectData effectData, SpriteAtlasService spriteAtlasService,
        ProjectileViewFactory projectileViewFactory, ProjectileViewRegistry projectileViewRegistry, ViewRulesData viewRules, EffectSpriteCache effectSpriteCache, TerrainHeightGrid terrain, StageData stage, RunService runService,
        PartyModel party, CombatRulesRepository combatRules, WorldPresenter world)
    {
        _stage = stage;
        _party = party;
        _world = world;
        _combatRules = combatRules.Rules;
        _runService = runService;
        _combatModel = combatModel;
        _combatFeedbackModel = combatFeedbackModel;
        _runModel = runModel;
        _runRules = runRules;
        _viewRules = viewRules;
        _terrain = terrain;
        _effectData = effectData;
        _effectSpriteCache = effectSpriteCache;
        _spriteAtlasService = spriteAtlasService;
        _projectileViewFactory = projectileViewFactory;
        _projectileViewRegistry = projectileViewRegistry;
    }

    public void Initialize()
    {
        _combatFeedbackModel.MonsterHit += OnMonsterHit;
        if (_stage.MapStageId == "stage_1_1")
            _skillCanvas = new SkillFxCanvas(_spriteAtlasService.LoadH1().Material);
    }

    public void Dispose()
    {
        _combatFeedbackModel.MonsterHit -= OnMonsterHit;
        _skillCanvas?.Dispose();
    }

    private bool ForestWeapons => LabProfile.Free && _stage.id == "stage_1_1" && _skillCanvas != null;

    private void OnMonsterHit(MonsterHitRecord hit)
    {
        // Both weapon hits and skills have their own contact marks.
        if (ForestWeapons && !string.IsNullOrEmpty(hit.SkillId))
        {
            return;
        }
        _hitList.Add(new HitEffect { Id = --_nextHitId, Position = hit.Position, Frame = Time.frameCount });
    }

    public int GetShownCount(string spriteName) => _shownCountDict.TryGetValue(spriteName, out var count) ? count : 0;

    public void LateTick()
    {
        _skillCanvas?.Begin(_viewRules.Frame);
        bool drawSkills = _skillCanvas != null && _runModel.Phase.CurrentValue == RunPhase.Battle;
        if (drawSkills)
        {
            DrawSkillCues(true);
            if (ForestWeapons)
            {
                DrawBasicReleases();
                // An explosion has one ground origin, even if it hits several bodies.
                foreach (var burst in _combatModel.BurstList)
                {
                    if (burst.Kind == BurstEffectKind.Explosion && burst.SkillId == null && burst.ItemId == "firestaff")
                    {
                        SkillWeaponFx.ForestFireBurst(_skillCanvas, _skillCanvas.Project(World(burst.Position)),
                            ProjectRadius(burst.Position, burst.Radius), GroundAspect(burst.Position),
                            1 - burst.RemainingSeconds / burst.Seconds);
                    }
                }
            }
        }
        SyncProjectileViews(drawSkills);
        if (drawSkills)
        {
            DrawSkillCues(false);
            if (ForestWeapons)
            {
                DrawForestContacts();
            }
        }
        _skillCanvas?.End();
        _aliveBurstIdSet.Clear();
        if (_runModel.Phase.CurrentValue != RunPhase.Battle)
        {
            _hitList.Clear();
        }

        foreach (var burst in _combatModel.BurstList)
        {
            if (ForestWeapons && burst.Kind != BurstEffectKind.Pulse)
            {
                continue;
            }
            if (_skillCanvas == null || string.IsNullOrEmpty(burst.SkillId)) DrawBurst(burst);
        }

        var delta = _runModel.IsPaused.CurrentValue ? 0f : Time.deltaTime * _runModel.SkillCutIn.FrameScale;
        for (var i = _hitList.Count - 1; i >= 0; i--)
        {
            var hit = _hitList[i];
            if (hit.Frame != Time.frameCount)
            {
                hit.Remaining -= delta;
            }

            if (hit.Remaining <= 0f)
            {
                _hitList.RemoveAt(i);
                continue;
            }

            DrawFrame((long)hit.Id << 32, "hit_star", HitSeconds - hit.Remaining,
                World(hit.Position) + TiltedViewMath.UprightOffset(BodyHeight, _viewRules.TiltDegrees));
        }

        _releaseBurstIdList.Clear();
        foreach (var id in _projectileViewRegistry.BurstIds)
        {
            if (!_aliveBurstIdSet.Contains(id))
            {
                _releaseBurstIdList.Add(id);
            }
        }

        foreach (var id in _releaseBurstIdList)
        {
            _projectileViewFactory.ReleaseBurst(id);
            _effectSpriteCache.ReleaseChain((uint)(id >> 32));
        }
    }

    // The existing slot clock starts only when an attack is released, including a miss.
    // There is no extra combat cue, damage event or sound when changing the comparison.
    private void DrawBasicReleases()
    {
        var up = TiltedViewMath.UprightOffset(1f, _viewRules.TiltDegrees);
        var height = up * (20f / Const.PixelsPerUnit);
        for (int i = 0; i < _combatModel.MemberStateList.Count; i++)
        {
            var member = _party.MemberList[i];
            if (!member.IsAlive)
            {
                continue;
            }
            foreach (var slot in _combatModel.MemberStateList[i].AutoWeapons)
            {
                if (slot.FiredSeconds <= 0)
                {
                    continue;
                }
                // The combat step already deducted one tick from FiredSeconds on release.
                float age = _combatRules.FiredSeconds - slot.FiredSeconds - (1 - _runService.StepFraction) * _runRules.SimStep;
                var foot = World(member.Position);
                var body = _skillCanvas.Project(foot + height);
                var target = _skillCanvas.Project(World(member.Position + slot.ReleaseOffset) + height);
                float scale = Vector2.Distance(_skillCanvas.Project(foot + up), _skillCanvas.Project(foot));
                var tip = WeaponTip(slot);
                if (_viewRules.ForestEffectsOnly || tip.HasValue)
                {
                    SkillWeaponFx.ForestHandRelease(_skillCanvas, slot.Item.Id, slot.Basic.Mode, body, target, scale, age, tip);
                }
            }
        }
    }

    // Paint the hit core last so simultaneous automatic skills cannot cover it.
    private void DrawForestContacts()
    {
        var cues = _combatModel.SkillCues;
        for (int i = 0; i < cues.Count; i++)
        {
            var cue = cues[i];
            if (!cue.IsBasicWeapon)
            {
                continue;
            }
            var floor = cue.Member?.Position ?? cue.To;
            var point = World(floor);
            var contact = point + TiltedViewMath.UprightOffset(20f / Const.PixelsPerUnit, _viewRules.TiltDegrees);
            SkillWeaponFx.ForestContact(_skillCanvas, cue, _skillCanvas.Project(point),
                _skillCanvas.Project(contact), _viewRules.Direction(cue.To, cue.To - cue.From));
        }
    }

    private Vector2? WeaponTip(BattleItemSlot slot)
    {
        if (ForestWeapons && !_viewRules.ForestEffectsOnly && _world.ForestWeaponAnchor(slot) is Vector3 anchor)
        {
            return _skillCanvas.Project(anchor);
        }
        return null;
    }

    // Passive marks sit below active weapons when four members activate in the same tick.
    private void DrawSkillCues(bool passive)
    {
        var cues = _combatModel.SkillCues;
        for (int i = 0; i < cues.Count; i++)
        {
            var cue = cues[i];
            if (cue.IsBasicWeapon)
            {
                continue;
            }
            bool caster = cue.Kind == SkillCueKind.Cast || cue.Kind == SkillCueKind.Release;
            // Gather/dust go into the first pass, beneath every projectile and weapon silhouette.
            if (passive ? cue.Kind != SkillCueKind.Passive && !caster : cue.Kind == SkillCueKind.Passive) continue;
            var fromFloor = cue.From;
            var toFloor = cue.To;
            if (cue.Kind == SkillCueKind.Cast && cue.Member != null) fromFloor = cue.Member.Position;
            if (cue.Id == "markPrey" && cue.Target != null) toFloor = cue.Target.Position;
            if (passive && cue.Member != null && cue.Target == null && cue.From == cue.To &&
                cue.Id != "finalFlame") fromFloor = toFloor = cue.Member.Position;

            var from = _skillCanvas.Project(World(fromFloor));
            var to = _skillCanvas.Project(World(toFloor));
            var tip = caster ? WeaponTip(cue.Slot) : null;
            if (passive && caster)
            {
                SkillCasterFx.Draw(_skillCanvas, cue, from, to, GroundAspect(fromFloor), ForestWeapons, tip);
                continue;
            }
            var radius = ProjectRadius(fromFloor, cue.Radius);
            if (passive)
                SkillPassiveFx.Draw(_skillCanvas, cue, from, to, radius);
            else
                SkillWeaponFx.Draw(_skillCanvas, cue, from, to, radius, ProjectRadius(fromFloor, cue.AreaTauntRadius),
                    cue.Kind == SkillCueKind.Release ? GroundAspect(fromFloor) : _viewRules.SinTilt, ForestWeapons, tip);
        }
    }

    private float ProjectRadius(Vector2 center, float radius)
    {
        if (radius <= 0) return 0;
        var world = World(center);
        return Vector2.Distance(_skillCanvas.Project(world), _skillCanvas.Project(world + _viewRules.Frame.Right * (radius * _runRules.UnitScale)));
    }

    // The screen-height of a floor circle depends on the tilted camera, terrain and depth.
    private float GroundAspect(Vector2 floor)
    {
        float step = .25f / _runRules.UnitScale;
        float across = ProjectRadius(floor, step);
        var near = _skillCanvas.Project(World(floor - Vector2.up * step));
        var far = _skillCanvas.Project(World(floor + Vector2.up * step));
        return Mathf.Clamp(Mathf.Abs(far.y - near.y) / (2f * across), .04f, 1f);
    }

    // 자유 장비 완드의 기본탄은 연쇄 타격 전에 날아간다. 기존 완드 효과표에는 타격 그림만 있다.
    internal static string ProjectileVisual(ProjectileState shot)
    {
        return shot.SkillId ?? (LabProfile.Free && shot.ItemId == "wand" ? "wand" : null);
    }

    // Capture even under B. Switching back to A mid-flight must not pull an old
    // projectile towards a weapon that has already recoiled or started its next attack.
    private Vector2? LaunchPoint(ProjectileState shot)
    {
        if (!_launchPointDict.TryGetValue(shot.Id, out var anchor))
        {
            var slot = shot.Action?.Weapon ?? shot.Action?.Slot;
            if (_world.ForestWeaponAnchor(slot) is not Vector3 point)
            {
                return null;
            }
            anchor = point;
            _launchPointDict.Add(shot.Id, point);
        }
        return _viewRules.ForestEffectsOnly ? null : _skillCanvas.Project(anchor);
    }

    private void SyncProjectileViews(bool drawSkills)
    {
        _aliveProjectileIdSet.Clear();
        foreach (var projectile in _combatModel.ProjectileList)
        {
            var launch = drawSkills && ForestWeapons ? LaunchPoint(projectile) : null;
            if (_launchPointDict.ContainsKey(projectile.Id))
            {
                _aliveProjectileIdSet.Add(projectile.Id);
            }
            if (ForestWeapons && (projectile.Action?.Weapon != null || SkillWeaponFx.IsArrow(projectile.SkillId)))
            {
                if (drawSkills)
                {
                    // 마지막 한 걸음의 양 끝만 사용한다. 유도탄도 다음 충돌 판정을 앞질러 그리지 않는다.
                    float back = projectile.IsExplosion ? 0 : Mathf.Min(projectile.Traveled,
                        projectile.Speed * _runRules.SimStep * (1 - _runService.StepFraction));
                    var floor = projectile.Position - projectile.Direction * back;
                    var foot = IsoProjection.FloorToWorld(floor, _runRules.UnitScale, _terrain);
                    var up = TiltedViewMath.UprightOffset(1f, _viewRules.TiltDegrees);
                    var center = _skillCanvas.Project(foot + up * (20f / Const.PixelsPerUnit));
                    float scale = (_skillCanvas.Project(foot + up) - _skillCanvas.Project(foot)).magnitude;
                    var next = IsoProjection.FloorToWorld(floor + projectile.Direction, _runRules.UnitScale, _terrain);
                    var direction = _skillCanvas.Project(next + up * (20f / Const.PixelsPerUnit)) - center;
                    var target = projectile.IsExplosion ? _skillCanvas.Project(World(projectile.TargetPosition)) : center;
                    var origin = projectile.Position - projectile.Direction * projectile.Traveled;
                    var start = IsoProjection.FloorToWorld(origin, _runRules.UnitScale, _terrain);
                    var offset = launch - _skillCanvas.Project(start + up * (20f / Const.PixelsPerUnit));
                    SkillWeaponFx.ForestFlight(_skillCanvas, projectile, center, direction, target, scale, back,
                        _viewRules.ForestEffectsOnly, offset);
                }
                continue;
            }
            string visual = _skillCanvas != null ? ProjectileVisual(projectile) : null;
            bool weapon = !string.IsNullOrEmpty(visual);
            if (drawSkills && weapon)
            {
                var foot = _skillCanvas.Project(World(projectile.Position));
                var direction = _viewRules.Direction(projectile.Position, projectile.Direction).normalized;
                var position = foot + Vector2.up * .30f;
                var target = _skillCanvas.Project(World(projectile.TargetPosition));
                float emergence = 1;
                if (launch.HasValue && projectile.Traveled < projectile.LaunchDistance)
                {
                    var arrival = projectile.IsExplosion ? target : target + Vector2.up * .30f;
                    float t = Mathf.Clamp01(projectile.Traveled / Mathf.Max(.001f, projectile.LaunchDistance));
                    var lift = visual == "meteorstaff" ? Vector2.up * 3.2f : Vector2.zero;
                    position = Vector2.Lerp(launch.Value, arrival, t) + lift * (t * (1 - t));
                    direction = (arrival - launch.Value + lift * (1 - 2 * t)).normalized;
                    emergence = Mathf.SmoothStep(0f, 1f, Vector2.Distance(launch.Value, position) / .52f);
                }
                SkillWeaponFx.Projectile(_skillCanvas, projectile, visual, position, direction, launch.HasValue ? null : target, emergence);
            }
            if (weapon) continue;
            _aliveProjectileIdSet.Add(projectile.Id);
            var spriteName = _effectData.Get(projectile.ItemId).Projectile;
            var clip = _effectData.GetClip(spriteName);
            var tangent = _viewRules.Direction(projectile.Position, projectile.Direction);
            if (!_terrain.IsFlat)
            {
                var from = IsoProjection.FloorToWorld(projectile.Position, _runRules.UnitScale, _terrain);
                var to = IsoProjection.FloorToWorld(projectile.Position + projectile.Direction.normalized * (.25f / _runRules.UnitScale), _runRules.UnitScale, _terrain);
                tangent = _viewRules.Frame.Direction(from, to - from);
            }
            var facing = EffectFrameMath.DirectionSprite(Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
            var index = EffectFrameMath.FrameAt(projectile.Traveled / projectile.Speed, clip.Frames, clip.Fps, clip.Loop);
            var sprite = _spriteAtlasService.Get(clip.FrameKey(index, EffectFrameMath.DirectionName(facing.index)));
            if (!_projectileViewRegistry.TryGetProjectile(projectile.Id, out var view))
            {
                view = _projectileViewFactory.CreateProjectile(projectile.Id, sprite);
                MarkShown(spriteName);
            }

            view.SetTerrain(_terrain);
            view.SetFrame(sprite, spriteName, index + 1, clip.MaterialIndex == 1);
            view.UpdateView(World(projectile.Position), tangent, _viewRules.Frame);
        }

        _releaseProjectileIdList.Clear();
        foreach (var id in _projectileViewRegistry.ProjectileIds)
        {
            if (!_aliveProjectileIdSet.Contains(id))
            {
                _releaseProjectileIdList.Add(id);
            }
        }

        foreach (var id in _releaseProjectileIdList)
        {
            _projectileViewFactory.ReleaseProjectile(id);
        }

        _releaseProjectileIdList.Clear();
        foreach (var id in _launchPointDict.Keys)
        {
            if (!_aliveProjectileIdSet.Contains(id))
            {
                _releaseProjectileIdList.Add(id);
            }
        }
        foreach (var id in _releaseProjectileIdList)
        {
            _launchPointDict.Remove(id);
        }
    }

    private void DrawBurst(BurstState burst)
    {
        var spriteName = _effectData.Get(burst.ItemId).Burst;
        var clip = _effectData.GetClip(spriteName);
        var sprite = _spriteAtlasService.Get(clip.FrameKey(0));
        var position = World(burst.Position);
        var key = (long)burst.Id << 32;
        if (burst.Kind == BurstEffectKind.Chain && !clip.IsSingleSprite)
        {
            var from = position + TiltedViewMath.UprightOffset(BodyHeight, _viewRules.TiltDegrees);
            var to = World(burst.EndPosition) + TiltedViewMath.UprightOffset(BodyHeight, _viewRules.TiltDegrees);
            var delta = to - from;
            var pixelDelta = _viewRules.Frame.Direction(from, delta);
            var texelPixels = _viewRules.Frame.FocalPixels / (_viewRules.Frame.Project(from).z * 48);
            var dx = Mathf.RoundToInt(pixelDelta.x / texelPixels);
            var dy = Mathf.RoundToInt(pixelDelta.y / texelPixels);
            if (dx == 0 && dy == 0)
            {
                return;
            }
            var chainElapsed = burst.Seconds - burst.RemainingSeconds;
            var frame = EffectFrameMath.FrameAt(chainElapsed, clip.Frames, clip.Fps, false);
            DrawFrame(key, spriteName, chainElapsed, from, false, false,
                _effectSpriteCache.Chain(dx, dy, (uint)burst.Id, frame));

            return;
        }

        var isFlipped = false;
        switch (burst.Kind)
        {
            case BurstEffectKind.Melee:
                position += _viewRulesOffset(_viewRules.Direction(burst.Position, burst.Direction).normalized * (sprite.rect.width / Const.PixelsPerUnit * .5f));
                position += TiltedViewMath.UprightOffset(BodyHeight, _viewRules.TiltDegrees);
                // 원본 베기 날이 왼쪽이다. 목표가 오른쪽이면 반전한다.
                isFlipped = burst.Direction.x > 0f;
                break;
            case BurstEffectKind.Chain:
                position += TiltedViewMath.UprightOffset(BodyHeight, _viewRules.TiltDegrees);
                break;
            case BurstEffectKind.Heal:
                position += TiltedViewMath.UprightOffset(HealHeight, _viewRules.TiltDegrees);
                break;
            case BurstEffectKind.HealArea:
                break;
            case BurstEffectKind.Explosion:
                position += TiltedViewMath.UprightOffset(BodyHeight, _viewRules.TiltDegrees);

                break;
            case BurstEffectKind.Pulse:
                break;
        }

        var elapsed = burst.Seconds - burst.RemainingSeconds;
        if (!clip.IsSingleSprite && (burst.Kind == BurstEffectKind.HealArea || burst.Kind == BurstEffectKind.Pulse))
        {
            var frame = EffectFrameMath.FrameAt(elapsed, clip.Frames, clip.Fps, false);
            var ring = _effectSpriteCache.Ring(burst.Kind == BurstEffectKind.HealArea ? "heal" : "pulse", burst.Radius * _runRules.UnitScale, frame);
            DrawFrame(key, spriteName, elapsed, position, false, true, ring);
        }
        else
        {
            DrawFrame(key, spriteName, elapsed, position, isFlipped,
                clip.IsSingleSprite && (burst.Kind == BurstEffectKind.HealArea || burst.Kind == BurstEffectKind.Pulse));
            if (burst.Kind == BurstEffectKind.Explosion && !clip.IsSingleSprite)
            {
                var groundClip = _effectData.GetClip("ground_boom");
                var frame = EffectFrameMath.FrameAt(elapsed, groundClip.Frames, groundClip.Fps, false);
                DrawFrame(key + 1, "ground_boom", elapsed, World(burst.Position), false, true,
                    _effectSpriteCache.Ring("boom", burst.Radius * _runRules.UnitScale, frame));
            }
        }
    }

    private void DrawFrame(long id, string key, float elapsed, Vector3 position, bool isFlipped = false, bool isGround = false, Sprite rasterSprite = null)
    {
        var clip = _effectData.GetClip(key);
        var index = EffectFrameMath.FrameAt(elapsed, clip.Frames, clip.Fps, clip.Loop);
        var sprite = rasterSprite == null ? _spriteAtlasService.Get(clip.FrameKey(index)) : rasterSprite;
        _aliveBurstIdSet.Add(id);
        if (!_projectileViewRegistry.TryGetBurst(id, out var view))
        {
            view = _projectileViewFactory.CreateBurst(id, sprite);
            MarkShown(key);
        }
        view.SetTerrain(_terrain);
        view.UpdateView(position, sprite, key, index + 1, clip.MaterialIndex, isFlipped, isGround, _viewRules.SinTilt, _viewRules.Frame);
        if (!_frameSeenDict.TryGetValue(key, out var frames))
        {
            frames = new List<int>();
            _frameSeenDict.Add(key, frames);
            _frameObservedIdDict.Add(key, id);
        }
        if (_frameObservedIdDict[key] == id && (frames.Count == 0 || frames[frames.Count - 1] != index + 1))
        {
            frames.Add(index + 1);
        }
    }

    private Vector3 World(Vector2 floor) => IsoProjection.FloorToWorldSnapped(floor, _runRules.UnitScale, _viewRules.SinTilt, _terrain);
    private Vector3 _viewRulesOffset(Vector2 screen) => TiltedViewMath.UprightRotation(_viewRules.TiltDegrees) * (Vector3)screen;

    private void MarkShown(string spriteName) => _shownCountDict[spriteName] = GetShownCount(spriteName) + 1;

    private class HitEffect
    {
        public int Id;
        public Vector2 Position;
        public int Frame;
        public float Remaining = HitSeconds;
    }
}
