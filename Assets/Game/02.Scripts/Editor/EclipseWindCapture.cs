using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class EclipseWindCapture
{
    private const string Dest = "output/verification/eclipse-wind-1217/";
    public static void Render()
    {
        Capture(false);
        Capture(true);
    }

    private static void Capture(bool full)
    {
        if (!Application.isBatchMode)
        {
            throw new InvalidOperationException("Batch only");
        }
        EditorSceneManager.OpenScene(EclipseMeadowBuilder.ScenePath);
        var cam = Camera.main;
        var wind = GameObject.Find("EclipseMeadow").GetComponent<EclipseMeadowWind>();
        var members = GameObject.Find("Idle Party").GetComponentsInChildren<MemberMotionPreview>();
        foreach (var m in members)
        {
            Debug.Log($"ECLIPSE_MEMBER {m.name} {m.Motions.Idle.Loop(0).Body.name} {m.Layers.Weapon.sprite.name}");
        }
        if (members.Length != 4 || wind.WindLayers.Length != 4)
        {
            throw new InvalidDataException("Expected 4 members, 4 wind layers");
        }
        var w = full ? 1280 : 1920;
        var h = w*9/16;
        Directory.CreateDirectory(Dest+"frames");
        var target = RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var tex = new Texture2D(w,h,TextureFormat.RGB24,false);
        var prior = RenderTexture.active;
        cam.targetTexture = target;
        try
        {
            var count = full ? 288 : 4;
            for (var i = 0; i < count; i++)
            {
                float time = full ? i/24f : new float[]{0f,1.4f,4.2f,12f}[i];
                wind.Sample(time);
                foreach (var member in members)
                {
                    member.Layers.Show(member.Motions.Idle.Loop(time), false);
                }
                if (i == 0)
                {
                    cam.Render();
                    cam.Render();
                }
                cam.Render();
                RenderTexture.active = target;
                tex.ReadPixels(new Rect(0,0,w,h),0,0);
                var file = full ? $"frames/{i:D4}.jpg" : $"still-{i}.png";
                File.WriteAllBytes(Dest+file,full ? tex.EncodeToJPG(96) : tex.EncodeToPNG());
                RenderTexture.active = prior;
            }
            if (ShaderUtil.ShaderHasError(wind.WindLayers[0].sharedMaterial.shader))
            {
                throw new InvalidDataException("Shader has errors");
            }
            Debug.Log($"ECLIPSE_OK {SystemInfo.graphicsDeviceType} {w}x{h} count={count}");
        }
        finally
        {
            cam.targetTexture = null;
            RenderTexture.active = prior;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(tex);
        }
    }
}
