using System.Collections.Generic;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>Anneau doré où s'accroche le lasso. Il brille quand il est à portée.</summary>
    public class LassoRing : MonoBehaviour
    {
        public static readonly List<LassoRing> All = new List<LassoRing>();
        public const float Reach = 11;
        [Tooltip("Où l'on retombe en venant de la gauche, puis de la droite (monde)")]
        public Vector3 landRight, landLeft;
        Transform ring, halo;
        Material glow;
        float ping;

        public Vector3 Hook => transform.position + Vector3.down * .55f;
        public Vector3 Landing(int dir) => dir > 0 ? landRight : landLeft;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => All.Clear();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            var gold = Shape.Mat(Shape.Hex("#FFC93C"), .8f, .8f);
            Shape.Add(transform, MeshKit.Cylinder, gold, new Vector3(0, .15f, 0), new Vector3(.5f, .3f, .5f));
            ring = Shape.Group(transform, "Anneau");
            glow = new Material(Shape.Mat(Shape.Hex("#FFC93C"), .7f, 0, 1.01f));
            Shape.Add(ring, MeshKit.Torus, glow, new Vector3(0, -.5f, 0), new Vector3(1.25f, 1.25f, 1.6f));
        }

        void OnDestroy() { if (glow) Destroy(glow); }

        /// <summary>Le meilleur anneau : devant soi, au-dessus, le plus proche.</summary>
        public static LassoRing Best(Hero h)
        {
            LassoRing best = null;
            float score = 99;
            foreach (var r in All)
            {
                var d = r.transform.position - h.transform.position;
                if (d.y < 2.2f || d.magnitude > Reach || Mathf.Abs(d.x) < .8f) continue;
                float s = d.magnitude + (d.x * h.Facing < 0 ? 5 : 0);
                if (s < score) { score = s; best = r; }
            }
            return best;
        }

        public void Ping() => ping = 1;

        void Update()
        {
            if (!Game.I || !ring) return;
            bool ready = Game.I.Has(Power.Lasso) && !Game.I.Frozen && !Game.I.hero.Busy && Best(Game.I.hero) == this;
            ping = Mathf.MoveTowards(ping, 0, Time.deltaTime * 1.5f);
            float pulse = ready ? 1.6f + Mathf.Sin(Time.time * 7) * .9f : .25f;
            glow.SetColor("_EmissionColor", Shape.Hex("#FFB52E") * (pulse + ping * 5));
            ring.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 9) * 25 * ping, 0, Mathf.Sin(Time.time * 2) * 4);
            ring.localScale = Vector3.one * (ready ? 1.08f + Mathf.Sin(Time.time * 7) * .07f : 1);
            if (ready) Game.I.hud.Hint(this, transform.position + Vector3.down * 1.9f, Controls.LassoKey, "lasso");
        }
    }
}
