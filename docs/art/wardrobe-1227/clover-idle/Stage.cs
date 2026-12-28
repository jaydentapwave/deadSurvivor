using UnityEngine;
using WindStudy;
using UnityEditor.SceneManagement;
using System.IO;
public static class Stage
{
    private const string Folder="output/direction/wardrobe-1227/clover-idle/";
    public static int Background()
    {
        var scene=EditorSceneManager.OpenPreviewScene("Assets/Game/01.Scene/ForestPixel.unity");
        var active=RenderTexture.active;
        var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        try{
            var field=scene.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
            field.Prepare(1920,1080);
            field.Draw(0,0,0);
            RenderTexture.active=field.Output;
            pixels.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
            File.WriteAllBytes(Folder+"field.png",pixels.EncodeToPNG());
        }
        finally{RenderTexture.active=active; Object.DestroyImmediate(pixels);EditorSceneManager.ClosePreviewScene(scene);}
        return 1;
    }
}
