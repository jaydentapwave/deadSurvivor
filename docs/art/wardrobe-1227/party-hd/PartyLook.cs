using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using WindStudy;
using Object = UnityEngine.Object;

// Editor-only preview. The PNGs stay outside Assets. Partition the four slots by UVs.
public static class PartyLook
{
    const string Source="docs/art/wardrobe-1227/party-hd/";
    const string Destination="output/direction/wardrobe-1227/party-hd/";
    static readonly int[] Foot={531,551,551,529};
    static readonly int[,] Sole={{263,666,1141,1582},{246,667,1108,1550}};
    static readonly int[,] Base={{783,785,785,785},{738,739,740,738}};
    static readonly int[,] Top={{163,172,171,180},{177,181,172,195}};

    static Mesh Card(int variant, int who)
    {
        // B has overlapping X bounds at the bow and the tip of the blade.
        int[][] edges=variant==0
            ?new[]{new[]{120,12,406,851,1305,1755},new[]{804,12,406,851,1305,1755}}
            :new[]{new[]{112,3,403,862,1345,1772},new[]{309,3,403,862,1345,1772},
                   new[]{362,3,403,862,1316,1772},new[]{480,3,403,862,1287,1772},
                   new[]{548,3,445,862,1287,1772},new[]{769,3,445,862,1287,1772}};
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
        float scale=462f/(Base[variant,who]-Top[variant,who]);
        foreach(var edge in edges)
        {
            int start=vertices.Count;
            for(int j=1;j<=2;j++)
            {
                int x=edge[who+j], y=edge[0];
                vertices.Add(new Vector3((x-Sole[variant,who])*scale/600f,
                    (600-Foot[who]+(Base[variant,who]-y)*scale)/600f,0));
                uv.Add(new Vector2(x/1774f,1-y/887f));
            }
            if(start>0)tris.AddRange(new[]{start-2,start-1,start,start,start-1,start+1});
        }
        var mesh=new Mesh{name="Party candidate"};
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
        return mesh;
    }

    public static int Main()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Editor busy");
        var active=RenderTexture.active;
        var temps=new List<Object>();
        int count=0;
        try
        {
            Directory.CreateDirectory(Destination);
            var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);temps.Add(pixels);
            string[] labels={"A","B","original"};
            var textures=new Texture2D[2];var meshes=new Mesh[2,4];
            for(int v=0;v<2;v++)
            {
                var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
                temps.Add(t);
                if(!t.LoadImage(File.ReadAllBytes(Source+labels[v]+".png"))||t.width!=1774||t.height!=887)
                    throw new InvalidDataException("Lineup size changed");
                t.filterMode=FilterMode.Bilinear;
                textures[v]=t;
                for(int a=0;a<4;a++)temps.Add(meshes[v,a]=Card(v,a));
            }
            foreach(string place in new[]{"ForestPixel","PixelCamp","PixelHarbor"})
            {
                var sc=EditorSceneManager.OpenPreviewScene("Assets/Game/01.Scene/"+place+".unity");
                try
                {
                    var field=sc.GetRootGameObjects()[0].GetComponent<WindFieldStudy>();
                    field.Prepare(1920,1080);
                    var camera=field.GetComponentInChildren<Camera>();
                    for(int v=2;v>=0;v--)
                    {
                        if(v<2)for(int i=0;i<4;i++)
                        {
                            var person=field.transform.Find("Hero"+i);
                            person.GetComponent<MeshFilter>().sharedMesh=meshes[v,i];
                            person.GetComponent<MeshRenderer>().sharedMaterial.mainTexture=textures[v];
                        }
                        for(int pass=0;pass<2;pass++)
                        {
                            camera.ResetProjectionMatrix();
                            if(pass==1)
                            {
                                var m=Matrix4x4.Perspective(21.24f,16f/9,.2f,168f);
                                m.m00*=2.75f;m.m11*=2.75f;m.m02=-.36f*2.75f;m.m12=-.312f*2.75f;
                                camera.projectionMatrix=m;
                            }
                            field.Draw(0,0,4);
                            RenderTexture.active=field.Output;
                            pixels.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
                            string file=place+"-"+labels[v]+(pass==0?"-full":"-near")+".png";
                            File.WriteAllBytes(Destination+file,pixels.EncodeToPNG());
                            count++;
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
