using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class BrunoActionTests
{
    private const string Folder = "Assets/Game/03.Resources/Art/AIGenerated/BrunoLayeredAction/";

    [Test]
    public void RealRunAndAttackKeepTheSameSwappedWeapon()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "BrunoActions.prefab");
        var go = Object.Instantiate(prefab);
        try
        {
            var preview = go.GetComponent<MemberMotionPreview>();
            var set = preview.Motions;
            Assert.IsTrue(set.IsReady);
            var attack = new MemberAttackMotion();
            var axe = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/03.Resources/Art/AIGenerated/BrunoLayeredIdle/bruno_layer_axe.png");
            Assert.IsNotNull(axe);
            var weapon = preview.Layers.Weapon;
            weapon.sprite = axe;
            var body = preview.Layers.GetComponent<SpriteRenderer>();
            var hand = body.transform.Find("Foreground").GetComponent<SpriteRenderer>();
            Assert.AreSame(set.Walk.Frames[0], set.Sample(true, .48f, attack));
            for (var i = 0; i < 8; i++)
            {
                var pose = set.Sample(true, i * .06f, attack);
                Assert.AreSame(set.Walk.Frames[i], pose);
                preview.Layers.Show(pose, false);
                Assert.AreSame(axe, weapon.sprite);
                Assert.IsFalse(hand.enabled);
                Assert.AreEqual(pose.GripPixels / 220, (Vector2)weapon.transform.parent.localPosition);
            }
            var character = Resources.Load<TextAsset>("Data/Character/bruno");
            var data = JsonUtility.FromJson<CharacterData>(character.text);
            attack.Start(data.Motion, new SpriteFacing(FacingDirection.Right, false), .6f);
            Assert.That(attack.HitSeconds, Is.EqualTo(.2f).Within(.00001f));
            var starts = new[] { 0f, .05f, .10f, .15f, .20f, .30f, .40f, .50f };
            for (var i = 0; i < starts.Length; i++)
            {
                var hit = attack.Advance(starts[i] + .001f - attack.Elapsed);
                Assert.AreEqual(i == 4, hit);
                var pose = set.Sample(true, 0, attack);
                Assert.AreSame(set.Attack.Frames[i], pose);
                preview.Layers.Show(pose, true);
                Assert.AreSame(axe, weapon.sprite);
                Assert.AreEqual(i >= 3 && i <= 6, hand.enabled);
                Assert.AreEqual(hand.enabled, weapon.sortingOrder > body.sortingOrder);
                Assert.AreEqual(pose.Foreground, hand.sprite);
                Assert.IsTrue(body.flipX);
            }
            attack.Advance(.1f);
            Assert.AreSame(set.Idle.Frames[0], set.Sample(false, 0, attack));
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }
}
