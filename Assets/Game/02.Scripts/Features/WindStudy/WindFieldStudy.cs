using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace WindStudy
{
    // Standalone visual study. Does not register with the expedition or consume its save data.
    public sealed partial class WindFieldStudy : MonoBehaviour
    {
        public TextAsset meshData;
        public Texture2D alpine;
        public Texture2D[] actors;
        public Shader valleyShader, actorShader, lensShader;
        readonly List<Object> owned = new();
        readonly List<Transform> figures = new();
        readonly List<Transform> contacts = new();
        Camera eye;
        Transform wheel;
        Material valley, lens;
        RenderTexture source, result;
        float clock, orbit, zoom = 1;
        bool paused, automatic = true;
        int party = 2;
        public RenderTexture Output => result;

        T Keep<T>(T obj) where T:Object {owned.Add(obj); return obj;}
        GameObject Child(string label)
        {
            var o = new GameObject(label);
            SceneManager.MoveGameObjectToScene(o, gameObject.scene);
            o.transform.SetParent(transform,false);
            return o;
        }
        Mesh ReadBatch(BinaryReader r, string label)
        {
            int count = r.ReadInt32(), indices = r.ReadInt32();
            var p = new Vector3[count]; var n = new Vector3[count]; var uv = new Vector2[count]; var c = new Color32[count];
            for (int i = 0; i < count; i++)
            {
                p[i] = Point(r); n[i] = Point(r).normalized;
                uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                c[i] = new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
            }
            var tris = new int[indices];
            for (int i = 0; i < indices; i++) tris[i] = r.ReadInt32();
            var mesh = Keep(new Mesh {name=label, indexFormat=count>65535?IndexFormat.UInt32:IndexFormat.UInt16});
            mesh.vertices=p;mesh.normals=n;mesh.uv=uv;mesh.colors32=c;mesh.triangles=tris;
            mesh.RecalculateBounds();mesh.UploadMeshData(true);
            return mesh;
        }
        static Vector3 Point(BinaryReader r) => new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        Transform Add(string label,Mesh mesh,Material mat,bool shadow=false)
        {
            var go=Child(label);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=go.AddComponent<MeshRenderer>();
            mr.sharedMaterial=mat;
            mr.shadowCastingMode=shadow?ShadowCastingMode.On:ShadowCastingMode.Off;
            return go.transform;
        }
        public void Prepare(int width,int height)
        {
            if (eye) return;
            valley=Keep(new Material(valleyShader){mainTexture=alpine});
            lens=Keep(new Material(lensShader));
            using (var r=new BinaryReader(new MemoryStream(meshData.bytes)))
            {
                Vector3 hub=Point(r);
                foreach (var label in new[]{"Hillside","Sails","Road","Wheat","Peaks"})
                {
                    var item=Add(label,ReadBatch(r,label),valley,label=="Hillside"||label=="Sails");
                    if (label=="Sails"){wheel=item;wheel.position=hub;}
                }
                if (r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailing scenery data");
            }
            var sun=Child("Afternoon").AddComponent<Light>();
            sun.type=LightType.Directional;sun.intensity=1.7f;sun.shadows=LightShadows.Soft;
            sun.shadowBias=.025f;sun.shadowNormalBias=.16f;
            sun.transform.rotation=Quaternion.LookRotation(new Vector3(.85f,-1,.42f));
            var card=Keep(new Mesh{name="Billboard"});
            card.vertices=new[]{new Vector3(-.5f,0),new Vector3(.5f,0),new Vector3(.5f,1),new Vector3(-.5f,1)};
            card.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};card.triangles=new[]{0,2,1,0,3,2};
            var shade=Keep(new Material(actorShader){renderQueue=2990});shade.SetFloat("_Shadow",1);
            for(int i=0;i<actors.Length;i++)
            {
                var body=Add(actors[i].name,card,Keep(new Material(actorShader){mainTexture=actors[i]}));
                var blob=Add("Foot "+i,card,shade);
                bool foe=i==4;
                body.localScale=foe?new Vector3(6.1f,3.05f,1):new Vector3(1.56f,1.56f,1);
                blob.rotation=Quaternion.Euler(90,0,0);
                blob.localScale=foe?new Vector3(7.4f,2.65f,1):new Vector3(1.85f,.87f,1);
                figures.Add(body);contacts.Add(blob);
            }
            eye=Child("Study lens").AddComponent<Camera>();eye.enabled=false;
            #if UNITY_EDITOR
            eye.scene=gameObject.scene;
            #endif
            eye.nearClipPlane=.2f;eye.farClipPlane=168;eye.allowHDR=true;
            eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.43f,.65f,.86f);
            eye.GetUniversalAdditionalCameraData().renderShadows=true;
            source=Keep(new RenderTexture(width,height,24,RenderTextureFormat.ARGBHalf));
            result=Keep(new RenderTexture(width,height,0,RenderTextureFormat.ARGB32));
            eye.targetTexture=source;
        }
        static readonly Vector3[] Four={new(-5.9f,0,1.54f),new(-4.42f,0,-.76f),new(-3.05f,0,1.08f),new(-1.53f,0,-1.27f),new(4.29f,0,-1.91f)};
        static readonly float[] Feet={531,551,551,529,0};
        public void Draw(float seconds,float yaw,int team,float magnify=1,bool effects=true)
        {
            var aim=new Vector3(0,2.48f,0);
            var rotation=Quaternion.Euler(10,yaw,0);
            eye.transform.SetPositionAndRotation(aim-rotation*Vector3.forward*30,rotation);
            eye.fieldOfView=21.24f/magnify;
            wheel.localRotation=Quaternion.Euler(0,0,seconds*30);
            valley.SetFloat("_Clock",seconds);lens.SetFloat("_Clock",seconds);
            for (int i=0;i<figures.Count;i++)
            {
                var f=figures[i];var shadow=contacts[i];
                bool on=team==4||(team==2&&(i==1||i==3||i==4));
                f.gameObject.SetActive(on);shadow.gameObject.SetActive(on);
                if(!on)continue;
                var pos=Four[i];
                if(team==2&&i!=4)pos=i==1?new Vector3(-3.95f,0,.25f):new Vector3(-.71f,0,0);
                f.rotation=Quaternion.Euler(0,yaw,0);
                f.position=pos-Vector3.up*(i==4?.062f:(600-Feet[i])*1.56f/600f);
                shadow.position=pos+new Vector3(.05f,.012f,-shadow.localScale.y*.47f);
            }
            if (_closet != null)
            {
                _closet.Animate(seconds, team);
                UpdateCostumes(yaw, team);
            }
            var active=RenderTexture.active;
            try
            {
                eye.Render();
                if(effects)Graphics.Blit(source,result,lens);else Graphics.Blit(source,result);
            }
            finally { RenderTexture.active=active; }
        }
        void Start()
        {
            Prepare(1920,1080);
            var clear = Child("Letterbox").AddComponent<Camera>();
            clear.clearFlags = CameraClearFlags.SolidColor;
            clear.backgroundColor = Color.black;
            clear.cullingMask = 0;
            var screen = Child("Presentation").AddComponent<Canvas>();
            screen.renderMode = RenderMode.ScreenSpaceOverlay;
            var view = Child("Frame").AddComponent<RawImage>();
            view.transform.SetParent(screen.transform, false);
            view.texture = result;
            view.raycastTarget = false;
            var fit = view.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = (float)result.width/result.height;
            CreateWardrobe(screen);
        }
        void Update()
        {
            _closet?.UpdateInsets();
            var kb=Keyboard.current;
            if (_closet != null && kb != null && (kb.cKey.wasPressedThisFrame ||
                (kb.escapeKey.wasPressedThisFrame && _closet.IsOpen)))
            {
                _closet.Toggle();
            }
            bool editing = _closet != null && _closet.IsOpen;
            if(!editing && kb!=null)
            {
                if(kb.spaceKey.wasPressedThisFrame)paused=!paused;
                if(kb.digit1Key.wasPressedThisFrame)party=0;
                if(kb.digit2Key.wasPressedThisFrame)party=2;
                if(kb.digit4Key.wasPressedThisFrame)party=4;
                if(kb.rKey.wasPressedThisFrame){orbit=0;zoom=1;automatic=true;}
                var dir=(kb.rightArrowKey.isPressed?1:0)-(kb.leftArrowKey.isPressed?1:0);
                if(dir!=0){automatic=false;orbit=Mathf.Clamp(orbit+dir*Time.deltaTime*13,-15,15);}
            }
            var m=Mouse.current;
            if (m != null && (_closet == null || !_closet.ConsumesPointer(
                m.position.ReadValue(), m.leftButton.wasPressedThisFrame, m.leftButton.isPressed)))
            {
                if(m.leftButton.isPressed){automatic=false;orbit=Mathf.Clamp(orbit-m.delta.ReadValue().x*.045f,-15,15);}
                zoom=Mathf.Clamp(zoom+m.scroll.ReadValue().y*.00065f,.95f,1.35f);
            }
            if(!paused)clock+=Time.deltaTime;
            if(automatic)orbit=Mathf.Sin(clock*Mathf.PI/6)*6;
            Draw(clock, editing ? 0 : orbit, editing ? 4 : party, editing ? 1 : zoom);
        }
        void OnDestroy()
        {
            if(eye)eye.targetTexture=null;
            foreach(var obj in owned)
            {
                if(!obj)continue;
                if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);
            }
            owned.Clear();
        }
    }
}
