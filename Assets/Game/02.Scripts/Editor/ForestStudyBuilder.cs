using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WindStudy;
using Object = UnityEngine.Object;

public static class ForestStudyBuilder
{
    public const string SceneFile = "Assets/Game/01.Scene/ForestStudy.unity";
    const string Art = "Assets/Game/03.Resources/Art/";
    const string Output = "output/direction/wardrobe-1227/forest3d/";

    static T Load<T>(string path) where T : Object
    {
        var item = AssetDatabase.LoadAssetAtPath<T>(Art + path);
        if (!item) throw new InvalidDataException(path);
        return item;
    }

    [MenuItem("DeadSurvivor/Forest Study/Build isolated scene")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(SceneFile).isLoaded)
            throw new InvalidOperationException("Close the study and return to Edit mode first.");
        var prior = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var view = new GameObject("Forest at daybreak").AddComponent<WindFieldStudy>();
            view.meshData = Load<TextAsset>("ForestStudy/Forest.bytes");
            view.actors = Array.ConvertAll(new[] {"Hero0","Hero1","Hero2","Hero3","Guardian"},
                name => Load<Texture2D>("WindStudy/" + name + ".png"));
            view.valleyShader = Load<Shader>("ForestStudy/Woodland.shader");
            view.lensShader = Load<Shader>("ForestStudy/Daybreak.shader");
            view.actorShader = Load<Shader>("WindStudy/Actor.shader");
            if (!EditorSceneManager.SaveScene(scene, SceneFile)) throw new IOException(SceneFile);
        }
        finally
        {
            SceneManager.SetActiveScene(prior);
            EditorSceneManager.CloseScene(scene,true);
        }
        Capture();
    }

    [MenuItem("DeadSurvivor/Forest Study/Capture")]
    public static void Capture() => Render(-1,0);

    public static void Render(int start,int end)
    {
        Directory.CreateDirectory(Output+"frames");
        var scene = EditorSceneManager.OpenPreviewScene(SceneFile);
        var previous = RenderTexture.active;
        var image = new Texture2D(1920,1080,TextureFormat.RGB24,false);
        try
        {
            var field = scene.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
            if (!field || !field.meshData || field.actors.Length != 5 || Array.Exists(field.actors,x => !x))
                throw new InvalidDataException("Scene references missing");
            foreach (var shader in new[] {field.lensShader,field.valleyShader,field.actorShader})
                if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException("Shader error " + shader);
            field.Prepare(image.width,image.height);
            void Frame(string name,float t,float angle,int actors,float zoom=1)
            {
                field.Draw(t,angle,actors,zoom);
                RenderTexture.active = field.Output;
                image.ReadPixels(new Rect(0,0,image.width,image.height),0,0,false);
                File.WriteAllBytes(Output + name, name.EndsWith(".jpg",StringComparison.Ordinal)
                    ? image.EncodeToJPG(96) : image.EncodeToPNG());
            }
            if (start < 0)
            {
                Frame("duel.png",0,0,2);
                Frame("wide.png",0,0,0);
                Frame("squad.png",2,-7,4);
                Frame("lodge.png",4,7,0,1.16f);
                Frame("left.png",3,-15,0,.95f);
                Frame("right.png",6,15,0,.95f);
            }
            else for (int i=start;i<end;i++)
            {
                float t=i/24f;
                Frame("frames/"+i.ToString("D4")+".jpg",t,Mathf.Sin(t*Mathf.PI/6)*7,2);
            }
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(image);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
