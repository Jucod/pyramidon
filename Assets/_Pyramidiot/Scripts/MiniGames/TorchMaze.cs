using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>
    /// Le labyrinthe dans le noir. Le héros n'éclaire qu'autour de lui ; chaque torche s'allume quand il passe
    /// à côté et le reste : les endroits éclairés sont ceux où l'on est déjà allé.
    /// Si l'on tourne en rond, une luciole montre le chemin.
    /// </summary>
    public class TorchMaze : MonoBehaviour
    {
        public static TorchMaze Active { get; private set; }

        [Tooltip("Le plan, du nord au sud : # mur, S départ, E sarcophage, T torche, C coffre, J vase")]
        public string[] map;
        public float tile = 3;
        public int bonus = 12;
        readonly List<MazeTorch> torches = new List<MazeTorch>();
        Vector2Int goal;
        float lostSince, best;
        bool allLit, guiding;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => Active = null;
        void OnEnable() => Active = this;
        void OnDisable() { if (Active == this) Active = null; }

        public Vector3 Spot(int col, int row) => transform.position + new Vector3(col * tile, 0, -row * tile);
        Vector2Int Cell(Vector3 p) { p -= transform.position; return new Vector2Int(Mathf.RoundToInt(p.x / tile), Mathf.RoundToInt(-p.z / tile)); }
        bool Open(Vector2Int c) => c.y >= 0 && c.y < map.Length && c.x >= 0 && c.x < map[c.y].Length && map[c.y][c.x] != '#';

        void Start()
        {
            GetComponentsInChildren(true, torches);
            for (int r = 0; r < map.Length; r++) { int c = map[r].IndexOf('E'); if (c >= 0) goal = new Vector2Int(c, r); }
            best = 999; lostSince = Time.time;
        }

        void Update()
        {
            var g = Game.I;
            if (!g || !g.Playing) return;
            int lit = 0;
            foreach (var t in torches) if (t.Lit) lit++;
            if (MiniGame.Active == null) g.hud.Banner(this, "Torches", lit / (float)torches.Count);
            if (!allLit && lit == torches.Count) { allLit = true; StartCoroutine(Everything()); }

            if (g.Frozen) { lostSince += Time.deltaTime; return; }
            var path = Path(g.hero.transform.position);
            if (path.Count < best - 1.5f) { best = path.Count; lostSince = Time.time; }
            if (!guiding && path.Count > 3 && Time.time - lostSince > 32) StartCoroutine(Guide());
        }

        /// <summary>Toutes les torches brillent : une pluie de pièces.</summary>
        IEnumerator Everything()
        {
            var g = Game.I;
            yield return new WaitForSeconds(.6f);
            g.Sound("fanfare");
            if (g.FirstTime("toutes_torches")) g.QuickLine("laby_toutes");
            for (int i = 0; i < bonus; i++) { Coin.Drop(g.hero.transform.position + Vector3.up * 3); yield return new WaitForSeconds(.07f); }
        }

        /// <summary>Le chemin le plus court jusqu'au sarcophage, case par case.</summary>
        public List<Vector3> Path(Vector3 from)
        {
            var list = new List<Vector3>();
            var start = Cell(from);
            if (!Open(start)) return list;
            var back = new Dictionary<Vector2Int, Vector2Int> { [goal] = goal };
            var todo = new Queue<Vector2Int>(); todo.Enqueue(goal);
            while (todo.Count > 0 && !back.ContainsKey(start))
            {
                var c = todo.Dequeue();
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (Open(c + d) && !back.ContainsKey(c + d)) { back[c + d] = c; todo.Enqueue(c + d); }
            }
            if (!back.ContainsKey(start)) return list;
            for (var c = start; ; c = back[c]) { list.Add(Spot(c.x, c.y)); if (c == goal) break; }
            return list;
        }

        /// <summary>Une luciole part du héros et file dans la bonne direction.</summary>
        IEnumerator Guide()
        {
            guiding = true;
            var g = Game.I;
            g.QuickLine("laby_aide");
            var fly = Shape.Group(transform, "Luciole");
            fly.position = g.hero.Chest + Vector3.up;
            Shape.Ball(fly, Shape.Mat(Shape.Hex("#E9FF8A"), .2f, 0, 4), Vector3.zero, .34f);
            Fx.StarTrail(fly);
            var l = fly.gameObject.AddComponent<Light>();
            l.type = LightType.Point; l.color = Shape.Hex("#DDFF7A"); l.range = 9; l.intensity = 9; l.shadows = LightShadows.None;
            g.Sound("magie", .6f);
            yield return new WaitForSeconds(.7f);
            var way = Path(g.hero.transform.position);
            for (int i = 1; i < way.Count && i < 9; i++)
            {
                var to = way[i] + Vector3.up * 1.5f;
                while ((fly.position - to).sqrMagnitude > .05f)
                {
                    // elle attend si le héros est loin derrière
                    float speed = (fly.position - g.hero.Chest).magnitude > 8 ? 1.2f : 6.5f;
                    fly.position = Vector3.MoveTowards(fly.position, to, speed * Time.deltaTime);
                    fly.GetChild(0).localPosition = new Vector3(Mathf.Sin(Time.time * 7), Mathf.Cos(Time.time * 9), 0) * .15f;
                    yield return null;
                }
            }
            for (float t = 1; t > 0; t -= Time.deltaTime) { l.intensity = 9 * t; fly.GetChild(0).localScale = Vector3.one * .34f * t; yield return null; }
            Destroy(fly.gameObject);
            lostSince = Time.time - 12;
            guiding = false;
        }
    }
}
