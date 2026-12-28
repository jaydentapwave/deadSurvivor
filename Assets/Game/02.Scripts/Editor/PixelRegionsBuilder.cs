using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WindStudy;
using Object = UnityEngine.Object;

public static class PixelRegionsBuilder
{
    const string Folder = "Assets/Game/03.Resources/Art/PixelRegions/";
    const string Output = "output/direction/wardrobe-1227/regions/";
    static readonly string[] Keys = { "mill", "bridge", "grove", "camp", "pass", "lake", "maple", "harbor" };

    static string PathOf(string key) => "Assets/Game/01.Scene/Pixel" + char.ToUpperInvariant(key[0]) + key.Substring(1) + ".unity";

    static T Load<T>(string name) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(Folder + name);
        return asset ? asset : throw new InvalidDataException(name);
    }

    [MenuItem("DeadSurvivor/Pixel Regions/Build isolated scenes")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play first.");
        foreach (var key in Keys)
            if (SceneManager.GetSceneByPath(PathOf(key)).isLoaded) throw new InvalidOperationException("Close " + key);
        var surface = Load<Shader>("Regions.shader");
        var horizon = Load<Shader>("Horizon.shader");
        if (ShaderUtil.ShaderHasError(surface) || ShaderUtil.ShaderHasError(horizon))
            throw new InvalidDataException("Check PixelRegions shader compilation.");
        var baseline = EditorSceneManager.OpenPreviewScene(ForestPixelBuilder.SceneFile);
        try
        {
            var original = baseline.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
            foreach (var key in Keys) BuildOne(key, original, surface, horizon);
        }
        finally { EditorSceneManager.ClosePreviewScene(baseline); }
    }

    static void BuildOne(string key, WindFieldStudy original, Shader surface, Shader horizon)
    {
        string file = PathOf(key);
        string guid = AssetDatabase.AssetPathToGUID(file);
        var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + key + ".png");
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false;
        importer.wrapModeU = TextureWrapMode.Mirror;
        importer.wrapModeV = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.SaveAndReimport();
        string matPath = Folder + key + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!mat)
        {
            mat = new Material(horizon);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.shader = horizon;
        mat.mainTexture = Load<Texture2D>(key + ".png");
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssetIfDirty(mat);
        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            var root = new GameObject("FP1 · " + key);
            SceneManager.MoveGameObjectToScene(root, sc);
            var study = root.AddComponent<WindFieldStudy>();
            study.meshData = Load<TextAsset>(key + ".bytes");
            study.alpine = original.alpine;
            study.valleyShader = surface;
            study.actorShader = original.actorShader;
            study.lensShader = original.lensShader;
            study.actors = original.actors;
            var horizonObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
            SceneManager.MoveGameObjectToScene(horizonObject, sc);
            Object.DestroyImmediate(horizonObject.GetComponent<Collider>());
            horizonObject.name = "Distant scenery";
            horizonObject.transform.SetParent(root.transform, false);
            horizonObject.transform.localPosition = new Vector3(0, 5, 10.5f);
            horizonObject.transform.localScale = new Vector3(60, 28, 1);
            var renderer = horizonObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (!EditorSceneManager.SaveScene(sc, file)) throw new IOException(file);
        }
        finally { EditorSceneManager.CloseScene(sc, true); }
        if (guid.Length > 0 && guid != AssetDatabase.AssetPathToGUID(file))
            throw new InvalidDataException("GUID changed " + file);
        var saved = EditorSceneManager.OpenPreviewScene(file);
        try
        {
            var study = saved.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
            if (study.meshData != Load<TextAsset>(key + ".bytes") || study.alpine != original.alpine ||
                study.actors.Length != 5 || !Array.TrueForAll(study.actors, actor => actor) ||
                study.actorShader != original.actorShader || study.lensShader != original.lensShader ||
                study.valleyShader != surface || study.GetComponentInChildren<MeshRenderer>().sharedMaterial != mat ||
                mat.mainTexture != Load<Texture2D>(key + ".png")) throw new InvalidDataException(file);
        }
        finally { EditorSceneManager.ClosePreviewScene(saved); }
    }

    [MenuItem("DeadSurvivor/Pixel Regions/Render front views")]
    public static void Front() => Render(0, Keys.Length);

    public static void Render(int first, int end, int mode = 0, int start = 0, int stop = 96)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play first.");
        for (int i = first; i < end; i++)
        {
            string key = Keys[i];
            string dir = Output + key + "/";
            Directory.CreateDirectory(dir);
            var sc = EditorSceneManager.OpenPreviewScene(PathOf(key));
            var previous = RenderTexture.active;
            var pixels = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                var study = sc.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
                study.Prepare(1920, 1080);
                void Shot(string name, int count, float seconds = 0, float yaw = 0)
                {
                    study.Draw(seconds, yaw, count);
                    RenderTexture.active = study.Output;
                    pixels.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0, false);
                    File.WriteAllBytes(dir + name, name.EndsWith(".png", StringComparison.Ordinal)
                        ? pixels.EncodeToPNG() : pixels.EncodeToJPG(93));
                }
                if (mode == 0) Shot("duel.png", 2);
                else if (mode == 1)
                {
                    Shot("wide.png", 0);
                    Shot("four.png", 4);
                    Shot("left.jpg", 2, 0, -15);
                    Shot("right.jpg", 2, 0, 15);
                }
                else
                {
                    for (int f = start; f < stop; f++)
                        Shot($"{f:D4}.jpg", 2, f / 24f, 6 * Mathf.Sin(f * Mathf.PI / 144f));
                }
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(pixels);
                EditorSceneManager.ClosePreviewScene(sc);
            }
        }
    }
}
