using UnityEngine;

namespace Pyramidiot
{
    /// <summary>
    /// Pièce d'or à ramasser. Elle vole vers le héros quand il est tout près.
    /// Un gros rubis vaut 5 pièces : il récompense les cachettes.
    /// </summary>
    public class Coin : MonoBehaviour
    {
        public int value = 1;
        Transform look;
        Vector3 speed;
        bool dropped, flying;
        float age, phase, floor = float.MinValue;

        /// <summary>Une pièce qui saute d'une bestiole, d'un vase ou d'un coffre.</summary>
        public static void Drop(Vector3 pos, int value = 1)
        {
            var c = Make(pos, value);
            c.dropped = true;
            c.speed = new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(6, 9.5f), 0);
            if (Physics.Raycast(pos, Vector3.down, out var h, 12, ~0, QueryTriggerInteraction.Ignore)) c.floor = h.point.y + .55f;
        }

        /// <summary>Une pièce qui file droit vers le héros (tir à l'arc).</summary>
        public static void Fly(Vector3 pos, int value = 1)
        {
            var c = Make(pos, value);
            c.flying = true;
            c.speed = new Vector3(Random.Range(-5f, 5f), Random.Range(3f, 8f), 0);
        }

        static Coin Make(Vector3 pos, int value)
        {
            var g = new GameObject("Piece");
            g.transform.SetParent(Game.I.Room.transform, false);      // elle disparaît avec la salle
            g.transform.position = pos;
            var c = g.AddComponent<Coin>();
            c.value = value;
            return c;
        }

        void Start()
        {
            phase = transform.position.x * .35f;
            look = Shape.Group(transform, "Forme");
            if (value >= 5) Shape.Add(look, MeshKit.Gem, Shape.Mat(Shape.Hex("#F0264A"), .92f, .1f, .8f), Vector3.zero, Vector3.one * .95f);
            else Disc(look, .72f);
        }

        /// <summary>Le dessin de la pièce : un bord épais et une petite pyramide au milieu.</summary>
        public static void Disc(Transform p, float size)
        {
            Shape.Add(p, MeshKit.Coin, Shape.Mat(Shape.Hex("#FFC02E"), .72f, .35f, .28f), Vector3.zero, Vector3.one * size, new Vector3(90, 0, 0));
            var mark = Shape.Mat(Shape.Hex("#FFE58A"), .7f, .2f, .5f);
            Shape.Add(p, MeshKit.Cone, mark, new Vector3(0, -.2f * size, 0), new Vector3(.44f, .42f, .15f) * size);
        }

        void Update()
        {
            if (!Game.I) return;
            float dt = Time.deltaTime;
            age += dt;
            look.localRotation = Quaternion.Euler(0, Time.time * 150 + phase * 90, 0);
            var to = Game.I.hero.Chest - transform.position;
            if (flying)
            {
                speed = Vector3.Lerp(speed, to.normalized * 26, Mathf.Clamp01(age * 4) * 9 * dt);
                transform.position += speed * dt;
            }
            else if (age > .45f && to.magnitude < 2.6f) transform.position += to.normalized * (13 - to.magnitude * 2) * dt;
            else if (dropped)
            {
                speed.y -= 24 * dt;
                var p = transform.position + speed * dt;
                if (p.y < floor && speed.y < 0) { p.y = floor; speed.y *= -.35f; speed.x *= .5f; }
                transform.position = p;
                if (p.y < -60) Destroy(gameObject);
            }
            else look.localPosition = Vector3.up * Mathf.Sin(Time.time * 2.4f + phase) * .12f;
            if (age > .3f && to.magnitude < .95f)
            {
                Game.I.AddCoins(value);
                Fx.Burst(transform.position, value >= 5 ? new Color(1, .4f, .5f) : new Color(1, .9f, .5f), value >= 5 ? 20 : 6, value >= 5 ? 6 : 3, .28f, .4f, 0);
                Destroy(gameObject);
            }
        }
    }
}
