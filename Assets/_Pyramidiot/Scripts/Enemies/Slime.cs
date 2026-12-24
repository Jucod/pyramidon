using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Le gluant : une goutte de gelée qui avance par petits bonds et fait « splotch ».</summary>
    public class Slime : Enemy
    {
        public Color color = new Color(.35f, .8f, .42f);
        const float Beat = 1.25f;
        Transform body;
        float clock, air;
        bool wasDown;

        void Reset() { hearts = 1; speed = 2.4f; chaseSpeed = 3.1f; radius = .7f; height = 1.05f; coins = 2; }

        protected override void Build()
        {
            clock = phase;
            tint = Color.Lerp(color, Color.white, .3f);
            Material jelly = Shape.Mat(color, .92f, 0, .12f), shine = Shape.Mat(Color.Lerp(color, Color.white, .7f), .95f, 0, .4f), dark = Shape.Mat(color * .45f, .6f);
            body = Shape.Group(model, "Corps");
            var drop = MeshKit.Lathe(new[] { new Vector2(0, 0), new Vector2(.62f, .02f), new Vector2(.80f, .16f), new Vector2(.78f, .40f), new Vector2(.62f, .72f), new Vector2(.38f, .96f), new Vector2(.14f, 1.08f), new Vector2(0, 1.1f) }, 28, true);
            Shape.Add(body, drop, jelly, Vector3.zero, Vector3.one);
            Shape.Ball(body, shine, new Vector3(-.3f, .78f, .3f), new Vector3(.22f, .14f, .1f), new Vector3(0, 0, 35));
            for (int i = 0; i < 3; i++) Shape.Ball(body, shine, new Vector3(.34f - i * .3f, .16f + i * .05f, .66f), .09f + i * .02f);
            Shape.Eyes(body, new Vector3(0, .56f, .58f), .42f, .34f);
            Shape.Ball(body, dark, new Vector3(0, .32f, .74f), new Vector3(.26f, .1f, .08f));
        }

        protected override float Move(Hero hero, float dt)
        {
            clock += dt;
            float k = Mathf.Repeat(clock, Beat) / Beat;
            air = k > .45f ? Mathf.Sin((k - .45f) / .55f * Mathf.PI) : 0;
            bool down = air <= 0;
            if (down && !wasDown) Fx.Burst(transform.position + Vector3.up * .1f, tint, 5, 2, .25f, .4f, 1, false);
            wasDown = down;
            if (down) return 0;
            float v = base.Move(hero, dt);
            var p = transform.position; p.y = home.y + air * .85f; transform.position = p;
            return v;
        }

        protected override void Animate(float moving, float dt)
        {
            float k = Mathf.Repeat(clock, Beat) / Beat, squash;
            if (air > 0) squash = -.16f * air;
            else { squash = Mathf.Sin(k / .45f * Mathf.PI * 3) * .12f * (1 - k) + Mathf.Clamp01((k - .3f) * 6) * .22f; var p = transform.position; p.y = Mathf.MoveTowards(p.y, home.y, 6 * dt); transform.position = p; }
            body.localScale = new Vector3(1 + squash, 1 - squash, 1 + squash);
        }
    }
}
