using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>
    /// Faire tomber des tours en carton : avec des bombes à la main, ou avec un trébuchet.
    /// Les flèches envoient plus près ou plus loin, une ligne de points montre où ça tombera, espace lance.
    /// Les munitions ne manquent jamais, et chaque tir est un peu plus fort que le précédent.
    /// La position est l'endroit où se tient le héros ; les tours apparaissent à sa droite.
    /// </summary>
    public class Siege : MiniGame
    {
        public enum Look { Bombs, Trebuchet }
        public Look look;

        class Box { public Transform t; public Rigidbody body; public Vector3 home; public bool down; public float speed; }
        class Cart { public readonly List<Box> load = new List<Box>(); public Transform floor; public readonly List<Transform> wheels = new List<Transform>(); public float speed; public bool hit; }

        const float Gravity = 15;
        readonly List<Box> boxes = new List<Box>();
        readonly Transform[] dots = new Transform[26];
        Transform shot, arm, sling;
        Material white, green;
        float aim = .25f, turning;
        int fired;
        bool flying, ready;

        bool Big => look == Look.Trebuchet;
        float Far => Mathf.Lerp(Big ? 9 : 5, Big ? 25 : 16, aim);
        Vector3 Origin => transform.position + (Big ? new Vector3(1.9f, 5.5f, 0) : new Vector3(.7f, 2, 0));

        /// <summary>Vitesse de départ pour retomber à la distance choisie, toujours avec une belle cloche.</summary>
        Vector3 Speed()
        {
            float angle = (Big ? 42 : 50) * Mathf.Deg2Rad, drop = Origin.y - transform.position.y;
            float x = Far - (Origin.x - transform.position.x), c = Mathf.Cos(angle);
            float v = Mathf.Sqrt(Gravity * x * x / (2 * c * c * (x * Mathf.Tan(angle) + drop)));
            return new Vector3(c, Mathf.Sin(angle), 0) * v;
        }

        static Vector3 Fly(Vector3 from, Vector3 v, float t) => from + v * t + Vector3.down * Gravity * .5f * t * t;

        // ------------------------------------------------------------ le décor
        protected override void Start()
        {
            Material wood = Shape.Mat(Shape.Hex("#8A5A30"), .25f), plank = Shape.Mat(Shape.Hex("#C08A4E"), .25f), iron = Shape.Mat(Shape.Hex("#5A6274"), .6f, .4f), red = Shape.Mat(Shape.Hex("#D9402E"), .4f);
            if (Big)
            {
                foreach (float z in new[] { -.75f, .75f })
                {
                    Shape.Rod(transform, wood, new Vector3(.5f, .35f, z), new Vector3(1.9f, 3.5f, z), .28f);
                    Shape.Rod(transform, wood, new Vector3(3.3f, .35f, z), new Vector3(1.9f, 3.5f, z), .28f);
                    Shape.Rod(transform, wood, new Vector3(.2f, .35f, z), new Vector3(3.9f, .35f, z), .32f);
                    foreach (float x in new[] { .7f, 3.4f }) Shape.Add(transform, MeshKit.Cylinder, plank, new Vector3(x, .42f, z * 1.35f), new Vector3(.9f, .2f, .9f), new Vector3(90, 0, 0));
                }
                Shape.Rod(transform, iron, new Vector3(1.9f, 3.45f, -.95f), new Vector3(1.9f, 3.45f, .95f), .24f);
                arm = Shape.Group(transform, "Bras", new Vector3(1.9f, 3.45f, 0));
                Shape.Rod(arm, plank, new Vector3(0, -1.4f, 0), new Vector3(0, 2.9f, 0), .26f);
                Shape.Add(arm, MeshKit.Block(new Vector3(1.1f, 1, 1.1f), .1f, 1), iron, new Vector3(0, -1.6f, 0), Vector3.one);
                Shape.Rod(arm, red, new Vector3(0, -1.05f, -.58f), new Vector3(0, -2.05f, -.58f), .16f);
                sling = Shape.Group(arm, "Fronde", new Vector3(0, 2.95f, 0));
                Shape.Add(sling, MeshKit.Cylinder, Shape.Mat(Shape.Hex("#5B3A1E"), .2f), Vector3.zero, new Vector3(.95f, .14f, .95f), new Vector3(0, 0, 90));
                Tilt(0);
            }
            else
            {
                // un tas de bombes bien rangées
                foreach (var (x, y) in new[] { (-1.9f, .42f), (-1.1f, .42f), (-1.5f, 1.08f) }) Bomb(Shape.Group(transform, "Bombe", new Vector3(x, y, 1.7f)), .8f);
            }
            Shape.Add(transform, MeshKit.Block(new Vector3(.26f, .08f, 3.4f), .03f, 1), red, new Vector3(-.7f, .02f, -.1f), Vector3.one);
            base.Start();
        }

        /// <summary>Le bras du trébuchet : 0 chargé (en arrière), 1 lâché.</summary>
        void Tilt(float k) => arm.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(128, -14, k));

        static void Bomb(Transform p, float size)
        {
            Shape.Ball(p, Shape.Mat(Shape.Hex("#2B2F45"), .85f), Vector3.zero, size);
            Shape.Add(p, MeshKit.Cylinder, Shape.Mat(Shape.Hex("#8A92A8"), .7f, .4f), new Vector3(0, size * .5f, 0), new Vector3(size * .32f, size * .14f, size * .32f));
            Shape.Rod(p, Shape.Mat(Shape.Hex("#E8D2A0"), .1f), new Vector3(0, size * .55f, 0), new Vector3(size * .2f, size * .85f, 0), size * .1f);
            var face = Shape.Group(p, "Tete"); face.localRotation = Quaternion.Euler(0, 180, 0);
            Shape.Eyes(face, new Vector3(0, size * .06f, size * .42f), size * .36f, size * .27f);
        }

        void Load()
        {
            shot = Shape.Group(transform, "Projectile");
            if (Big)
            {
                // une grosse citrouille
                var skin = Shape.Mat(Shape.Hex("#F2852E"), .55f, 0, .1f);
                for (int i = 0; i < 6; i++) Shape.Ball(shot, skin, Quaternion.Euler(0, i * 60, 0) * Vector3.forward * .22f, new Vector3(.62f, .86f, .62f));
                Shape.Rod(shot, Shape.Mat(Shape.Hex("#5C8A4A"), .3f), new Vector3(0, .36f, 0), new Vector3(.1f, .62f, 0), .14f);
            }
            else Bomb(shot, .72f);
            shot.localScale = Vector3.one * .1f;
        }

        // ------------------------------------------------------------ les tours en carton
        void Add(float x, float y, float w = 1.3f, float h = 1.3f, string color = "#D9A566", bool face = false)
        {
            var t = Shape.Group(transform, "Carton", new Vector3(x, y + h / 2, 0));
            Shape.Add(t, MeshKit.Block(new Vector3(w, h, 1.3f), .07f, 1), Shape.Mat(Shape.Hex(color), .12f, 0, .05f), Vector3.zero, Vector3.one);
            var tape = Shape.Mat(Shape.Hex("#F4E2BC"), .3f);
            Shape.Add(t, MeshKit.Block(new Vector3(w + .03f, .2f, 1.33f), .03f, 1), tape, Vector3.zero, Vector3.one);
            if (face)
            {
                var f = Shape.Group(t, "Tete"); f.localRotation = Quaternion.Euler(0, 180, 0);
                Shape.Eyes(f, new Vector3(0, h * .16f, .68f), w * .38f, w * .28f);
                Shape.Ball(f, Shape.Mat(Shape.Hex("#7A2E1E"), .3f), new Vector3(0, -h * .2f, .67f), new Vector3(w * .36f, h * .14f, .06f));
            }
            var c = t.gameObject.AddComponent<BoxCollider>(); c.size = new Vector3(w, h, 1.3f);
            var b = t.gameObject.AddComponent<Rigidbody>();
            b.mass = 1; b.isKinematic = true; b.useGravity = false;
            b.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
            boxes.Add(new Box { t = t, body = b, home = t.position });
            t.localScale = Vector3.zero;
        }

        void Flag(float x, float y)
        {
            Add(x, y, .9f, .9f, "#F2C14A", true);
            var b = boxes[boxes.Count - 1].t;
            Shape.Rod(b, Shape.Mat(Shape.Hex("#8A5A30"), .2f), new Vector3(0, .4f, 0), new Vector3(0, 1.7f, 0), .09f);
            Shape.Add(b, MeshKit.Block(new Vector3(.8f, .5f, .06f), .02f, 1), Shape.Mat(Shape.Hex("#D9402E"), .3f, 0, .2f), new Vector3(.42f, 1.42f, 0), Vector3.one);
        }

        void Wave(int n)
        {
            float s = Big ? 3 : 0;
            if (n == 0) { for (int i = 0; i < 3; i++) Add(9 + s + (i - 1) * 1.36f, 0); for (int i = 0; i < 2; i++) Add(9 + s + (i - .5f) * 1.36f, 1.3f, face: i == 1); if (Big) Flag(9 + s, 2.6f); }
            else if (n == 1)
            {
                for (int i = 0; i < 4; i++) Add(12.5f + s, i * 1.3f, color: i % 2 == 0 ? "#D9A566" : "#C98F52", face: i == 3);
                if (Big) { for (int i = 0; i < 4; i++) Add(17 + s, i * 1.3f, color: i % 2 == 0 ? "#C98F52" : "#D9A566", face: i == 2); Add(14.75f + s, 5.2f, 5.9f, .7f, "#B9783E"); Flag(14.75f + s, 5.9f); }
                else for (int i = 0; i < 2; i++) Add(8 + s, i * 1.3f, color: "#C98F52", face: i == 1);
            }
            else
            {
                // un vrai château
                float x = Big ? 13.5f : 10;
                foreach (float dx in new[] { 0, 5.6f }) for (int i = 0; i < 4; i++) Add(x + s + dx, i * 1.3f, 1.5f, 1.3f, i % 2 == 0 ? "#C7CEDC" : "#AEB8CC", i == 2);
                for (int i = 0; i < 3; i++) for (int j = 0; j < (Big ? 3 : 2); j++) Add(x + s + 1.44f + i * 1.36f, j * 1.3f, 1.34f, 1.3f, (i + j) % 2 == 0 ? "#D5DAE6" : "#BCC5D6", i == 1 && j == 1);
                foreach (float dx in new[] { 0, 5.6f }) Flag(x + s + dx, 5.2f);
            }
        }

        IEnumerator Rise()
        {
            G.Sound("pouf");
            for (float t = 0; t < 1; t += Time.deltaTime / .6f)
            {
                for (int i = 0; i < boxes.Count; i++) boxes[i].t.localScale = Vector3.one * Mathf.Max(.01f, UiKit.Pop(Mathf.Clamp01(t * 2 - i / (float)boxes.Count)));
                yield return null;
            }
            foreach (var b in boxes) b.t.localScale = Vector3.one;
        }

        // ------------------------------------------------------------ la partie
        IEnumerator Ready()
        {
            var h = G.hero;
            G.cam.Focus(transform.position + (Big ? new Vector3(11.5f, 6, 0) : new Vector3(8, 4.4f, 0)), Big ? 30 : 23.5f, G.FreeWalk ? 12 : 6);
            yield return h.WalkTo(transform.position + (Big ? new Vector3(-.4f, 0, 0) : Vector3.zero));
            h.Face(1);
            white = Shape.Mat(new Color(1, 1, 1), .5f, 0, .9f); green = Shape.Mat(Shape.Hex("#58F07A"), .5f, 0, 1.8f);
            for (int i = 0; i < dots.Length; i++) { dots[i] = Shape.Ball(transform, white, Vector3.zero, .24f); dots[i].gameObject.SetActive(false); }
            fired = 0; ready = flying = false;
        }

        void PutAway()
        {
            foreach (var d in dots) if (d) Destroy(d.gameObject);
            if (shot) Destroy(shot.gameObject);
            shot = null;
            if (Big) Tilt(0);
        }

        protected override IEnumerator Play()
        {
            var h = G.hero;
            yield return Ready();
            for (int n = 0; n < 3 && !left; n++)
            {
                Wave(n);
                yield return Rise();
                if (n == 0) yield return Explain(); else G.QuickLine("siege_vague" + n);
                int start = fired;
                Load();
                while (!left && Left() > 0)
                {
                    Aim();
                    G.hud.Banner(this, "Cartons", 1 - Left() / (float)boxes.Count);
                    if (ready) { ready = false; yield return Shoot(fired - start); if (Left() > 0 && !left) Load(); }
                    yield return null;
                }
                foreach (var d in dots) d.gameObject.SetActive(false);
                if (!left) { G.Sound("juste"); h.visual.Pose("Cheer", 1.1f); yield return new WaitForSeconds(.6f); }
                yield return Sweep(!left);
            }
            won = !left;
            PutAway();
        }

        // ------------------------------------------------------------ le mode record (à la bombe)
        readonly List<Cart> carts = new List<Cart>();
        const float Away = 18.5f, Finish = 1.9f;

        /// <summary>Des chariots de cartons foncent vers nous, de plus en plus vite. Le premier qui atteint la ligne arrête la partie.</summary>
        protected override IEnumerator Race()
        {
            yield return Ready();
            G.QuickLine("bombes_record");
            float next = Time.time + .6f, armed = 0;
            bool over = false;
            Load();
            while (!left && !over)
            {
                float pace = 1 + score * .05f, dt = Time.deltaTime;
                if (Time.time > next && carts.Count(c => !c.hit) < (score < 7 ? 1 : score < 18 ? 2 : 3)) { Roll(1.45f * pace); next = Time.time + Mathf.Max(1.1f, 4.2f / pace); }
                foreach (var c in carts)
                {
                    if (c.hit) continue;
                    var step = Vector3.left * c.speed * dt;
                    c.floor.localScale = Vector3.one * Mathf.MoveTowards(c.floor.localScale.x, 1, dt * 3);
                    c.floor.position += step;
                    foreach (var w in c.wheels) w.Rotate(0, c.speed * dt * 130, 0, Space.Self);
                    foreach (var b in c.load) { b.t.localScale = c.floor.localScale; b.t.position += step; b.home = b.t.position; }
                    over |= c.floor.localPosition.x < Finish;
                }
                if (shot == null && Time.time > armed) Load();
                if (shot != null) Aim(); else foreach (var d in dots) d.gameObject.SetActive(false);
                if (ready && shot != null) { ready = false; armed = Time.time + .45f; StartCoroutine(Throw(shot)); shot = null; fired++; }
                ready = false;
                ShowScore();
                yield return null;
            }
            foreach (var d in dots) d.gameObject.SetActive(false);
            if (over) { G.Sound("caisse"); G.cam.Shake(.2f, .3f); for (float t = 0; t < 1; t += Time.deltaTime) { ShowScore(); yield return null; } }
            foreach (var c in carts) { if (c.floor) Destroy(c.floor.gameObject); foreach (var b in c.load) if (b.t) Destroy(b.t.gameObject); }
            carts.Clear(); boxes.Clear();
            PutAway();
        }

        void Roll(float speed)
        {
            string[] colors = { "#D9A566", "#C98F52", "#C7CEDC", "#E8B04A" };
            var c = new Cart { speed = speed * Random.Range(.9f, 1.15f), floor = Shape.Group(transform, "Chariot", new Vector3(Away, 0, 0)) };
            Shape.Add(c.floor, MeshKit.Block(new Vector3(2, .22f, 1.4f), .06f, 1), Shape.Mat(Shape.Hex("#8A5A30"), .25f), new Vector3(0, .5f, 0), Vector3.one);
            foreach (float x in new[] { -.62f, .62f })
                foreach (float z in new[] { -.72f, .72f })
                {
                    var w = Shape.Group(c.floor, "Roue", new Vector3(x, .36f, z)); w.localRotation = Quaternion.Euler(90, 0, 0);
                    Shape.Add(w, MeshKit.Cylinder, Shape.Mat(Shape.Hex("#5B3A1E"), .3f), Vector3.zero, new Vector3(.72f, .16f, .72f));
                    Shape.Add(w, MeshKit.Block(new Vector3(.6f, .2f, .1f), .02f, 1), Shape.Mat(Shape.Hex("#F0CE8E"), .3f), Vector3.zero, Vector3.one);
                    c.wheels.Add(w);
                }
            c.floor.localScale = Vector3.one * .1f;
            int n = Random.Range(1, 4), first = boxes.Count;
            for (int i = 0; i < n; i++) Add(Away, .62f + i * 1.3f, color: colors[Random.Range(0, colors.Length)], face: i == n - 1);
            for (int i = first; i < boxes.Count; i++) { boxes[i].speed = c.speed; c.load.Add(boxes[i]); }
            carts.Add(c);
        }

        /// <summary>Une bombe part sans attendre la précédente.</summary>
        IEnumerator Throw(Transform bomb)
        {
            G.hero.visual.PlayUpper("Throw"); G.Sound("epee", .7f);
            Vector3 from = Origin, v = Speed();
            for (float t = 0; t < 4 && bomb; t += Time.deltaTime)
            {
                var at = Fly(from, v, t);
                bomb.position = at;
                bomb.Rotate(0, 0, -340 * Time.deltaTime, Space.World);
                var cart = carts.FirstOrDefault(c => !c.hit && c.load.Any(b => b.t && (b.t.GetComponent<BoxCollider>().ClosestPoint(at) - at).magnitude < .5f));
                if (cart != null || at.y < transform.position.y + .3f)
                {
                    Destroy(bomb.gameObject);
                    Blast(at);
                    // le souffle touche aussi ce qui est tout près
                    foreach (var c in carts.Where(c => !c.hit && (c == cart || c.load.Any(b => b.t && Mathf.Abs(b.t.position.x - at.x) < 1.7f))).ToList()) StartCoroutine(Wreck(c, at));
                    yield break;
                }
                yield return null;
            }
            if (bomb) Destroy(bomb.gameObject);
        }

        IEnumerator Wreck(Cart c, Vector3 at)
        {
            c.hit = true; score++;
            G.Sound("caisse", .6f);
            foreach (var b in c.load)
            {
                b.down = true; b.body.isKinematic = false;
                b.body.AddForce(new Vector3(Random.Range(1f, 6f), Random.Range(6f, 11f), 0), ForceMode.VelocityChange);
                b.body.AddTorque(0, 0, Random.Range(-9f, 9f), ForceMode.VelocityChange);
            }
            for (float t = 0; t < 1; t += Time.deltaTime / .9f) { if (c.floor) c.floor.localScale = Vector3.one * (1 - t); yield return null; }
            foreach (var b in c.load) { boxes.Remove(b); if (b.t) { Fx.Burst(b.t.position, Color.HSVToRGB(Random.value, .55f, 1), 10, 6, .45f, .7f, .5f); Destroy(b.t.gameObject); } }
            if (c.floor) Destroy(c.floor.gameObject);
            carts.Remove(c);
        }

        void Blast(Vector3 at)
        {
            G.Sound("boum");
            G.cam.Shake(Big ? .4f : .28f, .4f);
            Fx.Burst(at, new Color(1, .75f, .25f), 46, 11, .8f, .7f, .2f);
            Fx.Burst(at, Color.HSVToRGB(Random.value, .6f, 1), 34, 9, .5f, 1.1f, .8f);
            Fx.Dust(at, 14);
        }

        /// <summary>Combien de cartons tiennent encore debout ; zéro dès que presque tout est tombé.</summary>
        int Left()
        {
            int n = boxes.Count(b => !b.down);
            return n <= boxes.Count * .3f ? 0 : n;
        }

        void Aim()
        {
            if (Time.timeScale == 0) return;
            float dt = Time.deltaTime, want = Mathf.Abs(Controls.Move) > Mathf.Abs(Controls.Climb) ? Controls.Move : Controls.Climb;
            turning = Mathf.Abs(want) < .2f ? 0 : Mathf.Min(1, turning + dt * 1.8f);
            aim = Mathf.Clamp01(aim + want * Mathf.Lerp(.1f, .5f, turning) * dt);
            if (Big) { Tilt(0); shot.position = sling.position + arm.rotation * new Vector3(.45f, 0, 0); }
            else shot.position = G.hero.transform.position + new Vector3(.42f, 1.35f, -.45f);
            shot.localScale = Vector3.one * Mathf.MoveTowards(shot.localScale.x, 1, dt * 5);

            float end = Land(out bool hit, out _);
            Vector3 from = Origin, v = Speed();
            for (int i = 0; i < dots.Length; i++)
            {
                float t = .04f + i * (Big ? .085f : .062f);
                bool on = t < end;
                if (dots[i].gameObject.activeSelf != on) dots[i].gameObject.SetActive(on);
                dots[i].position = Fly(from, v, t) + Vector3.back * .3f;
                dots[i].localScale = Vector3.one * (hit ? .32f : .24f) * (1 - i * .014f);
                dots[i].GetComponent<Renderer>().sharedMaterial = hit ? green : white;
            }
            var over = G.hero.transform.position + Vector3.up * (Big ? 3.6f : 3.4f);
            if (fired == 0 && turning == 0 && !hit) G.hud.Hint(this, over, "hautbas", Big ? "citrouille" : "bombe");
            else if (fired < 3) G.hud.Hint(this, over, "espace", Big ? "citrouille" : "bombe");
            if (Press) { ready = true; }
        }

        /// <summary>Où et quand le projectile touchera quelque chose.</summary>
        float Land(out bool hit, out Vector3 at)
        {
            Vector3 from = Origin, v = Speed();
            for (float t = 0; t < 4; t += .025f)
            {
                at = Fly(from, v, t);
                foreach (var b in boxes) 
                {
                    if (b.down) continue;
                    var there = at + Vector3.right * b.speed * t;                    // un chariot avance pendant que la bombe vole
                    if ((b.t.GetComponent<BoxCollider>().ClosestPoint(there) - there).magnitude < .42f) { hit = true; return t; }
                }
                if (at.y < transform.position.y + .3f) { hit = false; return t; }
            }
            at = from; hit = false;
            return 4;
        }

        IEnumerator Shoot(int tries)
        {
            fired++; flying = true;
            foreach (var d in dots) d.gameObject.SetActive(false);
            Vector3 v = Speed();
            float end = Land(out _, out var target);
            if (Big)
            {
                G.hero.visual.PlayUpper("1H_Melee_Attack_Chop");
                G.Sound("craque");
                for (float t = 0; t < 1; t += Time.deltaTime / .3f)
                {
                    Tilt(t * t); shot.position = sling.position + arm.rotation * new Vector3(.45f, 0, 0);
                    yield return null;
                }
                G.cam.Shake(.12f, .25f); G.Sound("lasso");
            }
            else { G.hero.visual.PlayUpper("Throw"); G.Sound("epee", .7f); yield return new WaitForSeconds(.12f); }
            var from = Origin;
            for (float t = 0; t < end; t += Time.deltaTime)
            {
                shot.position = Fly(from, v, t);
                shot.Rotate(0, 0, -340 * Time.deltaTime, Space.World);
                if (Big) Tilt(1 + Mathf.Sin(t * 9) * .12f * Mathf.Exp(-t * 3));
                else if (Random.value < .6f) Fx.Burst(shot.position + Vector3.up * .5f, new Color(1, .8f, .3f), 1, 1.5f, .3f, .3f, 0);
                yield return null;
            }
            Boom(target, v + Vector3.down * Gravity * end, tries);
            if (shot) Destroy(shot.gameObject);
            shot = null;
            // on regarde tout s'écrouler
            for (float t = 0; t < 1.7f; t += Time.deltaTime) { if (Big) Tilt(1 - Mathf.Clamp01(t / 1.2f)); Fall(); yield return null; }
            flying = false;
        }

        void Boom(Vector3 at, Vector3 v, int tries)
        {
            Blast(at);
            float reach = (Big ? 3.1f : 2.7f) + tries * .55f, power = (Big ? 9 : 7.5f) + tries * 1.6f;
            // tout ce qui tient encore se réveille, et ce qui est près s'envole
            if (!boxes.Any(b => (b.t.position - at).magnitude < reach + .8f)) return;
            foreach (var b in boxes) { b.body.isKinematic = false; b.body.WakeUp(); }
            foreach (var b in boxes)
            {
                var d = b.t.position - at; d.z = 0;
                float k = 1 - d.magnitude / (reach + .8f);
                if (k <= 0) continue;
                var push = (d.normalized + Vector3.up * .55f + Vector3.right * Mathf.Sign(v.x) * .5f) * power * (.45f + k);
                b.body.AddForce(push, ForceMode.VelocityChange);
                b.body.AddTorque(0, 0, Random.Range(-9f, 9f), ForceMode.VelocityChange);
            }
        }

        void FixedUpdate()
        {
            if (!running) return;
            foreach (var b in boxes) if (b.body && !b.body.isKinematic) b.body.AddForce(Vector3.down * 24, ForceMode.Acceleration);
        }

        void Fall()
        {
            foreach (var b in boxes)
                if (!b.down && ((b.t.position - b.home).magnitude > .75f || Vector3.Angle(b.t.up, Vector3.up) > 35))
                {
                    b.down = true;
                    if (Random.value < .5f) G.Sound("caisse", .45f);
                    if (boxes.Count(o => o.down) % 3 == 0) Coin.Fly(b.t.position);
                }
        }

        /// <summary>Range les cartons avant la tour suivante.</summary>
        IEnumerator Sweep(bool party)
        {
            foreach (var b in boxes)
            {
                if (!b.t) continue;
                if (party) { Fx.Burst(b.t.position, Color.HSVToRGB(Random.value, .55f, 1), 12, 6, .45f, .7f, .5f); G.Sound("ballon", .35f); }
                Destroy(b.t.gameObject);
                if (party) yield return new WaitForSeconds(.04f);
            }
            boxes.Clear();
        }

        public override void Robot(ref Controls.Fake f)
        {
            if (flying || boxes.Count == 0 || shot == null) return;
            float keep = aim, best = 9, now = 0;
            for (float a = 0; a <= 1; a += .02f)
            {
                aim = a; Land(out bool hit, out _);
                if (hit && Mathf.Abs(a - keep) < best) { best = Mathf.Abs(a - keep); now = a - keep; }
            }
            aim = keep;
            if (best > 1 || best < .02f) { if (Random.value < .04f) f.jump = f.confirm = true; }
            else f.move = Mathf.Sign(now) * .6f;
        }
    }
}
