using System.Linq;
using NUnit.Framework;

// F4 데이터 스키마 — 실제 데이터 읽기, 행동마다 몬스터 하나, 웨이브 네 칸
public class MonsterDataTests
{
    [Test]
    public void FiveMonstersOnePerBehavior()
    {
        var context = new TestRunContext();
        var all = context.MonsterRepository.MonsterDataList;
        var monsters = all.Where(m => m.Boss == null).ToArray();
        CollectionAssert.AreEquivalent(new[] { "boar_chief", "slime_chief", "mushroom_chief", "rock_chief", "meadow_lord" }, all.Where(m => m.Boss != null).Select(m => m.Id));

        CollectionAssert.AreEquivalent(new[] { "slime", "mushroom", "boar", "rock", "puffer" }, monsters.Select(m => m.Id).ToArray());
        CollectionAssert.AreEquivalent(
            new[] { MonsterBehavior.Contact, MonsterBehavior.Projectile, MonsterBehavior.Charge, MonsterBehavior.Armored, MonsterBehavior.Bomb },
            monsters.Select(m => m.Behavior).ToArray());
        Assert.AreEqual(1f, context.MonsterRepository.Get("slime").Contact.Interval);
        Assert.AreEqual(1.8f, context.MonsterRepository.Get("rock").Contact.Interval);
        Assert.AreEqual(252f, context.MonsterRepository.Get("mushroom").Projectile.Range);
        Assert.AreEqual("#f2d3ff", context.MonsterRepository.Get("mushroom").Projectile.ShotColor);
        Assert.AreEqual(15, context.MonsterRepository.Get("boar").Charge.RallyMax);
        Assert.AreEqual(6, context.MonsterRepository.Get("puffer").Bomb.GroupSize);
        Assert.AreEqual(7f, context.MonsterRepository.Get("puffer").Bomb.SteerRate);
        // 중장갑이 가장 크다(AC18 구별)
        Assert.AreEqual(monsters.Max(m => m.Radius), context.MonsterRepository.Get("rock").Radius);
    }

    [Test]
    public void RegionBossOnlyInRegionBossStage()
    {
        var c = new TestRunContext();
        var repository = c.MonsterRepository;
        var sprites = repository.MonsterDataList.Where(m => m.Boss == null).Select(m => m.Sprite).ToArray();
        var motion = new DQMotionLibrary(c.ResourceService, new SpriteAtlasService(c.ResourceService));
        foreach (var boss in repository.MonsterDataList.Where(m => m.Boss != null))
        {
            CollectionAssert.Contains(sprites, boss.Sprite);
            var actor = motion.Get(boss.Sprite);
            foreach (FacingDirection direction in System.Enum.GetValues(typeof(FacingDirection)))
                Assert.IsNotNull(actor.Clip(actor.PhaseAction(MonsterPhase.Windup), direction), $"{boss.Id}/{direction}");
        }
        foreach (var stage in new RegionRepository(c.ResourceService).Get(c.Stage.region).stages
                     .Select(new StageRepository(c.ResourceService).Get))
        foreach (var entry in stage.zones.SelectMany(z => z.waves).SelectMany(w => w.enemies))
        {
            if (repository.Get(entry.monster).Boss != null)
                Assert.AreEqual(stage.bossKind == "regionBoss", entry.monster == "meadow_lord", stage.id);
        }
    }

    [Test]
    public void WavesHaveSpawnFields()
    {
        var context = new TestRunContext();
        foreach (var zone in context.Stage.zones)
        {
            Assert.IsNotEmpty(zone.waves, zone.id);
            foreach (var wave in zone.waves)
            {
                Assert.IsNotEmpty(wave.enemies, zone.id);
                foreach (var entry in wave.enemies)
                {
                    Assert.IsNotNull(context.MonsterRepository.Get(entry.monster), entry.monster);
                    Assert.Greater(entry.count, 0, zone.id);
                    Assert.Greater(entry.hpScale, 0f, zone.id);
                    Assert.Greater(entry.damageScale, 0f, zone.id);
                    CollectionAssert.Contains(new[] { "left", "right", "both", "threeSides", "bottom" }, entry.side);
                }
            }
        }
    }

    [Test]
    public void SpawnRulesLoad()
    {
        var rules = new TestRunContext().MonsterRepository.SpawnRules;
        Assert.AreEqual(1f, rules.InitialAttackDelay);
        Assert.AreEqual(0.6f, rules.EntryInterval);
        Assert.AreEqual(0.8f, rules.EntryDepthMargin);
    }
}
