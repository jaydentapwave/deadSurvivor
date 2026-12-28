using UnityEngine;
using UnityEngine.UI;

namespace WindStudy
{
    public sealed partial class WindFieldStudy
    {
        private static readonly string[] CostumeScenes =
        {
            "ForestPixel", "PixelMill", "PixelBridge", "PixelGrove", "PixelCamp",
            "PixelPass", "PixelLake", "PixelMaple", "PixelHarbor"
        };

        private readonly Transform[] _monsters = new Transform[3];
        private readonly Transform[] _monsterFeet = new Transform[3];
        private CloverClosetView _closet;

        private void CreateWardrobe(Canvas screen)
        {
            int region = System.Array.IndexOf(CostumeScenes, gameObject.scene.name);
            if (region < 0)
            {
                return;
            }
            var shader = Resources.Load<Shader>("Art/Clover/CloverCostume");
            var tex = new Texture2D[4];
            for (int i = 0; i < 4; i++)
            {
                tex[i] = Keep(new Texture2D(CloverParts.Width, CloverParts.Height, TextureFormat.RGBA32, false)
                {
                    name = "Traveler" + i, wrapMode = TextureWrapMode.Clamp
                });
                SetSprite(figures[i], shader, tex[i], region, 0, new Rect(0, 0, CloverParts.Width, CloverParts.Height),
                    221, 704, 1.2012f / 667, (600 - Feet[i]) * 1.56f / 600);
                contacts[i].localScale = new Vector3(1.18f, .58f, 1);
            }

            var enemies = Keep(CloverParts.Sheet("pocket", false));
            figures[4].GetComponent<MeshRenderer>().enabled = false;
            contacts[4].GetComponent<MeshRenderer>().enabled = false;
            AddFoe(0, new Vector3(1.2f, 0, -.68f), new Rect(14, 615, 489, 328), 244, 1.10f);
            AddFoe(1, new Vector3(3.94f, .79f, 1.37f), new Rect(538, 588, 443, 352), 742, 1.18f);
            AddFoe(2, new Vector3(6.84f, 0, -.8f), new Rect(1023, 600, 484, 353), 1266, 1.48f);
            party = 4;
            _closet = new CloverClosetView(screen, tex);

            void AddFoe(int index, Vector3 position, Rect rect, float pivot, float height)
            {
                float scale = 1.2012f * height / (rect.height - 16);
                var body = _monsters[index] = Instantiate(figures[4], transform, false);
                body.name = "CloverFoe" + index;
                body.position = position;
                SetSprite(body, shader, enemies, region, index == 1 ? 2 : 1, rect, pivot, rect.yMax - 8, scale, 0);
                var foot = _monsterFeet[index] = Instantiate(contacts[4], transform, false);
                foot.GetComponent<MeshRenderer>().enabled = index != 1;
                float width = scale * rect.width;
                foot.localScale = new Vector3(.79f * width, .295f * width, 1);
                foot.position = new Vector3(position.x + .05f, .012f, position.z - foot.localScale.y * .47f);
            }
        }

        private void SetSprite(Transform actor, Shader shader, Texture2D texture, int region, int kind,
            Rect rect, float pivot, float baseline, float scale, float lift)
        {
            var material = Keep(new Material(shader) { mainTexture = texture });
            var mesh = Keep(new Mesh { name = "Clover billboard" });
            Vector3 Point(float x, float y) => new Vector3((x - pivot) * scale, (baseline - y) * scale + lift, 0);
            mesh.vertices = new[] { Point(rect.xMin, rect.yMax), Point(rect.xMax, rect.yMax),
                Point(rect.xMin, rect.yMin), Point(rect.xMax, rect.yMin) };
            float l = rect.xMin / texture.width, r = rect.xMax / texture.width;
            float b = 1 - rect.yMax / texture.height, t = 1 - rect.yMin / texture.height;
            mesh.uv = new[] { new Vector2(l, b), new Vector2(r, b), new Vector2(l, t), new Vector2(r, t) };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            material.SetVector("_Rect", new Vector4(l, b, r, t));
            material.SetVector("_Size", new Vector4(rect.width * scale, rect.height * scale, 0, 0));
            material.SetFloat("_Kind", kind);
            material.SetFloat("_Map", region);
            actor.localScale = Vector3.one;
            actor.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = actor.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.enabled = true;
            var shadow = Keep(new Material(material) { renderQueue = 2990 });
            shadow.SetFloat("_Project", 1);
            // A child inherits position, rotation and the party-size visibility switch.
            var cast = Add("Projected shadow", mesh, shadow);
            cast.SetParent(actor, false);
            cast.localPosition = Vector3.zero;
            cast.localRotation = Quaternion.identity;
        }

        private void UpdateCostumes(float yaw, int team)
        {
            for (int i = 0; i < _monsters.Length; i++)
            {
                _monsters[i].gameObject.SetActive(team != 0);
                _monsterFeet[i].gameObject.SetActive(team != 0);
                _monsters[i].rotation = Quaternion.Euler(0, yaw, 0);
            }
        }
    }
}
