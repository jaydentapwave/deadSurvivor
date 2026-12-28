using UnityEngine;

// 원정대원 그림. 대원 체력은 전투 HUD에서만 표시한다.
// 쓰러지면 쓰러진 그림(좌우 반전은 쓰러질 때 방향)으로 바꾸고 downedDimSeconds 동안 downedColor까지 어두워진다(아트 기준서 3.10). 부활하면 방향 그림으로 돌아온다.
// 몸 그림은 자식(Body)이라 대기·피격 오프셋은 몸 자식만 옮기고 HP 막대는 따라가지 않는다. 번쩍임은 몸 자식의 자식(같은 스프라이트·flipX, 흰 재질).
public class MemberView : MonoBehaviour
{
    private DQAttackFxLibrary _dqFx;
    private SpriteRenderer _dqFxRenderer;
    public SpriteRenderer DQAttackFxRenderer => _dqFxRenderer;
    public void ApplyProjection(PerspectiveFrame frame, TerrainHeightGrid terrain = null)
    {
        var upright = bodyRenderer.transform.parent;
        var pivot = bodyRenderer.sprite.pivot;
        if (bodyRenderer.flipX) pivot.x = bodyRenderer.sprite.rect.width - pivot.x;
        upright.position = frame.SnapCard(transform.position, pivot, bodyRenderer.sprite.pixelsPerUnit, terrain);
    }

    [SerializeField] private SpriteRenderer bodyRenderer;
    public SpriteRenderer BodyRenderer => bodyRenderer;
    private MemberMotionLayers _layers;
    private MemberMotionSet _motions;
    private MemberMotionSet.Pose _pose;
    private MemberMotionSet.Pose _flashPose;
    private Vector2 _gestureAngles;
    private Vector2 _flashGestureAngles;
    private string _heldItemId;
    private Vector3 _baseBodyOffset;
    private Vector2 _gestureStep;
    private Vector2 _flashGestureStep;
    private SkillPoseTrail _trail;
    private float _impactHold;
    private SpriteFacing _impactFacing;

    public void ClearSkillPose()
    {
        _gestureStep = _flashGestureStep = Vector2.zero;
        _gestureAngles = Vector2.zero;
        _impactHold = 0f;
        _trail?.Clear();
    }
    public bool HasLayers => _motions != null;
    public SpriteRenderer WeaponRenderer => HasLayers ? _layers.Weapon : null;

    public void SetHeldWeapon(string itemId, Sprite weapon)
    {
        _heldItemId = itemId;
        _layers.Weapon.sprite = weapon;
    }

    private SkillAttackGesture GestureFor(string itemId) =>
        itemId == _heldItemId ? SkillAttackGesture.For(itemId) : default;

    public void InitializeLayers(MemberMotionSet motions)
    {
        if (!motions.IsReady)
        {
            GameLogger.LogError($"[MemberView] Incomplete member motions: {motions.name}");
            return;
        }
        _heldItemId = null;
        ClearSkillPose();
        _motions = motions;
        _layers ??= MemberMotionLayers.Create(bodyRenderer);
        _layers.Weapon.sprite = motions.DefaultWeapon;
        _pose = motions.Idle.Frames[0];
        _flashPose = null;
        ApplySprite();
    }

    [SerializeField] private Material shadowMaterial;
    [SerializeField] private Material shadowCasterMaterial;
    [SerializeField] private UprightShadowCaster shadowCaster;
    [SerializeField] private SpriteRenderer flashRenderer;
    [SerializeField] private SpriteRenderer hpBackRenderer;
    [SerializeField] private SpriteRenderer hpFillRenderer;
    // HP 바탕의 자식, 빨간 구간(F6)
    [SerializeField] private HpLossBarView hpLossBarView;
    [SerializeField] private int bodyDiameterPixels = 14;
    // 그림이 있을 때 막대 자리의 몸 키(아트 기준서 K1 캐릭터 키)
    [SerializeField] private int artHeightPixels = 48;
    [SerializeField] private Vector2Int hpBarPixels = new(14, 2);
    [SerializeField] private int hpBarGapPixels = 2;
    private static readonly Color HpBackColor = Color.white;
    private static readonly Color HpFillColor = new(86f / 255, 135f / 255, 87f / 255); // Art standard 3.13 B
    // 쓰러짐(아트 기준서 3.10 사망: 0.3초 어둡게)
    [SerializeField] private float downedDimSeconds = 0.3f;
    [SerializeField] private Color downedColor = new(0.45f, 0.45f, 0.45f, 1f);
    // 대기·피격·방향 값(기획서 E절, 아트 기준서 3.10, 가정 AI2·AI4)
    [SerializeField] private float idlePeriodSeconds = 0.8f;
    [SerializeField] private float idleStaggerSeconds = 0.2f;
    [SerializeField] private float hitFlashSeconds = 0.1f;
    [SerializeField] private float minMovePixels = 0.25f;
    [SerializeField] private float facingAxisRatio = 0.25f;

    private Sprite _forestBody;
    private ForestMemberMotion _forestMotion;
    private int _forestFrame;
    private float _forestReaction;
    private float _forestRise;
    private H1MemberClips _h1;

    public void InitializeForest(Sprite body, Material lighting, ForestMemberMotion motion = null)
    {
        _forestBody = body;
        _forestMotion = motion;
        ResetForestPose();
        bodyRenderer.sharedMaterial = lighting;
        ApplySprite();
        InitializeShadow(body.rect.width);
    }

    private void ResetForestPose()
    {
        _forestFrame = 0;
        _forestReaction = _forestRise = 0;
    }

    private void ForestPose(float step, float lift, float lean)
    {
        float sign = Facing.IsFlipped ? -1 : 1;
        bodyRenderer.transform.localPosition = _baseBodyOffset + new Vector3(sign * step, lift, 0);
        bodyRenderer.transform.localRotation = Quaternion.Euler(0, 0, sign * lean);
    }

    public void InitializeH1(H1MemberClips clips, Material material)
    {
        _h1 = clips;
        bodyRenderer.sharedMaterial = material;
        var bar = hpBackRenderer.transform.localPosition;
        bar.y = 1.63f;
        hpBackRenderer.transform.localPosition = hpFillRenderer.transform.localPosition = bar;
        _motionSprite = clips.Rest;
        ApplySprite();
        InitializeShadow(100);
    }

    private DQActorClips _dq;
    private Sprite _dqHitSprite;
    private float _dqIdleClock;
    private float _dqFallClock;
    private bool _dqWasMoving;
    public bool HasDQ => _dq != null;
    public string DQActorId => _dq?.Data.actorId;
    public int DQFrame { get; private set; }
    public string DQAction { get; private set; }
    public long DQHitAttackId { get; private set; }

    public void InitializeDQ(DQActorClips actor, DQAttackFxLibrary attackFx)
    {
        _dq = actor;
        _dqFx = attackFx;
        if (_dqFx != null)
        {
            if (_dqFxRenderer == null)
            {
                var child = new GameObject("DQ attack cue", typeof(SpriteRenderer));
                child.layer = bodyRenderer.gameObject.layer;
                child.transform.SetParent(bodyRenderer.transform, false);
                _dqFxRenderer = child.GetComponent<SpriteRenderer>();
                _dqFxRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _dqFxRenderer.receiveShadows = false;
            }
            _dqFxRenderer.sharedMaterial = actor.Data.actorId == "bruno" || actor.Data.actorId == "lena"
                ? _dqFx.bladeMaterial : _dqFx.magicMaterial;
            _dqFxRenderer.enabled = false;
        }
        if (dqLightProfiles != null)
        {
            bodyRenderer.sharedMaterial = dqLightProfiles.Find(actor.Data.actorId);
        }
        _dqHitSprite = null;
        _dqIdleClock = 0;
        _dqFallClock = 0;
        _dqWasMoving = false;
        _downedSprite = actor.Lying;
        var directions = new Sprite[5];
        for (var i = 0; i < 5; i++)
        {
            directions[i] = actor.Static((FacingDirection)i);
            foreach (var action in new[] { "walk", "idle", "attack" })
            {
                if (actor.Clip(action, (FacingDirection)i) == null)
                {
                    throw new System.InvalidOperationException("Missing DQ member direction: " + actor.Data.actorId);
                }
            }
        }
        InitializeDirections(directions);
        // Adopted DQ body height 56px. The existing bar size/colour remains unchanged.
        var bar = hpBackRenderer.transform.localPosition;
        bar.y = (56 + hpBarGapPixels) / (float)Const.PixelsPerUnit;
        hpBackRenderer.transform.localPosition = bar;
        hpFillRenderer.transform.localPosition = bar;
        FacingFallbackCount = 0;
    }

    public void ResetDQVisualState()
    {
        ResetForestPose();
        _flashPose = null;
        ClearSkillPose();
        _dqHitSprite = null;
        _motionSprite = null;
        _dqIdleClock = _dqFallClock = 0;
        _dqWasMoving = false;
        DQAction = null;
        DQFrame = 0;
        DQHitAttackId = 0;
        if (_dqFxRenderer != null)
        {
            _dqFxRenderer.enabled = false;
        }
    }

    public void AdvanceDQClock(float delta)
    {
        _impactHold = Mathf.Max(0f, _impactHold - delta);
        _trail?.Advance(delta);
        _forestReaction = Mathf.Max(0, _forestReaction - delta);
        _forestRise = Mathf.Max(0, _forestRise - delta);
        _dqIdleClock += delta;
        _dqFallClock = IsDowned ? _dqFallClock + delta : 0;
    }

    public void ApplyDQHit(DQHitRecord hit)
    {
        if ((_dq == null && !HasLayers) || IsDowned)
        {
            return;
        }
        _dqHitSprite = null;
        Facing = hit.Facing;
        DQAction = "attack-hit";
        bool newHit = DQHitAttackId != hit.AttackId;
        DQHitAttackId = hit.AttackId;
        if (HasLayers)
        {
            _flashPose = null;
            _pose = _motions.Impact;
            var gesture = GestureFor(hit.SkillItemId);
            _gestureAngles = gesture.ImpactAngles;
            _gestureStep = gesture.ImpactStep;
            if (gesture.Enabled && newHit)
            {
                _impactHold = SkillAttackGesture.ImpactHoldSeconds;
                _impactFacing = hit.Facing;
                _trail ??= new SkillPoseTrail(bodyRenderer);
                _trail.Show(bodyRenderer, WeaponRenderer, _motions, gesture, Facing.IsFlipped, _baseBodyOffset);
            }
            else if (!gesture.Enabled) _impactHold = 0f;
            // DQFrame은 원본 전투 시계를 유지한다. 실제로 그릴 자세는 위에서 선택한다.
            DQFrame = _dq != null ? _dq.Clip("attack", Facing.Direction).eventFrame : _motions.ImpactIndex;
            ApplySprite();
            return;
        }
        var clip = _dq.Clip("attack", Facing.Direction);
        DQFrame = clip.eventFrame;
        if (_forestMotion != null)
        {
            _forestFrame = ForestMemberMotion.Impact;
            _forestReaction = _forestRise = 0;
        }
        else if (_forestBody != null)
        {
            ForestPose(.16f, .025f, -9);
        }
        else
        {
            _motionSprite = _h1?.Impact ?? _dq.Frame(clip, DQFrame);
        }
        ApplySprite();
    }

    private Sprite _downedSprite;
    private Sprite _motionSprite;
    private Sprite[] _directionSprites;
    private Sprite[][] _walkFrameTable;
    private Sprite[][] _attackFrameTable;
    private int _spriteMask;
    private int _walkMask;
    private int _attackMask;
    public int FacingFallbackCount
    {
        get; private set;
    }
    private MemberMotionData _motionData;
    [SerializeField] private Material dqBlobShadowMaterial;
    [SerializeField] private DQCharacterLightProfiles dqLightProfiles;
    private DQBlobShadow _dqBlobShadow;
    private MaterialPropertyBlock _dqLightingProperties;
    private UprightContactShadow _contactShadow;

    public int BodyDiameterPixels => bodyDiameterPixels;
    public Vector2Int HpBarPixels => hpBarPixels;
    public HpLossBarView HpLossBarView => hpLossBarView;
    public float IdlePeriodSeconds => idlePeriodSeconds;
    public float IdleStaggerSeconds => idleStaggerSeconds;
    public float HitFlashSeconds => hitFlashSeconds;
    public float MinMovePixels => minMovePixels;
    public float FacingAxisRatio => facingAxisRatio;
    public bool HasArt
    {
        get; private set;
    }
    public bool IsDowned
    {
        get; private set;
    }
    public string BodySpriteName => bodyRenderer.sprite.name;
    public Color BodyColor => bodyRenderer.color;
    public SpriteFacing Facing { get; private set; } = SpriteFacing.Front;
    public bool IsFlashOn => flashRenderer.enabled;
    public Vector3 BodyOffset => bodyRenderer.transform.localPosition;

    // 그림이 없으면 frontSprite = backSprite = downedSprite = 임시 원, hasArt = false. HP 틀·흰 채움: 피벗 왼쪽 가운데
    public void Initialize(Sprite frontSprite, Sprite backSprite, Sprite downedSprite, Sprite hpBarSprite, Sprite hpFillSprite, bool hasArt)
    {
        if (HasLayers) bodyRenderer.transform.localRotation = Quaternion.identity;
        _heldItemId = null;
        ClearSkillPose();
        _layers?.Hide();
        _motions = null;
        _pose = _flashPose = null;
        _motionSprite = null;
        if (_h1 != null || _forestBody != null)
        {
            bodyRenderer.transform.localRotation = Quaternion.identity;
        }
        _forestBody = null;
        _forestMotion = null;
        ResetForestPose();
        _h1 = null;
        _dq = null;
        _dqHitSprite = null;
        _dqIdleClock = _dqFallClock = 0;
        _dqWasMoving = false;
        DQAction = null;
        DQFrame = 0;
        DQHitAttackId = 0;
        _motionData = null;
        FacingFallbackCount = 0;
        _directionSprites = new[] { null, frontSprite, null, backSprite, null };
        _spriteMask = SpriteMask(_directionSprites);
        _downedSprite = downedSprite;
        HasArt = hasArt;
        IsDowned = false;
        bodyRenderer.color = Color.white;
        var bodyHeightPixels = hasArt ? artHeightPixels : bodyDiameterPixels;
        var barY = (bodyHeightPixels + hpBarGapPixels) / (float)Const.PixelsPerUnit;
        var barX = -hpBarPixels.x * 0.5f / Const.PixelsPerUnit;
        UiBarUtils.Initialize(hpBackRenderer, hpFillRenderer, hpBarSprite, hpFillSprite,
            (Vector2)hpBarPixels / Const.PixelsPerUnit, new Vector2(barX, barY), HpBackColor, HpFillColor);
        HideHealthBar();
        ApplyMotion(SpriteFacing.Front, Vector2Int.zero, false);
        shadowCaster.Initialize(bodyRenderer, shadowCasterMaterial, HD2DBackgroundRig.BackgroundLayer);
    }

    // downedSeconds: 쓰러진 뒤 흐른 시간(산 대원이면 쓰지 않는다)
    public void UpdateView(Vector3 worldPosition, float hpRatio, bool isAlive, float downedSeconds)
    {
        transform.localPosition = worldPosition;
        bodyRenderer.color = isAlive ? Color.white : Color.Lerp(Color.white, downedColor, downedSeconds / downedDimSeconds);
        if (IsDowned == isAlive)
        {
            IsDowned = !isAlive;
            if (_forestMotion != null)
            {
                _forestFrame = IsDowned ? ForestMemberMotion.Down : ForestMemberMotion.Rise;
                _forestRise = IsDowned ? 0 : ForestMemberMotion.RiseSeconds;
                _forestReaction = 0;
            }
            _flashPose = null;
            if (HasLayers)
            {
                _pose = _motions.Idle.Frames[0];
                ClearSkillPose();
                bodyRenderer.transform.localPosition = _baseBodyOffset;
                bodyRenderer.transform.localRotation = Quaternion.identity;
            }
            _dqFallClock = 0;
            _dqIdleClock = 0;
            _dqHitSprite = null;
            _motionSprite = null;
            ApplySprite();
        }
    }

    public void HideHealthBar()
    {
        // HpBack의 자식인 피격 잔상도 함께 숨긴다.
        hpBackRenderer.gameObject.SetActive(false);
        hpFillRenderer.gameObject.SetActive(false);
    }

    // 방향(앞·뒤 스프라이트, 좌우 반전)·몸 오프셋(정수 픽셀)·흰 번쩍임을 한 번에 적용
    public void ApplyMotion(SpriteFacing facing, Vector2Int bodyOffsetPixels, bool isFlashOn)
    {
        if (HasLayers)
        {
            if (!isFlashOn || !flashRenderer.enabled)
            {
                _flashPose = isFlashOn ? _pose : null;
                _flashGestureAngles = _gestureAngles;
                _flashGestureStep = _gestureStep;
            }
        }
        else if (_forestMotion != null)
        {
            if (isFlashOn && !flashRenderer.enabled && !IsDowned)
            {
                _forestReaction = ForestMemberMotion.ReactionSeconds;
            }
        }
        else if (_dq != null)
        {
            if (isFlashOn && !flashRenderer.enabled)
            {
                _dqHitSprite = bodyRenderer.sprite;
            }
            else if (!isFlashOn)
            {
                _dqHitSprite = null;
            }
        }
        Facing = _impactHold > 0f ? _impactFacing : facing;
        _baseBodyOffset = SpriteMotion.ToUnits(bodyOffsetPixels);
        bodyRenderer.transform.localPosition = _baseBodyOffset;
        ApplySprite();
        flashRenderer.enabled = isFlashOn;
    }

    public void InitializeDirections(Sprite[] sprites)
    {
        _directionSprites = sprites;
        _spriteMask = SpriteMask(sprites);
        ApplySprite();
    }

    public void InitializeClips(MemberMotionData data, Sprite[] walkFront, Sprite[] walkBack, Sprite[] attackFront, Sprite[] attackBack)
    {
        InitializeClips(data, new[] { null, walkFront, null, walkBack, null },
            new[] { null, attackFront, null, attackBack, null });
    }

    public void InitializeClips(MemberMotionData data, Sprite[][] walkFrameTable, Sprite[][] attackFrameTable)
    {
        _motionData = data;
        _walkFrameTable = walkFrameTable;
        _attackFrameTable = attackFrameTable;
        _walkMask = ClipMask(walkFrameTable);
        _attackMask = ClipMask(attackFrameTable);
        FacingFallbackCount = 0;
        for (var i = 0; i < 5; i++)
        {
            var bit = 1 << i;
            if ((_spriteMask & bit) == 0 || (_walkMask & bit) == 0 || (_attackMask & bit) == 0)
            {
                FacingFallbackCount++;
            }
        }
    }

    public void SetGround(TerrainHeightGrid terrain, Vector3 normal, Material terrainShadow)
    {
        if (_dqBlobShadow != null)
        {
            _dqBlobShadow.SetGround(terrain, terrainShadow);
            return;
        }
        if (!terrain.IsFlat)
        {
            _contactShadow.SetGround(normal, terrainShadow);
        }
    }

    public void InitializeShadow(float widthPixels = 28)
    {
        if (dqBlobShadowMaterial != null)
        {
            _dqBlobShadow = GetComponent<DQBlobShadow>() ?? gameObject.AddComponent<DQBlobShadow>();
            _dqBlobShadow.Initialize(bodyRenderer, dqBlobShadowMaterial, widthPixels / bodyRenderer.sprite.pixelsPerUnit);
            shadowCaster.SetCastingShadow(false);
            return;
        }
        if (_contactShadow == null)
        {
            _contactShadow = gameObject.AddComponent<UprightContactShadow>();
        }
        _contactShadow.Initialize(bodyRenderer, shadowMaterial);
    }

    // 프레임 선택만 한다. 공격 시계·발동은 CombatService 소유.
    public void ApplyAnimation(bool isMoving, float walkClock, MemberAttackMotion attack)
    {
        if (_impactHold > 0f && HasLayers && !IsDowned)
        {
            return;
        }
        _motionSprite = null;
        if (_dq != null || (HasLayers && !IsDowned))
        {
            DQAction = IsDowned ? "fall" : attack.IsPlaying ? "attack" : isMoving ? "walk" : "idle";
            if (isMoving != _dqWasMoving)
            {
                _dqIdleClock = 0;
                _dqWasMoving = isMoving;
            }
            var clock = IsDowned ? _dqFallClock : isMoving ? walkClock : _dqIdleClock;
            var clip = _dq?.Clip(DQAction, Facing.Direction);
            if (_dq != null)
            {
                DQFrame = DQAction == "attack"
                    ? DQClipMath.AttackFrame(clip, attack.Elapsed, attack.HitSeconds, attack.HasHit)
                    : DQClipMath.FrameAt(clip, clock);
            }
            if (HasLayers && !IsDowned)
            {
                var gesture = GestureFor(attack.SkillItemId);
                _gestureAngles = _gestureStep = Vector2.zero;
                _pose = attack.IsPlaying && gesture.Enabled
                    ? gesture.Sample(_motions, attack, out _gestureAngles, out _gestureStep)
                    : _motions.Sample(isMoving, clock, attack);
            }
            else if (_forestMotion != null)
            {
                float fall = IsDowned ? Mathf.Clamp01(_dqFallClock / clip.Seconds) : 0;
                _forestFrame = _forestMotion.Sample(IsDowned, fall, _forestRise, _forestReaction,
                    isMoving, walkClock, _dqIdleClock, attack);
            }
            else if (_forestBody != null)
            {
                float fall = IsDowned ? Mathf.Clamp01(_dqFallClock / clip.Seconds) : 0;
                float strike = !IsDowned && attack.IsPlaying ? attack.HasHit
                    ? 1 - Mathf.InverseLerp(attack.HitSeconds, attack.Duration, attack.Elapsed)
                    : -.4f * Mathf.InverseLerp(0, attack.HitSeconds, attack.Elapsed) : 0;
                float lift = isMoving && !IsDowned ? .06f * Mathf.Abs(Mathf.Sin(clock * 12)) : 0;
                ForestPose(.16f * strike, lift, fall * 78 - strike * 9);
            }
            else if (_h1 != null)
            {
                _motionSprite = IsDowned
                    ? (_motions != null ? _motions.Idle.Frames[0].Body : _h1.Rest)
                    : _h1.Sample(isMoving, clock, attack);
                var fall = IsDowned ? Mathf.Clamp01(_dqFallClock / clip.Seconds) : 0;
                bodyRenderer.transform.localRotation = Quaternion.Euler(0, 0, fall * (Facing.IsFlipped ? -72 : 72));
            }
            else
            {
                _motionSprite = IsDowned && _dqFallClock >= clip.Seconds ? _dq.Lying : _dq.Frame(clip, DQFrame);
            }
            ApplySprite();
            return;
        }
        if (!IsDowned && _motionData != null && HasArt)
        {
            if (attack.IsPlaying)
            {
                var direction = SpriteFacing.ResolveAvailable(attack.Facing.Direction, _attackMask);
                var frames = _attackFrameTable[(int)direction];
                _motionSprite = frames[attack.GetFrame(frames.Length)];
            }
            else if (isMoving)
            {
                var direction = SpriteFacing.ResolveAvailable(Facing.Direction, _walkMask);
                var frames = _walkFrameTable[(int)direction];
                var frame = Mathf.FloorToInt(walkClock * _motionData.Fps + 1e-5f) % frames.Length;
                _motionSprite = frames[frame];
            }
        }

        ApplySprite();
    }

    public void SetVisible(bool isVisible) => gameObject.SetActive(isVisible);

    // 쓰러짐이면 쓰러진 그림, 아니면 방향의 앞·뒤 그림. 좌우 반전은 늘 Facing(쓰러진 뒤에는 쓰러질 때 방향)
    private void ApplySprite()
    {
        var sprite = !IsDowned && _dqHitSprite != null ? _dqHitSprite : _dq != null && _motionSprite != null ? _motionSprite : IsDowned ? _downedSprite : _motionSprite != null ? _motionSprite : _directionSprites[(int)SpriteFacing.ResolveAvailable(Facing.Direction, _spriteMask)];
        if (HasLayers && !IsDowned)
        {
            var pose = _flashPose ?? _pose;
            var angles = _flashPose != null ? _flashGestureAngles : _gestureAngles;
            var step = _flashPose != null ? _flashGestureStep : _gestureStep;
            bodyRenderer.transform.localPosition = _baseBodyOffset + new Vector3(Facing.IsFlipped ? -step.x : step.x, step.y, 0f);
            bodyRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, Facing.IsFlipped ? -angles.x : angles.x);
            _layers.Show(pose, Facing.IsFlipped, angles.y);
            sprite = pose.Body;
        }
        else if (HasLayers)
        {
            _layers.Hide();
            // 쓰러진 첫 프레임부터 장비와 함께 숨긴 팔과 손을 온전한 자세로 대체한다.
            sprite = _h1?.Motions.DownedBody ?? sprite;
        }
        if (_forestBody != null)
        {
            sprite = _forestMotion == null ? _forestBody : _forestMotion[_forestFrame];
        }
        DQSpriteLighting.Apply(bodyRenderer, sprite, ref _dqLightingProperties);
        bodyRenderer.flipX = Facing.IsFlipped;
        if (_dqFxRenderer != null)
        {
            var cue = !HasLayers && _h1 == null && _dq != null && _dqFx != null && !IsDowned && (DQAction == "attack" || DQAction == "attack-hit")
                ? _dqFx.GetFrame(_dq.Data.actorId, Facing.Direction, DQFrame) : null;
            _dqFxRenderer.sprite = cue;
            _dqFxRenderer.flipX = Facing.IsFlipped;
            _dqFxRenderer.sortingLayerID = bodyRenderer.sortingLayerID;
            _dqFxRenderer.sortingOrder = bodyRenderer.sortingOrder + 1;
            _dqFxRenderer.enabled = cue != null;
        }
        flashRenderer.sprite = sprite;
        flashRenderer.flipX = Facing.IsFlipped;
    }
    private static int SpriteMask(Sprite[] sprites)
    {
        var mask = 0;
        for (var i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] != null)
            {
                mask |= 1 << i;
            }
        }
        return mask;
    }

    private static int ClipMask(Sprite[][] frames)
    {
        var mask = 0;
        for (var i = 0; i < frames.Length; i++)
        {
            if (frames[i] != null && frames[i].Length > 0)
            {
                mask |= 1 << i;
            }
        }
        return mask;
    }

}
