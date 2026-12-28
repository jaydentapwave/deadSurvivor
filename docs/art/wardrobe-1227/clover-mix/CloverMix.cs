using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using WindStudy;
using Object = UnityEngine.Object;

// Transient preview. No asset imports or scene saves. Study of original village cast in fixed scenery.
public static class CloverMix
{
    const string Root="docs/art/wardrobe-1227/";
    const string Destination="output/direction/wardrobe-1227/clover-mix/";
    // Pixel bounds (left, top, right, bottom, stance pivot). 8 px above and 6 below each person.
    static readonly int[,,] Boxes={
        {{84,28,481,709,298},{598,32,1008,710,827},{1138,23,1538,710,1353},{1680,35,2077,710,1899},
         {14,615,503,943,244},{538,588,981,940,742},{1023,600,1507,953,1266}},
        {{86,31,476,707,298},{600,35,1002,707,825},{1139,26,1529,707,1347},{1679,39,2065,707,1888},
         {14,615,503,943,244},{538,588,981,940,742},{1023,600,1507,953,1266}},
        {{85,30,479,713,298},{600,35,1005,713,826},{1136,26,1532,714,1343},{1682,38,2077,714,1892},
         {14,615,503,943,244},{538,588,981,940,742},{1023,600,1507,953,1266}},
        {{89,34,474,706,298},{600,37,997,706,825},{1139,27,1523,706,1342},{1677,40,2057,706,1878},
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
                xyz.Add(new Vector3((x-pivot)*scale,(b-pad-y)*scale+lift,0));
                uv.Add(new Vector2(x/(float)tex.width,1-y/(float)tex.height));
            }
            foreach(int v in new[]{0,2,1,2,3,1})indices.Add(start+v);
        }
        Tile(l,t,r,b);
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
    static GameObject Shade(Transform obj, Transform foot, Shader sh, List<Object> temps, int region, int kind,int mode)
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
        return ground.gameObject;
    }
    static readonly string[] Regions={"ForestPixel","PixelMill","PixelBridge","PixelGrove","PixelCamp","PixelPass","PixelLake","PixelMaple","PixelHarbor"};
    public static int Main() => Render(Regions);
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
            // Index zero is a complete render. Each subsequent patch holds only the pixels
            // that change when two adjacent travelers swap outfits. Last two captures are controls.
            const int left=320, top=580, wPatch=672, hPatch=280;
            var patch=new Texture2D(wPatch,hPatch,TextureFormat.RGBA32,false);
            temps.Add(patch);
            var control=new[]{"1231","2312"};
            
            var sheets=new[]{Load(temps,"clover-mix/mix",2172,724),Load(temps,"clover-wear/town",2172,724),Load(temps,"clover-wear/roam",2172,724),Load(temps,"clover-field/plain",2172,724)};
            var monsters=Load(temps,"village-cast/pocket",1536,1024);
            var src=File.ReadAllText(Root+"clover-field/CloverFit.shader").Replace("// CANOPY_SOURCE",File.ReadAllText("Assets/Game/03.Resources/Art/ForestLight/Canopy.hlsl"));
            var shader=ShaderUtil.CreateShaderAsset(src, false);
            temps.Add(shader);
            if(ShaderUtil.ShaderHasError(shader))throw new Exception(ShaderUtil.GetShaderMessages(shader)[0].message);

            foreach(string place in places)
            {
                var sc=EditorSceneManager.OpenPreviewScene("Assets/Game/01.Scene/"+place+".unity");
                try
                {
                    var field=sc.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
                    field.Prepare(1920,1080);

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
                        var mesh=SpriteMesh(monsters,0,4+i,out float w);temps.Add(mesh);
                        bodies[i].GetComponent<MeshFilter>().sharedMesh=mesh;
                        mat.mainTexture=monsters;
                        float x=X[i],y=i==1?.79f:0f;
                        bodies[i].localPosition=new Vector3(x,y,Z[i]);
                        feet[i].localScale=new Vector3(w*1.23f,w*(i==1?.22f:.44f),1);
                        feet[i].localPosition=new Vector3(x+.05f,.012f,Z[i]-feet[i].localScale.y*.47f);
                    }
                    field.Draw(0,0,4);
                    int region=Array.IndexOf(Regions,place);
                    for(int i=0;i<3;i++)
                        Shade(bodies[i],feet[i],shader,temps,region,i==1?2:1,1);
                    // Keep the same map, lighting and monster objects for all wardrobe changes.
                    var contactScales=new Vector3[4];
                    for(int i=0;i<4;i++)contactScales[i]=field.transform.Find("Foot "+i).localScale;
                    Color32[] baseline=null;
                    for(int take=0;take<=30+control.Length;take++)
                    {
                        for(int i=0;i<4;i++)
                        {
                            int row=0;
                            if(take>30)row=control[take-31][i]-'0';
                            else if(take>0 && (take-1)/15==i/2){
                                int pair=(take-1)%15+1;
                                row=i%2==0?pair/4:pair%4;
                            }
                            var hero=field.transform.Find("Hero"+i);
                            var mesh=SpriteMesh(sheets[row],row,i,out _);
                            temps.Add(mesh);
                            hero.GetComponent<MeshFilter>().sharedMesh=mesh;
                            hero.GetComponent<MeshRenderer>().sharedMaterial.mainTexture=sheets[row];
                        }
                        var projections=new GameObject[4];
                        for(int i=0;i<4;i++){
                            var foot=field.transform.Find("Foot "+i);
                            foot.localScale=contactScales[i];
                            projections[i]=Shade(field.transform.Find("Hero"+i),foot,shader,temps,region,0,1);
                        }
                        field.Draw(0,0,4);
                        RenderTexture.active=field.Output;
                        if(take==0){
                            pixels.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
                            baseline=pixels.GetPixels32();
                            File.WriteAllBytes(Destination+place+".png",pixels.EncodeToPNG());
                        }else{
                            patch.ReadPixels(new Rect(left,1080-top-hPatch,wPatch,hPatch),0,0,false);
                            if(take<=30){
                                var colors=patch.GetPixels32();
                                for(int j=0;j<colors.Length;j++){
                                    var p=colors[j];
                                    var q=baseline[(1080-top-hPatch+j/wPatch)*1920+left+j%wPatch];
                                    colors[j]=(p.r==q.r && p.g==q.g && p.b==q.b)
                                        ?new Color32(0,0,0,0):new Color32(p.r,p.g,p.b,255);
                                }
                                patch.SetPixels32(colors);
                            }
                            File.WriteAllBytes(Destination+place+"-"+take+".png",patch.EncodeToPNG());
                        }
                        count++;
                        foreach(var projection in projections)Object.DestroyImmediate(projection);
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
