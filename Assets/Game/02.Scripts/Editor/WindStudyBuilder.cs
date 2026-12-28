using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WindStudy;
using Object = UnityEngine.Object;

public static class WindStudyBuilder
{
    public const string SceneFile="Assets/Game/01.Scene/WindStudy.unity";
    const string Folder="Assets/Game/03.Resources/Art/WindStudy/";
    const string Output="output/direction/wardrobe-1227/wind3d/";
    static T Asset<T>(string name) where T:Object
    {
        var asset=AssetDatabase.LoadAssetAtPath<T>(Folder+name);
        if(!asset)throw new InvalidOperationException("Wind study is missing "+name);
        return asset;
    }
    [MenuItem("DeadSurvivor/Wind Study/Build isolated scene")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Build in Edit mode");
        if(SceneManager.GetSceneByPath(SceneFile).isLoaded)throw new InvalidOperationException("Close the study scene before rebuilding it");
        foreach(var name in new[]{"Hero0","Hero1","Hero2","Hero3","Guardian","Alpine"})
        {
            var imp=(TextureImporter)AssetImporter.GetAtPath(Folder+name+".png");
            imp.textureType=TextureImporterType.Default; imp.alphaIsTransparency=name!="Alpine";
            imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled=true;imp.wrapMode=TextureWrapMode.Clamp;
            imp.filterMode=FilterMode.Bilinear;imp.SaveAndReimport();
        }
        var prior=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var root=new GameObject("Wind Study").AddComponent<WindFieldStudy>();
            root.meshData=Asset<TextAsset>("Valley.bytes");root.alpine=Asset<Texture2D>("Alpine.png");
            root.actors=Array.ConvertAll(new[]{"Hero0","Hero1","Hero2","Hero3","Guardian"},id=>Asset<Texture2D>(id+".png"));
            root.valleyShader=Asset<Shader>("Valley.shader");root.lensShader=Asset<Shader>("Lens.shader");root.actorShader=Asset<Shader>("Actor.shader");
            if(!EditorSceneManager.SaveScene(scene,SceneFile))throw new IOException(SceneFile);
        }
        finally
        {
            SceneManager.SetActiveScene(prior);
            EditorSceneManager.CloseScene(scene,true);
        }
        Capture();
    }
    [MenuItem("DeadSurvivor/Wind Study/Capture study")]
    public static void Capture() => Render(-1,0);
    public static void Render(int from,int to)
    {
        Directory.CreateDirectory(Output+"frames");
        var scene=EditorSceneManager.OpenPreviewScene(SceneFile);
        try
        {
            var field=scene.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
            if(!field || !field.meshData || !field.alpine || field.actors.Length!=5 || Array.Exists(field.actors,x=>!x))
                throw new InvalidDataException("WindStudy references were not saved");
            foreach(var s in new[]{field.lensShader,field.valleyShader,field.actorShader})
                if(!s||ShaderUtil.ShaderHasError(s))throw new InvalidOperationException("Shader error "+s);
            field.Prepare(1920,1080);
            if(from<0)
            {
                Shot(field,0,0,2,"duel.png");
                Shot(field,.55f,-7,4,"squad.png");
                Shot(field,1.35f,7,0,"field.png");
                Shot(field,0,0,0,"wide.png");
            }
            else for(int i=from;i<to;i++)
            {
                float t=i/24f;
                Shot(field,t,Mathf.Sin(t*Mathf.PI/6)*7,2,"frames/"+i.ToString("D4")+".jpg");
            }
        }
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
    static void Shot(WindFieldStudy field,float time,float yaw,int count,string path)
    {
        var saved=RenderTexture.active;var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        try
        {
            field.Draw(time,yaw,count);
            RenderTexture.active=field.Output;
            pixels.ReadPixels(new Rect(0,0,1920,1080),0,0);
            File.WriteAllBytes(Output+path,path.EndsWith(".jpg",StringComparison.Ordinal)?pixels.EncodeToJPG(96):pixels.EncodeToPNG());
        }
        finally{RenderTexture.active=saved;Object.DestroyImmediate(pixels);}
    }
}
