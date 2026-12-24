using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>
    /// L'épreuve de tir à l'arc. On vise avec haut et bas, on tire avec espace.
    /// Une ligne de points montre où ira la flèche ; elle devient verte quand ça va toucher.
    /// Pas de chrono, pas de flèche perdue : plus on rate, plus les cibles deviennent faciles.
    /// La position est l'endroit où se tient le tireur ; les cibles apparaissent à sa droite.
    /// </summary>
    public class ArcheryRange : MonoBehaviour
    {
        public static ArcheryRange Active { get; private set; }
        public Gate gate;
        public int bonus = 10;
        [Tooltip("Deuxième épreuve, un peu plus vive")]
        public bool harder;
        [Tooltip("Le stand du village : on peut recommencer autant qu'on veut")]
        public bool fair;
        bool away;

        class Mark
        {
            public Transform look;
            public Vector3 home, sway;
            public float period, phase, radius, born, rise, start;
            public int value;
            public bool balloon, hit;
            public Vector3 At(float t) => home + Vector3.up * rise * (t - start) + sway * Mathf.Sin((t + phase) * Mathf.PI * 2 / period);
        }

        class Shaft { public Transform t; public Vector3 from, speed; public float age; public bool stuck; }

        const float Speed = 25, Gravity = 11, Reach = 1.35f;
        readonly List<Mark> marks = new List<Mark>();
        readonly List<Shaft> shafts = new List<Shaft>();
        readonly Transform[] dots = new Transform[24];
        Material white, green;
        float angle = 8, turning, clock, nextShot, help;
        int hits, total, shots;
        bool running, done, aimed, race;
        int score;
        public int Score => score;
        const string Id = "tir";
        const float Sky = 10.6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => Active = null;
        void OnDisable() { if (Active == this) Active = null; }

        Vector3 Dir(float a) => Quaternion.Euler(0, 0, a) * Vector3.right;
        Vector3 Hand(float a) => transform.position + new Vector3(0, 1.45f, 0) + Dir(a) * 1.1f;
        static Vector3 Fly(Vector3 from, Vector3 speed, float t) => from + speed * t + Vector3.down * Gravity * .5f * t * t;

        void Start()
        {
            Material wood = Shape.Mat(Shape.Hex("#8A5A30"), .2f), plank = Shape.Mat(Shape.Hex("#C08A4E"), .2f), red = Shape.Mat(Shape.Hex("#D9402E"), .4f);
            var sign = Shape.Group(transform, "Pancarte", new Vector3(-2.2f, 0, 2.3f));
            for (int s = -1; s <= 1; s += 2) Shape.Rod(sign, wood, new Vector3(s * 1.15f, 0, .1f), new Vector3(s * 1.15f, 4.1f, .1f), .22f);
            Shape.Add(sign, MeshKit.Block(new Vector3(2.9f, 2.1f, .2f), .09f, 3), plank, new Vector3(0, 2.95f, 0), Vector3.one);
            Rings(Shape.Group(sign, "Cible", new Vector3(0, 2.95f, -.12f)), .8f);
            // le trait rouge où l'on se place
            Shape.Add(transform, MeshKit.Block(new Vector3(.26f, .08f, 3.4f), .03f, 1), red, new Vector3(.75f, .02f, -.1f), Vector3.one);
        }

        static void Rings(Transform p, float r, bool gold = false)
        {
            string[] c = gold ? new[] { "#FFE9A8", "#FFB31F", "#FFE9A8", "#FFB31F", "#FFFFFF" } : new[] { "#F7EBCF", "#D9402E", "#F7EBCF", "#D9402E", "#FFC93C" };
            for (int i = 0; i < 5; i++)
                Shape.Add(p, MeshKit.Cylinder, Shape.Mat(Shape.Hex(c[i]), .35f, 0, i == 4 ? 1.3f : gold ? .35f : .08f), new Vector3(0, 0, -.02f * i),
                    new Vector3(2 - i * .39f, .14f + i * .05f, 2 - i * .39f) * r, new Vector3(-90, 0, 0));
        }

        Mark Add(float x, float y, float radius, bool balloon, Vector3 sway = default, float period = 5, int value = 2, bool gold = false)
        {
            var m = new Mark { home = transform.position + new Vector3(x, y, 0), sway = sway, period = period, phase = x * .37f, radius = radius, value = value, balloon = balloon, born = Time.time + marks.Count(k => !k.hit) * .16f };
            m.look = Shape.Group(transform, balloon ? "Ballon" : "Cible");
            if (balloon)
            {
                string[] c = { "#F2385A", "#FFB31F", "#3FA9F5", "#7BD65A", "#B35BE8" };
                var skin = gold ? Shape.Mat(Shape.Hex("#FFC93C"), .9f, .4f, .7f) : Shape.Mat(Shape.Hex(c[Mathf.RoundToInt(Mathf.Abs(x * 2)) % 5]), .85f, 0, .12f);
                Shape.Ball(m.look, skin, Vector3.zero, new Vector3(1.75f, 2.1f, 1.75f) * radius);
                Shape.Add(m.look, MeshKit.Cone, skin, new Vector3(0, -1.22f, 0) * radius, Vector3.one * .3f * radius);
                Shape.Ball(m.look, Shape.Mat(Color.white, .9f, 0, .5f), new Vector3(-.38f, .5f, -.66f) * radius, new Vector3(.3f, .5f, .15f) * radius, new Vector3(0, 0, -30));
                Shape.Rod(m.look, Shape.Mat(Shape.Hex("#FFF3D6")), new Vector3(0, -2.6f, 0) * radius, new Vector3(0, -1.2f, 0) * radius, .035f);
            }
            else
            {
                var face = Shape.Group(m.look, "Face");
                face.localRotation = Quaternion.Euler(0, 24, 0);
                Rings(face, radius, value > 3);
            }
            m.look.localScale = Vector3.zero;
            marks.Add(m);
            return m;
        }

        void Wave(int n)
        {
            float k = harder ? .8f : 1;                                    // plus vif la deuxième fois
            if (n == 0) { Add(8.5f, 1.7f, 1.1f, false); Add(12.5f, 4.4f, 1.1f, false); Add(17, 2.6f, 1.15f, false); }
            else if (n == 1)
            {
                Add(7.5f, 5.6f, .95f, true, new Vector3(0, .8f, 0), 5 * k); Add(11, 2.4f, .95f, true, new Vector3(.5f, .9f, 0), 4.6f * k);
                Add(14.5f, 6.6f, 1, true, new Vector3(0, 1, 0), 5.4f * k); Add(18, 3.8f, 1, true, new Vector3(.6f, 1.2f, 0), 5 * k);
            }
            else
            {
                Add(10.5f, 3.4f, 1.1f, false, new Vector3(0, 1.8f, 0), 6 * k, 3); Add(15, 5.6f, 1.1f, false, new Vector3(2.2f, 0, 0), 6.4f * k, 3);
                Add(18.6f, 3.6f, 1.2f, false, new Vector3(0, 2.2f, 0), 7 * k, 5);
            }
        }

        void Update()
        {
            if (!done && !running && Game.I && Game.I.Playing && !Game.I.Frozen && Game.I.Has(Power.Bow))
            {
                var h = Game.I.hero;
                var d = h.transform.position - transform.position;
                if (fair) { if (new Vector2(d.x, d.z).magnitude > 2.6f) away = true; else if (!away) return; }
                if (h.Grounded && !h.Busy && Mathf.Abs(d.x) < 1 && Mathf.Abs(d.y) < 2 && (!fair || Mathf.Abs(d.z) < 1.2f)) { away = false; Game.I.StartCoroutine(Run()); }
            }
            if (!running && marks.Count == 0) return;
            clock += Time.deltaTime;
            foreach (var m in marks)
            {
                if (m.hit) continue;
                m.look.position = m.At(clock) + Vector3.forward * .3f;
                float t = (Time.time - m.born) / .45f;
                m.look.localScale = Vector3.one * (t <= 0 ? 0 : UiKit.Pop(t));
                if (m.balloon) m.look.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(clock * 1.5f + m.phase) * 7);
            }
        }

        /// <summary>Quelle cible la flèche va-t-elle toucher, et au bout de combien de temps ?</summary>
        Mark Predict(float a, out float time)
        {
            Vector3 from = Hand(a), v = Dir(a) * Speed;
            for (time = 0; time < Reach; time += .02f)
            {
                var p = Fly(from, v, time);
                foreach (var m in marks) if (!m.hit && ((Vector2)(m.At(clock + time) - p)).magnitude < m.radius * (1 + help)) return m;
                if (p.y < transform.position.y) break;
            }
            return null;
        }

        /// <summary>L'angle à prendre pour toucher quelque chose, pour le testeur automatique : différence avec l'angle actuel.</summary>
        public float Correction()
        {
            float best = 999;
            for (float a = -15; a <= 65; a += 1) if (Mathf.Abs(a - angle) < Mathf.Abs(best) && Predict(a, out _) != null) best = a - angle;
            return best;
        }

        IEnumerator Run()
        {
            running = true; Active = this;
            var g = Game.I;
            g.Freeze(true);
            g.cam.Focus(transform.position + new Vector3(8.6f, 4.7f, 0), 24.5f);
            yield return g.hero.WalkTo(transform.position);
            g.hero.Face(1);
            var want = RecordUI.Reply.Fun;
            if (fair) { yield return g.records.Ask(Id, "Le tir à l'arc"); want = g.records.Answer; }
            if (want == RecordUI.Reply.Leave) { End(); yield break; }
            white = Shape.Mat(new Color(1, 1, 1), .5f, 0, .9f); green = Shape.Mat(Shape.Hex("#58F07A"), .5f, 0, 1.8f);
            for (int i = 0; i < dots.Length; i++) dots[i] = Shape.Ball(transform, white, Vector3.zero, .2f);
            Show(false);
            if (want == RecordUI.Reply.Record)
            {
                do { yield return Race(); yield return g.records.Board(Id, score); } while (g.records.Answer == RecordUI.Reply.Record);
                End(); yield break;
            }
            total = 10;
            Wave(0);
            g.hero.visual.AimBow(Dir(angle));
            if (g.FirstTime("tir")) yield return g.PlayScene("tir");
            nextShot = Time.time + .4f;
            for (int n = 0; n < 3; n++)
            {
                if (n > 0) { yield return new WaitForSeconds(.5f); Wave(n); g.QuickLine("tir_vague" + n); }
                while (marks.Any(m => !m.hit)) { Aim(); yield return null; }
            }
            Show(false);
            yield return new WaitForSeconds(.5f);
            g.hero.visual.AimBow(Vector3.zero);
            g.Sound("fanfare");
            g.hero.visual.Pose("Cheer", 2.6f);
            for (int i = 0; i < 5; i++) Fx.Burst(transform.position + new Vector3(Random.Range(0f, 14f), Random.Range(4f, 8f), 0), Color.HSVToRGB(Random.value, .6f, 1), 40, 9, .6f, 1.4f, .4f);
            for (int i = 0; i < bonus; i++) { Coin.Fly(transform.position + new Vector3(8 + i * .5f, 7, 0)); yield return new WaitForSeconds(.05f); }
            if (!fair || g.FirstTime("stand_fini")) yield return g.PlayScene("tir_fini");
            done = !fair;
            if (gate) gate.OpenUp();
            End();
        }

        void Sweep()
        {
            foreach (var s in shafts) if (s.t) Destroy(s.t.gameObject);
            foreach (var m in marks) if (m.look) Destroy(m.look.gameObject);
            shafts.Clear(); marks.Clear();
        }

        void End()
        {
            Sweep();
            foreach (var d in dots) if (d) Destroy(d.gameObject);
            hits = 0; running = race = false; Active = null;
            Game.I.cam.Release();
            Game.I.Freeze(false);
            Game.I.SaveProgress();
        }

        // ------------------------------------------------------------ le mode record
        /// <summary>Les ballons montent, de plus en plus vite. Le premier qui s'envole arrête la partie.</summary>
        IEnumerator Race()
        {
            var g = Game.I;
            Sweep();
            score = 0; help = 0; race = true;
            g.hero.visual.AimBow(Dir(angle));
            g.QuickLine("tir_record");
            float next = Time.time + .8f;
            int sent = 0;
            Mark gone = null;
            nextShot = Time.time + .4f;
            while (gone == null)
            {
                float pace = 1 + score * .045f;
                int up = marks.Count(m => !m.hit);
                if (Time.time > next && up < (score < 6 ? 1 : score < 18 ? 2 : 3))
                {
                    bool gold = ++sent % 8 == 0;
                    var m = Add(Random.Range(7.5f, 16.5f), .8f, gold ? .8f : 1, true, new Vector3(Random.Range(.2f, .5f + score * .03f), 0, 0), Random.Range(3.2f, 5f), gold ? 3 : 1, gold);
                    m.rise = 1.15f * pace * (gold ? 1.2f : 1); m.start = clock; m.born = Time.time;
                    next = Time.time + Mathf.Max(.55f, 2.4f / pace);
                }
                Aim();
                gone = marks.FirstOrDefault(m => !m.hit && m.At(clock).y > transform.position.y + Sky);
                marks.RemoveAll(m => m.hit);
                foreach (var s in shafts.Where(s => s.stuck && s.t)) Destroy(s.t.gameObject, 1.2f);
                shafts.RemoveAll(s => s.stuck);
                yield return null;
            }
            Show(false);
            race = false;
            g.Sound("lasso");
            g.hero.visual.AimBow(Vector3.zero);
            for (float t = 0; t < 1.1f; t += Time.deltaTime) { MiniGame.ShowScore(this, Id, score); yield return null; }
            for (int i = 0; i < score / 2; i++) Coin.Fly(transform.position + new Vector3(2 + i * .3f, 6, 0));
            Sweep();
        }

        void Show(bool on) { foreach (var d in dots) d.gameObject.SetActive(on); }

        void Aim()
        {
            var g = Game.I;
            if (Time.timeScale == 0) return;
            float dt = Time.deltaTime, want = Controls.Climb;
            // doucement au début, puis plus vite si on garde la touche appuyée
            turning = Mathf.Abs(want) < .2f ? 0 : Mathf.Min(1, turning + dt * 1.6f);
            angle = Mathf.Clamp(angle + want * Mathf.Lerp(16, 62, turning) * dt, -15, 65);
            if (Mathf.Abs(want) > .2f) aimed = true;
            g.hero.Face(1);
            g.hero.visual.AimBow(Dir(angle));

            var target = Predict(angle, out float when);
            for (int i = 0; i < dots.Length; i++)
            {
                float t = .03f + i * .05f;
                var p = Fly(Hand(angle), Dir(angle) * Speed, t);
                bool on = t < when && p.y > transform.position.y;
                if (dots[i].gameObject.activeSelf != on) dots[i].gameObject.SetActive(on);
                dots[i].position = p + Vector3.back * .2f;
                dots[i].localScale = Vector3.one * (target != null ? .27f : .2f) * (1 - i * .018f);
                dots[i].GetComponent<Renderer>().sharedMaterial = target != null ? green : white;
            }
            if (race) MiniGame.ShowScore(this, Id, score); else g.hud.Banner(this, "Cibles", hits / (float)total);
            var over = transform.position + new Vector3(-.2f, 3.4f, 0);
            if (!aimed) g.hud.Hint(this, over, "hautbas", "arc");
            else if (shots < 2) g.hud.Hint(this, over, "espace", "arc");

            if ((Controls.Confirm || Controls.Bow || Controls.Attack) && Time.time > nextShot)
            {
                nextShot = Time.time + .42f; shots++;
                g.Sound("arc");
                g.hero.visual.Squash(-.08f);
                var s = new Shaft { from = Hand(angle), speed = Dir(angle) * Speed, t = Shape.Group(transform, "Fleche") };
                Arrow.Model(s.t);
                s.t.localScale = Vector3.one * 1.25f;
                shafts.Add(s);
            }
            foreach (var s in shafts) if (!s.stuck) Move(s, dt);
        }

        void Move(Shaft s, float dt)
        {
            for (int k = 0; k < 3; k++)                                    // petits pas : une flèche rapide ne traverse pas une cible
            {
                s.age += dt / 3;
                var p = Fly(s.from, s.speed, s.age);
                var v = s.speed + Vector3.down * Gravity * s.age;
                s.t.position = p;
                s.t.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
                foreach (var m in marks)
                    if (!m.hit && ((Vector2)(m.At(clock) - p)).magnitude < m.radius * (1 + help)) { Strike(m, s, p); return; }
                if (p.y < transform.position.y + .1f || s.age > Reach + .6f)
                {
                    s.stuck = true;
                    if (p.y < transform.position.y + .1f) Fx.Dust(p, 5); else s.t.gameObject.SetActive(false);
                    if (!race) help = Mathf.Min(.8f, help + .07f);      // en mode record, pas de coup de pouce
                    return;
                }
            }
        }

        void Strike(Mark m, Shaft s, Vector3 p)
        {
            m.hit = true; hits++;
            s.stuck = true;
            var g = Game.I;
            g.cam.Shake(.1f, .2f);
            if (race) score += m.value;
            else for (int i = 0; i < m.value; i++) Coin.Fly(m.look.position + (Vector3)Random.insideUnitCircle * .6f);
            if (m.balloon)
            {
                s.t.gameObject.SetActive(false);
                g.Sound("ballon");
                Fx.Burst(m.look.position, Color.HSVToRGB(Random.value, .7f, 1), 34, 9, .5f, .7f, .5f);
                Destroy(m.look.gameObject);
            }
            else
            {
                g.Sound("cible");
                Fx.Burst(m.look.position, new Color(1, .8f, .3f), 26, 7, .45f, .8f);
                s.t.SetParent(m.look, true);
                StartCoroutine(Fall(m.look));
            }
        }

        IEnumerator Fall(Transform t)
        {
            Vector3 from = t.position;
            for (float k = 0; k < 1 && t; k += Time.deltaTime / .7f)
            {
                t.localRotation = Quaternion.Euler(0, k * 900, 0);
                t.position = from + new Vector3(0, Mathf.Sin(k * Mathf.PI) * 1.2f, 0);
                t.localScale = Vector3.one * (1 - k * k);
                yield return null;
            }
            if (t) Destroy(t.gameObject);
        }
    }
}
