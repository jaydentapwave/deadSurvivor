using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using WindStudy;
using Object = UnityEngine.Object;

// Transient preview. No asset imports or scene saves. New travelers in fixed scenery.
public static class HometownCrew
{
    const string Root="docs/art/wardrobe-1227/";
    const string Destination="output/direction/wardrobe-1227/hometown/";
    // Bounds include 8px above hair, 6px below soles. Final value is center of stance.
    static readonly int[,,] Boxes={
        {{31,98,459,814,273},{483,128,870,814,699},{895,108,1266,815,1092},{1275,103,1758,815,1554}},
        {{1,58,533,685,291},{611,88,1010,685,726},{1054,59,1610,685,1360},{1611,43,2170,685,1913}}};
    static readonly int[] Foot={531,551,551,529};

    static Mesh SpriteMesh(Texture tex,int row,int i)
    {
        int l=Boxes[row,i,0],t=Boxes[row,i,1],r=Boxes[row,i,2],b=Boxes[row,i,3];
        float pivot=Boxes[row,i,4];
        float scale=1.2012f/(b-t-14)/1.56f;
        float lift=(600-Foot[i])/600f;
        var xyz=new List<Vector3>();var uv=new List<Vector2>();
        foreach(int y in new[]{b,t})
        foreach(int x in new[]{l,r}){
            xyz.Add(new Vector3((x-pivot)*scale,(b-6-y)*scale+lift,0));
            uv.Add(new Vector2(x/(float)tex.width,1-y/(float)tex.height));
        }
        var mesh=new Mesh{name="Wayfarer"};mesh.SetVertices(xyz);mesh.SetUVs(0,uv);mesh.SetTriangles(new[]{0,2,1,2,3,1},0);
        return mesh;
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
        mat.SetVector("_Rect",new Vector4(uv[0].x,uv[0].y,uv[uv.Length-1].x,uv[uv.Length-1].y));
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
            string[] versions={"clover","flint"};
            var sheets=new Texture2D[versions.Length];
            for(int k=0;k<sheets.Length;k++)sheets[k]=Load(temps,"hometown/"+versions[k],k==0?1774:2172,k==0?887:724);

            var src=File.ReadAllText(Root+"field-fit/ActorFit.shader").Replace("// CANOPY_SOURCE",File.ReadAllText("Assets/Game/03.Resources/Art/ForestLight/Canopy.hlsl"));
            var shader=ShaderUtil.CreateShaderAsset(src, false);
            temps.Add(shader);
            if(ShaderUtil.ShaderHasError(shader))throw new Exception(ShaderUtil.GetShaderMessages(shader)[0].message);

            foreach(string place in places)
            for(int row=0;row<versions.Length;row++)
            {
                var sc=EditorSceneManager.OpenPreviewScene("Assets/Game/01.Scene/"+place+".unity");
                try
                {
                    var field=sc.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
                    field.Prepare(1920,1080);

                    for(int i=0;i<4;i++)
                    {
                        var hero=field.transform.Find("Hero"+i);
                        var mesh=SpriteMesh(sheets[row],row,i);
                        temps.Add(mesh);
                        hero.GetComponent<MeshFilter>().sharedMesh=mesh;
                        hero.GetComponent<MeshRenderer>().sharedMaterial.mainTexture=sheets[row];
                    }
                    var enemy=field.transform.Find(field.actors[4].name);
                    var shade=field.transform.Find("Foot 4");
                    enemy.GetComponent<MeshRenderer>().enabled=false;
                    shade.GetComponent<MeshRenderer>().enabled=false;
                    field.Draw(0,0,4);
                    int region=place=="ForestPixel"?0:place=="PixelMill"?1:2;
                    for(int i=0;i<4;i++)
                        Shade(field.transform.Find("Hero"+i),field.transform.Find("Foot "+i),shader,temps,region,0,1);
                    field.Draw(0,0,4);
                    RenderTexture.active=field.Output;
                    pixels.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
                    File.WriteAllBytes(Destination+place+"-"+versions[row]+".png",pixels.EncodeToPNG());
                    count++;
                }
                finally{RenderTexture.active=active;EditorSceneManager.ClosePreviewScene(sc);}
            }
            if(ShaderUtil.ShaderHasError(shader))throw new Exception(ShaderUtil.GetShaderMessages(shader)[0].message);
        }
        finally{foreach(var obj in temps)Object.DestroyImmediate(obj);}
        return count;
    }
}
