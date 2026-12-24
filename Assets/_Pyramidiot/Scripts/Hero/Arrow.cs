using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Une flèche qui file tout droit et se recale un peu vers ce qu'on vise.</summary>
    public class Arrow : MonoBehaviour
    {
        const float Speed = 24, Range = 22;
        int dir;
        float travelled;
        Vector3 toward;

        /// <summary>« toward » : à droite ou à gauche dans les salles, n'importe où dans le village.</summary>
        public static void Fire(Vector3 pos, Vector3 toward)
        {
            var g = new GameObject("Fleche");
            g.transform.position = pos;
            g.transform.rotation = Quaternion.FromToRotation(Vector3.right, toward);
            Model(g.transform);
            if (Game.I.Level(Power.Bow) > 1) Fx.Flame(g.transform, new Vector3(.5f, 0, 0), .4f);     // flèche de feu
            var a = g.AddComponent<Arrow>();
            a.dir = toward.x >= 0 ? 1 : -1; a.toward = toward;
        }

        /// <summary>La flèche seule, pointée vers +X.</summary>
        public static void Model(Transform t)
        {
            var wood = Shape.Mat(Shape.Hex("#8A5327"));
            Shape.Rod(t, wood, new Vector3(-.6f, 0, 0), new Vector3(.5f, 0, 0), .07f);
            Shape.Add(t, MeshKit.Cone, Shape.Mat(Shape.Hex("#FFD86B"), .6f, .2f, 1.6f), new Vector3(.45f, 0, 0), new Vector3(.2f, .35f, .2f), new Vector3(0, 0, -90));
            foreach (float a in new[] { 0f, 120f, 240f })
                Shape.Add(t, MeshKit.Block(new Vector3(.3f, .02f, .14f), .01f, 1), Shape.Mat(Shape.Hex("#D9402E")),
                    new Vector3(-.5f, 0, 0) + Quaternion.Euler(a, 0, 0) * new Vector3(0, 0, .08f), Vector3.one, new Vector3(a, 0, 0));
        }

        void Update()
        {
            float d = Speed * Time.deltaTime;
            var p = transform.position;
            if (Game.I.FreeWalk) { Stray(p, p + toward * d, d); return; }
            float aim = p.y, best = 9;
            foreach (var t in ArrowTarget.All) Consider(t && !t.Done, t ? t.transform.position : p, p, 1.7f, ref aim, ref best);
            foreach (var e in Enemy.All) Consider(e && e.Alive, e ? e.Center : p, p, 1.3f, ref aim, ref best);
            p.y = Mathf.MoveTowards(p.y, aim, d * .35f);
            var next = p + Vector3.right * dir * d;

            foreach (var t in ArrowTarget.All)
                if (t && !t.Done && Mathf.Abs(t.transform.position.x - next.x) < .7f && Mathf.Abs(t.transform.position.y - next.y) < 1.1f)
                {
                    t.Strike();
                    Destroy(gameObject);
                    return;
                }
            foreach (var e in Enemy.All)
                if (e && e.Alive && Mathf.Abs(e.Center.x - next.x) < e.radius + .3f && Mathf.Abs(e.Center.y - next.y) < e.height * .5f + .4f)
                {
                    e.Hit(1 + Game.I.Level(Power.Bow), dir, HitKind.Arrow);
                    Destroy(gameObject);
                    return;
                }
            if (Physics.Linecast(p, next, out _, ~0, QueryTriggerInteraction.Ignore) || (travelled += d) > Range)
            {
                Fx.Dust(p, 4);
                Destroy(gameObject);
                return;
            }
            transform.position = next;
        }

        /// <summary>Dans le village, la flèche vole tout droit et coupe les herbes.</summary>
        void Stray(Vector3 p, Vector3 next, float d)
        {
            foreach (var b in Breakable.All.ToArray())
                if (b && (new Vector2(b.Center.x - next.x, b.Center.z - next.z)).magnitude < .9f && Mathf.Abs(b.Center.y - next.y) < 1.4f) { b.Break(); Destroy(gameObject); return; }
            if (Physics.Linecast(p, next, out _, ~0, QueryTriggerInteraction.Ignore) || (travelled += d) > Range) { Fx.Dust(p, 4); Destroy(gameObject); return; }
            transform.position = next;
        }

        void Consider(bool ok, Vector3 target, Vector3 p, float window, ref float aim, ref float best)
        {
            float ahead = (target.x - p.x) * dir;
            if (!ok || ahead < 0 || ahead > best || Mathf.Abs(target.y - p.y) > window) return;
            best = ahead; aim = target.y;
        }
    }
}
