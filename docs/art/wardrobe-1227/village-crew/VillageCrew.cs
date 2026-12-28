using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using WindStudy;
using Object = UnityEngine.Object;

// Transient preview. No asset imports or scene saves. Study of original village cast in fixed scenery.
public static class VillageCrew
{
    const string Root="docs/art/wardrobe-1227/";
    const string Destination="output/direction/wardrobe-1227/village-crew/";
    // Pixel bounds (left, top, right, bottom, stance pivot). 8 px above and 6 below each person.
    static readonly int[,,] Boxes={
        {{46,118,568,647,327},{599,124,1059,647,835},{1105,120,1553,648,1341},{1626,120,2094,648,1900},
         {14,615,503,943,244},{538,588,981,940,742},{1023,600,1507,953,1266}},
        {{38,113,552,643,302},{603,128,1059,643,850},{1142,98,1535,643,1356},{1657,97,2097,643,1893},
         {14,615,503,943,244},{538,588,981,940,742},{1023,600,1507,953,1266}},
        {{48,99,563,660,352},{626,125,1047,660,848},{1165,94,1536,660,1339},{1656,97,2096,660,1893},
         {14,615,503,943,244},{538,588,981,940,742},{1023,600,1507,953,1266}}};
    static readonly float[] H={1,1,1,1,1.10f,1.18f,1.48f};
    static readonly float[] X={1.2f,3.94f,6.84f}, Z={-.68f,1.37f,-.8f};
    static readonly int[] Foot={531,551,551,529};

    static Mesh SpriteMesh(Texture tex,int row,int i,out float width)
    {
        int l=Boxes[row,i,0],t=Boxes[row,i,1],r=Boxes[row,i,2],b=Boxes[row,i,3];
        bool person=i<4;
        int pad=person?6:8;
        float pivot=Boxes[row,i,4];
        float scale=1.2012f*H[i]/(b-t-8-pad);
        width=(r-l)*scale;
        if(person)scale/=1.56f;
        float lift=person?(600-Foot[i])/600f:0;
        var xyz=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
        void Tile(int x1,int y1,int x2,int y2){
            int start=uv.Count;
            foreach(int y in new[]{y2,y1})
            foreach(int x in new[]{x1,x2}){
                // Only the compact study narrows below the chin. Preserve the face and height.
                float h=(b-pad-y)/(float)(b-t-8-pad);
                float taper=person && row==0 ? (i==3?.11f:.075f)*Mathf.SmoothStep(1,0,Mathf.InverseLerp(.25f,.43f,h)):0f;
                xyz.Add(new Vector3((x-pivot)*scale*(1f-taper),(b-pad-y)*scale+lift,0));
                uv.Add(new Vector2(x/(float)tex.width,1-y/(float)tex.height));
            }
            foreach(int v in new[]{0,2,1,2,3,1})indices.Add(start+v);
        }
        if(person && row==0){
            for(int y=b;y>t;y-=10)Tile(l,Math.Max(t,y-10),r,y);
        }else Tile(l,t,r,b);
        var mesh=new Mesh{name="Mill cast"};mesh.SetVertices(xyz);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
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
            string[] versions={"compact","gesture","ready"};
            var sheets=new Texture2D[versions.Length];
            for(int k=0;k<sheets.Length;k++)sheets[k]=Load(temps,"village-crew/"+versions[k],2172,724);
            var monsters=Load(temps,"village-cast/pocket",1536,1024);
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
                        var mesh=SpriteMesh(sheets[row],row,i,out _);
                        temps.Add(mesh);
                        hero.GetComponent<MeshFilter>().sharedMesh=mesh;
                        hero.GetComponent<MeshRenderer>().sharedMaterial.mainTexture=sheets[row];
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
                        var mesh=SpriteMesh(monsters,row,4+i,out float w);temps.Add(mesh);
                        bodies[i].GetComponent<MeshFilter>().sharedMesh=mesh;
                        mat.mainTexture=monsters;
                        float x=X[i],y=i==1?.79f:0f;
                        bodies[i].localPosition=new Vector3(x,y,Z[i]);
                        feet[i].localScale=new Vector3(w*1.23f,w*(i==1?.22f:.44f),1);
                        feet[i].localPosition=new Vector3(x+.05f,.012f,Z[i]-feet[i].localScale.y*.47f);
                    }
                    field.Draw(0,0,4);
                    int region=place=="ForestPixel"?0:place=="PixelMill"?1:2;
                    for(int i=0;i<4;i++)
                        Shade(field.transform.Find("Hero"+i),field.transform.Find("Foot "+i),shader,temps,region,0,1);
                    for(int i=0;i<3;i++)
                        Shade(bodies[i],feet[i],shader,temps,region,i==1?2:1,1);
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
