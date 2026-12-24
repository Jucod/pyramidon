using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Scorpion rigolo : il recule quand la torche approche et fait claquer ses pinces.</summary>
    public class Scorpion : Enemy
    {
        public Color color = new Color(.93f, .42f, .2f);
        Transform body, tail;
        readonly Transform[] claws = new Transform[2], jaws = new Transform[2], tailBits = new Transform[6];
        readonly Transform[] legs = new Transform[6];

        void Reset() { hearts = 2; speed = 1.5f; chaseSpeed = 2.7f; radius = .8f; height = 1; coins = 3; }

        protected override void Build()
        {
            tint = Color.Lerp(color, Color.yellow, .3f);
            Material shell = Shape.Mat(color, .55f), dark = Shape.Mat(color * .62f, .4f), gold = Shape.Mat(Shape.Hex("#FFC93C"), .6f, .3f);
            body = Shape.Group(model, "Corps", new Vector3(0, .42f, 0));
            Shape.Ball(body, shell, new Vector3(0, .05f, .25f), new Vector3(.86f, .62f, .72f));
            for (int i = 0; i < 3; i++) Shape.Ball(body, i % 2 == 0 ? dark : shell, new Vector3(0, .02f, -.08f - i * .25f), new Vector3(.8f - i * .13f, .5f - i * .06f, .36f));
            Shape.Eyes(body, new Vector3(0, .28f, .48f), .34f, .28f);
            Shape.Ball(body, dark, new Vector3(0, .02f, .59f), new Vector3(.26f, .06f, .08f));

            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1;
                claws[i] = Shape.Group(body, "Pince", new Vector3(s * .42f, 0, .38f));
                Shape.Rod(claws[i], dark, Vector3.zero, new Vector3(s * .25f, .05f, .32f), .13f);
                Shape.Ball(claws[i], shell, new Vector3(s * .28f, .08f, .52f), new Vector3(.36f, .3f, .46f));
                jaws[i] = Shape.Group(claws[i], "Machoire", new Vector3(s * .28f, .08f, .66f));
                Shape.Add(jaws[i], MeshKit.Cone, gold, new Vector3(-s * .09f, 0, 0), new Vector3(.15f, .34f, .15f), new Vector3(82, 0, 0));
                Shape.Add(claws[i], MeshKit.Cone, gold, new Vector3(s * .37f, .08f, .66f), new Vector3(.15f, .34f, .15f), new Vector3(82, 0, 0));
            }
            for (int i = 0; i < 6; i++)
            {
                int s = i < 3 ? -1 : 1;
                legs[i] = Shape.Group(body, "Patte", new Vector3(s * .3f, -.05f, .15f - i % 3 * .27f));
                Shape.Rod(legs[i], dark, Vector3.zero, new Vector3(s * .36f, .1f, 0), .09f);
                Shape.Rod(legs[i], dark, new Vector3(s * .36f, .1f, 0), new Vector3(s * .5f, -.34f, 0), .08f);
            }
            tail = Shape.Group(body, "Queue", new Vector3(0, .08f, -.72f));
            var parent = tail;
            for (int i = 0; i < 6; i++)
            {
                tailBits[i] = Shape.Group(parent, "Anneau", i == 0 ? Vector3.zero : new Vector3(0, .27f, 0));
                if (i < 5) Shape.Ball(tailBits[i], i % 2 == 0 ? shell : dark, new Vector3(0, .1f, 0), Vector3.one * (.36f - i * .025f));
                else
                {
                    Shape.Ball(tailBits[i], gold, new Vector3(0, .08f, 0), .27f);
                    Shape.Add(tailBits[i], MeshKit.Cone, gold, new Vector3(0, .14f, 0), new Vector3(.17f, .3f, .17f));
                }
                parent = tailBits[i];
            }
        }

        protected override void Animate(float moving, float dt)
        {
            float w = Time.time * (3 + moving * 5) + phase;
            body.localPosition = new Vector3(0, .42f + Mathf.Abs(Mathf.Sin(w)) * .04f, 0);
            for (int i = 0; i < 6; i++) legs[i].localRotation = Quaternion.Euler(0, Mathf.Sin(w + i * 2.1f) * 16, 0);
            for (int i = 0; i < 2; i++)
            {
                claws[i].localRotation = Quaternion.Euler(-8 + Mathf.Sin(w * .6f + i * 2) * 9, 0, 0);
                jaws[i].localRotation = Quaternion.Euler(0, (i == 0 ? 1 : -1) * Mathf.Max(0, Mathf.Sin(w * .9f + i)) * 26, 0);
            }
            for (int i = 0; i < 6; i++) tailBits[i].localRotation = Quaternion.Euler((i == 0 ? -28 : 27) + Mathf.Sin(w * .5f - i * .5f) * 5, 0, Mathf.Sin(w * .4f - i * .4f) * 6);
        }

        public override void Hit(int damage, int fromDir, HitKind kind)
        {
            base.Hit(damage, fromDir, kind);
            if (kind == HitKind.Torch) stunnedUntil = Time.time + 1.4f;     // la flamme lui fait peur
        }
    }
}
