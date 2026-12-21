using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// A안 미리보기 전용. Main과 빌드 씬 목록은 변경하지 않는다.
public static class EclipseMeadowBuilder
{
    private const string Source = "Assets/Game/03.Resources/Art/AIGenerated/";
    private const string Folder = Source + "EclipseWind/";
    public const string ScenePath = "Assets/Game/01.Scene/Lookdev_EclipseWind.unity";
    public const string PrefabPath = Folder + "EclipseMeadow.prefab";
    private const string ShaderPath = "Assets/Game/03.Resources/Shaders/EclipseMeadow.shader";
    private const float Unit = .01f;

    public static void BuildOnce()
    {
        if (File.Exists(PrefabPath) || File.Exists(ScenePath))
        {
            throw new InvalidOperationException("기존 풍차 시안을 덮어쓸 수 없습니다.");
        }
        if (!Application.isBatchMode)
        {
            throw new InvalidOperationException("전용 배치 세션에서만 실행하세요.");
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildScene(scene);
    }

    private static void BuildScene(Scene scene)
    {
        var field = Import("EclipseField");
        var mill = Import("EclipseMill");
        var grass = Import("EclipseGrass");
        var root = new GameObject("EclipseMeadow");
        var wind = root.AddComponent<EclipseMeadowWind>();
        var ground = Layer(root, "Landscape", field, 0, -100, new Rect(0,0,1672,941),
            836,470.5f,1672,941, .5f,.5f);
        var rotor = Layer(root, "Rotor", mill, 1, -90, new Rect(0,0,992,992),
            324,170,272,272, .5f,.5f);
        var cloth = Layer(root, "Streamer", mill, 2, -89, new Rect(920,416,616,248),
            324,170,265,98, 40f/616,50f/248, 48,6);
        var far = Layer(root, "Reeds", grass, 3, -80, new Rect(0,117,2172,154),
            836,442,1790,101, .5f,1f, 200,8);
        var near = Layer(root, "Poppies", grass, 4, 90, new Rect(0,362,2172,342),
            836,958,1790,260, .5f,1f, 224,12);
        wind.Rotor = rotor.transform;
        wind.WindLayers = new Renderer[] { ground, cloth, far, near };
        wind.Sample(0f);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        PrefabUtility.InstantiatePrefab(prefab, scene);

        var camera = new GameObject("Preview Camera", typeof(Camera)).GetComponent<Camera>();
        camera.transform.position = new Vector3(0, 0, -10);
        camera.orthographic = true;
        camera.orthographicSize = 4.7f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.065f,.055f,.062f);
        camera.allowHDR = false;
        camera.allowMSAA = false;
        camera.tag = "MainCamera";
        var team = new GameObject("Idle Party");
        var shadow = Layer(team, "Contact", Texture2D.whiteTexture, 5, -2, new Rect(0,0,2,2),
            0,0,114,22,.5f,.5f);
        Member(team, shadow, "EclipseParty/LenaActions", 864,574,.40f,0);
        Member(team, shadow, "BrunoLayeredAction/BrunoActions",1110,624,.45f,10);
        Member(team, shadow, "EclipseParty/BoltActions",724,634,.44f,20);
        Member(team, shadow, "EclipseParty/MiraSideActions",864,694,.455f,30);
        Object.DestroyImmediate(shadow.gameObject);
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
        {
            throw new IOException(ScenePath);
        }
        AssetDatabase.SaveAssets();
    }

    private static Texture2D Import(string name)
    {
        var path = Folder + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.sRGBTexture = true;
        importer.alphaIsTransparency = name != "EclipseField";
        importer.maxTextureSize = 4096;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = name == "EclipseMill";
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static MeshRenderer Layer(GameObject parent, string name, Texture2D tex, int part,
        int order, Rect source, float x, float y, float width, float height, float pivotX,
        float pivotY, int cols = 1, int rows = 1)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = new Vector3((x-836)*Unit, (470.5f-y)*Unit, 0);
        var count = (cols+1)*(rows+1);
        var vertices = new Vector3[count];
        var atlas = new Vector2[count];
        var local = new Vector2[count];
        var indices = new int[cols*rows*6];
        var n = 0;
        for (var row = 0; row <= rows; row++)
        {
            for (var col = 0; col <= cols; col++)
            {
                var k = row*(cols+1)+col;
                var u = col/(float)cols;
                var v = row/(float)rows;
                vertices[k] = new Vector3((u-pivotX)*width, (pivotY-v)*height, 0)*Unit;
                local[k] = new Vector2(u,1-v);
                atlas[k] = new Vector2((source.x+u*source.width)/tex.width, 1-(source.y+v*source.height)/tex.height);
                if (col == cols || row == rows)
                {
                    continue;
                }
                indices[n++] = k;
                indices[n++] = k+1;
                indices[n++] = k+cols+1;
                indices[n++] = k+1;
                indices[n++] = k+cols+2;
                indices[n++] = k+cols+1;
            }
        }
        var mesh = new Mesh { name = name, vertices = vertices, uv = atlas, uv2 = local, triangles = indices };
        var bounds = mesh.bounds;
        bounds.Expand(2f);
        mesh.bounds = bounds;
        var mat = new Material(AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath)) { name = name };
        if (part != 5)
        {
            mat.mainTexture = tex;
        }
        mat.SetFloat("_Part", part);
        var path = Folder + "Wind" + name;
        if (File.Exists(path+".asset") || File.Exists(path+".mat"))
        {
            throw new IOException(path);
        }
        AssetDatabase.CreateAsset(mesh, path+".asset");
        AssetDatabase.CreateAsset(mat, path+".mat");
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        renderer.sortingOrder = order;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    private static void Member(GameObject team, MeshRenderer shadow, string path, float x,
        float y, float scale, int order)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Source + path + ".prefab");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, team.transform);
        var motion = instance.GetComponent<MemberMotionPreview>();
        var contact = Object.Instantiate(shadow, team.transform);
        contact.name = instance.name + " Shade";
        var pixel = 9.4f/1080f;
        instance.transform.localPosition = new Vector3(x-960,540-y,0)*pixel;
        contact.transform.localPosition = instance.transform.localPosition;
        instance.transform.localScale = Vector3.one*(scale*220*pixel);
        var body = motion.Layers.GetComponent<SpriteRenderer>();
        body.sortingOrder = order;
        motion.Layers.Show(motion.Motions.Idle.Loop(0f), false);
        UseFieldMaterial(motion);
        foreach (var component in instance.GetComponentsInChildren<Component>(true))
        {
            if (component is Transform || component is SpriteRenderer)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }
        }
    }

    public static void UseFieldMaterial(MemberMotionPreview motion)
    {
        const string path = "Assets/Game/03.Resources/Resources/Art/H1/H1Sprite.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        foreach (var renderer in motion.GetComponentsInChildren<SpriteRenderer>(true))
        {
            renderer.sharedMaterial = mat;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
    }
}
