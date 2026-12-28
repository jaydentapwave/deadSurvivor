using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using WindStudy;
using Object = UnityEngine.Object;

// Transient preview. No asset imports or scene saves. D anchors from DotLook.cs.
public static class FieldFit
{
    const string Root="docs/art/wardrobe-1227/";
    const string Destination="output/direction/wardrobe-1227/field-fit/";
    // Bounds at alpha >125. x anchor follows the stance, height follows the idle body.
    static readonly int[,] Bounds={{59,389,498,738},{600,381,1179,690},{1234,124,1705,738}};
    static readonly float[] Relative={1.13f,1.19f,2.17f};
    static readonly float[] Anchors={302,876,1526};
    static readonly float[] X={1.18f,3.94f,6.89f}, Z={-.68f,1.37f,-.8f};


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
    static void Shade(Transform obj, Transform foot, Shader sh, List<Object> temps, int region, int kind,int mode)
    {
        var renderer=obj.GetComponent<MeshRenderer>();
        var tex=renderer.sharedMaterial.mainTexture;
        var mesh=obj.GetComponent<MeshFilter>().sharedMesh;
        Vector2[] uv=mesh.uv;
        Vector3 size=Vector3.Scale(mesh.bounds.size,obj.localScale);
        var mat=new Material(sh){mainTexture=tex};
        temps.Add(mat);
        mat.SetVector("_Size",new Vector4(size.x,size.y,0,0));
        mat.SetVector("_Rect",new Vector4(uv[0].x,uv[0].y,uv[3].x,uv[3].y));
        mat.SetFloat("_Map",region);
        mat.SetFloat("_Kind",kind);
        mat.SetFloat("_Mode",mode);
        renderer.sharedMaterial=mat;
        var blob=new Material(mat){renderQueue=2990};
        temps.Add(blob);
        blob.SetFloat("_Project",1);
        var ground=Object.Instantiate(obj, obj.parent,false);
        ground.GetComponent<MeshRenderer>().sharedMaterial=blob;
        // The projected silhouette complements a smaller ground contact.
        foot.localScale=Vector3.Scale(foot.localScale,kind==2?new Vector3(.01f,.01f,1):new Vector3(.64f,.67f,1));
    }
    public static int Main() => Render(new[]{"ForestPixel","PixelMill","PixelBridge"});
    public static int Forest() => Render(new[]{"ForestPixel"});
    static int Render(string[] places)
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
            var src=File.ReadAllText(Root+"field-fit/ActorFit.shader").Replace("// CANOPY_SOURCE",File.ReadAllText("Assets/Game/03.Resources/Art/ForestLight/Canopy.hlsl"));
            var shader=ShaderUtil.CreateShaderAsset(src, false);
            temps.Add(shader);
            if(ShaderUtil.ShaderHasError(shader))throw new Exception(ShaderUtil.GetShaderMessages(shader)[0].message);

            int[] edge={26,462,954,1461,1958},sole={292,771,1263,1773},foot={531,551,551,529},top={147,151,149,150};
            foreach(string place in places)
            for(int mode=0;mode<=2;mode++)
            {
                var sc=EditorSceneManager.OpenPreviewScene("Assets/Game/01.Scene/"+place+".unity");
                try
                {
                    var field=sc.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
                    field.Prepare(1920,1080);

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

                    {
                        for(int i=0;i<3;i++)
                        {
                            int species=i;

                            int j=species,l=Bounds[j,0],t=Bounds[j,1],r=Bounds[j,2],b=Bounds[j,3];
                            float scale=1.2012f*Relative[species]/(Bounds[species,3]-Bounds[species,1]);

                            float w=(Bounds[species,2]-Bounds[species,0])*scale;
                            Texture tex=normal;
                            var mesh=Quad(tex,l-9,t-9,r+9,b+9,Anchors[j],b,scale,0);temps.Add(mesh);
                            bodies[i].GetComponent<MeshFilter>().sharedMesh=mesh;
                            bodies[i].GetComponent<MeshRenderer>().sharedMaterial.mainTexture=tex;
                            float x=X[i];
                            // Keep the hanging bell clear of the fixed lamp on the bridge.
                            if(place=="PixelBridge" && species==2) x=7.55f;
                            float y=species==1?1.57f-(b-t)*scale*.5f:0;
                            bodies[i].localPosition=new Vector3(x,y,Z[i]);
                            feet[i].localScale=new Vector3(w*1.23f,w*(species==1?.22f:.44f),1);
                            feet[i].localPosition=new Vector3(x+.05f,.012f,Z[i]-feet[i].localScale.y*.47f);
                        }
                        field.Draw(0,0,4);
                        if(mode>0)
                        {
                            int region=place=="ForestPixel"?0:place=="PixelMill"?1:2;
                            for(int i=0;i<4;i++)
                                Shade(field.transform.Find("Hero"+i),field.transform.Find("Foot "+i),shader,temps,region,0,mode);
                            for(int i=0;i<3;i++)
                                Shade(bodies[i],feet[i],shader,temps,region,i==1?2:1,mode);
                            field.Draw(0,0,4);
                        }
                        RenderTexture.active=field.Output;
                        pixels.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
                        File.WriteAllBytes(Destination+place+"-"+mode+".png",pixels.EncodeToPNG());
                        count++;
                    }
                }
                finally{RenderTexture.active=active;EditorSceneManager.ClosePreviewScene(sc);}
            }
            if(ShaderUtil.ShaderHasError(shader))throw new Exception(ShaderUtil.GetShaderMessages(shader)[0].message);
        }
        finally{foreach(var obj in temps)Object.DestroyImmediate(obj);}
        return count;
    }
}
