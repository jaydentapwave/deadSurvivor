using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WindStudy;
using Object = UnityEngine.Object;

// Each study keeps its own mesh. Never save or enter Play in the source scene.
public static class ForestMapsBuilder
{
    const string Folder = "Assets/Game/03.Resources/Art/ForestMaps/";
    const string Output = "output/direction/forest-maps-1228/v03/";
    static readonly string[] Names = { "Brook", "Camp", "Shrine", "Mine" };

    [MenuItem("DeadSurvivor/Forest Maps/Build and capture studies")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Build the maps in Edit mode.");
        var surface = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "Props.shader");
        if (!surface || ShaderUtil.ShaderHasError(surface))
            throw new InvalidDataException("Check ForestMaps/Props.shader.");
        Directory.CreateDirectory(Output);
        foreach (string name in Names)
        {
            string path = "Assets/Game/01.Scene/Forest" + name + ".unity";
            if (SceneManager.GetSceneByPath(path).isLoaded)
                throw new InvalidOperationException("Close " + path + " before rebuilding.");
            string guid = AssetDatabase.AssetPathToGUID(path);
            var mesh = AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + name + ".bytes");
            if (!mesh) throw new FileNotFoundException(name);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                var source = EditorSceneManager.OpenPreviewScene(ForestPixelBuilder.SceneFile);
                try
                {
                    var original = source.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
                    var root = new GameObject("Forest " + name);
                    SceneManager.MoveGameObjectToScene(root, scene);
                    var study = root.AddComponent<WindFieldStudy>();
                    study.meshData = mesh;
                    study.alpine = original.alpine;
                    study.actorShader = original.actorShader;
                    study.actors = original.actors;
                    study.lensShader = original.lensShader;
                    study.valleyShader = surface;
                }
                finally { EditorSceneManager.ClosePreviewScene(source); }
                if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException(path);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
            if (!string.IsNullOrEmpty(guid) && guid != AssetDatabase.AssetPathToGUID(path))
                throw new InvalidDataException("Scene GUID changed for " + name);
            Capture(path, mesh, surface, name);
        }
    }

    static void Capture(string path, TextAsset mesh, Shader surface, string name)
    {
        var scene = EditorSceneManager.OpenPreviewScene(path);
        var before = RenderTexture.active;
        var pixels = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        try
        {
            var study = scene.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
            if (study.meshData != mesh || !study.alpine || study.actors.Length != 5 ||
                Array.Exists(study.actors, actor => !actor) || !study.actorShader || !study.lensShader ||
                study.valleyShader != surface || ShaderUtil.ShaderHasError(study.valleyShader))
                throw new InvalidDataException("Check map references in " + path);
            study.Prepare(pixels.width, pixels.height);
            void Frame(int actors, float yaw, string suffix)
            {
                study.Draw(0, yaw, actors);
                RenderTexture.active = study.Output;
                pixels.ReadPixels(new Rect(0, 0, pixels.width, pixels.height), 0, 0, false);
                File.WriteAllBytes(Output + name + suffix, suffix.EndsWith(".png", StringComparison.Ordinal)
                    ? pixels.EncodeToPNG() : pixels.EncodeToJPG(90));
            }
            Frame(0, 0, ".png");
            Frame(2, 0, "-duel.jpg");
            Frame(0, -12, "-left.jpg");
            Frame(0, 12, "-right.jpg");
        }
        finally
        {
            RenderTexture.active = before;
            Object.DestroyImmediate(pixels);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
