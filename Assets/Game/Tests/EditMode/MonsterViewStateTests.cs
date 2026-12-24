using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// F4 AC19 — MonsterView가 Windup에서 돌진 방향 선, Fuse에서 폭발 반경 원을 켜고 다른 상태에서 끈다
public class MonsterViewStateTests
{
    private GameObject _root;
    private MonsterView _view;
    private EffectSpriteCache _effects;

    [SetUp]
    public void SetUp()
    {
        _effects = new EffectSpriteCache(new ResourceService());
        _root = new GameObject("MonsterView");
        var body = _root.AddComponent<SpriteRenderer>();
        var line = new GameObject("DashLine").AddComponent<SpriteRenderer>();
        var area = new GameObject("BlastArea").AddComponent<SpriteRenderer>();
        line.transform.SetParent(_root.transform, false);
        area.transform.SetParent(_root.transform, false);
        _view = _root.AddComponent<MonsterView>();
        var serialized = new SerializedObject(_view);
        serialized.FindProperty("bodyRenderer").objectReferenceValue = body;
        serialized.FindProperty("dashLineRenderer").objectReferenceValue = line;
        serialized.FindProperty("blastAreaRenderer").objectReferenceValue = area;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        _view.Initialize(CreateSprite(8, 8, new Vector2(0.5f, 0f)), null, false, CreateSprite(4, 2, new Vector2(0f, 0.5f)),
            CreateSprite(64, 64, new Vector2(0.5f, 0f)), 322f, 90f, 0.0113f);
        _view.InitializeEffects(_effects);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
        _effects.Dispose();
    }

    [TestCase("slime", "contact")]
    [TestCase("mushroom", "shoot")]
    public void PreparedAttackUsesFramesBeforeImpactAndDropsCancelledPose(string id, string action)
    {
        using var atlas = new SpriteAtlasService(new ResourceService());
        var actor = atlas.DQ.Get(id);
        _view.InitializeDQ(actor);
        var facing = new SpriteFacing(FacingDirection.Right, false);
        var clip = actor.Clip(action, facing.Direction);
        _view.SetDQAttackWindup(facing, 0f);
        _view.ApplyDQAnimation(.5f, false);
        Assert.AreEqual(action, _view.DQAction);
        Assert.AreEqual(0, _view.DQFrame);
        _view.SetDQAttackWindup(facing, 1f);
        _view.ApplyDQAnimation(.5f, false);
        Assert.AreEqual(clip.eventFrame - 1, _view.DQFrame);
        _view.SetDQAttackWindup(facing, -1f);
        _view.ApplyDQAnimation(0, false);
        Assert.AreEqual("static", _view.DQAction);
        _view.BeginDQAttack(facing, true);
        _view.ApplyDQAnimation(0, false);
        Assert.AreEqual(clip.eventFrame, _view.DQFrame);
    }

    [Test]
    public void StartsWithBothOff()
    {
        Assert.IsFalse(_view.IsDashLineVisible);
        Assert.IsFalse(_view.IsBlastAreaVisible);
    }

    [Test]
    public void WindupShowsDashLineOnly()
    {
        _view.UpdateState(MonsterPhase.Windup, Vector2.right);

        Assert.IsTrue(_view.IsDashLineVisible);
        Assert.IsFalse(_view.IsBlastAreaVisible);
    }

    [Test]
    public void FuseShowsBlastAreaOnly()
    {
        _view.UpdateState(MonsterPhase.Fuse, Vector2.zero);

        Assert.IsFalse(_view.IsDashLineVisible);
        Assert.IsTrue(_view.IsBlastAreaVisible);
    }

    [Test]
    public void WarningFrameSourcesFollowActualFlatAndConformedRenderers()
    {
        _view.UpdateState(MonsterPhase.Windup, Vector2.right);
        Assert.IsTrue(_view.DashFrameSource.IsShown);
        Assert.IsFalse(_view.BlastFrameSource.IsShown);
        Assert.That(_view.DashFrameSource.ActiveRenderer, Is.TypeOf<SpriteRenderer>());
        Assert.That(_view.DashFrameSource.SourceSprite.name, Does.StartWith("dash_line_"));
        var grid = TerrainHeightGrid.FromMillimetres(1, 0, 0, 2, 2, new[] { 0, 40, 0, 40 });
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/03.Resources/Materials/HD2D/HD2D_GroundShadow.mat");
        var serialized = new SerializedObject(_view);
        serialized.FindProperty("terrainWarningMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/03.Resources/Materials/HD2D/HD2D_EffectGround_Warn_Terrain.mat");
        serialized.ApplyModifiedPropertiesWithoutUndo();
        _view.InitializeShadow(CreateSprite(8, 4, new Vector2(.5f, .5f)), 8);
        _view.SetTerrain(grid, Vector3.up, material);
        _view.UpdateState(MonsterPhase.Fuse, Vector2.zero);
        Assert.IsTrue(_view.BlastFrameSource.IsShown);
        Assert.IsFalse(_view.DashFrameSource.IsShown);
        Assert.That(_view.BlastFrameSource.ActiveRenderer, Is.TypeOf<MeshRenderer>());
        Assert.That(_view.BlastFrameSource.SourceSprite.name, Does.StartWith("ground_blast_"));
        Assert.That(_view.BlastFrameSource.FrameNumber, Is.InRange(1, 2));
    }

    [Test]
    public void OtherPhasesTurnBothOff()
    {
        foreach (var phase in new[] { MonsterPhase.Approach, MonsterPhase.Dash, MonsterPhase.Recover, MonsterPhase.Swarm })
        {
            _view.UpdateState(MonsterPhase.Windup, Vector2.up);
            _view.UpdateState(MonsterPhase.Fuse, Vector2.zero);
            _view.UpdateState(phase, Vector2.zero);

            Assert.IsFalse(_view.IsDashLineVisible, phase.ToString());
            Assert.IsFalse(_view.IsBlastAreaVisible, phase.ToString());
        }
    }

    // 그림 넣기 AC8 — 그림 몸은 배율 1·Sort Point Pivot, 반전·오프셋은 ApplyMotion, 풀에서 다시 Initialize하면 초기화
    [Test]
    public void ArtBodyFlipsAndResetsOnReinitialize()
    {
        var bodyRenderer = _root.GetComponent<SpriteRenderer>();
        var art = CreateSprite(64, 64, new Vector2(0.5f, 0f));
        _view.Initialize(art, null, true, CreateSprite(4, 2, new Vector2(0f, 0.5f)), CreateSprite(64, 64, new Vector2(0.5f, 0f)), 0f, 0f,
            0.0113f);

        Assert.IsTrue(_view.HasArt);
        Assert.AreSame(art, bodyRenderer.sprite);
        Assert.AreEqual(Vector3.one, bodyRenderer.transform.localScale);

        _view.ApplyMotion(true, new Vector2Int(0, -1));
        Assert.IsTrue(_view.IsFlipped);
        Assert.AreEqual(-1f, _view.BodyOffset.y * Const.PixelsPerUnit, 1e-5f);

        _view.Initialize(art, null, true, CreateSprite(4, 2, new Vector2(0f, 0.5f)), CreateSprite(64, 64, new Vector2(0.5f, 0f)), 0f, 0f,
            0.0113f);
        Assert.IsFalse(_view.IsFlipped);
        Assert.AreEqual(Vector3.zero, _view.BodyOffset);
    }

    // 쓰러짐·예고 T2·T3 — 예고 그림이 있으면 Windup·Fuse 동안 예고 그림, 끝나면 평소 그림. 다시 꺼내면 평소 그림
    [TestCase(MonsterPhase.Windup, MonsterPhase.Dash)]
    [TestCase(MonsterPhase.Fuse, MonsterPhase.Approach)]
    public void WarningPhaseSwapsBodyAndBack(MonsterPhase warningPhase, MonsterPhase nextPhase)
    {
        var bodyRenderer = _root.GetComponent<SpriteRenderer>();
        var art = CreateSprite(64, 64, new Vector2(0.5f, 0f));
        var warning = CreateSprite(64, 64, new Vector2(0.5f, 0f));
        _view.Initialize(art, warning, true, CreateSprite(4, 2, new Vector2(0f, 0.5f)), CreateSprite(64, 64, new Vector2(0.5f, 0f)), 0f,
            0f, 0.0113f);

        _view.UpdateState(MonsterPhase.Approach, Vector2.zero);
        Assert.IsFalse(_view.IsWarning);
        Assert.AreSame(art, bodyRenderer.sprite);

        _view.UpdateState(warningPhase, Vector2.right);
        Assert.IsTrue(_view.IsWarning);
        Assert.AreSame(warning, bodyRenderer.sprite);

        _view.UpdateState(warningPhase, Vector2.right);
        Assert.AreSame(warning, bodyRenderer.sprite);

        _view.UpdateState(nextPhase, Vector2.zero);
        Assert.IsFalse(_view.IsWarning);
        Assert.AreSame(art, bodyRenderer.sprite);

        _view.UpdateState(warningPhase, Vector2.right);
        _view.Initialize(art, warning, true, CreateSprite(4, 2, new Vector2(0f, 0.5f)), CreateSprite(64, 64, new Vector2(0.5f, 0f)), 0f,
            0f, 0.0113f);
        Assert.IsFalse(_view.IsWarning);
        Assert.AreSame(art, bodyRenderer.sprite);
    }

    [Test]
    public void NoWarningSpriteKeepsBody()
    {
        var bodyRenderer = _root.GetComponent<SpriteRenderer>();
        var body = bodyRenderer.sprite;

        _view.UpdateState(MonsterPhase.Windup, Vector2.right);
        Assert.IsFalse(_view.IsWarning);
        Assert.AreSame(body, bodyRenderer.sprite);

        _view.UpdateState(MonsterPhase.Fuse, Vector2.zero);
        Assert.IsFalse(_view.IsWarning);
        Assert.AreSame(body, bodyRenderer.sprite);
    }

    [Test]
    public void PrefabBodyIsChildWithPivotSortPoint()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<MonsterView>("Assets/Game/03.Resources/Resources/Prefab/MonsterView.prefab");
        var body = (SpriteRenderer)new SerializedObject(prefab).FindProperty("bodyRenderer").objectReferenceValue;

        Assert.AreNotSame(prefab.gameObject, body.gameObject);
        Assert.AreSame(prefab.transform.Find("Upright"), body.transform.parent);
        Assert.AreEqual(0f, Quaternion.Angle(Quaternion.Euler(18, 0, 0), body.transform.parent.localRotation), 1e-3f);
        Assert.AreEqual(SpriteSortPoint.Pivot, body.spriteSortPoint);
        Assert.IsNull(prefab.GetComponent<SpriteRenderer>());
    }

    [Test]
    public void GroundWarningCircleAndDashUseFloorMetres()
    {
        var area = _root.transform.Find("BlastArea");
        var renderer = area.GetComponent<SpriteRenderer>();
        Assert.AreEqual(new Vector3(1, 2, 1), area.localScale);
        Assert.That(renderer.sprite.rect.width / 48f, Is.InRange(90f * 2 * .0113f, 90f * 2 * .0113f + .13f));
        Assert.That(Quaternion.Angle(Quaternion.Euler(90, 0, 0), area.localRotation), Is.LessThan(.001f));
        _view.UpdateState(MonsterPhase.Windup, Vector2.up);
        var line = _root.transform.Find("DashLine");
        Assert.AreEqual(0f, line.localEulerAngles.y);
        Assert.AreEqual(new Vector3(1, 2, 1), line.localScale);
        Assert.AreEqual(.001f, line.localPosition.y, 1e-6f);
    }

    [Test]
    public void WarningAndNormalPicturesKeepEightDirectionFacingAcrossPoolReuse()
    {
        var normal = CreateSprite(64, 64, new Vector2(.5f, 0f));
        var warning = CreateSprite(64, 64, new Vector2(.5f, 0f));
        _view.Initialize(normal, warning, true, normal, normal, 0f, 0f, .0113f);
        var right = CreateSprite(64, 64, new Vector2(.5f, 0f));
        _view.InitializeDirections(new[] { normal, normal, right, normal, normal },
            new[] { warning, warning, null, warning, warning });
        _view.ApplyMotion(new SpriteFacing(FacingDirection.Right, true), Vector2Int.zero);
        Assert.AreSame(right, _root.GetComponent<SpriteRenderer>().sprite);
        _view.UpdateState(MonsterPhase.Windup, Vector2.left);
        Assert.AreSame(warning, _root.GetComponent<SpriteRenderer>().sprite);
        Assert.AreEqual("left", _view.Facing.Label);
        _view.UpdateState(MonsterPhase.Approach, Vector2.zero);
        Assert.AreSame(right, _root.GetComponent<SpriteRenderer>().sprite);
        _view.Initialize(normal, warning, true, normal, normal, 0f, 0f, .0113f);
        Assert.AreEqual(SpriteFacing.Front, _view.Facing);
        Assert.IsFalse(_view.IsFlipped);
    }

    [Test]
    public void ShadowTracksFractionalWidthAcrossFacingWarningAndPoolReuse()
    {
        var normal = CreateSprite(17, 16, new Vector2(.5f, 0f));
        var side = CreateSprite(29, 16, new Vector2(.5f, 0f));
        var warning = CreateSprite(35, 16, new Vector2(.5f, 0f));
        _view.Initialize(normal, warning, true, normal, normal, 0, 0, .0113f);
        _view.InitializeShadow(CreateSprite(24, 12, new Vector2(.5f, 0f)), 17);
        Assert.AreEqual(17, _view.ShadowWidthPixels, .001f);
        Assert.AreEqual(HD2DBackgroundRig.BackgroundLayer, _root.transform.Find("Shadow").gameObject.layer);
        _view.InitializeDirections(new[] { normal, normal, side, normal, normal },
            new[] { warning, warning, warning, warning, warning });
        _view.ApplyMotion(new SpriteFacing(FacingDirection.Right, true), Vector2Int.zero);
        Assert.AreEqual(29, _view.ShadowWidthPixels, .001f);
        Assert.AreEqual(29f / 24f, _root.transform.Find("Shadow").localScale.x, .001f);
        _view.UpdateState(MonsterPhase.Windup, Vector2.left);
        Assert.AreEqual(35, _view.ShadowWidthPixels, .001f);
        _view.UpdateState(MonsterPhase.Approach, Vector2.zero);
        Assert.AreEqual(29, _view.ShadowWidthPixels, .001f);
        _view.Initialize(normal, warning, true, normal, normal, 0, 0, .0113f);
        Assert.AreEqual(17, _view.ShadowWidthPixels, .001f);
        Assert.AreEqual(1, _root.GetComponentsInChildren<FootShadowView>().Length);
    }

    [Test]
    public void ProductionMonsterUsesUnrotatedColourAndSharedHardShadow()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<MonsterView>("Assets/Game/03.Resources/Resources/Prefab/MonsterView.prefab");
        var data = new SerializedObject(prefab);
        var body = (SpriteRenderer)data.FindProperty("bodyRenderer").objectReferenceValue;
        Assert.AreEqual(0, body.sharedMaterial.GetFloat("_HueShift"));
        var shadow = (Material)data.FindProperty("shadowMaterial").objectReferenceValue;
        Assert.AreEqual("HD2D/HD2D_HardShadowCard", shadow.shader.name);
    }

    private static Sprite CreateSprite(int width, int height, Vector2 pivot)
    {
        var texture = new Texture2D(width, height);
        return Sprite.Create(texture, new Rect(0, 0, width, height), pivot, Const.PixelsPerUnit);
    }
}
