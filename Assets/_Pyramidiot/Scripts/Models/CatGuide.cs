using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Bastet, le petit chat noir et or qui accompagne le héros et lui parle.</summary>
    public class CatGuide : MonoBehaviour
    {
        Transform body, head, jaw;
        readonly Transform[] legs = new Transform[4], tail = new Transform[7], ears = new Transform[2];
        float facing = 1, heading = 150, blink, hop, lastY;
        Vector3 speed;

        void Start()
        {
            Material fur = Shape.Mat(Shape.Hex("#2B2440"), .45f), gold = Shape.Mat(Shape.Hex("#FFC93C"), .8f, .7f), pink = Shape.Mat(Shape.Hex("#F08CA0"), .3f);
            var root = Shape.Group(transform, "Chat");
            body = Shape.Group(root, "Corps", new Vector3(0, .42f, 0));
            Shape.Ball(body, fur, new Vector3(0, 0, -.1f), new Vector3(.46f, .46f, .82f));
            head = Shape.Group(body, "Tete", new Vector3(0, .3f, .36f));
            Shape.Ball(head, fur, new Vector3(0, .12f, .05f), new Vector3(.66f, .58f, .56f));
            Shape.Ball(head, fur, new Vector3(0, .02f, .28f), new Vector3(.3f, .2f, .18f));
            Shape.Ball(head, pink, new Vector3(0, .08f, .38f), new Vector3(.08f, .06f, .05f));
            jaw = Shape.Ball(head, pink, new Vector3(0, -.03f, .34f), new Vector3(.12f, .04f, .06f));
            Material eye = Shape.Mat(Shape.Hex("#B8F24A"), .9f, 0, 1.3f), black = Shape.Mat(new Color(.03f, .03f, .05f), .9f), white = Shape.Mat(Color.white, .8f, 0, .5f);
            for (int s = -1; s <= 1; s += 2)
            {
                Shape.Ball(head, eye, new Vector3(s * .15f, .17f, .27f), new Vector3(.18f, .2f, .1f));
                Shape.Ball(head, black, new Vector3(s * .145f, .17f, .305f), new Vector3(.07f, .16f, .06f));
                Shape.Ball(head, white, new Vector3(s * .165f, .22f, .325f), .035f);
                var ear = Shape.Group(head, "Oreille", new Vector3(s * .2f, .32f, .02f));
                Shape.Add(ear, MeshKit.Cone, fur, Vector3.zero, new Vector3(.25f, .36f, .14f), new Vector3(0, 0, -s * 14));
                Shape.Add(ear, MeshKit.Cone, pink, new Vector3(0, .02f, .035f), new Vector3(.15f, .24f, .1f), new Vector3(0, 0, -s * 14));
                Shape.Add(ear, MeshKit.Torus, gold, new Vector3(s * .1f, .05f, .06f), Vector3.one * .15f);
                ears[s < 0 ? 0 : 1] = ear;
            }
            Shape.Add(body, MeshKit.Torus, gold, new Vector3(0, .14f, .26f), new Vector3(.44f, .44f, .9f), new Vector3(-38, 0, 0));
            Shape.Ball(body, Shape.Mat(Shape.Hex("#2FA7B8"), .8f, 0, 1), new Vector3(0, -.02f, .42f), .11f);
            for (int i = 0; i < 4; i++)
            {
                legs[i] = Shape.Group(body, "Patte", new Vector3(i % 2 == 0 ? -.13f : .13f, -.1f, i < 2 ? .18f : -.34f));
                Shape.Rod(legs[i], fur, Vector3.zero, new Vector3(0, -.32f, 0), .14f);
                Shape.Ball(legs[i], gold, new Vector3(0, -.29f, .02f), new Vector3(.15f, .07f, .17f));
            }
            var parent = Shape.Group(body, "Queue", new Vector3(0, .1f, -.46f));
            for (int i = 0; i < 7; i++)
            {
                tail[i] = Shape.Group(parent, "Bout", i == 0 ? Vector3.zero : new Vector3(0, .14f, 0));
                Shape.Rod(tail[i], i == 5 ? gold : fur, Vector3.zero, new Vector3(0, .16f, 0), .1f);
                parent = tail[i];
            }
            Dress();
        }

        // ------------------------------------------------------------ le nœud de la boutique
        string trying;
        Transform bow;

        public void Try(string id) { trying = id; Dress(); }

        void Dress()
        {
            if (!head) return;
            bool on = trying == "noeud" || Wardrobe.WornAt(Wardrobe.Place.Cat) == "noeud";
            if (on && !bow)
            {
                bow = Wardrobe.Model("noeud", head);
                bow.localPosition = new Vector3(.17f, .43f, .12f);
                bow.localRotation = Quaternion.Euler(-12, 0, -16);
                bow.localScale = Vector3.one * .95f;
            }
            if (bow) bow.gameObject.SetActive(on);
        }

        public void Snap()
        {
            var h = Game.I.hero;
            transform.position = Behind(h);
            lastY = transform.position.y;
        }

        /// <summary>Sa place : un pas derrière le héros, mais jamais dans un mur.</summary>
        static Vector3 Behind(Hero h)
        {
            var p = Place(h);
            if (Game.I.FreeWalk && Physics.Linecast(h.Chest, p + Vector3.up, out var wall, ~0, QueryTriggerInteraction.Ignore) && !wall.collider.GetComponentInParent<Hero>())
                p = Ground(Vector3.Lerp(h.transform.position, wall.point, .6f));
            return p;
        }

        static Vector3 Place(Hero h) => Ground(h.transform.position + (Game.I.FreeWalk ? -h.Heading * 1.5f + Vector3.Cross(Vector3.up, h.Heading) * .9f : new Vector3(-1.8f * h.Facing, 0, .9f)));

        static Vector3 Ground(Vector3 p)
        {
            var from = new Vector3(p.x, p.y + 1.6f, Game.I.FreeWalk ? p.z : Mathf.Min(p.z, 1));
            if (Physics.Raycast(from, Vector3.down, out var h, 5, ~0, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
            return p;
        }

        void Update()
        {
            if (!Game.I || !body) return;
            var h = Game.I.hero;
            float dt = Mathf.Min(Time.deltaTime, .033f);
            bool climbing = h.Climbing && h.transform.position.y > h.Vine.transform.position.y + 1.5f;
            var want = climbing ? new Vector3(h.Vine.transform.position.x + h.Vine.side * .1f, h.transform.position.y - 1.7f, .35f)
                                : Behind(h);
            bool village = Game.I.FreeWalk;
            var old = transform.position;
            if ((want - old).magnitude > 16) old = want;
            bool still = Mathf.Abs(want.x - old.x) < .5f && Mathf.Abs(want.y - old.y) < .4f && (!village || h.Speed < .5f && (want - old).magnitude < 1.8f);
            var next = still ? new Vector3(old.x, Mathf.Lerp(old.y, want.y, 10 * dt), old.z)
                             : Vector3.SmoothDamp(old, want, ref speed, .22f, 15);
            transform.position = next;
            float vx = (next.x - old.x) / Mathf.Max(dt, .001f);

            float target = Mathf.Abs(vx) > .5f ? Mathf.Sign(vx) : h.transform.position.x > next.x ? 1 : -1;
            facing = Mathf.MoveTowards(facing, target, 7 * dt);
            bool talking = Game.I.bubble.Speaker == "bastet";
            transform.rotation = Quaternion.Euler(0, talking ? 160 : 180 - facing * 62, 0);
            if (village && !talking)
            {
                // dans le village, il trotte dans tous les sens
                var way = next - old; way.y = 0;
                vx = way.magnitude / Mathf.Max(dt, .001f);
                if (vx > .8f) heading = Mathf.MoveTowardsAngle(heading, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 600 * dt);
                transform.rotation = Quaternion.Euler(0, heading, 0);
            }

            if (climbing) transform.rotation = Quaternion.Euler(-78, h.Vine.side * 90, 0);
            float run = Mathf.Clamp01((Mathf.Abs(vx) + (climbing ? Mathf.Abs(next.y - old.y) / Mathf.Max(dt, .001f) : 0)) / 4), w = Time.time * 17;
            hop = Mathf.Lerp(hop, Mathf.Clamp01(Mathf.Abs(want.y - next.y)), 8 * dt);
            body.localPosition = new Vector3(0, .42f + Mathf.Abs(Mathf.Sin(w)) * .09f * run + Mathf.Sin(Time.time * 2.2f) * .012f, 0);
            body.localRotation = Quaternion.Euler(Mathf.Sin(w) * 6 * run, 0, 0);
            for (int i = 0; i < 4; i++) legs[i].localRotation = Quaternion.Euler(Mathf.Sin(w + (i < 2 ? 0 : Mathf.PI) + i % 2 * .5f) * 42 * run, 0, 0);
            for (int i = 0; i < 7; i++) tail[i].localRotation = Quaternion.Euler((i == 0 ? -62 : 17) + Mathf.Sin(Time.time * 2.4f - i * .5f) * 7, 0, Mathf.Sin(Time.time * 1.8f - i * .55f) * 11);

            bool open = talking && Game.I.sound.Speaking;
            jaw.localScale = new Vector3(.12f, open ? .05f + Mathf.Abs(Mathf.Sin(Time.time * 17)) * .11f : .035f, .06f);
            head.localRotation = Quaternion.Euler(open ? Mathf.Sin(Time.time * 8) * 5 : 0, 0, Mathf.Sin(Time.time * 1.1f) * 4);
            for (int i = 0; i < 2; i++) ears[i].localRotation = Quaternion.Euler(0, 0, Mathf.PerlinNoise(Time.time * 1.7f, i * 9) > .72f ? (i == 0 ? 12 : -12) : 0);
        }
    }
}
