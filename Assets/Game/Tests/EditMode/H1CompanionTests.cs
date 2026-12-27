using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class H1CompanionTests
{
    [TestCase("lena", "shortbow", "longbow", "crossbow", "repeater", "throwingknife")]
    [TestCase("mira", "firestaff", "meteorstaff", "wand", "starorb", "stormtome")]
    [TestCase("bolt", "relic", "lighthammer", "censer", "chalice", "harp")]
    public void EachLoadoutUsesTheOriginalAttackClock(string id, params string[] weapons)
    {
        var resources = new ResourceService();
        using var library = new H1SpriteLibrary(resources);
        var clips = library.Get(id);
        var art = clips.Motions;
        var member = resources.LoadJson<CharacterData>("Data/Character/" + id);
        Assert.AreEqual(weapons[0], member.StartItem);
        Assert.AreSame(art.Weapon(member.StartItem), art.Motions(null).DefaultWeapon);
        Assert.AreEqual("h1_" + id + "_face", clips.Portrait.name);
        Assert.AreSame(library.Seolhwa.Weapon("sword"), art.Weapon("sword"));
        Assert.IsNull(art.Weapon("unknown"));
        foreach (var weapon in weapons)
        {
            var set = art.Motions(weapon);
            Assert.AreEqual("h1_" + id + "_" + weapon, art.Weapon(weapon).name);
            Assert.IsTrue(set.IsReady);
            Assert.AreEqual(8, set.Idle.Frames.Length);
            Assert.AreEqual(12, set.Walk.Frames.Length);
            Assert.AreEqual(16, set.Attack.Frames.Length);
            Assert.AreEqual(8, set.ImpactIndex);
            var attack = new MemberAttackMotion();
            attack.Start(member.Motion, new SpriteFacing(FacingDirection.Right, false), .3f);
            Assert.AreNotSame(set.Impact, set.Sample(false, 0f, attack));
            Assert.IsTrue(attack.Advance(attack.HitSeconds));
            Assert.AreSame(set.Impact, set.Sample(false, 0f, attack));
            foreach (var clip in new[] { set.Idle, set.Walk, set.Attack })
            {
                foreach (var pose in clip.Frames)
                {
                    Assert.AreEqual(new Vector2(100, 20), pose.Body.pivot);
                    Assert.AreEqual(new Vector2(68, 8), pose.Foreground.pivot);
                    Assert.Greater(pose.GripPixels.x, 0);
                    Assert.Greater(pose.GripPixels.y, 0);
                }
            }
        }
        if (id == "lena")
        {
            Assert.AreSame(art.Motions("shortbow"), art.Motions("longbow"));
            Assert.AreNotSame(art.Motions("shortbow"), art.Motions("crossbow"));
            Assert.AreSame(art.Motions("crossbow"), art.Motions("throwingknife"));
        }
    }

    [Test]
    public void SwappingPartyOrderReusesOneWeaponAndClearsThePreviousSupport()
    {
        var resources = new ResourceService();
        using var library = new H1SpriteLibrary(resources);
        var root = new GameObject("Reused member");
        try
        {
            var view = root.AddComponent<MemberView>();
            var serialized = new SerializedObject(view);
            foreach (var field in new[] { "bodyRenderer", "flashRenderer", "hpBackRenderer", "hpFillRenderer" })
            {
                var child = new GameObject(field);
                child.transform.SetParent(root.transform, false);
                serialized.FindProperty(field).objectReferenceValue = child.AddComponent<SpriteRenderer>();
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var rest = library.Get("lena").Rest;
            view.InitializeDirections(new[] { rest, rest, rest, rest, rest });
            using var atlas = new SpriteAtlasService(resources);
            var state = new MemberCombatState();
            var equipment = new SeolhwaEquipment(view, library.Get("lena").Motions);
            state.SkillSlotList.Add(new BattleItemSlot(resources.LoadJson<ItemData>("Data/Item/shortbow")));
            state.SkillSlotList.Add(new BattleItemSlot(resources.LoadJson<ItemData>("Data/Item/crossbow")));
            equipment.Equip(state);
            equipment.Show(0f, 0f);
            var weapon = view.WeaponRenderer;
            var support = view.BodyRenderer.transform.Find("SupportWeapon").GetComponent<SpriteRenderer>();
            Assert.IsTrue(support.enabled);
            Assert.AreEqual("h1_lena_crossbow", support.sprite.name);
            state.SkillSlotList.RemoveAt(0);
            equipment.Equip(state);
            Assert.AreEqual("h1_lena_crossbow", weapon.sprite.name);
            Assert.AreEqual("h1_lena_body_36", view.BodySpriteName);

            state.SkillSlotList.Clear();
            foreach (var id in new[] { "mira", "bolt", "lena" })
            {
                var art = library.Get(id).Motions;
                view.InitializeDQ(atlas.DQ.Get(id), null);
                view.InitializeH1(library.Get(id), library.Material);
                equipment.Bind(art);
                equipment.Equip(state);
                equipment.Show(0f, 0f);
                Assert.IsFalse(support.enabled);
                Assert.IsNull(support.sprite);
                Assert.AreSame(weapon, view.WeaponRenderer);
                Assert.AreSame(art.Motions(null).DefaultWeapon, weapon.sprite);
                view.ApplyDQHit(new DQHitRecord(1, 1, new SpriteFacing(FacingDirection.Right, true)));
                Assert.AreSame(art.Motions(null).Impact.Body, view.BodyRenderer.sprite);
                Assert.Less(weapon.transform.parent.localPosition.x, 0);
                view.UpdateView(Vector3.zero, 0f, false, .1f);
                Assert.IsFalse(weapon.enabled);
                Assert.AreEqual("h1_" + id + "_down", view.BodySpriteName);
                view.ApplyAnimation(false, 0f, new MemberAttackMotion());
                Assert.AreSame(art.DownedBody, view.BodyRenderer.sprite);
                Assert.AreNotSame(art.Motions(null).Idle.Frames[0].Body, view.BodyRenderer.sprite);
                view.UpdateView(Vector3.zero, 1f, true, 0f);
                Assert.AreSame(art.Motions(null).Idle.Frames[0].Body, view.BodyRenderer.sprite);
                Assert.IsTrue(weapon.enabled);
            }
            Assert.AreEqual(1, root.GetComponentsInChildren<MemberMotionLayers>().Length);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
