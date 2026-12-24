using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class EclipsePartyTests
{
    private const string Folder = "Assets/Game/03.Resources/Art/AIGenerated/EclipseParty/";

    [TestCase("lena", "LenaActions", 6)]
    [TestCase("mira", "MiraActions", 6)]
    [TestCase("bolt", "BoltActions", 4)]
    public void EquippedPosesTrackTheCharacterClockAndHideWhenEmpty(string id, string name, int hitIndex)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".prefab");
        var go = Object.Instantiate(prefab);
        try
        {
            var preview = go.GetComponent<MemberMotionPreview>();
            var set = preview.Motions;
            Assert.IsTrue(set.IsReady);
            Assert.AreEqual(4, set.Idle.Frames.Length);
            Assert.AreEqual(8, set.Walk.Frames.Length);
            Assert.AreEqual(8, set.Attack.Frames.Length);
            Assert.AreEqual(hitIndex, set.ImpactIndex);
            var layers = preview.Layers;
            var weapon = layers.Weapon;
            var overlay = layers.transform.Find("Foreground").GetComponent<SpriteRenderer>();
            Assert.AreSame(set.DefaultWeapon, weapon.sprite);
            var swap = AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}{id}/{id}_gear_1.png");
            Assert.IsNotNull(swap);
            Assert.AreEqual(weapon.sprite.pivot, swap.pivot);
            weapon.sprite = swap;
            foreach (var clip in new[] { set.Idle, set.Walk, set.Attack })
            {
                foreach (var frame in clip.Frames)
                {
                    layers.Show(frame, true);
                    Assert.AreSame(swap, weapon.sprite);
                    Assert.AreEqual(new Vector2(-frame.GripPixels.x, frame.GripPixels.y) / 220f,
                        (Vector2)weapon.transform.parent.localPosition);
                    Assert.AreEqual(frame.Foreground != null, overlay.enabled);
                }
            }
            var data = JsonUtility.FromJson<CharacterData>(Resources.Load<TextAsset>("Data/Character/" + id).text);
            var clock = new MemberAttackMotion();
            clock.Start(data.Motion, new SpriteFacing(FacingDirection.Right, false), .6f);
            Assert.IsFalse(clock.Advance(clock.HitSeconds - .005f));
            Assert.AreNotSame(set.Impact, set.Sample(false, 0, clock));
            Assert.IsTrue(clock.Advance(.005f));
            Assert.AreSame(set.Impact, set.Sample(true, .2f, clock));
            layers.Show(set.Impact, false);
            Assert.IsTrue(overlay.enabled);
            weapon.sprite = null;
            layers.Show(set.Impact, false);
            Assert.IsFalse(overlay.enabled);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }
}
