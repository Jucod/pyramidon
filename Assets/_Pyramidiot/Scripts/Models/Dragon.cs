using UnityEngine;

namespace Pyramidiot
{
    /// <summary>
    /// Flamme, le gros dragon qui s'ennuie. Il dort en ronflant de petits nuages, ouvre un œil,
    /// puis bat des ailes quand il parle. Il garde la couronne du roi sur la tête jusqu'à la fin.
    /// </summary>
    [ExecuteAlways]
    public class Dragon : Speaker
    {
        Transform root, body, head, jaw, lidL, lidR, wingL, wingR, crown;
        readonly Transform[] neck = new Transform[5], tail = new Transform[9];
        float awake, nextPuff, talk;
        bool wantAwake;

        static readonly Vector3 Shoulders = new Vector3(0, 2.75f, .1f), HeadUp = new Vector3(0, 4.55f, .75f), HeadDown = new Vector3(.25f, 2.7f, 1.75f);

        public override string Id => "dragon";
        public override Vector3 Mouth => transform.position + Vector3.up * 5.3f;

        void OnEnable() { Build(); Pose(0, 0); }
        void OnDisable() { if (root) Kill(root.gameObject); }
        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        public override void Wake()
        {
            if (wantAwake) return;
            wantAwake = true;
            Game.I.Sound("dragon");
            Game.I.cam.Shake(.2f, .9f);
            Puff(10);
        }

        void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                if (transform.GetChild(i).name == "Dragon") Kill(transform.GetChild(i).gameObject);
            root = Shape.Group(transform, "Dragon");
            Material skin = Shape.Mat(Shape.Hex("#3FB56B"), .45f), dark = Shape.Mat(Shape.Hex("#2A8C55"), .4f), belly = Shape.Mat(Shape.Hex("#FBE7A6"), .35f), fold = Shape.Mat(Shape.Hex("#EFCB74"), .35f),
                fire = Shape.Mat(Shape.Hex("#FF8A3C"), .5f, 0, .25f), horn = Shape.Mat(Shape.Hex("#FFF3DA"), .6f), ink = Shape.Mat(new Color(.08f, .07f, .06f), .7f), gold = Shape.Mat(Shape.Hex("#FFC93C"), .8f, .75f);

            body = Shape.Group(root, "Corps");
            Shape.Ball(body, skin, new Vector3(0, 1.65f, -.35f), new Vector3(3.3f, 3.1f, 3.3f));
            Shape.Ball(body, belly, new Vector3(0, 1.5f, .30f), new Vector3(2.45f, 2.65f, 2.4f));
            for (int i = 0; i < 5; i++)
            {
                float y = .75f + i * .42f, k = Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((y - 1.5f) / 1.325f, 2)));
                Shape.Ball(body, fold, new Vector3(0, y, .30f + 1.12f * k), new Vector3(1.75f * k, .1f, .28f));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Shape.Ball(body, skin, new Vector3(s * 1.35f, .75f, .25f), new Vector3(1.35f, 1.5f, 1.9f));
                Shape.Ball(body, dark, new Vector3(s * 1.45f, .3f, 1.05f), new Vector3(1.05f, .6f, 1.25f));
                for (int i = -1; i <= 1; i++) Shape.Ball(body, horn, new Vector3(s * 1.45f + i * .32f, .2f, 1.62f), new Vector3(.24f, .26f, .34f));
                Shape.Rod(body, skin, new Vector3(s * 1.2f, 2.35f, .55f), new Vector3(s * 1.15f, 1.6f, 1.35f), .5f);
                Shape.Ball(body, dark, new Vector3(s * 1.1f, 1.52f, 1.45f), .56f);
                for (int i = -1; i <= 1; i++) Shape.Ball(body, horn, new Vector3(s * 1.1f + i * .16f, 1.4f, 1.7f), .14f);
            }
            for (int i = 0; i < 4; i++)
                Shape.Add(body, MeshKit.Cone, fire, new Vector3(0, 3.0f - i * .52f, -1.35f - i * .32f), new Vector3(.5f, .75f, .34f), new Vector3(-48 - i * 14, 0, 0));

            wingL = Wing(-1, dark, fire); wingR = Wing(1, dark, fire);
            for (int i = 0; i < neck.Length; i++) neck[i] = Shape.Ball(root, skin, Vector3.zero, 1.5f - i * .1f);
            BuildTail(skin, fire);
            BuildHead(skin, dark, belly, fire, horn, ink, gold);
        }

        void BuildTail(Material skin, Material fire)
        {
            var parent = Shape.Group(root, "Queue", new Vector3(.9f, .75f, -1.1f));
            parent.localRotation = Quaternion.Euler(0, 62, 0);
            for (int i = 0; i < tail.Length; i++)
            {
                tail[i] = Shape.Group(parent, "Bout", i == 0 ? Vector3.zero : new Vector3(0, 0, .52f));
                Shape.Ball(tail[i], skin, new Vector3(0, 0, .2f), new Vector3(1.35f - i * .125f, 1.25f - i * .12f, 1.1f - i * .05f));
                if (i % 2 == 1) Shape.Add(tail[i], MeshKit.Cone, fire, new Vector3(0, .5f - i * .045f, .2f), new Vector3(.34f, .5f - i * .02f, .26f));
                parent = tail[i];
            }
            Shape.Add(parent, MeshKit.Cone, fire, new Vector3(0, .02f, .42f), new Vector3(.85f, .95f, .3f), new Vector3(90, 0, 0));
        }

        Transform Wing(int s, Material bone, Material skin)
        {
            var w = Shape.Group(root, "Aile", new Vector3(s * 1.05f, 2.85f, -.85f));
            Vector3 elbow = new Vector3(s * 1.0f, 1.25f, -.1f);
            Shape.Rod(w, bone, Vector3.zero, elbow, .26f);
            Vector3[] tips = { new Vector3(s * 2.9f, 1.75f, -.15f), new Vector3(s * 2.75f, .55f, -.1f), new Vector3(s * 1.95f, -.35f, -.05f) };
            foreach (var t in tips) Shape.Rod(w, bone, elbow, t, .15f);
            // la toile entre les doigts
            var all = new[] { tips[0], tips[1], tips[2], new Vector3(s * .15f, -.35f, 0) };
            for (int i = 0; i < 3; i++) Shape.Add(w, Web(elbow, all[i], all[i + 1]), skin, Vector3.zero, Vector3.one);
            return w;
        }

        /// <summary>Un morceau de toile visible des deux côtés, avec un bord creusé.</summary>
        static Mesh Web(Vector3 top, Vector3 a, Vector3 b)
        {
            const int n = 8;
            var v = new Vector3[(n + 2) * 2]; var t = new int[n * 6];
            for (int side = 0; side < 2; side++)
            {
                int o = side * (n + 2);
                v[o] = top;
                for (int i = 0; i <= n; i++)
                {
                    float k = i / (float)n;
                    v[o + 1 + i] = Vector3.Lerp(Vector3.Lerp(a, b, k), top, Mathf.Sin(k * Mathf.PI) * .24f);
                }
                for (int i = 0; i < n; i++)
                {
                    int q = side * n * 3 + i * 3;
                    t[q] = o; t[q + 1] = o + 1 + i + (side == 0 ? 0 : 1); t[q + 2] = o + 1 + i + (side == 0 ? 1 : 0);
                }
            }
            var m = new Mesh { name = "Toile", vertices = v, triangles = t, uv = new Vector2[v.Length], hideFlags = HideFlags.DontSave };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        void BuildHead(Material skin, Material dark, Material belly, Material fire, Material horn, Material ink, Material gold)
        {
            head = Shape.Group(root, "Tete");
            Shape.Ball(head, skin, new Vector3(0, .15f, 0), new Vector3(2.15f, 1.75f, 1.8f));
            Shape.Ball(head, skin, new Vector3(0, -.18f, .95f), new Vector3(1.6f, 1.0f, 1.45f));
            for (int s = -1; s <= 1; s += 2)
            {
                Shape.Ball(head, dark, new Vector3(s * .36f, .16f, 1.42f), new Vector3(.36f, .3f, .34f));
                Shape.Ball(head, ink, new Vector3(s * .38f, .17f, 1.57f), new Vector3(.15f, .13f, .1f));
                Shape.Add(head, MeshKit.Cone, horn, new Vector3(s * .62f, .85f, -.25f), new Vector3(.36f, 1.15f, .36f), new Vector3(-24, 0, -s * 20));
                Shape.Add(head, MeshKit.Cone, fire, new Vector3(s * 1.0f, .2f, -.2f), new Vector3(.62f, .95f, .22f), new Vector3(-20, 0, -s * 72));
                Shape.Add(head, MeshKit.Cone, horn, new Vector3(s * .42f, -.46f, 1.38f), new Vector3(.16f, .28f, .16f), new Vector3(180, 0, 0));
                Shape.Ball(head, Shape.Mat(Shape.Hex("#F59A8A"), .3f), new Vector3(s * .82f, -.12f, .62f), new Vector3(.36f, .24f, .3f));
            }
            Shape.Eyes(head, new Vector3(0, .55f, .68f), .92f, .68f, .12f);
            lidL = Shape.Ball(head, dark, new Vector3(-.46f, .55f, .70f), new Vector3(.76f, .84f, .56f));
            lidR = Shape.Ball(head, dark, new Vector3(.46f, .55f, .70f), new Vector3(.76f, .84f, .56f));
            jaw = Shape.Group(head, "Machoire", new Vector3(0, -.48f, .3f));
            Shape.Ball(jaw, belly, new Vector3(0, -.08f, .62f), new Vector3(1.3f, .46f, 1.4f));
            Shape.Ball(jaw, Shape.Mat(Shape.Hex("#E0574A"), .5f), new Vector3(0, .06f, .72f), new Vector3(.8f, .22f, 1.0f));

            // la couronne du roi, un peu de travers
            crown = Shape.Group(head, "Couronne", new Vector3(.12f, 1.02f, -.02f));
            crown.localRotation = Quaternion.Euler(4, 0, -9);
            KingCrown(crown, gold, .52f);
        }

        /// <summary>Couronne à pointes, utilisée par le dragon puis par le héros.</summary>
        public static void KingCrown(Transform t, Material gold, float r)
        {
            Shape.Add(t, MeshKit.Lathe(new[] { new Vector2(r * .94f, 0), new Vector2(r * 1.05f, 0), new Vector2(r * 1.08f, r * .16f), new Vector2(r, r * .2f), new Vector2(r * 1.04f, r * .62f), new Vector2(r * .97f, r * .62f), new Vector2(r * .93f, 0) }, 28, false), gold, Vector3.zero, Vector3.one);
            Shape.Ball(t, Shape.Mat(Shape.Hex("#B3202E"), .25f), new Vector3(0, r * .42f, 0), new Vector3(r * 1.84f, r * 1.1f, r * 1.84f));
            string[] stones = { "#E0314A", "#2E9BE6", "#2FBF71", "#2E9BE6" };
            for (int i = 0; i < 8; i++)
            {
                var q = Quaternion.Euler(0, i * 45, 0);
                Shape.Add(t, MeshKit.Cone, gold, q * new Vector3(0, r * .55f, r), new Vector3(r * .5f, r * .62f, r * .2f), new Vector3(0, i * 45, 0));
                Shape.Ball(t, gold, q * new Vector3(0, r * 1.2f, r), r * .2f);
                Shape.Ball(t, Shape.Mat(Shape.Hex(stones[i % 4]), .9f, 0, .7f), q * new Vector3(0, r * .4f, r * 1.05f), new Vector3(r * .24f, r * .28f, r * .16f));
            }
        }

        void Puff(int n)
        {
            for (int s = -1; s <= 1; s += 2)
                Fx.Burst(head.TransformPoint(new Vector3(s * .38f, .2f, 1.75f)), new Color(1, 1, 1, .55f), n, 1.6f, .8f, 1.3f, -.12f, false);
        }

        void Update()
        {
            if (!root || !head) return;
            if (!Application.isPlaying) { Pose(0, 0); return; }
            awake = Mathf.MoveTowards(awake, wantAwake ? 1 : 0, Time.deltaTime * .75f);
            talk = Mathf.MoveTowards(talk, Talking ? 1 : 0, Time.deltaTime * 6);
            if (Time.time > nextPuff) { nextPuff = Time.time + (wantAwake ? 5 : 3.1f); Puff(wantAwake ? 3 : 5); }
            if (crown.gameObject.activeSelf && Game.I && Game.I.Has(Power.Crown)) crown.gameObject.SetActive(false);
            Pose(Time.time, Mathf.SmoothStep(0, 1, awake));
        }

        void Pose(float t, float up)
        {
            float breath = Mathf.Sin(t * (up > .5f ? 2.2f : 1.4f)), happy = Application.isPlaying && Game.I && Game.I.hero.visual.Cheering ? 1 : 0;
            body.localScale = new Vector3(1 + breath * .012f, 1 + breath * .022f, 1 + breath * .012f);
            root.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(t * 6)) * .35f * happy;

            head.localPosition = Vector3.Lerp(HeadDown, HeadUp, up) + new Vector3(Mathf.Sin(t * .9f) * .08f * up, breath * .07f, 0);
            head.localRotation = Quaternion.Euler(Mathf.Lerp(20, 4, up) + Mathf.Sin(t * 8) * 5 * talk, Mathf.Sin(t * .7f) * 6 * up, Mathf.Lerp(9, 0, up) + Mathf.Sin(t * 1.3f) * 3 * up);
            for (int i = 0; i < neck.Length; i++)
            {
                float k = i / (neck.Length - 1f);
                var mid = Vector3.Lerp(Shoulders, head.localPosition, .5f) + new Vector3(0, .25f, -.35f);
                neck[i].localPosition = Vector3.Lerp(Vector3.Lerp(Shoulders, mid, k), Vector3.Lerp(mid, head.localPosition + new Vector3(0, -.2f, -.35f), k), k);
            }
            float open = Mathf.Clamp01(up * 1.4f - .2f), wink = up > .9f && Mathf.Repeat(t, 4.2f) < .13f ? 0 : 1;
            var lid = new Vector3(.76f, .84f * Mathf.Lerp(1, .02f, open * wink), .56f);
            foreach (var l in new[] { lidL, lidR })
            {
                l.localScale = lid;
                l.localPosition = new Vector3(l.localPosition.x, .55f + .42f * (1 - lid.y / .84f), .70f);
                l.gameObject.SetActive(lid.y > .05f);
            }
            jaw.localRotation = Quaternion.Euler(6 + talk * Mathf.Abs(Mathf.Sin(t * 12)) * 17 + happy * 12, 0, 0);
            float flap = Mathf.Lerp(-16, 6, up) + Mathf.Sin(t * Mathf.Lerp(1.5f, 7, Mathf.Max(talk, happy))) * Mathf.Lerp(3, 17, Mathf.Max(talk, happy));
            wingL.localRotation = Quaternion.Euler(0, 14, -flap); wingR.localRotation = Quaternion.Euler(0, -14, flap);
            for (int i = 0; i < tail.Length; i++)
                tail[i].localRotation = Quaternion.Euler(i == 0 ? 6 : i > 5 ? -9 : 0, -11 + Mathf.Sin(t * 1.6f - i * .45f) * Mathf.Lerp(1.2f, 5, up), 0);
        }
    }
}
