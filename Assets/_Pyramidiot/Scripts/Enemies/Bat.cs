using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Chauve-souris toute ronde. Elle vole haut, descend doucement, puis remonte : on peut passer dessous.</summary>
    public class Bat : Enemy
    {
        public float high = 2.9f, low = .75f;
        public Color color = new Color(.42f, .36f, .66f);
        Transform body, wingL, wingR;

        void Reset() { hearts = 1; speed = 1.7f; chaseSpeed = 2.1f; radius = .6f; height = 1; coins = 2; }

        protected override void Build()
        {
            tint = Color.Lerp(color, Color.white, .35f);
            Material fur = Shape.Mat(color, .2f), dark = Shape.Mat(color * .6f, .3f), pink = Shape.Mat(Shape.Hex("#F2A0B4"), .3f), white = Shape.Mat(Color.white, .5f);
            body = Shape.Group(model, "Corps", new Vector3(0, .5f, 0));
            Shape.Ball(body, fur, Vector3.zero, new Vector3(.98f, .92f, .88f));
            Shape.Ball(body, Shape.Mat(Color.Lerp(color, Color.white, .35f), .2f), new Vector3(0, -.12f, .17f), new Vector3(.66f, .58f, .62f));
            Shape.Eyes(body, new Vector3(0, .13f, .36f), .38f, .34f);
            Shape.Ball(body, pink, new Vector3(0, -.02f, .5f), new Vector3(.14f, .1f, .08f));
            for (int s = -1; s <= 1; s += 2)
            {
                Shape.Add(body, MeshKit.Cone, fur, new Vector3(s * .28f, .3f, .02f), new Vector3(.38f, .56f, .2f), new Vector3(0, 0, -s * 16));
                Shape.Add(body, MeshKit.Cone, pink, new Vector3(s * .285f, .34f, .07f), new Vector3(.22f, .38f, .14f), new Vector3(0, 0, -s * 16));
                Shape.Add(body, MeshKit.Cone, white, new Vector3(s * .08f, -.15f, .47f), new Vector3(.07f, .13f, .07f), new Vector3(180, 0, 0));
                Shape.Ball(body, dark, new Vector3(s * .16f, -.46f, .1f), new Vector3(.17f, .13f, .24f));
            }
            wingL = Wing(-1, dark, fur); wingR = Wing(1, dark, fur);
        }

        Transform Wing(int s, Material bone, Material skin)
        {
            var w = Shape.Group(body, "Aile", new Vector3(s * .38f, .08f, -.06f));
            Shape.Rod(w, bone, Vector3.zero, new Vector3(s * .5f, .26f, 0), .08f);
            Shape.Rod(w, bone, new Vector3(s * .5f, .26f, 0), new Vector3(s * 1.12f, .02f, 0), .07f);
            for (int i = 0; i < 4; i++)
                Shape.Ball(w, skin, new Vector3(s * (.2f + i * .25f), .02f - i * .015f, 0), new Vector3(.36f, .56f - i * .08f, .05f));
            return w;
        }

        protected override float Move(Hero hero, float dt)
        {
            float v = base.Move(hero, dt), wave = Mathf.Sin(Time.time * .95f + phase);
            var p = transform.position;
            p.y = Mathf.MoveTowards(p.y, home.y + Mathf.Lerp(low, high, Mathf.SmoothStep(0, 1, wave * 1.4f + .75f)), 2.2f * dt);
            transform.position = p;
            return v;
        }

        protected override void Animate(float moving, float dt)
        {
            bool dizzy = Time.time < stunnedUntil;
            float flap = Mathf.Sin(Time.time * (dizzy ? 34 : 15) + phase) * 38;
            wingL.localRotation = Quaternion.Euler(0, 12, -flap); wingR.localRotation = Quaternion.Euler(0, -12, flap);
            body.localPosition = new Vector3(0, .5f - flap * .0022f, 0);
            body.localRotation = Quaternion.Euler(moving * 4, 0, Mathf.Sin(Time.time * 2 + phase) * 6);
        }
    }
}
