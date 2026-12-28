using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class SeolhwaEquipmentTests
{
    [Test]
    public void AllMembersDisplayTheSameTwentyWeaponsAndCanGoUnarmed()
    {
        var resources = new ResourceService();
        using var library = new H1SpriteLibrary(resources);
        var items = new ItemRepository(resources, true);
        var root = new GameObject("Weapon display");
        try
        {
            var view = CreateMember(root, library.Seolhwa);
            var equipment = new SeolhwaEquipment(view, library.Seolhwa);
            foreach (string id in new[] { "bruno", "lena", "mira", "bolt" })
            {
                var art = library.Get(id).Motions;
                equipment.Bind(art);
                var state = new MemberCombatState();
                int count = 0;
                foreach (var item in items.ItemDataList)
                {
                    if (item.Mode == ItemMode.Passive) continue;
                    state.AutoWeapons.Add(new BattleItemSlot(item));
                    equipment.Equip(state, true);
                    Assert.IsNotNull(view.WeaponRenderer.sprite, id + "/" + item.Id);
                    Assert.AreSame(library.Seolhwa.Weapon(item.Id), view.WeaponRenderer.sprite);
                    state.AutoWeapons.Clear();
                    count++;
                }
                Assert.AreEqual(20, count);
                equipment.Equip(state, true);
                Assert.IsNull(view.WeaponRenderer.sprite);
            }
        }
        finally { Object.DestroyImmediate(root); }
    }

    [Test]
    public void StagePortraitAndWeaponClipsKeepTheBrunoContract()
    {
        var resources = new ResourceService();
        using var library = new H1SpriteLibrary(resources);
        var art = library.Seolhwa;
        var bruno = resources.LoadJson<CharacterData>("Data/Character/bruno");
        Assert.AreEqual("sword", bruno.StartItem);
        Assert.AreSame(art.Portrait, library.Get("bruno").Portrait);
        Assert.AreNotSame(art.Portrait, library.Get("lena").Portrait);
        Assert.AreNotSame(art.Motions("spear"), art.Motions("sword"));
        foreach (var id in new[] { "sword", "axe", "greatsword", "mace", "spear" })
        {
            var set = art.Motions(id);
            Assert.IsTrue(set.IsReady);
            Assert.AreEqual("seolhwa_" + id, art.Weapon(id).name);
            var attack = new MemberAttackMotion();
            attack.Start(bruno.Motion, new SpriteFacing(FacingDirection.Right, false), .3f);
            Assert.AreNotSame(set.Impact, set.Sample(false, 0f, attack));
            Assert.IsTrue(attack.Advance(attack.HitSeconds));
            Assert.AreSame(set.Impact, set.Sample(false, 0f, attack));
            Assert.IsNotNull(set.Impact.Foreground);
            Assert.AreEqual(new Vector2(100, 20), set.Impact.Body.pivot);
            Assert.AreEqual(new Vector2(68, 8), set.Impact.Foreground.pivot);
        }
    }

    [Test]
    public void RealSlotsChangeLayersWithoutChangingCombatOrDuplicatingRenderers()
    {
        var resources = new ResourceService();
        using var art = new SeolhwaMotionLibrary(resources);
        var root = new GameObject("Test member");
        try
        {
            var view = CreateMember(root, art);
            var equipment = new SeolhwaEquipment(view, art);
            var state = new MemberCombatState();
            var primary = new BattleItemSlot(resources.LoadJson<ItemData>("Data/Item/sword"));
            var secondary = new BattleItemSlot(resources.LoadJson<ItemData>("Data/Lab/Item/spear"));
            state.SkillSlotList.Add(primary);
            state.SkillSlotList.Add(secondary);
            equipment.Equip(state);
            equipment.Show(0f, 0f);
            var weapon = view.WeaponRenderer;
            var support = view.BodyRenderer.transform.Find("SupportWeapon").GetComponent<SpriteRenderer>();
            Assert.AreSame(art.Weapon("sword"), weapon.sprite);
            Assert.AreSame(art.Weapon("spear"), support.sprite);
            var resting = support.transform.localPosition;
            secondary.SkillHitCount++;
            equipment.Show(0f, .016f);
            Assert.AreNotEqual(resting, support.transform.localPosition);
            Assert.AreEqual(1, secondary.SkillHitCount);
            Assert.AreSame(primary, state.SkillSlotList[0]);
            state.SkillSlotList.RemoveAt(0);
            equipment.Equip(state);
            equipment.Show(0f, .016f);
            Assert.IsFalse(support.enabled);
            Assert.AreSame(weapon, view.WeaponRenderer);
            Assert.AreSame(art.Weapon("spear"), weapon.sprite);
            view.ApplyDQHit(new DQHitRecord(1, 1, new SpriteFacing(FacingDirection.Right, true)));
            Assert.AreSame(art.Motions("spear").Impact.Body, view.BodyRenderer.sprite);
            Assert.Less(weapon.transform.parent.localPosition.x, 0);
            view.UpdateView(Vector3.zero, 0f, false, .1f);
            Assert.IsFalse(weapon.enabled);
            view.UpdateView(Vector3.zero, 1f, true, 0f);
            Assert.IsTrue(weapon.enabled);
            equipment.Reset();
            Assert.IsFalse(support.enabled);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static MemberView CreateMember(GameObject root, SeolhwaMotionLibrary art)
    {
        var view = root.AddComponent<MemberView>();
        var serialized = new SerializedObject(view);
        foreach (var name in new[] { "bodyRenderer", "flashRenderer", "hpBackRenderer", "hpFillRenderer" })
        {
            var child = new GameObject(name);
            child.transform.SetParent(root.transform, false);
            serialized.FindProperty(name).objectReferenceValue = child.AddComponent<SpriteRenderer>();
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var rest = art.Motions("sword").Idle.Frames[0].Body;
        view.InitializeDirections(new[] { rest, rest, rest, rest, rest });
        return view;
    }

    [Test]
    public void FloatingWeaponsFollowOnlyTheirOwnReleaseAndReuseLayers()
    {
        var resources = new ResourceService();
        using var art = new SeolhwaMotionLibrary(resources);
        var root = new GameObject("Floating test");
        try
        {
            var view = CreateMember(root, art);
            var equipment = new SeolhwaEquipment(view, art);
            var state = new MemberCombatState();
            var sword = new BattleItemSlot(resources.LoadJson<ItemData>("Data/Item/sword"));
            var greatsword = new BattleItemSlot(resources.LoadJson<ItemData>("Data/Lab/Item/greatsword"));
            var spear = new BattleItemSlot(resources.LoadJson<ItemData>("Data/Lab/Item/spear"));
            state.AutoWeapons.AddRange(new[] { sword, greatsword, spear });
            equipment.Equip(state, true);
            equipment.Show(0, 0);
            SpriteRenderer Part(string name) => view.BodyRenderer.transform.Find(name).GetComponent<SpriteRenderer>();
            var blade = Part("FloatingWeapon0");
            var lance = Part("FloatingWeapon1");
            Assert.AreSame(art.Weapon("sword"), view.WeaponRenderer.sprite);
            Assert.AreSame(art.Weapon("greatsword"), blade.sprite);
            Assert.AreSame(art.Weapon("spear"), lance.sprite);
            var idle = lance.transform.localPosition;
            var other = blade.transform.localPosition;
            spear.Basic = resources.LoadJson<CharacterData>("Data/Character/bruno").BasicAttack;
            spear.FiredSeconds = .15f;
            equipment.Show(0, 0);
            Assert.Greater(lance.transform.localPosition.x, 1f);
            Assert.AreEqual(other, blade.transform.localPosition);
            spear.ReleaseOffset = Vector2.down;
            equipment.Show(0, 0);
            Assert.Less(lance.transform.up.y, -.8f);
            var tip = (Vector2)(lance.transform.localPosition + lance.transform.up * 1.06f);
            Assert.Less((tip - Vector2.down).magnitude, .001f);
            spear.ReleaseOffset = Vector2.right;
            equipment.Show(0, 0);
            Assert.Greater(lance.transform.up.x, .8f);
            tip = (Vector2)(lance.transform.localPosition + lance.transform.up * 1.06f);
            Assert.Less((tip - Vector2.right).magnitude, .001f);
            Assert.IsTrue(Part("WeaponEcho1").enabled);
            Assert.IsFalse(Part("WeaponEcho0").enabled);
            greatsword.FiredSeconds = .15f;
            equipment.Show(0, 0);
            Assert.AreNotEqual(lance.transform.localRotation, blade.transform.localRotation);
            equipment.Equip(state, false);
            equipment.Show(0, 0);
            Assert.IsFalse(lance.enabled || blade.enabled || Part("WeaponEcho1").enabled);
            Assert.AreEqual(.15f, spear.FiredSeconds);
            equipment.Equip(state, true);
            spear.FiredSeconds = greatsword.FiredSeconds = 0;
            equipment.Show(0, 0);
            Assert.AreSame(lance, Part("FloatingWeapon1"));
            Assert.AreEqual(idle, lance.transform.localPosition);
            view.UpdateView(Vector3.zero, 0f, false, .1f);
            equipment.Show(0, 0);
            Assert.IsFalse(lance.enabled || blade.enabled);
            view.UpdateView(Vector3.zero, 1f, true, 0f);
            state.AutoWeapons.RemoveRange(0, 2);
            equipment.Equip(state, true);
            equipment.Show(0, 0);
            Assert.AreSame(art.Weapon("spear"), view.WeaponRenderer.sprite);
            Assert.IsFalse(lance.enabled || blade.enabled);
            equipment.Equip(state, false);
            Assert.AreSame(art.Weapon("sword"), view.WeaponRenderer.sprite);
            equipment.Reset();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
