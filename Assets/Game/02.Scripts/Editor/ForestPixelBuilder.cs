using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WindStudy;
using Object = UnityEngine.Object;

public static class ForestPixelBuilder
{
    public const string SceneFile = "Assets/Game/01.Scene/ForestPixel.unity";
    const string Art = "Assets/Game/03.Resources/Art/ForestPixel/";
    const string Output = "output/direction/wardrobe-1227/forestpixel/";

    [MenuItem("DeadSurvivor/Forest Pixel/Build isolated scene")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            UnityEngine.SceneManagement.SceneManager.GetSceneByPath(SceneFile).isLoaded)
            throw new InvalidOperationException("Close the study and return to Edit mode.");
        string path = Art+"Palette.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.sRGBTexture = false; // shader combines palette bytes before its own linear conversion
        importer.SaveAndReimport();
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Art+"PixelSurface.shader");
        if (!atlas || atlas.width!=512 || atlas.height!=256 || !shader || ShaderUtil.ShaderHasError(shader))
            throw new InvalidDataException("Palette or surface shader missing");
        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try
        {
            var root = new GameObject("Forest pixel surfaces");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,sc);
            var field = root.AddComponent<WindFieldStudy>();
            var source = EditorSceneManager.OpenPreviewScene(ForestLightBuilder.SceneFile);
            try
            {
                var original = source.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
                field.meshData = original.meshData;
                field.actors = original.actors;
                field.actorShader = original.actorShader;
                field.lensShader = original.lensShader;
            }
            finally { EditorSceneManager.ClosePreviewScene(source); }
            field.alpine=atlas;
            field.valleyShader=shader;
            if (!EditorSceneManager.SaveScene(sc,SceneFile)) throw new IOException(SceneFile);
        }
        finally { EditorSceneManager.CloseScene(sc,true); }
        Compare();
    }

    [MenuItem("DeadSurvivor/Forest Pixel/Compare")]
    public static void Compare()
    {
        Render(-1,0,true);
        Render(-1,0);
    }

    public static void Render(int start,int end,bool old=false,int orbit=-1)
    {
        var folder=Output+(old?"before/":"");
        Directory.CreateDirectory(folder+"frames");
        Directory.CreateDirectory(folder+"orbit");
        var sc=EditorSceneManager.OpenPreviewScene(old?ForestLightBuilder.SceneFile:SceneFile);
        var previous=RenderTexture.active;
        var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        try
        {
            var study=sc.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
            if (!study || !study.meshData || !study.valleyShader || ShaderUtil.ShaderHasError(study.valleyShader)
                || (!old && !study.alpine)) throw new InvalidDataException("Invalid study references");
            study.Prepare(pixels.width,pixels.height);
            var cam=study.GetComponentInChildren<Camera>();
            void Frame(string file,float t,float yaw,int actors,float zoom=1,float x=0,float y=0)
            {
                cam.ResetProjectionMatrix();
                if (zoom>1)
                {
                    var m=Matrix4x4.Perspective(21.24f,16f/9,.2f,168f);
                    m.m00*=zoom; m.m11*=zoom; m.m02=x*zoom; m.m12=y*zoom;
                    cam.projectionMatrix=m;
                }
                study.Draw(t,yaw,actors);
                RenderTexture.active=study.Output;
                pixels.ReadPixels(new Rect(0,0,pixels.width,pixels.height),0,0,false);
                File.WriteAllBytes(folder+file,file.EndsWith(".jpg",StringComparison.Ordinal)
                    ?pixels.EncodeToJPG(92):pixels.EncodeToPNG());
            }
            if (start<0)
            {
                Frame("duel.png",0,0,2);
                Frame("wide.png",0,0,0);
                Frame("squad.png",2,-7,4);
                Frame("lodge.png",0,0,0,2.62f,.36f,.435f);
                Frame("grove.png",0,0,0,2.76f,-.502f,.145f);
                Frame("door.png",0,0,0,4.8f,.344f,.327f);
                Frame("roof.png",0,0,0,4.14f,.373f,.651f);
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
