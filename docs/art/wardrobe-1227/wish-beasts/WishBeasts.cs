using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using WindStudy;
using Object = UnityEngine.Object;

// Transient preview. No asset imports or scene saves. D anchors from DotLook.cs.
public static class WishBeasts
{
    const string Root="docs/art/wardrobe-1227/";
    const string Destination="output/direction/wardrobe-1227/wish-beasts/";
    // Bounds at alpha >125. x anchor follows the stance, height follows the idle body.
    static readonly int[,] Bounds={{59,389,498,738},{600,381,1179,690},{1234,124,1705,738},
        {32,58,481,757},{538,376,1225,649},{1252,117,1740,756}};
    static readonly float[] Relative={1.13f,1.19f,2.17f};
    static readonly float[] Anchors={302,876,1526,290,859,1499};
    static readonly float[] X={1.18f,3.94f,6.89f}, Z={-.68f,1.37f,-.8f};
    static readonly int[,] Party={{0,1,2},{0,0,1},{0,0,2}};
    static readonly string[] SetNames={"trio","wind","bell"};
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
    public static int Main() => Render(new[]{"ForestPixel","PixelMill","PixelBridge"});
    public static int BridgeZoom() => Render(new[]{"PixelBridge"},1);
    static int Render(string[] places, int fromPass=0)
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
            var normal=Load(temps,"wish-beasts/idle",1774,887);
            var alert=Load(temps,"wish-beasts/tell",1774,887);
            int[] edge={26,462,954,1461,1958},sole={292,771,1263,1773},foot={531,551,551,529},top={147,151,149,150};
            foreach(string place in places)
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
                    var bodies=new Transform[3];var feet=new Transform[3];
                    for(int i=0;i<3;i++)
                    {
                        bodies[i]=Object.Instantiate(enemy,field.transform,false);
                        feet[i]=Object.Instantiate(shade,field.transform,false);
                        var mat=new Material(enemy.GetComponent<MeshRenderer>().sharedMaterial);temps.Add(mat);
                        bodies[i].GetComponent<MeshRenderer>().sharedMaterial=mat;
                        bodies[i].GetComponent<MeshRenderer>().enabled=true;
                        feet[i].GetComponent<MeshRenderer>().enabled=true;
                        bodies[i].localScale=Vector3.one;
                    }
                    for(int set=0;set<3;set++)
                    for(int state=0;state<2;state++)
                    {
                        for(int i=0;i<3;i++)
                        {
                            int species=Party[set,i];
                            int pose=(set==0||i==2)?state:0;
                            int j=species+3*pose,l=Bounds[j,0],t=Bounds[j,1],r=Bounds[j,2],b=Bounds[j,3];
                            float scale=1.2012f*Relative[species]/(Bounds[species,3]-Bounds[species,1]);
                            if(pose==1 && species==0) scale*=439f/449;
                            float w=(Bounds[species,2]-Bounds[species,0])*scale;
                            Texture tex=pose==0?normal:alert;
                            var mesh=Quad(tex,l-9,t-9,r+9,b+9,Anchors[j],b,scale,0);temps.Add(mesh);
                            bodies[i].GetComponent<MeshFilter>().sharedMesh=mesh;
                            bodies[i].GetComponent<MeshRenderer>().sharedMaterial.mainTexture=tex;
                            float x=set==0?X[i]:(i==2?6.1f:i==1?3.33f:1.18f);
                            // Keep the hanging bell clear of the fixed lamp on the bridge.
                            if(place=="PixelBridge" && species==2) x=set==0?7.55f:7.46f;
                            float y=species==1?1.57f-(b-t)*scale*.5f:0;
                            bodies[i].localPosition=new Vector3(x,y,Z[i]);
                            feet[i].localScale=new Vector3(w*1.23f,w*(species==1?.22f:.44f),1);
                            feet[i].localPosition=new Vector3(x+.05f,.012f,Z[i]-feet[i].localScale.y*.47f);
                        }
                        for(int pass=fromPass;pass<2;pass++)
                        {
                            camera.ResetProjectionMatrix();
                            if(pass==1)
                            {
                                var m=Matrix4x4.Perspective(21.24f,16f/9,.2f,168f);
                                bool onBridge=place=="PixelBridge";
                                float zoom=onBridge?1.96f:2.12f;
                                float center=onBridge?.425f:(set==0?.392f:.36f);
                                m.m00*=zoom;m.m11*=zoom;m.m02=center*zoom;m.m12=-.207f*zoom;
                                camera.projectionMatrix=m;
                            }
                            field.Draw(0,0,4);
                            RenderTexture.active=field.Output;
                            pixels.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
                            string file=place+"-"+SetNames[set]+(state==0?"-idle":"-tell")+(pass==0?"-full":"-near")+".png";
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
