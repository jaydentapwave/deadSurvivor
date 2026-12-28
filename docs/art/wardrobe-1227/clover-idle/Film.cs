using UnityEngine;
using WindStudy;
using System.IO;
public static class Film
{
    const string Folder="output/direction/wardrobe-1227/clover-idle/";
    public static int Sample()=>Capture(1);
    public static int Take()=>Capture(240);
    static int Capture(int count){
        var study=Object.FindAnyObjectByType<WindFieldStudy>();
        var eye=study.transform.Find("Study lens").GetComponent<Camera>();
        var active=RenderTexture.active;
        var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        try{
            study.Draw(0,0,4);
            var matrix=eye.projectionMatrix;
            const float zoom=3.52f;
            matrix.m00*=zoom;matrix.m11*=zoom;
            matrix.m02=(626f/960f-1f)*zoom;matrix.m12=(1f-703f/540f)*zoom;
            eye.projectionMatrix=matrix;
            using(var output=new FileStream(Folder+(count==1?"sample.rgb":"idle.rgb"), FileMode.Create, FileAccess.Write)){
                for(int tick=0;tick<count;tick++){
                    study.Draw((tick+.01f)/20f,0,4);
                    RenderTexture.active=study.Output;
                    pixels.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
                    output.Write(pixels.GetRawTextureData(),0,1920*1080*3);
                }
            }
        }finally{eye.ResetProjectionMatrix();RenderTexture.active=active;Object.Destroy(pixels);}
        return count;
    }
}
