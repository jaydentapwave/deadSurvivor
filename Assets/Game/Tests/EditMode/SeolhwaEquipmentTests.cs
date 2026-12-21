using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class SeolhwaEquipmentTests
{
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
}
