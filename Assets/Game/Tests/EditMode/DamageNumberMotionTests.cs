using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// F6 AC7 — 피해 숫자 합치기·반올림·움직임·상한 교체(기획서 B절). 값은 실제 feedback_rules.json
[Category("DQScreen")]
public class DamageNumberMotionTests
{
    private static DamageNumberRulesData Rules => new FeedbackRulesRepository(new ResourceService()).Rules.DamageNumber;

    [Test]
    public void SameMonsterThreeHitsInOneFrameMergeIntoOneAtFirstPosition()
    {
        var recordList = new List<MonsterHitRecord>
        {
            new(7, 1.2f, new Vector2(10f, 20f), null),
            new(8, 4f, new Vector2(50f, 60f), null),
            new(7, 2.3f, new Vector2(11f, 21f), null),
            new(7, 0.6f, new Vector2(12f, 22f), null),
        };
        var resultList = new List<MonsterHitRecord>();

        DamageNumberMotion.Merge(recordList, resultList, new Dictionary<(int, string), int>());

        Assert.AreEqual(2, resultList.Count);
        Assert.AreEqual(7, resultList[0].MonsterId);
        Assert.AreEqual(4.1f, resultList[0].Amount, 1e-4f);
        Assert.AreEqual(new Vector2(10f, 20f), resultList[0].Position);
        Assert.AreEqual(8, resultList[1].MonsterId);
        Assert.AreEqual(4, DamageNumberMotion.GetValue(resultList[0].Amount));
    }

    [Test]
    public void SameFrameSeparatesWeaponDamageFromOtherWeaponsAndBasicHits()
    {
        var hits = new List<MonsterHitRecord>
        {
            new(1, 4, Vector2.zero, null),
            new(1, 7, Vector2.zero, null, "shortbow", "lena", Vector2.right),
            new(1, 3, Vector2.zero, null, "shortbow", "lena", Vector2.right),
            new(1, 15, Vector2.zero, null, "firestaff", "mira", Vector2.left)
        };
        var merged = new List<MonsterHitRecord>();
        DamageNumberMotion.Merge(hits, merged, new Dictionary<(int, string), int>());
        Assert.AreEqual(3, merged.Count);
        Assert.IsNull(merged[0].SkillId);
        Assert.AreEqual(10, merged[1].Amount);
        Assert.AreEqual("lena", merged[1].CharacterId);
        Assert.AreEqual(Vector2.left, merged[2].Direction);
    }

    [Test]
    public void ValueIsRoundedHalfUpAndAtLeastOne()
    {
        Assert.AreEqual(1, DamageNumberMotion.GetValue(0.2f));
        Assert.AreEqual(2, DamageNumberMotion.GetValue(2.49f));
        Assert.AreEqual(3, DamageNumberMotion.GetValue(2.5f));
        Assert.AreEqual(4, DamageNumberMotion.GetValue(3.5f));
    }

    [Test]
    public void RiseAndAlphaFollowAge()
    {
        var rules = Rules;
        var fadeStart = rules.Lifetime * rules.FadeStartRatio;

        Assert.AreEqual(0f, DamageNumberMotion.GetRisePx(0f, rules), 1e-5f);
        Assert.AreEqual(1f, DamageNumberMotion.GetAlpha(0f, rules), 1e-5f);
        Assert.AreEqual(1f, DamageNumberMotion.GetAlpha(fadeStart - 0.001f, rules), 1e-5f);
        Assert.Less(DamageNumberMotion.GetAlpha(fadeStart + 0.05f, rules), 1f);
        Assert.AreEqual(rules.RisePx, DamageNumberMotion.GetRisePx(rules.Lifetime, rules), 1e-4f);
        Assert.AreEqual(0f, DamageNumberMotion.GetAlpha(rules.Lifetime, rules), 1e-5f);
    }

    [Test]
    public void FullRegistryEvictsOldestForNewNumber()
    {
        var maxActive = Rules.MaxActive;
        Assert.AreEqual(0, DamageNumberMotion.GetEvictCount(maxActive - 1, maxActive));
        Assert.AreEqual(1, DamageNumberMotion.GetEvictCount(maxActive, maxActive));

        var registry = new DamageNumberViewRegistry();
        var objectList = new List<GameObject>();
        for (var i = 0; i < 3; i++)
        {
            var go = new GameObject($"number{i}");
            objectList.Add(go);
            registry.Register(new DamageNumberEntry(go.AddComponent<DamageNumberView>(), new Vector3(i, 0f, 0f), Vector3.zero));
        }

        // 상한 3에서 새 숫자 하나: 가장 오래된 것(앞)을 빼고 끝에 넣는다
        var evictCount = DamageNumberMotion.GetEvictCount(registry.Count, 3);
        for (var i = 0; i < evictCount; i++)
        {
            registry.Unregister(0);
        }

        var newObject = new GameObject("number3");
        objectList.Add(newObject);
        registry.Register(new DamageNumberEntry(newObject.AddComponent<DamageNumberView>(), new Vector3(3f, 0f, 0f), Vector3.zero));

        Assert.AreEqual(3, registry.Count);
        Assert.AreEqual(new Vector3(1f, 0f, 0f), registry.EntryList[0].StartPosition);
        Assert.AreEqual(new Vector3(3f, 0f, 0f), registry.EntryList[2].StartPosition);
        foreach (var go in objectList)
        {
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void SameTargetStacksApartAcrossFramesAndMovementWhileOtherTargetsStayIndependent()
    {
        var entryList = new List<DamageNumberEntry>
        {
            new(null, Vector3.zero, Vector3.zero, 7) { Age = .3f },
            new(null, Vector3.one * 20, Vector3.zero, 8),
            new(null, Vector3.one * 2, Vector3.zero, 7) { Age = .1f },
            new(null, Vector3.one * 3, Vector3.zero, 7)
        };
        var rules = Rules;
        var old = DamageNumberMotion.GetStackOffsetPx(entryList, 0, rules.FontSizePx);
        var middle = DamageNumberMotion.GetStackOffsetPx(entryList, 2, rules.FontSizePx);
        Assert.AreEqual(-3, old.x);
        Assert.AreEqual(3, middle.x);
        Assert.AreEqual(Vector2.zero, DamageNumberMotion.GetStackOffsetPx(entryList, 3, rules.FontSizePx));
        Assert.AreEqual(Vector2.zero, DamageNumberMotion.GetStackOffsetPx(entryList, 1, rules.FontSizePx));
        var gap = Mathf.Ceil(rules.FontSizePx) + 2;
        Assert.AreEqual(gap * 2, old.y);
        Assert.AreEqual(gap, middle.y);
        Assert.GreaterOrEqual(old.y + DamageNumberMotion.GetRisePx(.3f, rules)
            - middle.y - DamageNumberMotion.GetRisePx(.1f, rules), gap);
        foreach (var index in new[] { 0, 2, 3 })
        {
            Assert.AreEqual(Vector3.one * 3, DamageNumberMotion.GetStackOrigin(entryList, index));
        }
        Assert.AreEqual(Vector3.one * 20, DamageNumberMotion.GetStackOrigin(entryList, 1));
        entryList.RemoveAt(0);
        Assert.AreEqual(middle, DamageNumberMotion.GetStackOffsetPx(entryList, 1, rules.FontSizePx));
    }

    [TestCase(0f, 7)]
    [TestCase(.18f, -2)]
    public void MixedStackUsesProjectedHeightOfLowerGlyphPlusTwoToThreePixels(float age, int targetId)
    {
        const float projectedHeight = 22.5f;
        var entries = new List<DamageNumberEntry>
        {
            new(null, Vector3.zero, Vector3.zero, targetId),
            new(null, Vector3.zero, Vector3.zero, targetId, emphasized: true) { Age = age },
            new(null, Vector3.zero, Vector3.zero, targetId)
        };
        var upper = DamageNumberMotion.GetStackOffsetPx(entries, 0, 16, projectedHeight);
        var middle = DamageNumberMotion.GetStackOffsetPx(entries, 1, 16, projectedHeight);
        float emphasizedHeight = projectedHeight * DamageNumberMotion.Scale(true, age);
        Assert.That(upper.y - middle.y - emphasizedHeight, Is.InRange(2f, 3f));
        Assert.That(middle.y - projectedHeight, Is.InRange(2f, 3f));
    }

    [Test]
    public void UnassignedTargetsAndNewRegistryDoNotInheritStackSlots()
    {
        var entryList = new List<DamageNumberEntry>
        {
            new(null, Vector3.one, Vector3.zero),
            new(null, Vector3.zero, Vector3.zero)
        };
        Assert.AreEqual(Vector2.zero, DamageNumberMotion.GetStackOffsetPx(entryList, 0, Rules.FontSizePx));
        Assert.AreEqual(Vector3.one, DamageNumberMotion.GetStackOrigin(entryList, 0));
        entryList.Clear();
        entryList.Add(new DamageNumberEntry(null, Vector3.zero, Vector3.zero, 7));
        Assert.AreEqual(Vector2.zero, DamageNumberMotion.GetStackOffsetPx(entryList, 0, Rules.FontSizePx));
    }

    [TestCase(80, 62, 8, 75, -31)]
    [TestCase(10, 29, 9, 15, 31)]
    public void MemberColumnClearsAdjacentMonsterLabelsTowardScreenCenter(
        float memberX, float farX, float farWidth, float nearX, float expectedShift)
    {
        var member = new Rect(memberX, 10, 10, 25);
        var monsters = new[] { new Rect(farX, 12, farWidth, 10), new Rect(nearX, 17, 10, 8) };
        float shift = DamageNumberMotion.GetMemberColumnOffset(member, monsters, 100, 3);
        Assert.AreEqual(expectedShift, shift);

        member.y = 50;
        Assert.AreEqual(0f, DamageNumberMotion.GetMemberColumnOffset(member, monsters, 100, 3));
    }

    [Test]
    public void MemberLossMergesAfterAbsorptionStacksWithHealAndResetsOnPoolReuse()
    {
        var context = new TestRunContext();
        context.PartyService.CreateParty();
        var member = context.PartyModel.MemberList[0];
        var atlas = new SpriteAtlasService(context.ResourceService);
        var parent = new GameObject("Member numbers");
        var registry = new DamageNumberViewRegistry();
        var rules = new FeedbackRulesRepository(context.ResourceService);
        var factory = new DamageNumberViewFactory(new PoolManager(), new PlaceholderSpriteFactory(), atlas, rules, registry,
            context.ResourceService.Load<DamageNumberView>("Prefab/DamageNumberView"), parent.transform);
        using var presenter = new DamageNumberPresenter(context.RunModel, context.CombatFeedbackModel, rules,
            context.RunRules, factory, registry, null, context.ViewRules, TerrainHeightGrid.Flat,
            context.PartyModel, new StageData { id = "stage_1_1" });
        presenter.Initialize();
        context.RunModel.SetPhase(RunPhase.Battle);
        context.RunModel.SetPaused(true);
        Sprite plus = null;
        try
        {
            member.Defense = 0f;
            member.Shield = 10f;
            context.PartyService.ApplyDamage(member, 8f);
            presenter.LateTick();
            Assert.AreEqual(0, registry.Count);

            context.PartyService.ApplyDamage(member, 5f);
            context.PartyService.ApplyDamage(member, 4f);
            context.PartyService.Heal(member, 1f);
            context.CombatFeedbackModel.ClearMemberHits(); // HP 막대가 먼저 읽은 경우
            Assert.IsTrue(context.CombatFeedbackModel.ConsumeHitReaction());
            presenter.LateTick();

            Assert.AreEqual(2, registry.Count);
            var heal = registry.EntryList[0];
            var loss = registry.EntryList[1];
            var healDigits = heal.View.GetComponentsInChildren<SpriteRenderer>();
            var lossDigits = loss.View.GetComponentsInChildren<SpriteRenderer>();
            plus = healDigits[0].sprite;
            Assert.AreEqual(new Color32(112, 255, 161, 255), (Color32)healDigits[0].color);
            Assert.AreSame(atlas.Get("digit_1"), healDigits[1].sprite);
            Assert.AreEqual(new Color32(255, 86, 90, 255), (Color32)lossDigits[0].color);
            Assert.AreSame(atlas.Get("digit_7"), lossDigits[0].sprite);
            Assert.IsFalse(lossDigits[1].enabled);
            Assert.IsTrue(loss.Emphasized);
            Assert.AreEqual(heal.MonsterId, loss.MonsterId);
            Assert.Greater(heal.View.transform.position.y, loss.View.transform.position.y);
            Assert.Greater(loss.View.transform.position.y, loss.AnchorPosition.y);

            var frame = new PerspectiveFrame(loss.AnchorPosition + Vector3.back * 10f + Vector3.left,
                Quaternion.identity, 35f, 16f / 9f, 1080);
            context.ViewRules.SetProjection(frame, context.RunRules.UnitScale, TerrainHeightGrid.Flat);
            presenter.LateTick();
            float healX = frame.Project(heal.View.transform.position).x;
            float lossX = frame.Project(loss.View.transform.position).x;
            factory.Create(11, loss.StartPosition, loss.AnchorPosition, 10, loss.HeadHeight, "mira");
            presenter.LateTick();
            var enemyBounds = registry.EntryList[2].View.ScreenBounds(frame);
            Assert.Less(loss.View.ScreenBounds(frame).xMax, enemyBounds.xMin - 8f);
            Assert.AreEqual(frame.Project(heal.View.transform.position).x - healX,
                frame.Project(loss.View.transform.position).x - lossX, .1f);

            // 가장 최근 피해 숫자를 돌려주고 다른 표시로 다시 사용한다.
            factory.Release(1);
            context.PartyService.Heal(member, 1f);
            presenter.LateTick();
            Assert.AreSame(loss.View, registry.EntryList[2].View);
            Assert.AreSame(plus, lossDigits[0].sprite);
            Assert.IsTrue(lossDigits[1].enabled);
            Assert.AreEqual((Color32)healDigits[0].color, (Color32)lossDigits[0].color);

            context.PartyService.ApplyDamage(member, 3f);
            context.RunModel.SetPhase(RunPhase.Lobby);
            Assert.AreEqual(0, registry.Count);
            context.RunModel.SetPhase(RunPhase.Battle);
            presenter.LateTick();
            Assert.AreEqual(0, registry.Count);
        }
        finally
        {
            Object.DestroyImmediate(parent);
            if (plus != null)
            {
                Object.DestroyImmediate(plus.texture);
                Object.DestroyImmediate(plus);
            }
            for (int digit = 0; digit <= 9; digit++)
            {
                Object.DestroyImmediate(atlas.Get($"digit_{digit}"));
            }
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void N1N2NonzeroDepthAndTerrainSurviveRiseAndPoolReuse(bool hasTerrain)
    {
        var context = new TestRunContext();
        var resources = context.ResourceService;
        var atlas = new SpriteAtlasService(resources);
        var placeholder = new PlaceholderSpriteFactory();
        var parent = new GameObject("N1 numbers");
        var registry = new DamageNumberViewRegistry();
        var pool = new PoolManager();
        var rules = new FeedbackRulesRepository(resources);
        var factory = new DamageNumberViewFactory(pool, placeholder, atlas, rules, registry,
            resources.Load<DamageNumberView>("Prefab/DamageNumberView"), parent.transform);
        var monsters = new MonsterViewFactory(pool, resources, new MonsterViewRegistry(), placeholder, atlas, context.RunRules, new EffectSpriteCache(resources));
        var heights = new int[73 * 73];
        for (var j = 0; j < 73; j++)
        {
            for (var i = 0; i < 73; i++)
            {
                heights[j * 73 + i] = i >= 36 ? 250 : -100;
            }
        }
        var terrain = hasTerrain ? TerrainHeightGrid.FromMillimetres(1, -36, -36, 73, 73, heights) : TerrainHeightGrid.Flat;
        using var presenter = new DamageNumberPresenter(context.RunModel, context.CombatFeedbackModel, rules,
            context.RunRules, factory, registry, monsters, context.ViewRules, terrain, context.PartyModel, context.Stage);
        context.RunModel.SetPhase(RunPhase.Battle);
        context.RunModel.SetPaused(true);
        DamageNumberView previous = null;
        try
        {
            foreach (var floor in new[] {new Vector2(1000,1500),new Vector2(-800,-400)})
            {
                var monster = context.MonsterRepository.MonsterDataList[0];
                context.CombatFeedbackModel.AddMonsterHit(1,12,floor,monster);
                presenter.LateTick();
                var entry = registry.EntryList[0];
                var anchor = IsoProjection.FloorToWorldSnapped(floor,context.RunRules.UnitScale,context.ViewRules.SinTilt, terrain);
                Assert.That(Vector3.Distance(anchor,entry.AnchorPosition),Is.LessThan(1e-5));
                if (hasTerrain)
                {
                    Assert.AreEqual(floor.x > 0 ? .25f : -.1f, anchor.y, .000001f);
                }
                entry.Age = .3f;
                presenter.LateTick();
                var h = monsters.GetHeadHeight(monster)+rules.Rules.DamageNumber.OffsetPx/Const.PixelsPerUnit
                    +DamageNumberMotion.GetRisePx(.3f,rules.Rules.DamageNumber)/Const.PixelsPerUnit;
                Assert.That(Vector3.Distance(anchor+TiltedViewMath.UprightOffset(h,context.ViewRules.TiltDegrees),entry.View.transform.position),Is.LessThan(1e-4));
                // 정지 상태에서 같은 숫자를 다른 Game 뷰 크기·화각으로 그려도 머리 위 픽셀 간격은 유지된다.
                var head = anchor + TiltedViewMath.UprightOffset(monsters.GetHeadHeight(monster), context.ViewRules.TiltDegrees);
                var camera = head + Vector3.back * 10;
                var frames = new[]
                {
                    new PerspectiveFrame(camera, Quaternion.identity, 35, 4f / 3, 1536),
                    new PerspectiveFrame(camera, Quaternion.identity, 25, 16f / 9, 1080)
                };
                foreach (var frame in frames)
                {
                    context.ViewRules.SetProjection(frame, context.RunRules.UnitScale, terrain);
                    presenter.LateTick();
                    var offset = frame.Project(entry.View.transform.position) - frame.Project(head);
                    var expected = rules.Rules.DamageNumber.OffsetPx + DamageNumberMotion.GetRisePx(.3f, rules.Rules.DamageNumber);
                    Assert.AreEqual(expected * frame.Height / 540f, offset.y, .01f);
                    Assert.AreEqual(0f, offset.x, .01f);
                }
                context.ViewRules.Frame = default;
                if(previous != null) Assert.AreSame(previous,entry.View);
                previous=entry.View;
                factory.Release(0);
            }
        }
        finally
        {
            Object.DestroyImmediate(parent);
            // Runtime services use deferred Destroy. EditMode owns these test clones directly.
            var sprites = (Dictionary<string, Sprite>)typeof(SpriteAtlasService).GetField("_spriteDict",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(atlas);
            foreach (var sprite in sprites.Values) Object.DestroyImmediate(sprite);
        }
    }
}
