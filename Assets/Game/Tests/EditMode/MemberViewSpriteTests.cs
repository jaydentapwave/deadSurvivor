using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 그림 넣기 AC8 — MemberView가 방향대로 앞·뒤 스프라이트와 flipX를 바꾸고, 번쩍임·오프셋은 몸 자식만, 그림이 없으면 F1 크기
public class MemberViewSpriteTests
{
    private GameObject _root;
    private MemberView _view;
    private SpriteRenderer _body;
    private SpriteRenderer _flash;
    private SpriteRenderer _hpBack;
    private SpriteRenderer _hpFill;
    private Sprite _front;
    private Sprite _back;
    private Sprite _downed;
    private Sprite _bar;

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("Member");
        _body = CreateChild("Body", _root.transform);
        _flash = CreateChild("Flash", _body.transform);
        _hpBack = CreateChild("HpBack", _root.transform);
        _hpFill = CreateChild("HpFill", _root.transform);
        _view = _root.AddComponent<MemberView>();
        var serialized = new SerializedObject(_view);
        serialized.FindProperty("bodyRenderer").objectReferenceValue = _body;
        serialized.FindProperty("flashRenderer").objectReferenceValue = _flash;
        serialized.FindProperty("hpBackRenderer").objectReferenceValue = _hpBack;
        serialized.FindProperty("hpFillRenderer").objectReferenceValue = _hpFill;
        serialized.FindProperty("shadowCaster").objectReferenceValue = _body.gameObject.AddComponent<UprightShadowCaster>();
        serialized.FindProperty("shadowCasterMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/03.Resources/Materials/HD2D/HD2D_ShadowOnly.mat");
        serialized.ApplyModifiedPropertiesWithoutUndo();
        _front = CreateSprite(64, 64);
        _back = CreateSprite(64, 64);
        _downed = CreateSprite(64, 64);
        _bar = CreateSprite(14, 2);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
        foreach (var sprite in new[] { _front, _back, _downed, _bar })
        {
            Object.DestroyImmediate(sprite.texture);
            Object.DestroyImmediate(sprite);
        }
    }

    [TestCase("bruno")]
    [TestCase("lena")]
    [TestCase("mira")]
    [TestCase("bolt")]
    public void ForestCastMotionFollowsWalkDamageAndRecovery(string id)
    {
        var resources = new ResourceService();
        using var atlas = new SpriteAtlasService(resources);
        var art = atlas.LoadForest();
        var set = art.Motion(id);
        var body = art.Member(id);
        var attack = new MemberAttackMotion();
        _view.Initialize(_front, _back, _downed, _bar, _bar, true);
        _view.InitializeDQ(atlas.DQ.Get(id), null);
        _view.InitializeForest(body, art.MemberLighting, set);
        Assert.AreEqual(FilterMode.Point, set[0].texture.filterMode);
        Assert.AreEqual(1, set[0].texture.mipmapCount);
        Assert.AreEqual(7, art.MemberLighting.GetFloat("_FrameRows"));
        var facing = new SpriteFacing(FacingDirection.Right, true);
        _view.ApplyMotion(facing, Vector2Int.zero, false);
        for (int i = 0; i <= 12; i++)
        {
            _view.ApplyAnimation(true, ForestMemberMotion.WalkPeriod * (i + .25f) / 12, attack);
            Assert.AreSame(set[8 + i % 12], _body.sprite);
            Assert.AreEqual(6, _body.sprite.pivot.y, .001f);
            Assert.IsTrue(_body.flipX);
            Assert.IsNull(_view.WeaponRenderer);
        }
        _view.ApplyMotion(facing, Vector2Int.zero, true);
        _view.ApplyAnimation(false, 0, attack);
        Assert.AreSame(set[32], _body.sprite);
        Assert.AreSame(_body.sprite, _flash.sprite);
        _view.AdvanceDQClock(0);
        _view.ApplyAnimation(false, 0, attack);
        Assert.AreSame(set[32], _body.sprite);
        _view.ApplyMotion(facing, Vector2Int.zero, false);
        _view.AdvanceDQClock(.2f);
        var data = resources.LoadJson<CharacterData>("Data/Character/" + id);
        foreach (float period in new[] { .2f, 1f })
        {
            attack.Start(data.Motion, facing, period);
            _view.ApplyAnimation(false, 0, attack);
            Assert.AreSame(set[20], _body.sprite);
            Assert.IsTrue(attack.Advance(attack.HitSeconds));
            _view.ApplyAnimation(false, 0, attack);
            Assert.AreSame(set[25], _body.sprite);
            attack.Advance(attack.Duration);
            _view.ApplyDQHit(new DQHitRecord(attack.AttackId, 1, facing));
            Assert.AreSame(set[25], _body.sprite);
        }
        _view.UpdateView(Vector3.zero, 0, false, 0);
        _view.AdvanceDQClock(2);
        _view.ApplyAnimation(false, 0, attack);
        Assert.AreSame(set[45], _body.sprite);
        Assert.AreEqual(Quaternion.identity, _body.transform.localRotation);
        _view.UpdateView(Vector3.zero, 1, true, 0);
        _view.AdvanceDQClock(.15f);
        _view.ApplyAnimation(false, 0, attack);
        Assert.AreSame(set[49], _body.sprite);
        _view.AdvanceDQClock(.2f);
        _view.ApplyAnimation(false, 0, attack);
        Assert.Less(_body.sprite.rect.xMin, set[7].rect.xMax);
        Assert.AreEqual(set[0].rect.y, _body.sprite.rect.y);
        _view.Initialize(_front, _back, _downed, _bar, _bar, true);
        Assert.AreSame(_front, _body.sprite);
    }

    [Test]
    public void ForestCastKeepsEmptyHandsAtImpactAndAfterRevival()
    {
        using var atlas = new SpriteAtlasService(new ResourceService());
        var art = atlas.LoadForest();
        var body = art.Member("bruno");
        _view.Initialize(_front, _back, _downed, _bar, _bar, true);
        _view.InitializeDQ(atlas.DQ.Get("bruno"), null);
        _view.InitializeForest(body, art.Lighting);
        var facing = new SpriteFacing(FacingDirection.Right, true);
        _view.ApplyDQHit(new DQHitRecord(1, 1, facing));
        Assert.IsNull(_view.WeaponRenderer);
        Assert.AreSame(body, _body.sprite);
        Assert.Less(_view.BodyOffset.x, 0);
        _view.UpdateView(Vector3.zero, 0, false, 0);
        _view.AdvanceDQClock(2);
        _view.ApplyAnimation(false, 0, new MemberAttackMotion());
        Assert.AreSame(body, _body.sprite);
        Assert.Greater(Quaternion.Angle(Quaternion.identity, _body.transform.localRotation), 60);
        _view.UpdateView(Vector3.zero, 1, true, 0);
        _view.ApplyAnimation(false, 0, new MemberAttackMotion());
        Assert.AreEqual(Quaternion.identity, _body.transform.localRotation);
        Assert.AreSame(body, _body.sprite);
    }

    [Test]
    public void ArtStartsFrontRightWithBarAboveCharacterHeight()
    {
        _view.Initialize(_front, _back, _downed, _bar, _bar, true);

        Assert.IsTrue(_view.HasArt);
        Assert.AreSame(_front, _body.sprite);
        Assert.IsFalse(_body.flipX);
        Assert.IsFalse(_flash.enabled);
        Assert.AreEqual(Vector3.one, _body.transform.localScale);
        Assert.AreEqual((48 + 2) / (float)Const.PixelsPerUnit, _hpBack.transform.localPosition.y, 1e-6f);
    }

    [Test]
    public void PlaceholderKeepsF1BarHeight()
    {
        _view.Initialize(_front, _front, _front, _bar, _bar, false);

        Assert.IsFalse(_view.HasArt);
        Assert.AreEqual((14 + 2) / (float)Const.PixelsPerUnit, _hpBack.transform.localPosition.y, 1e-6f);
    }

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public void FacingPicksSpriteAndFlip(bool isBack, bool isFlipped)
    {
        _view.Initialize(_front, _back, _downed, _bar, _bar, true);

        _view.ApplyMotion(new SpriteFacing(isBack ? FacingDirection.UpRight : FacingDirection.DownRight, isFlipped), Vector2Int.zero, true);

        Assert.AreSame(isBack ? _back : _front, _body.sprite);
        Assert.AreSame(_body.sprite, _flash.sprite);
        Assert.AreEqual(isFlipped, _body.flipX);
        Assert.AreEqual(isFlipped, _flash.flipX);
        Assert.IsTrue(_flash.enabled);
    }

    [Test]
    public void OffsetMovesBodyOnlyInWholePixels()
    {
        _view.Initialize(_front, _back, _downed, _bar, _bar, true);
        var barPosition = _hpBack.transform.localPosition;

        _view.ApplyMotion(SpriteFacing.Front, new Vector2Int(-1, 1), false);

        Assert.AreEqual(-1f, _body.transform.localPosition.x * Const.PixelsPerUnit, 1e-5f);
        Assert.AreEqual(1f, _body.transform.localPosition.y * Const.PixelsPerUnit, 1e-5f);
        Assert.AreEqual(barPosition, _hpBack.transform.localPosition);
        Assert.IsFalse(_flash.enabled);
    }

    // 쓰러짐 T1 — HP 0이면 쓰러진 그림(반전은 쓰러질 때 방향), 0.3초 동안 어두워져 남고, 부활하면 그 방향의 서 있는 그림
    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public void DownedSwapsSpriteDimsAndRevives(bool isBack, bool isFlipped)
    {
        _view.Initialize(_front, _back, _downed, _bar, _bar, true);
        var facing = new SpriteFacing(isBack ? FacingDirection.UpRight : FacingDirection.DownRight, isFlipped);
        _view.ApplyMotion(facing, Vector2Int.zero, false);
        _view.UpdateView(Vector2.zero, 1f, true, 0f);
        Assert.AreEqual(Color.white, _body.color);
        Assert.IsFalse(_hpBack.gameObject.activeInHierarchy);
        Assert.IsFalse(_hpFill.gameObject.activeInHierarchy);

        _view.UpdateView(Vector2.zero, 0f, false, 0f);
        _view.ApplyMotion(_view.Facing, Vector2Int.zero, false);
        Assert.IsTrue(_view.IsDowned);
        Assert.AreSame(_downed, _body.sprite);
        Assert.AreSame(_downed, _flash.sprite);
        Assert.AreEqual(isFlipped, _body.flipX);
        Assert.AreEqual(Color.white, _body.color);
        Assert.IsFalse(_hpBack.gameObject.activeInHierarchy);

        _view.UpdateView(Vector2.zero, 0f, false, 0.15f);
        var halfDim = _body.color.r;
        Assert.Less(halfDim, 1f);

        _view.UpdateView(Vector2.zero, 0f, false, 0.3f);
        var fullDim = _body.color;
        Assert.Less(fullDim.r, halfDim);
        Assert.AreEqual(1f, fullDim.a);

        _view.UpdateView(Vector2.zero, 0f, false, 5f);
        Assert.AreEqual(fullDim, _body.color);
        Assert.AreSame(_downed, _body.sprite);

        _view.UpdateView(Vector2.zero, 0.5f, true, 0f);
        Assert.IsFalse(_view.IsDowned);
        Assert.AreSame(isBack ? _back : _front, _body.sprite);
        Assert.AreEqual(isFlipped, _body.flipX);
        Assert.AreEqual(Color.white, _body.color);
        Assert.IsFalse(_hpBack.gameObject.activeInHierarchy);
        Assert.IsFalse(_hpFill.gameObject.activeInHierarchy);
    }

    [Test]
    public void ReinitializeStandsUpAgain()
    {
        _view.Initialize(_front, _back, _downed, _bar, _bar, true);
        _view.UpdateView(Vector2.zero, 0f, false, 1f);

        _view.Initialize(_front, _back, _downed, _bar, _bar, true);

        Assert.IsFalse(_view.IsDowned);
        Assert.AreSame(_front, _body.sprite);
        Assert.AreEqual(Color.white, _body.color);
    }

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public void WalkLoopsAttackOverridesIdleAndDownedOverridesBoth(bool isBack, bool isFlipped)
    {
        var data = JsonUtility.FromJson<MemberMotionData>("{\"fps\":10,\"walkFrames\":2,\"attackFrames\":2,\"hitFront\":1,\"hitBack\":1}");
        var facing = new SpriteFacing(isBack ? FacingDirection.UpRight : FacingDirection.DownRight, isFlipped);
        var attack = new MemberAttackMotion();
        _view.Initialize(_front, _back, _downed, _bar, _bar, true);
        _view.InitializeClips(data, new[] { _front, _bar }, new[] { _back, _bar },
            new[] { _downed, _bar }, new[] { _downed, _bar });
        _view.ApplyMotion(facing, Vector2Int.zero, false);
        _view.ApplyAnimation(true, 0.1f, attack);
        Assert.AreSame(_bar, _body.sprite);
        _view.ApplyAnimation(true, 0.2f, attack);
        Assert.AreSame(isBack ? _back : _front, _body.sprite);
        _view.ApplyAnimation(false, 0.1f, attack);
        Assert.AreSame(isBack ? _back : _front, _body.sprite);
        attack.Start(data, facing, 1f);
        _view.ApplyAnimation(true, 0.1f, attack);
        Assert.AreSame(_downed, _body.sprite); // 공격 0번(구분용 그림)
        attack.Advance(0.1f);
        _view.ApplyAnimation(false, 0f, attack);
        Assert.AreSame(_bar, _body.sprite);
        _view.UpdateView(Vector2.zero, 0f, false, 0f);
        _view.ApplyAnimation(true, 0.1f, attack);
        Assert.AreSame(_downed, _body.sprite);
        Assert.AreSame(_body.sprite, _flash.sprite);
        Assert.AreEqual(isFlipped, _body.flipX);
        attack.Stop();
        _view.UpdateView(Vector2.zero, 1f, true, 0f);
        _view.ApplyAnimation(false, 0f, attack);
        Assert.AreSame(isBack ? _back : _front, _body.sprite);
    }

    [Test]
    public void ShadowIsCreatedOnlyOnceAndStaysAtFeetDuringMotion()
    {
        _view.Initialize(_front, _back, _downed, _bar, _bar, true);
        _view.InitializeShadow();
        _view.InitializeShadow();
        Assert.AreEqual(1, _root.GetComponentsInChildren<UprightContactShadow>().Length);
        var shadow = _root.GetComponentInChildren<UprightContactShadow>();
        var mesh = shadow.GetComponentInChildren<MeshFilter>().sharedMesh;
        var position = shadow.transform.localPosition;
        _view.ApplyMotion(SpriteFacing.Front, Vector2Int.one, true);
        Assert.AreEqual(position, shadow.transform.localPosition);
        Assert.AreSame(mesh, shadow.GetComponentInChildren<MeshFilter>().sharedMesh);
        Assert.AreEqual(0, _root.GetComponentsInChildren<FootShadowView>().Length);
    }

    [Test]
    public void StaticRightUsesNewPictureWhileMissingWalkUsesNearestFrontClip()
    {
        var data = JsonUtility.FromJson<MemberMotionData>("{\"fps\":10,\"walkFrames\":2,\"attackFrames\":2,\"hitFront\":1,\"hitBack\":1}");
        _view.Initialize(_front, _back, _downed, _bar, _bar, true);
        _view.InitializeDirections(new[] { _front, _front, _bar, _back, _downed });
        _view.InitializeClips(data, new[] { _front, _front }, new[] { _back, _back },
            new[] { _front, _front }, new[] { _back, _back });
        _view.ApplyMotion(new SpriteFacing(FacingDirection.Right, true), Vector2Int.zero, false);
        Assert.AreSame(_bar, _body.sprite);
        Assert.IsTrue(_body.flipX);
        _view.ApplyAnimation(true, .1f, new MemberAttackMotion());
        Assert.AreSame(_front, _body.sprite);
        Assert.AreEqual(FacingDirection.Right, _view.Facing.Direction);
        Assert.AreEqual(3, _view.FacingFallbackCount);
        _view.ApplyAnimation(false, 0f, new MemberAttackMotion());
        Assert.AreSame(_bar, _body.sprite);
    }

    [Test]
    public void SameWeaponSurvivesWalkHitFlashAndReturnUntilMemberRebind()
    {
        var set = ScriptableObject.CreateInstance<MemberMotionSet>();
        try
        {
            set.DefaultWeapon = _bar;
            var idle = new MemberMotionSet.Pose { Body = _front };
            var walk = new MemberMotionSet.Pose { Body = _back, GripPixels = new Vector2(12, 3), Angle = -30 };
            var hit = new MemberMotionSet.Pose { Body = _front, InFront = true, Foreground = _bar };
            var end = new MemberMotionSet.Pose { Body = _back, HideWeapon = true };
            set.Idle.Frames = new[] { idle };
            set.Walk.Frames = new[] { idle, walk };
            Assert.IsFalse(set.IsReady);
            set.Attack.Frames = new[] { walk, hit, end };
            set.ImpactIndex = 1;
            _view.Initialize(_front, _back, _downed, _bar, _bar, true);
            _view.InitializeLayers(set);
            var weapon = _view.WeaponRenderer;
            var pivot = _body.transform.Find("WeaponPivot");
            Assert.AreSame(pivot.Find("Weapon"), weapon.transform);
            weapon.sprite = _downed;
            var attack = new MemberAttackMotion();
            var facing = new SpriteFacing(FacingDirection.Right, true);
            _view.ApplyMotion(facing, Vector2Int.zero, false);
            _view.ApplyAnimation(true, .05f, attack);
            Assert.AreSame(_back, _body.sprite);
            Assert.AreEqual(new Vector2(-12, 3) / _back.pixelsPerUnit, (Vector2)pivot.localPosition);
            Assert.That(pivot.localEulerAngles.z, Is.EqualTo(30).Within(.001f));
            Assert.AreEqual(-1, pivot.localScale.x);
            Assert.Less(weapon.sortingOrder, _body.sortingOrder);
            _view.ApplyMotion(facing, Vector2Int.zero, true);
            _view.ApplyAnimation(false, 0, attack);
            Assert.AreSame(_back, _flash.sprite);
            Assert.AreSame(_back, _body.sprite);
            _view.ApplyMotion(facing, Vector2Int.zero, false);
            var data = JsonUtility.FromJson<MemberMotionData>("{\"fps\":10,\"attackFrames\":6,\"hitFront\":2}");
            attack.Start(data, facing, .3f);
            _view.ApplyAnimation(true, 0, attack);
            Assert.AreSame(_back, _body.sprite);
            Assert.IsTrue(attack.Advance(attack.HitSeconds));
            _view.ApplyAnimation(true, 0, attack);
            Assert.AreSame(_front, _body.sprite);
            Assert.Greater(weapon.sortingOrder, _body.sortingOrder);
            Assert.AreSame(_bar, _body.transform.Find("Foreground").GetComponent<SpriteRenderer>().sprite);
            attack.Advance(.15f);
            _view.ApplyAnimation(false, 0, attack);
            Assert.IsFalse(weapon.enabled);
            _view.ApplyDQHit(new DQHitRecord(1, 1, facing));
            Assert.IsTrue(weapon.enabled);
            Assert.AreSame(_front, _body.sprite);
            attack.Stop();
            _view.ApplyAnimation(false, 0, attack);
            Assert.AreSame(weapon, _view.WeaponRenderer);
            Assert.AreSame(_downed, weapon.sprite);
            _view.Initialize(_front, _back, _downed, _bar, _bar, true);
            Assert.IsFalse(weapon.enabled);
            Assert.IsFalse(_view.HasLayers);
            _view.InitializeLayers(set);
            Assert.AreSame(weapon, _view.WeaponRenderer);
            Assert.AreSame(_bar, weapon.sprite);
        }
        finally
        {
            Object.DestroyImmediate(set);
        }
    }

    private static SpriteRenderer CreateChild(string name, Transform parent)
    {
        var child = new GameObject(name).AddComponent<SpriteRenderer>();
        child.transform.SetParent(parent, false);
        return child;
    }

    private static Sprite CreateSprite(int width, int height)
    {
        var texture = new Texture2D(width, height);
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0f), Const.PixelsPerUnit);
    }
}
