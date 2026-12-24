using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Éléments de décor fabriqués par le code. Ici l'Égypte ; le château est dans Decor.Chateau.cs, le village dans Decor.Village.cs.</summary>
    [ExecuteAlways]
    public partial class Decor : MonoBehaviour
    {
        public enum Kind
        {
            Column, Obelisk, Palm, Door, LightShaft, Pyramid, Dune, Cat, Cloud,
            Pillar, Window, Arch, Tower, Castle, Tree, Bush, Chandelier, Crystals, Flag, Hill, Treasure, Books,
            Home, Shop, Forge, School, Camp, FestiveTree, Lamp, Fence, Flowers, Gifts, Moon
        }
        public Kind kind;
        public float height = 9, width = 3;
        public Color color = new Color(1, .82f, .5f, .16f);
        [Tooltip("Matériau de pierre, pour les grandes pyramides")]
        public Material stone;
        Transform root;

        void OnEnable()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                if (transform.GetChild(i).name == "Decor") Kill(transform.GetChild(i).gameObject);
            root = Shape.Group(transform, "Decor");
            switch (kind)
            {
                case Kind.Column: Column(); break;
                case Kind.Obelisk: Obelisk(); break;
                case Kind.Palm: Palm(); break;
                case Kind.Door: Door(); break;
                case Kind.LightShaft: LightShaft(); break;
                case Kind.Pyramid: Pyramid(); break;
                case Kind.Cloud: Cloud(); break;
                case Kind.Dune: Shape.Add(root, MeshKit.Sphere, SandMat(), Vector3.zero, new Vector3(height * 3.2f, height, height * 1.8f)); break;
                case Kind.Cat: Cat(); break;
                default: if (kind >= Kind.Home) Village(); else Chateau(); break;
            }
        }

        void OnDisable() { if (root) Kill(root.gameObject); }
        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        static Material Stone => Shape.Mat(Shape.Hex("#E3B878"), .15f);
        static Material Gold => Shape.Mat(Shape.Hex("#FFC93C"), .7f, .65f);
        static Material SandMat() => Shape.Mat(Shape.Hex("#F2CB86"), .05f);

        void Column()
        {
            Shape.Add(root, MeshKit.Block(new Vector3(2.1f, .5f, 2.1f), .1f, 3), Stone, new Vector3(0, .25f, 0), Vector3.one);
            float h = height - 2.4f;
            var shaft = MeshKit.Lathe(new[] { new Vector2(.78f, 0), new Vector2(.86f, .25f), new Vector2(.82f, h * .5f), new Vector2(.7f, h) }, 20, true);
            Shape.Add(root, shaft, Stone, new Vector3(0, .5f, 0), Vector3.one);
            string[] c = { "#1F6F8B", "#D9A021", "#B5432E" };
            for (int i = 0; i < 3; i++)
            {
                Shape.Add(root, MeshKit.Cylinder, Shape.Mat(Shape.Hex(c[i]), .3f), new Vector3(0, h - .55f + i * .28f, 0), new Vector3(1.56f, .22f, 1.56f));
                Shape.Add(root, MeshKit.Cylinder, Shape.Mat(Shape.Hex(c[2 - i]), .3f), new Vector3(0, 1.1f + i * .28f, 0), new Vector3(1.78f, .22f, 1.78f));
            }
            var lotus = MeshKit.Lathe(new[] { new Vector2(.7f, 0), new Vector2(.82f, .35f), new Vector2(1.2f, 1.0f), new Vector2(1.38f, 1.2f), new Vector2(0, 1.2f) }, 20, true);
            Shape.Add(root, lotus, Shape.Mat(Shape.Hex("#2E8F7B"), .3f), new Vector3(0, h + .4f, 0), Vector3.one);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36;
                Shape.Add(root, MeshKit.Sphere, i % 2 == 0 ? Gold : Shape.Mat(Shape.Hex("#B5432E"), .3f), new Vector3(0, h + 1.05f, 0) + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 1.06f), new Vector3(.34f, .85f, .16f), new Vector3(26, a, 0));
            }
            Shape.Add(root, MeshKit.Block(new Vector3(1.9f, .5f, 1.9f), .08f, 3), Stone, new Vector3(0, height - .35f, 0), Vector3.one);
        }

        void Obelisk()
        {
            Shape.Add(root, MeshKit.Block(new Vector3(2.4f, .9f, 2.4f), .1f, 3), Stone, new Vector3(0, .45f, 0), Vector3.one);
            Shape.Add(root, FourSided(1.45f, .95f, height), Stone, new Vector3(0, .9f, 0), Vector3.one);
            Shape.Add(root, FourSided(.95f, .02f, 1.3f), Gold, new Vector3(0, .9f + height, 0), Vector3.one);
        }

        static Mesh FourSided(float r0, float r1, float h) => MeshKit.Lathe(new[] { new Vector2(r0, 0), new Vector2(r1, h) }, 4, false);

        void Palm()
        {
            Material bark = Shape.Mat(Shape.Hex("#9A6A3A"), .1f), leaf = Shape.Mat(Shape.Hex("#3FA65A"), .3f), leaf2 = Shape.Mat(Shape.Hex("#2E8A4E"), .3f);
            Vector3 p = Vector3.zero;
            int n = Mathf.RoundToInt(height / .7f);
            for (int i = 0; i < n; i++)
            {
                var q = new Vector3(Mathf.Sin(i * .13f) * height * .12f, i * .7f + .7f, 0);
                Shape.Rod(root, bark, p, q + (q - p) * .15f, .62f - i * .02f);
                p = q;
            }
            for (int i = 0; i < 9; i++)
            {
                var r = Quaternion.Euler(0, i * 40, 0);
                Vector3 a = p;
                for (int k = 1; k <= 4; k++)
                {
                    var b = p + r * new Vector3(0, .55f * k - .24f * k * k, .95f * k);
                    var f = Shape.Ball(root, i % 2 == 0 ? leaf : leaf2, (a + b) / 2, new Vector3(.75f - k * .1f, .12f, 1.3f));
                    f.localRotation = Quaternion.LookRotation(b - a);
                    a = b;
                }
            }
            for (int i = 0; i < 3; i++) Shape.Ball(root, bark, p + Quaternion.Euler(0, i * 120, 0) * new Vector3(0, -.25f, .35f), .42f);
        }

        void Door()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Shape.Add(root, MeshKit.Block(new Vector3(1.1f, 5, 1.4f), .12f, 3), Stone, new Vector3(s * 2.1f, 2.5f, 0), Vector3.one, new Vector3(0, 0, s * 3));
                for (int i = 0; i < 3; i++)
                    Shape.Add(root, MeshKit.Block(new Vector3(1.16f, .2f, 1.46f), .05f, 3), Shape.Mat(Shape.Hex(i == 1 ? "#D9A021" : "#1F6F8B"), .3f), new Vector3(s * (2.0f + .0f), 3.7f + i * .3f, 0), Vector3.one, new Vector3(0, 0, s * 3));
            }
            Shape.Add(root, MeshKit.Block(new Vector3(5.9f, 1.0f, 1.7f), .14f, 3), Stone, new Vector3(0, 5.3f, 0), Vector3.one);
            Shape.Ball(root, Shape.Mat(Shape.Hex("#FF8A2E"), .5f, 0, 1.8f), new Vector3(0, 5.35f, -.85f), new Vector3(.8f, .8f, .3f));
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 3; i++)
                    Shape.Ball(root, Shape.Mat(Shape.Hex(i == 1 ? "#FFC93C" : "#2FA7B8"), .4f), new Vector3(s * (1.15f + i * .1f), 5.5f - i * .16f, -.86f), new Vector3(1.5f - i * .2f, .17f, .12f));
            Shape.Add(root, MeshKit.Block(new Vector3(3.3f, 4.8f, .2f), .05f, 3), Shape.Mat(Shape.Hex("#FFD98A"), .1f, 0, 1.25f), new Vector3(0, 2.4f, .45f), Vector3.one);
        }

        void LightShaft()
        {
            var m = new Material(Resources.Load<Material>("Materiaux/ParticuleLueur")) { hideFlags = HideFlags.DontSave };
            m.SetColor("_BaseColor", color);
            for (int i = 0; i < 3; i++)
                Quad(m, new Vector3(i * 1.5f - 1.5f, height * .5f, i * .25f), new Vector3(2.6f + i * .7f, height * 1.7f, 1), new Vector3(0, 0, -17 + i * 2));
        }

        void Quad(Material m, Vector3 pos, Vector3 scale, Vector3 euler)
        {
            var mesh = new Mesh { hideFlags = HideFlags.DontSave };
            mesh.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            mesh.RecalculateNormals();
            var r = Shape.Add(root, mesh, m, pos, scale, euler, "Rayon").GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Pyramid()
        {
            Material a = Shape.Mat(Shape.Hex("#F0C070"), .08f), b = Shape.Mat(Shape.Hex("#E2AC5A"), .08f);
            const int steps = 22;
            for (int i = 0; i < steps; i++)
            {
                float w = height * 1.75f * (1 - i / (float)steps), h = height / steps;
                Shape.Add(root, MeshKit.Block(new Vector3(w, h * 1.02f, w), .12f, h * 4), stone ? stone : i % 2 == 0 ? a : b, new Vector3(0, (i + .5f) * h, 0), Vector3.one);
            }
            Shape.Add(root, FourSided(height * .075f, 0, height * .09f), Shape.Mat(Shape.Hex("#FFD24A"), .8f, .6f, .6f), new Vector3(0, height * .985f, 0), Vector3.one, new Vector3(0, 45, 0));
        }

        void Cloud()
        {
            var m = Shape.Mat(new Color(1, .99f, .96f), .05f, 0, .32f);
            float[] x = { -1.9f, -1.0f, 0, 1.05f, 1.9f, .4f, -.5f }, y = { 0, .35f, .55f, .3f, 0, .05f, 0 }, s = { 1.1f, 1.6f, 2, 1.5f, 1, 1.7f, 1.5f };
            for (int i = 0; i < x.Length; i++)
                Shape.Ball(root, m, new Vector3(x[i], y[i], 0) * height, new Vector3(s[i] * 1.15f, s[i] * .8f, s[i]) * height)
                    .GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Statue de chat assis.</summary>
        void Cat()
        {
            Material m = Shape.Mat(Shape.Hex("#4A4460"), .5f);
            Shape.Add(root, MeshKit.Block(new Vector3(1.6f, .7f, 2.2f), .1f, 3), Stone, new Vector3(0, .35f, 0), Vector3.one);
            Shape.Ball(root, m, new Vector3(0, 1.35f, -.25f), new Vector3(1.1f, 1.5f, 1.35f));
            Shape.Ball(root, m, new Vector3(0, 1.9f, .15f), new Vector3(.85f, 1.5f, .85f));
            Shape.Ball(root, m, new Vector3(0, 2.8f, .3f), new Vector3(.85f, .75f, .8f));
            for (int s = -1; s <= 1; s += 2)
            {
                Shape.Rod(root, m, new Vector3(s * .22f, .7f, .55f), new Vector3(s * .2f, 1.9f, .35f), .32f);
                Shape.Add(root, MeshKit.Cone, m, new Vector3(s * .25f, 3.0f, .25f), new Vector3(.34f, .55f, .2f), new Vector3(0, 0, -s * 10));
                Shape.Ball(root, Shape.Mat(Shape.Hex("#B8F24A"), .8f, 0, 1.2f), new Vector3(s * .18f, 2.85f, .66f), new Vector3(.17f, .13f, .1f));
            }
            Shape.Add(root, MeshKit.Torus, Gold, new Vector3(0, 2.4f, .22f), new Vector3(.95f, .95f, 1.6f), new Vector3(80, 0, 0));
        }
    }
}
