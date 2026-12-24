using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Petite araignée ronde. Peut marcher, ou descendre du plafond sur son fil.</summary>
    public class Spider : Enemy
    {
        public bool onThread;
        [Tooltip("Longueur du fil quand elle descend du plafond")]
        public float drop = 4;
        public Color color = new Color(.48f, .32f, .72f);

        readonly Transform[] hips = new Transform[8], knees = new Transform[8];
        Transform body;
        LineRenderer thread;
        float hop;

        void Reset() { hearts = 1; }

        protected override void Build()
        {
            tint = Color.Lerp(color, Color.white, .3f);
            Material fur = Shape.Mat(color, .25f), dark = Shape.Mat(color * .55f, .2f), sock = Shape.Mat(Shape.Hex("#FFB347"), .3f);
            body = Shape.Group(model, "Corps", new Vector3(0, .62f, 0));
            Shape.Ball(body, fur, new Vector3(0, .12f, -.42f), new Vector3(.95f, .88f, .98f));
            Shape.Ball(body, fur, new Vector3(0, .02f, .22f), new Vector3(.78f, .72f, .7f));
            for (int i = 0; i < 3; i++) Shape.Ball(body, sock, new Vector3(0, .48f - i * .1f, -.42f - i * .17f), new Vector3(.3f - i * .06f, .14f, .14f));
            Shape.Eyes(body, new Vector3(0, .12f, .5f), .34f, .3f);
            Shape.Ball(body, dark, new Vector3(0, -.13f, .55f), new Vector3(.22f, .07f, .08f));
            for (int s = -1; s <= 1; s += 2) Shape.Add(body, MeshKit.Cone, Shape.Mat(Color.white), new Vector3(s * .06f, -.13f, .57f), new Vector3(.06f, .09f, .06f), new Vector3(180, 0, 0));

            for (int i = 0; i < 8; i++)
            {
                int s = i < 4 ? -1 : 1, k = i % 4;
                hips[i] = Shape.Group(body, "Patte", new Vector3(s * .28f, 0, .24f - k * .2f));
                Shape.Rod(hips[i], dark, Vector3.zero, new Vector3(.52f, 0, 0), .11f);
                knees[i] = Shape.Group(hips[i], "Genou", new Vector3(.52f, 0, 0));
                Shape.Rod(knees[i], dark, Vector3.zero, new Vector3(.62f, 0, 0), .09f);
                Shape.Ball(knees[i], sock, new Vector3(.6f, 0, 0), .15f);
            }

            if (!onThread) return;
            canStomp = false;
            thread = Shape.Group(transform, "Fil").gameObject.AddComponent<LineRenderer>();
            thread.sharedMaterial = Shape.Mat(new Color(.95f, .95f, 1f), .2f, 0, .6f);
            thread.widthMultiplier = .035f;
            thread.positionCount = 2;
        }

        protected override float Move(Hero hero, float dt)
        {
            if (!onThread) return base.Move(hero, dt);
            // descend doucement, attend, remonte : l'enfant a le temps de passer dessous
            float cycle = Mathf.Repeat(Time.time * .24f + phase, 1);
            float low = Mathf.SmoothStep(0, 1, cycle * 3.2f) * Mathf.SmoothStep(1, 0, (cycle - .62f) * 4.5f);
            var p = home; p.y = home.y + (1 - low) * drop;
            transform.position = p;
            dir = hero.transform.position.x > p.x ? 1 : -1;
            return .6f;
        }

        protected override void Animate(float moving, float dt)
        {
            float w = Time.time * (3 + moving * 5) + phase;
            float amp = moving > 0 ? 1 : .2f;
            hop = Mathf.Abs(Mathf.Sin(w)) * .07f * amp;
            body.localPosition = new Vector3(0, .62f + hop, 0);
            body.localRotation = Quaternion.Euler(Mathf.Sin(w * .5f) * 4, 0, Mathf.Sin(w) * 3 * amp);
            for (int i = 0; i < 8; i++)
            {
                int s = i < 4 ? -1 : 1, k = i % 4;
                float p = w + (k + (s > 0 ? 1 : 0)) * Mathf.PI;
                float spread = -36 + k * 26 + Mathf.Sin(p) * 15 * amp;
                float lift = 32 + Mathf.Max(0, Mathf.Cos(p)) * 24 * amp;
                hips[i].localRotation = Quaternion.Euler(0, s > 0 ? spread : 180 - spread, 0) * Quaternion.Euler(0, 0, onThread ? 48 : lift);
                knees[i].localRotation = Quaternion.Euler(0, 0, onThread ? -70 : -92);
            }
            if (thread)
            {
                thread.SetPosition(0, transform.position + Vector3.up * .8f);
                thread.SetPosition(1, new Vector3(home.x, home.y + drop + 5, 0));
            }
        }
    }
}
