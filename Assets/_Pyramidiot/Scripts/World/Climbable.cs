using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>
    /// Liane ou échelle le long d'une paroi : on monte avec la flèche du haut.
    /// La position est le pied. Arrivé en haut, le héros saute tout seul du bon côté.
    /// </summary>
    public class Climbable : MonoBehaviour
    {
        public static readonly List<Climbable> All = new List<Climbable>();
        public float height = 8;
        [Tooltip("De quel côté est la paroi : 1 à droite, -1 à gauche")]
        public int side = 1;
        public bool ladder;

        public float Top => transform.position.y + height;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => All.Clear();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public static Climbable At(Vector3 feet) =>
            All.FirstOrDefault(c => Mathf.Abs(feet.x - c.transform.position.x) < 1.05f && feet.y > c.transform.position.y - .6f && feet.y < c.Top - .3f);

        void Start() { if (ladder) Ladder(); else Vine(); }

        void Vine()
        {
            Material stem = Shape.Mat(Shape.Hex("#3E7A3A"), .2f), a = Shape.Mat(Shape.Hex("#4FB35A"), .3f), b = Shape.Mat(Shape.Hex("#7CCB5E"), .3f);
            string[] f = { "#FF8FB1", "#FFE27A", "#FFFFFF" };
            for (int s = 0; s < 3; s++)
            {
                float z = -1 + s * .75f;
                Vector3 last = Point(0, s);
                int n = Mathf.CeilToInt(height / .6f);
                for (int i = 1; i <= n; i++)
                {
                    var p = Point(i * height / n, s);
                    Shape.Rod(transform, stem, last, p, .15f);
                    float w = i % 2 == 0 ? 1 : -1;
                    Shape.Ball(transform, i % 3 == 0 ? b : a, p + new Vector3(-side * .16f, 0, w * .22f), new Vector3(.12f, .34f, .46f), new Vector3(w * 35, 0, side * 28));
                    if ((i + s) % 5 == 0) Shape.Ball(transform, Shape.Mat(Shape.Hex(f[(i + s) / 5 % 3]), .3f, 0, .25f), p + new Vector3(-side * .28f, .1f, 0), .2f);
                    last = p;
                }
            }
        }

        Vector3 Point(float y, int s) => new Vector3(side * .42f + Mathf.Sin(y * 1.3f + s * 2) * .09f, y, -1 + s * .75f + Mathf.Sin(y * .9f + s) * .16f);

        void Ladder()
        {
            Material wood = Shape.Mat(Shape.Hex("#A8713C"), .2f), dark = Shape.Mat(Shape.Hex("#7A4F2A"), .2f);
            var g = Shape.Group(transform, "Echelle", new Vector3(side * .25f, 0, .35f));
            g.localRotation = Quaternion.Euler(0, side * 58, 0);
            for (int s = -1; s <= 1; s += 2) Shape.Rod(g, wood, new Vector3(s * .62f, -.1f, 0), new Vector3(s * .62f, height + .9f, 0), .19f);
            for (float y = .35f; y < height + .6f; y += .62f) Shape.Rod(g, dark, new Vector3(-.62f, y, 0), new Vector3(.62f, y, 0), .14f);
        }

        void Update()
        {
            if (!Game.I || !Game.I.Playing || Game.I.Frozen) return;
            var h = Game.I.hero;
            var d = h.transform.position - transform.position;
            if (!h.Climbing && Mathf.Abs(d.x) < 3.2f && d.y > -1 && d.y < height * .5f)
                Game.I.hud.Hint(this, h.transform.position + Vector3.up * 3.1f, "haut", null);
        }
    }
}
