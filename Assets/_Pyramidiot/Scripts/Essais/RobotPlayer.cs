#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>
    /// Joue tout seul pour vérifier qu'une salle peut être finie, sans tricher : il n'utilise que les
    /// commandes d'un vrai joueur. Il note les chutes, les bobos et les blocages dans Temp/robot.txt.
    /// N'existe que dans l'éditeur, jamais dans le jeu fabriqué.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class RobotPlayer : MonoBehaviour
    {
        public static int startRoom = 0, stopAfterRoom = 8;
        public static float speed = 2;
        public static bool photos = true, clumsy = true;
        /// <summary>Pour ne rejouer que la fin d'une salle : départ à cette position x et y.</summary>
        public static Vector2 skipTo;
        /// <summary>Quand c'est vrai, les commandes sont laissées à l'essai manuel.</summary>
        public static bool idle;
        /// <summary>Le nom d'un mini-jeu du village à jouer tout de suite.</summary>
        public static string visit;

        float confirmAt, answerAt, startAt, stuckSince, bestX, jumpUntil, waitLog, shotAt = 2;
        int falls, hurts, lastHearts, room = -1, shots, puzzles;
        Exercise seen;
        bool wrongGiven;
        Vector3 before;

        public static void Say(string s) => File.AppendAllText("Temp/robot.txt", $"{Time.time,7:0.0}s  {s}\n");

        public static void Launch(int from, int to, float timeScale, bool withPhotos)
        {
            File.WriteAllText("Temp/robot.txt", "");
            Directory.CreateDirectory("Temp/photos");
            startRoom = from; stopAfterRoom = to; speed = timeScale; photos = withPhotos; idle = false;
            Application.logMessageReceived += Log;
            new GameObject("Robot").AddComponent<RobotPlayer>();
        }

        static void Log(string msg, string stack, LogType type)
        {
            if (type != LogType.Log && !msg.Contains("NoSubscription")) Say($"{type} : {msg} @ {stack.Split('\n').FirstOrDefault(l => l.Contains("Pyramidiot"))}");
        }

        void OnDestroy() => Application.logMessageReceived -= Log;

        void Start()
        {
            Controls.fake = new Controls.Fake();
            Time.timeScale = speed;
            stuckSince = Time.time; startAt = Time.time + 1.5f;                        // le temps de changer de salle
            if (startRoom == 0) Game.I.Play(true); else Game.I.JumpTo(startRoom);
        }

        public static void Photo(string name) => ScreenCapture.CaptureScreenshot($"Temp/photos/{name}.png");

        void Update()
        {
            var g = Game.I;
            var f = new Controls.Fake();
            if (idle) { return; }
            float now = Time.time;
            if (photos && now > shotAt) { shotAt = now + 4; Photo($"r{g.Index}_{shots++:000}"); }

            if (g.puzzle.Current != null) Think(g, now);
            else if (ArcheryRange.Active && g.bubble.Speaker == null) Aim(ref f, now);
            else if (MiniGame.Active && g.bubble.Speaker == null) { MiniGame.Active.Robot(ref f); stuckSince = now; }
            else if (now > confirmAt && (g.Frozen || g.bubble.Speaker != null)) { confirmAt = now + 1.6f; f.confirm = true; }

            int index = g.Index;
            if (index != room && g.Playing && now > startAt)
            {
                if (room >= 0) Say($"--- salle {room} finie : {falls} chutes, {hurts} bobos, {puzzles} énigmes");
                if (index > stopAfterRoom || room > 0 && index == 0) { Say("FIN DE L'ESSAI"); Controls.fake = new Controls.Fake(); enabled = false; return; }
                room = index; falls = hurts = puzzles = 0; bestX = -99; stuckSince = now; lastHearts = g.hero.Hearts;
                Say($"--- entre dans la salle {index}");
                if (skipTo.x > 0) { g.hero.Teleport(new Vector3(skipTo.x, skipTo.y + .2f, 0)); skipTo = Vector2.zero; g.cam.Snap(); }
            }
            if (g.Playing && !g.Frozen) { if (g.InVillage) Stroll(g, ref f, now); else if (TorchMaze.Active) Wander(g, ref f, now); else Play(g, ref f, now); } else stuckSince = now;
            Controls.fake = f;
        }

        void Think(Game g, float now)
        {
            var e = g.puzzle.Current;
            if (e != seen) { seen = e; answerAt = now + 2.2f; wrongGiven = !clumsy || puzzles % 3 != 0; puzzles++; if (photos) Invoke(nameof(PuzzlePhoto), 1.6f); }
            if (now < answerAt) return;
            answerAt = now + 2.5f;
            if (!wrongGiven) { wrongGiven = true; g.puzzle.Answer((e.bonne + 1) % e.choix.Length); return; }
            g.puzzle.Answer(e.bonne);
        }

        // l'épreuve de tir : on tourne l'arc jusqu'au bon angle, puis on tire
        float fireAt;
        void Aim(ref Controls.Fake f, float now)
        {
            float c = ArcheryRange.Active.Correction();
            if (Mathf.Abs(c) > 200) return;
            if (Mathf.Abs(c) > 1.2f) f.climb = Mathf.Sign(c) * (Mathf.Abs(c) > 8 ? 1 : .5f);
            else if (now > fireAt) { fireAt = now + .7f; f.confirm = true; }
        }

        // le labyrinthe : le chemin le plus court, avec un détour par les murs de temps en temps
        void Wander(Game g, ref Controls.Fake f, float now)
        {
            var p = g.hero.transform.position;
            var way = TorchMaze.Active.Path(p);
            if (way.Count <= 2 && way.Count > 0)
            {
                var tomb = FindAnyObjectByType<Sarcophagus>();
                var to = tomb.transform.position - p; to.y = 0;
                if (to.magnitude > 1.9f) { f.move = to.normalized.x; f.climb = to.normalized.z; }
                else f.jump = Time.frameCount % 20 == 0;
            }
            else if (way.Count > 2)
            {
                var d = way[1] - p;
                if (Mathf.Abs(d.x) > .4f && Mathf.Abs(d.z) > .4f) d = way[0] - p;           // d'abord au milieu de la case
                f.move = Mathf.Clamp(d.x * 2, -1, 1); f.climb = Mathf.Clamp(d.z * 2, -1, 1);
            }
            if (now - stuckSince > 60) { Say($"BLOQUE dans le labyrinthe en {p}"); Photo("bloque_laby"); enabled = false; }
        }

        MiniGame visited;
        int visits;
        void Visit(Game g, ref Controls.Fake f, float now)
        {
            if (!visited)
            {
                visited = FindObjectsByType<MiniGame>().FirstOrDefault(m => m.id == visit);
                if (!visited) { Say("mini-jeu introuvable : " + visit); enabled = false; return; }
                g.hero.Teleport(visited.transform.position + (visited is PictureTable ? Vector3.back * 2 : Vector3.zero));
                Say("va jouer à " + visit);
                stuckSince = now;
            }
            if (g.Done("jeu_" + visit)) { Say($"GAGNE : {visit}, {g.Coins} pièces"); if (++visits > 1) enabled = false; g.Data.done.Remove("jeu_" + visit); return; }
            f.jump = Time.frameCount % 20 == 0;
            if (now - stuckSince > 30) { Say("le mini-jeu ne démarre pas"); Photo("bloque_jeu"); enabled = false; }
        }

        // le village : parler à Arthur, puis entrer dans le monde demandé
        int leg;
        void Stroll(Game g, ref Controls.Fake f, float now)
        {
            if (!string.IsNullOrEmpty(visit)) { if (now > startAt) Visit(g, ref f, now); return; }
            var h = g.hero;
            bool castle = stopAfterRoom >= g.First(World.Castle);
            float s = castle ? 1 : -1;
            var way = g.Done("arthur") ? new[] { new Vector2(5.5f * s, 1), new Vector2(12 * s, 10.3f), new Vector2(18 * s, 13), new Vector2(18 * s, 15.6f) } : new[] { new Vector2(1.6f, -3.4f) };
            if (leg >= way.Length) leg = g.Done("arthur") ? way.Length - 1 : 0;
            var d = way[leg] - new Vector2(h.transform.position.x, h.transform.position.z);
            if (d.magnitude < .7f)
            {
                if (!g.Done("arthur")) { f.jump = true; if (now - stuckSince > 20) { Say("Arthur ne répond pas"); enabled = false; } return; }
                if (leg < way.Length - 1) leg++;
            }
            d = Vector2.ClampMagnitude(d, 1);
            f.move = d.x; f.climb = d.y;
            if (now - stuckSince > 45) { Say($"BLOQUE au village en {h.transform.position}"); Photo("bloque_village"); enabled = false; }
        }

        void PuzzlePhoto() { if (seen != null) Photo("enigme_" + seen.id); }

        static bool Ground(float x, float y, out float top, float up = 3.1f, float down = 6)
        {
            top = 0;
            if (!Physics.Raycast(new Vector3(x, y + up, 0), Vector3.down, out var h, up + down, ~0, QueryTriggerInteraction.Ignore)) return false;
            top = h.point.y;
            return true;
        }

        void Play(Game g, ref Controls.Fake f, float now)
        {
            var h = g.hero;
            var p = h.transform.position;
            if (h.Hearts < lastHearts) { hurts++; Say($"bobo en x={p.x:0.0}"); }
            lastHearts = h.Hearts;
            if (before.x - p.x > 1.5f && !h.Swinging) { falls++; Say($"retour de x={before.x:0.0} à x={p.x:0.0}"); }
            before = p;
            if (p.x > bestX + .6f) { bestX = p.x; stuckSince = now; }
            if (now - stuckSince > 45) { Say($"BLOQUE en x={p.x:0.0} y={p.y:0.0} dans la salle {room}"); Photo("bloque_" + room); enabled = false; return; }
            if (h.Busy) return;

            f.move = 1;
            f.jumpHeld = true;

            // grimper
            if (h.Climbing) { f.climb = 1; return; }
            if (Climbable.At(p) && Climbable.At(p).Top > p.y + 1) { f.climb = 1; return; }

            // coffre magique : on l'ouvre
            var chest = g.Room.GetComponentsInChildren<PuzzleSpot>().FirstOrDefault(c => !c.god && !c.Solved && Mathf.Abs(c.transform.position.x - p.x) < 1.2f && Mathf.Abs(c.transform.position.y - p.y) < 2);
            if (chest && h.Grounded) { f.move = 0; f.jump = Time.frameCount % 20 == 0; return; }

            // un mini-jeu qui attend qu'on appuie
            var game = FindObjectsByType<MiniGame>().FirstOrDefault(m => !m.Closed && !m.auto && !m.replay && Mathf.Abs(m.transform.position.x - p.x) < 1.2f && Mathf.Abs(m.transform.position.y - p.y) < 2);
            if (game && h.Grounded) { f.move = 0; f.jump = Time.frameCount % 20 == 0; return; }

            // le gros monstre : sauter quand il fonce, taper quand il a la tête qui tourne
            var boss = Enemy.All.OfType<Boss>().FirstOrDefault(b => b.Fighting && Mathf.Abs(b.transform.position.x - p.x) < 24);
            if (boss)
            {
                float dx = boss.transform.position.x - p.x, away = Mathf.Abs(dx);
                stuckSince = now;
                if (boss.Dizzy) { f.move = away > boss.radius + 1.4f ? Mathf.Sign(dx) : Mathf.Sign(dx) * .01f; f.attack = away < boss.radius + 2.2f; }
                else if (boss.Charging) { f.move = 0; if (away < 5.5f && h.Grounded) { f.jump = true; jumpUntil = now + 1; } if (!h.Grounded) f.move = Mathf.Sign(dx); }
                else f.move = away < 6 ? -Mathf.Sign(dx) : 0;
                return;
            }

            // de ressort en ressort
            var spring = Spring.All.Where(s => s.transform.position.x > p.x - 1 && s.transform.position.x < p.x + 9 && s.transform.position.y < p.y + 1.5f && s.transform.position.y > p.y - 12).OrderBy(s => s.transform.position.x).ToArray();
            if (spring.Length > 0 && !h.Grounded)
            {
                // juste lancé par un ressort : viser le suivant, s'il y en a un
                var next = spring.FirstOrDefault(s => s.transform.position.x > p.x + (h.Velocity.y > 0 ? 2 : -1));
                if (next && !Ground(next.transform.position.x + 2.4f, next.transform.position.y, out _, .5f, 3) || next && next.transform.position.x > p.x) { f.move = Mathf.Clamp((next.transform.position.x - p.x) * .55f, -1, 1); return; }
            }

            // une cible à portée : on tire
            var target = ArrowTarget.All.FirstOrDefault(t => !t.Done && t.transform.position.x > p.x && t.transform.position.x - p.x < 13 && Mathf.Abs(t.transform.position.y - h.Chest.y) < 1.6f);
            if (target && g.Has(Power.Bow) && h.Grounded) { f.move = target.transform.position.x - p.x > 12.8f ? 1 : 0; f.bow = f.move == 0; if (f.move == 0) return; }

            // une bestiole devant : on s'arrête et on tape
            var foe = Enemy.All.Where(e => e.Alive && !(e is Boss) && Mathf.Abs(e.Center.y - h.Chest.y) < 2.2f && e.Center.x > p.x - 1 && e.Center.x - p.x < 3.1f + e.radius).OrderBy(e => Mathf.Abs(e.Center.x - p.x)).FirstOrDefault();
            if (foe && h.Grounded) { f.move = foe.Center.x > p.x ? .01f : -.2f; f.attack = true; return; }

            if (h.Grounded)
            {
                var platform = OnPlatform(p);
                bool wall = Physics.SphereCast(p + Vector3.up * .8f, .3f, Vector3.right, out var w, 1.1f, ~0, QueryTriggerInteraction.Ignore);
                bool edge = !Ground(p.x + .75f, p.y, out _, .3f, .9f);
                if (wall && w.collider.GetComponentInParent<Gate>()) { f.move = 0; return; }
                if (wall)
                {
                    float reach = g.Has(Power.Wings) ? 5.6f : 3;
                    if (platform && (!Ground(w.point.x + .5f, p.y, out var roof, 9) || roof > p.y + reach)) { f.move = 0; return; }
                    f.jump = true; jumpUntil = now + 1;
                    return;
                }
                if (!edge) return;

                if (spring.Length > 0) { f.jump = true; jumpUntil = now + 1; return; }
                // trou : peut-on sauter ?
                float far = g.Has(Power.Wings) ? 8.6f : 5.2f, high = g.Has(Power.Wings) ? 5.3f : 2.9f;
                for (float d = 1.2f; d < far; d += .35f)
                    if (Ground(p.x + d, p.y, out var top, high, 8) && Ground(p.x + d + .8f, p.y, out _, high, 8) && (!platform || !Hit(p.x + d, p.y, high, platform)))
                    { f.jump = true; jumpUntil = now + 1; return; }
                if (g.Has(Power.Lasso) && LassoRing.Best(h) && LassoRing.Best(h).transform.position.x > p.x) { f.lasso = true; return; }
                f.move = 0;
                if (now > waitLog) { waitLog = now + 6; Say($"attend au bord x={p.x:0.0}"); }
            }
            else if (g.Has(Power.Wings) && h.Velocity.y < 1 && h.Velocity.y > -9 && !Ground(p.x + .4f, p.y, out _, .2f, 2.5f)) f.jump = true;
        }

        static MovingPlatform OnPlatform(Vector3 p) =>
            Physics.Raycast(p + Vector3.up * .5f, Vector3.down, out var h, 1.2f, ~0, QueryTriggerInteraction.Ignore) ? h.collider.GetComponentInParent<MovingPlatform>() : null;

        static bool Hit(float x, float y, float up, MovingPlatform m) =>
            Physics.Raycast(new Vector3(x, y + up, 0), Vector3.down, out var h, up + 6, ~0, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<MovingPlatform>() == m;
    }
}
#endif
