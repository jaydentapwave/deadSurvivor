using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using WindStudy;
using Object = UnityEngine.Object;

// Transient preview. No asset imports or scene saves. D anchors from DotLook.cs.
public static class Bestiary
{
    const string Root="docs/art/wardrobe-1227/";
    const string Destination="output/direction/wardrobe-1227/monsters-dot/";
    // Alpha > 125 bounds, top-left origin, end exclusive. Last two rows replace boar and puffer.
    static readonly int[,] Bounds={{39,316,340,568},{377,210,748,568},{782,125,1254,568},
        {1295,214,1734,568},{1782,235,2138,547},{140,268,826,709},{1193,21,1887,742}};
    static readonly float[] Relative={.54f,.74f,1.05f,.76f,.55f,.65f,.92f};
    static readonly float[] X={1.22f,2.7f,4.12f,5.8f,7f}, Z={-.62f,1.29f,-1.16f,1.05f,-.76f};
    static Mesh Quad(Texture t,int l,int top,int r,int b,float ox,float oy,float scale,float lift)
    {
        float x0=(l-ox)*scale,x1=(r-ox)*scale,y0=lift+(oy-b)*scale,y1=lift+(oy-top)*scale;
        float u=l/(float)t.width,v=r/(float)t.width,s=1f-b/(float)t.height,a=1f-top/(float)t.height;
        return new Mesh{name="Preview only",vertices=new[]{new Vector3(x0,y0),new Vector3(x1,y0),
            new Vector3(x0,y1),new Vector3(x1,y1)},uv=new[]{new Vector2(u,s),new Vector2(v,s),
            new Vector2(u,a),new Vector2(v,a)},triangles=new[]{0,2,1,2,3,1}};
    }
    static Texture2D Load(List<Object> temps,string path,int w,int h)
    {
        var t=new Texture2D(2,2,TextureFormat.RGBA32,false);temps.Add(t);
        if(!t.LoadImage(File.ReadAllBytes(Root+path+".png"))||t.width!=w||t.height!=h)
            throw new InvalidDataException(path);
        t.filterMode=FilterMode.Bilinear;
        return t;
    }
    public static int Main()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Editor busy");
        var active=RenderTexture.active;
        var temps=new List<Object>();
        int count=0;
        try
        {
            Directory.CreateDirectory(Destination);
            var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);temps.Add(pixels);
            var d=Load(temps,"party-dot/D",1983,793);
            var normal=Load(temps,"monsters-dot/normal",2172,724);
            var alert=Load(temps,"monsters-dot/alert",1983,793);
            int[] edge={26,462,954,1461,1958},sole={292,771,1263,1773},foot={531,551,551,529},top={147,151,149,150};
            foreach(string place in new[]{"ForestPixel","PixelCamp","PixelHarbor"})
            {
                var sc=EditorSceneManager.OpenPreviewScene("Assets/Game/01.Scene/"+place+".unity");
                try
                {
                    var field=sc.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
                    field.Prepare(1920,1080);
                    var camera=field.GetComponentInChildren<Camera>();
                    for(int i=0;i<4;i++)
                    {
                        var hero=field.transform.Find("Hero"+i);
                        var mesh=Quad(d,edge[i],115,edge[i+1],704,sole[i],685,462f/600/(685-top[i]),(600-foot[i])/600f);
                        temps.Add(mesh);
                        hero.GetComponent<MeshFilter>().sharedMesh=mesh;
                        hero.GetComponent<MeshRenderer>().sharedMaterial.mainTexture=d;
                    }
                    var enemy=field.transform.Find(field.actors[4].name);
                    var shade=field.transform.Find("Foot 4");
                    enemy.GetComponent<MeshRenderer>().enabled=false;
                    shade.GetComponent<MeshRenderer>().enabled=false;
                    var bodies=new Transform[5];var feet=new Transform[5];
                    for(int i=0;i<5;i++)
                    {
                        bodies[i]=Object.Instantiate(enemy,field.transform,false);
                        feet[i]=Object.Instantiate(shade,field.transform,false);
                        var mat=new Material(enemy.GetComponent<MeshRenderer>().sharedMaterial);temps.Add(mat);
                        bodies[i].GetComponent<MeshRenderer>().sharedMaterial=mat;
                        bodies[i].GetComponent<MeshRenderer>().enabled=true;
                        feet[i].GetComponent<MeshRenderer>().enabled=true;
                        bodies[i].localScale=Vector3.one;
                    }
                    for(int state=0;state<2;state++)
                    {
                        for(int i=state==0?0:3;i<5;i++)
                        {
                            int j=i+state*2,l=Bounds[j,0],t=Bounds[j,1],r=Bounds[j,2],b=Bounds[j,3];
                            float scale=1.2012f*Relative[j]/(b-t),w=(r-l)*scale;
                            Texture tex=state==0?normal:alert;
                            var mesh=Quad(tex,l-9,t-9,r+9,b+9,(l+r)*.5f,b,scale,0);temps.Add(mesh);
                            bodies[i].GetComponent<MeshFilter>().sharedMesh=mesh;
                            bodies[i].GetComponent<MeshRenderer>().sharedMaterial.mainTexture=tex;
                            bodies[i].localPosition=new Vector3(X[i],i==4?.65f-(b-t)*scale*.5f:0,Z[i]);
                            feet[i].localScale=new Vector3(1.55f*w,.69f*w,1);
                            feet[i].localPosition=new Vector3(X[i]+.05f,.012f,Z[i]-feet[i].localScale.y*.47f);
                        }
                        for(int pass=0;pass<2;pass++)
                        {
                            camera.ResetProjectionMatrix();
                            if(pass==1)
                            {
                                var m=Matrix4x4.Perspective(21.24f,16f/9,.2f,168f);
                                m.m00*=2.45f;m.m11*=2.45f;m.m02=.412f*2.45f;m.m12=-.325f*2.45f;
                                camera.projectionMatrix=m;
                            }
                            field.Draw(0,0,4);
                            RenderTexture.active=field.Output;
                            pixels.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
                            string file=place+(state==0?"-normal":"-alert")+(pass==0?"-full":"-near")+".png";
                            File.WriteAllBytes(Destination+file,pixels.EncodeToPNG());count++;
                        }
                    }
                }
                finally{RenderTexture.active=active;EditorSceneManager.ClosePreviewScene(sc);}
            }
        }
        finally{foreach(var obj in temps)Object.DestroyImmediate(obj);}
        return count;
    }
}
