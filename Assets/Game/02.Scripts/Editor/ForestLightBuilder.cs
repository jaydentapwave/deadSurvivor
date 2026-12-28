using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WindStudy;
using Object = UnityEngine.Object;

public static class ForestLightBuilder
{
    public const string SceneFile = "Assets/Game/01.Scene/ForestLight.unity";
    const string Output = "output/direction/wardrobe-1227/forestlight/";
    static T Load<T>(string id) where T : Object
    {
        var data = AssetDatabase.LoadAssetAtPath<T>("Assets/Game/03.Resources/Art/ForestLight/" + id);
        if (!data) throw new InvalidDataException(id);
        return data;
    }

    [MenuItem("DeadSurvivor/Forest Light/Build isolated scene")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(SceneFile).isLoaded)
            throw new InvalidOperationException("Close the study and return to Edit mode first.");
        var prior = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var view = new GameObject("Morning in the woods").AddComponent<WindFieldStudy>();
            var source = EditorSceneManager.OpenPreviewScene(ForestStudyBuilder.SceneFile);
            try
            {
                view.actors = source.GetRootGameObjects()[0].GetComponent<WindFieldStudy>().actors;
            }
            finally { EditorSceneManager.ClosePreviewScene(source); }
            view.meshData = Load<TextAsset>("Glade.bytes");
            view.valleyShader = Load<Shader>("Woodland.shader");
            view.actorShader = Load<Shader>("Rim.shader");
            view.lensShader = Load<Shader>("Lens.shader");
            if (!EditorSceneManager.SaveScene(scene, SceneFile)) throw new IOException(SceneFile);
        }
        finally
        {
            SceneManager.SetActiveScene(prior);
            EditorSceneManager.CloseScene(scene,true);
        }
        Capture();
    }

    [MenuItem("DeadSurvivor/Forest Light/Compare")]
    public static void Compare()
    {
        Render(-1,0,true);
        Capture();
    }

    public static void Capture() => Render(-1,0);
    public static void Render(int start,int end,bool old=false,int orbit=-1)
    {
        var folder = Output+(old ? "before/" : "");
        Directory.CreateDirectory(folder+"frames");
        Directory.CreateDirectory(folder+"orbit");
        var sc = EditorSceneManager.OpenPreviewScene(old ? ForestStudyBuilder.SceneFile : SceneFile);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(1920,1080,TextureFormat.RGB24,false);
        try
        {
            var field = sc.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
            if (!field || !field.meshData || field.actors.Length!=5 || Array.Exists(field.actors,x=>!x))
                throw new InvalidDataException("Scene references missing");
            foreach(var shader in new[]{field.lensShader,field.valleyShader,field.actorShader})
                if(!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException("Shader error "+shader);
            field.Prepare(pixels.width,pixels.height);
            var lens=field.GetComponentInChildren<Camera>();
            void Frame(string file,float time,float yaw,int team,float zoom=1,float x=0,float y=0)
            {
                lens.ResetProjectionMatrix();
                if(zoom>1)
                {
                    var projection = Matrix4x4.Perspective(21.24f,16f/9,.2f,168f);
                    projection.m00*=zoom;
                    projection.m11*=zoom;
                    projection.m02=x*zoom;
                    projection.m12=y*zoom;
                    lens.projectionMatrix=projection;
                }
                field.Draw(time,yaw,team);
                RenderTexture.active=field.Output;
                pixels.ReadPixels(new Rect(0,0,pixels.width,pixels.height),0,0,false);
                File.WriteAllBytes(folder+file,file.EndsWith(".jpg",StringComparison.Ordinal)
                    ? pixels.EncodeToJPG(93) : pixels.EncodeToPNG());
            }
            if (start<0)
            {
                Frame("duel.png",0,0,2);
                Frame("wide.png",0,0,0);
                Frame("squad.png",2,-7,4);
                Frame("lodge.png",0,0,0,2.16f,.37f,.42f);
                Frame("grove.png",0,0,0,2.1f,-.462f,.267f);
                Frame("left.png",2,-15,0);
                Frame("right.png",4,15,0);
            }
            else for(int i=start;i<end;i++)
            {
                if(orbit>=0) Frame($"orbit/{orbit}_{i}.jpg",0,(i-30)*.5f,orbit);
                else Frame($"frames/{i:D4}.jpg",i/24f,Mathf.Sin(i*Mathf.PI/144)*7,2);
            }
        }
        finally
        {
            RenderTexture.active=previous;
            Object.DestroyImmediate(pixels);
            EditorSceneManager.ClosePreviewScene(sc);
        }
    }
}
