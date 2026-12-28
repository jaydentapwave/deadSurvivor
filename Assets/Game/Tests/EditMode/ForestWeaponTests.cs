using System.Linq;
using NUnit.Framework;
using UnityEngine;

internal sealed class ForestWeaponTests : ClasslessFixture
{
    [TestCase(1f, 0f, 250f)]
    [TestCase(-1f, .4f, 90f)]
    [TestCase(0f, -1f, 170f)]
    public void MuzzleCorrectionKeepsMovingForwardAndEndsAtContact(float x, float y, float range)
    {
        var step = new Vector2(x, y * .38f) * .007f;
        const float speed = 440;
        var previous = Vector2.zero;
        for (int i = 0; i <= 30; i++)
        {
            float distance = range * i / 30;
            var point = step * distance + SkillWeaponFx.ForestLaunchOffset(step, speed,
                distance / speed, range - distance, .62f, .25f);
            if (i > 0)
            {
                Assert.Greater(Vector2.Dot(point - previous, step), 0f);
            }
            previous = point;
        }
        Assert.Less((previous - step * range).magnitude, .0001f);
    }

    [TestCase("shortbow", -1f, .15f, 290f, false)]
    [TestCase("shortbow", 1f, -.32f, 200f, true)]
    [TestCase("longbow", .1f, .44f, 130f, false)]
    [TestCase("crossbow", -1f, -.1f, 55f, false)]
    [TestCase("repeater", 0f, -.38f, 155f, true)]
    public void ArrowPointsAlongFlightAndStaysOnCourseAfterPiercing(string id, float x, float y, float range, bool skill)
    {
        Vector2 step = new Vector2(x, y) * .007f;
        Vector2 Point(float distance, out Vector2 facing) => step * distance +
            SkillWeaponFx.ArrowOffset(id, step, distance, range, .62f, skill, skill ? .12f : 0, out facing);
        for (int i = 1; i < 30; i++)
        {
            float distance = range * i / 30;
            Point(distance, out var facing);
            Vector2 motion = Point(distance + 1, out _) - Point(distance - 1, out _);
            Assert.Greater(Vector2.Dot(motion, step), 0);
            Assert.Greater(Vector2.Dot(facing, motion.normalized), .9999f);
        }
        Assert.AreEqual(step * range, Point(range, out _));
        Assert.AreEqual(step * (range + 10), Point(range + 10, out _));
    }

    [Test]
    public void FlightClockFollowsSubframesAndFreezesOnPause()
    {
        Start();
        c.RunService.AdvanceFrame(c.RunRules.SimStep * .5f);
        Assert.AreEqual(.5f, c.RunService.StepFraction, .0001f);
        c.RunService.TogglePause();
        c.RunService.AdvanceFrame(.12f);
        Assert.AreEqual(.5f, c.RunService.StepFraction, .0001f);
        c.RunService.TogglePause();
        c.RunService.AdvanceFrame(c.RunRules.SimStep * .75f);
        Assert.AreEqual(.25f, c.RunService.StepFraction, .0001f);
    }

    [TestCase(1), TestCase(-1)]
    public void OnlyReleasedSlotSwingsAndUnequipHidesExtraRenderers(int side)
    {
        using var atlas = new SpriteAtlasService(new ResourceService());
        atlas.LoadForest();
        var state = new MemberCombatState();
        foreach (var id in new[] { "sword", "shortbow", "greatsword" })
        {
            var item = c.ItemRepository.Get(id);
            state.AutoWeapons.Add(new BattleItemSlot(item)
            {
                Basic = c.ItemRepository.BasicAttack(c.CharacterRepository.Get("bruno"), item)
            });
        }
        state.HeldWeaponIndex = 1;
        var body = new GameObject("multi slot");
        var view = new ViewRulesData();
        var frame = new PerspectiveFrame(Vector3.back * 10, Quaternion.identity, 20, 16f / 9f, 540);
        view.SetProjection(frame, c.RunRules.UnitScale, TerrainHeightGrid.Flat);
        try
        {
            var rack = new ForestWeaponRack(body.AddComponent<SpriteRenderer>(), atlas);
            rack.Show(state, Vector2.zero, view, side < 0, 0);
            var first = body.transform.GetChild(0);
            var blade = body.transform.GetChild(2);
            var idle = first.position;
            Assert.AreSame(atlas.Get(state.AutoWeapons[1].Item.Icon), first.GetComponent<SpriteRenderer>().sprite);
            var slot = state.AutoWeapons[2];
            slot.ReleaseOffset = Vector2.right * (160 * side);
            slot.AttackCount++;
            rack.Show(state, Vector2.zero, view, side < 0, 0);
            Assert.AreEqual(idle, first.position);
            var sprite = blade.GetComponent<SpriteRenderer>().sprite;
            Vector2 tip = ForestWeaponRack.Anchor(slot.Item.Id, sprite.rect.size);
            tip.y = sprite.rect.height - tip.y;
            var point = blade.TransformPoint((tip - sprite.pivot) / sprite.pixelsPerUnit);
            var foot = IsoProjection.FloorToWorldSnapped(slot.ReleaseOffset, view.WorldScale, view.SinTilt, view.VisualTerrain);
            var contact = foot + TiltedViewMath.UprightOffset(20f / Const.PixelsPerUnit, view.TiltDegrees);
            Assert.Less(Vector2.Distance(frame.Project(contact), frame.Project(point)), 1f);
            rack.Show(state, Vector2.zero, view, side < 0, .04f);
            Assert.Less(Vector3.Distance(point, blade.TransformPoint((tip - sprite.pivot) / sprite.pixelsPerUnit)), .001f);
            state.AutoWeapons.RemoveAt(2);
            rack.Show(state, Vector2.zero, view, side < 0, .05f);
            Assert.IsFalse(blade.GetComponent<SpriteRenderer>().enabled);
        }
        finally
        {
            Object.DestroyImmediate(body);
        }
    }

    [TestCase("sword"), TestCase("axe"), TestCase("greatsword"), TestCase("spear"), TestCase("mace")]
    [TestCase("shortbow"), TestCase("longbow"), TestCase("crossbow"), TestCase("repeater"), TestCase("throwingknife")]
    [TestCase("firestaff"), TestCase("starorb"), TestCase("wand"), TestCase("meteorstaff"), TestCase("stormtome")]
    [TestCase("relic"), TestCase("censer"), TestCase("chalice"), TestCase("harp"), TestCase("lighthammer")]
    public void BasicWeaponUsesActualContactAndClearsAfterBattle(string id)
    {
        var save = c.Progress.Snapshot();
        var hero = save.heroes.Single(h => h.characterId == "bruno");
        hero.items[0].itemId = id;
        Assert.AreEqual(SaveResult.Saved, c.ProgressService.Commit(save));
        Start();
        var state = c.CombatModel.MemberStateList[0];
        var slot = state.AutoWeapons.Single();
        Assert.AreEqual(id, slot.Item.Id);
        var owner = c.PartyModel.MemberList[0];
        bool heal = slot.Basic.Mode == "heal";
        owner.Hp = owner.MaxHp * .25f;
        float hp = owner.Hp;
        var enemy = c.AddMonster(883, owner.Position + Vector2.right * 118, 3000);
        foreach (var member in c.CombatModel.MemberStateList)
        {
            foreach (var weapon in member.AutoWeapons)
            {
                weapon.SkillCooldown = 30;
                if (weapon != slot)
                {
                    weapon.AttackCooldown = 30;
                }
            }
        }
        using var atlas = new SpriteAtlasService(new ResourceService());
        atlas.LoadForest();
        using var canvas = new SkillFxCanvas(Resources.Load<Material>("Art/H1/H1Sprite"));
        var frame = new PerspectiveFrame(Vector3.back * 10, Quaternion.identity, 20, 16f / 9f, 540);
        var view = new ViewRulesData();
        view.SetProjection(frame, c.RunRules.UnitScale, TerrainHeightGrid.Flat);
        var body = new GameObject("test caster");
        try
        {
            var rack = new ForestWeaponRack(body.AddComponent<SpriteRenderer>(), atlas);
            rack.Show(state, owner.Position, view, false, 0);
            var weapon = body.transform.GetChild(0).GetComponent<SpriteRenderer>();
            Assert.IsTrue(weapon.enabled && weapon.sprite != null);
            Assert.Greater(weapon.transform.localPosition.y, 1.3f);
            var mesh = GameObject.Find("Skill effects").GetComponent<MeshFilter>().sharedMesh;
            SkillCue contact = null;
            for (int i = 1; i <= 65 && contact == null; i++)
            {
                c.CombatService.Step(1f / 30);
                rack.Show(state, owner.Position, view, false, i / 30f);
                foreach (var shot in c.CombatModel.ProjectileList.Where(s => s.Action?.Weapon == slot))
                {
                    canvas.Begin(frame);
                    SkillWeaponFx.ForestFlight(canvas, shot, Vector2.zero, Vector2.right, Vector2.right, .5f);
                    canvas.End();
                    Assert.Greater(mesh.vertexCount, 0);
                }
                contact = c.CombatModel.SkillCues.FirstOrDefault(q => q.IsBasicWeapon && q.Id == id);
            }
            Assert.IsNotNull(contact);
            Assert.AreEqual(heal ? SkillCueKind.Heal : SkillCueKind.Impact, contact.Kind);
            if (heal)
            {
                Assert.Greater(owner.Hp, hp);
                Assert.AreEqual(3000f, enemy.Hp);
                Assert.AreSame(owner, contact.Member);
            }
            else
            {
                Assert.Less(enemy.Hp, 3000);
                Assert.AreEqual(enemy.Position, contact.To);
            }
            canvas.Begin(frame);
            SkillWeaponFx.ForestContact(canvas, contact, Vector2.zero, Vector2.up * .2f, Vector2.left);
            canvas.End();
            Assert.Greater(mesh.vertexCount, 0);
            Assert.IsTrue(SkillSoundPresenter.TryGetSound(contact, out _, out _, out _, out _));
            rack.Show(null, default, view, false, 1);
            Assert.IsFalse(weapon.enabled);
            c.CombatService.PrepareWave();
            Assert.IsEmpty(c.CombatModel.SkillCues);
        }
        finally
        {
            Object.DestroyImmediate(body);
        }
    }
}
