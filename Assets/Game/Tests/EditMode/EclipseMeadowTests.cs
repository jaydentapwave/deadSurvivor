using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class EclipseMeadowTests
{
    private const string Folder = "Assets/Game/03.Resources/Art/AIGenerated/EclipseWind/";

    [Test]
    public void WindWrapsWithTheHubFixedAndTwoSeparatedGrassMeshes()
    {
        var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "EclipseMeadow.prefab"));
        try
        {
            var wind = root.GetComponent<EclipseMeadowWind>();
            var axle = wind.Rotor.localPosition;
            wind.Sample(0f);
            var initial = wind.Rotor.localRotation;
            wind.Sample(3f);
            Assert.That(Quaternion.Angle(initial, wind.Rotor.localRotation), Is.GreaterThan(60f));
            Assert.That(wind.Rotor.localPosition, Is.EqualTo(axle));
            var block = new MaterialPropertyBlock();
            Assert.That(wind.WindLayers.Length, Is.EqualTo(4));
            foreach (var layer in wind.WindLayers)
            {
                layer.GetPropertyBlock(block);
                Assert.That(block.GetVector("_Wind").x, Is.EqualTo(Mathf.PI / 2).Within(.001f));
                Assert.That(ShaderUtil.ShaderHasError(layer.sharedMaterial.shader), Is.False);
            }
            var far = root.transform.Find("Reeds").GetComponent<MeshFilter>().sharedMesh;
            var near = root.transform.Find("Poppies").GetComponent<MeshFilter>().sharedMesh;
            Assert.That(far.uv.Min(v => v.y), Is.GreaterThan(near.uv.Max(v => v.y)));
            Assert.That(far.vertexCount, Is.GreaterThan(4));
            Assert.That(near.vertexCount, Is.GreaterThan(4));
            wind.Sample(12f);
            Assert.That(Quaternion.Angle(initial, wind.Rotor.localRotation), Is.LessThan(.01f));
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public IEnumerator WindPreviewMovesAndCanBePausedInPlayMode()
    {
        if (!Application.isBatchMode)
        {
            Assert.Ignore("전용 배치 세션에서만 시안 씬을 엽니다.");
        }
        EditorSceneManager.OpenScene("Assets/Game/01.Scene/Lookdev_EclipseWind.unity");
        yield return new EnterPlayMode();
        var wind = GameObject.Find("EclipseMeadow").GetComponent<EclipseMeadowWind>();
        var actors = GameObject.Find("Idle Party").GetComponentsInChildren<MemberMotionPreview>();
        var start = wind.Rotor.localRotation;
        yield return null;
        yield return null;
        var moved = wind.Rotor.localRotation;
        wind.Paused = true;
        yield return null;
        yield return null;
        var paused = wind.Rotor.localRotation;
        var distinct = actors.Select(a => a.Layers.GetComponent<SpriteRenderer>().sprite.texture).Distinct().Count();
        var armed = actors.Count(a => a.Layers.Weapon.enabled && a.Layers.Weapon.sprite != null);
        Assert.That(moved, Is.Not.EqualTo(start));
        Assert.That(paused, Is.EqualTo(moved));
        Assert.That(distinct, Is.EqualTo(4));
        Assert.That(armed, Is.EqualTo(4));
        yield return new ExitPlayMode();
    }
}
