using System.Collections;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>
    /// La grosse boule de pierre qui roule derrière le héros. Elle ralentit quand elle est tout près :
    /// tant qu'on court, elle ne rattrape jamais. Si elle touche, on recommence au point de reprise, sans perdre de cœur.
    /// </summary>
    public class Boulder : MonoBehaviour
    {
        [Tooltip("Elle se réveille quand le héros passe ici")]
        public float startX = 16;
        [Tooltip("Elle tombe dans un trou ici")]
        public float endX = 70;
        public float radius = 2.1f;
        enum State { Waiting, Rolling, Gone }
        State state;
        Vector3 home;
        Transform ball;
        float rumble, fallSpeed;

        void Start()
        {
            home = transform.position;
            ball = Shape.Group(transform, "Boule");
            Material stone = Shape.Mat(Shape.Hex("#C89B63"), .15f), dark = Shape.Mat(Shape.Hex("#A67B49"), .15f);
            Shape.Ball(ball, stone, Vector3.zero, radius * 2);
            // des bosses pour la voir tourner, et une bonne tête grincheuse
            var r = new System.Random(4);
            for (int i = 0; i < 26; i++)
            {
                var d = Quaternion.Euler((float)r.NextDouble() * 360, (float)r.NextDouble() * 360, 0) * Vector3.forward;
                Shape.Ball(ball, i % 2 == 0 ? dark : stone, d * radius * .93f, Vector3.one * radius * (.28f + (float)r.NextDouble() * .3f));
            }
            var face = Shape.Group(ball, "Tete", Vector3.zero);
            face.localRotation = Quaternion.Euler(0, 180, 0);
            Shape.Eyes(face, new Vector3(0, radius * .28f, radius * .93f), radius * .62f, radius * .46f);
            for (int s = -1; s <= 1; s += 2) Shape.Ball(face, dark, new Vector3(s * radius * .33f, radius * .62f, radius * .92f), new Vector3(radius * .5f, radius * .13f, radius * .3f), new Vector3(0, 0, s * 18));
            Shape.Ball(face, Shape.Mat(Shape.Hex("#4A3018"), .3f), new Vector3(0, -radius * .22f, radius * 1.0f), new Vector3(radius * .5f, radius * .12f, radius * .15f));
        }

        void Update()
        {
            if (!Game.I || !Game.I.Playing || Game.I.Frozen) return;
            var h = Game.I.hero;
            float dt = Mathf.Min(Time.deltaTime, .033f), x = h.transform.position.x;
            if (state == State.Waiting && x > startX && x < startX + 6) StartCoroutine(Wake());
            if (state != State.Rolling) return;

            var p = transform.position;
            if (p.x < endX)
            {
                float gap = x - p.x - radius, speed = Mathf.Clamp(3 + gap * .42f, 3.4f, 7.4f);
                p.x += speed * dt;
                ball.Rotate(0, 0, -speed * dt / radius * Mathf.Rad2Deg, Space.World);
                if (Physics.Raycast(p + Vector3.up * .5f, Vector3.down, out var hit, radius + 6, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.GetComponentInParent<Hero>())
                {
                    float floor = hit.point.y + radius;
                    if (p.y > floor + .02f) { fallSpeed += 40 * dt; p.y = Mathf.Max(floor, p.y - fallSpeed * dt); if (p.y <= floor) { if (fallSpeed > 6) { Game.I.cam.Shake(.35f, .3f); Game.I.Sound("atterrit"); } fallSpeed = 0; } }
                    else p.y = Mathf.MoveTowards(p.y, floor, 9 * dt);
                }
                transform.position = p;
                rumble -= dt;
                if (rumble < 0) { rumble = .3f; Game.I.cam.Shake(.06f, .3f); Fx.Dust(p + Vector3.down * radius * .9f, 5); Game.I.Sound("roule", Mathf.Clamp01(1.1f - gap * .05f)); }
                foreach (var b in Breakable.All.ToArray()) if (b && Mathf.Abs(b.Center.x - p.x) < radius && Mathf.Abs(b.Center.y - p.y) < radius + .6f) b.Break();
                if (gap < -.15f && gap > -radius * 2 && Mathf.Abs(h.Chest.y - p.y) < radius + .7f && !h.Busy)
                {
                    Game.I.Sound("touche");
                    h.Caught();
                    StartCoroutine(BackHome(.6f));
                }
                else if (x < p.x - radius * 3) StartCoroutine(BackHome(0));       // le héros est revenu en arrière (chute)
            }
            else
            {
                // au fond du trou !
                fallSpeed += 34 * dt;
                transform.position = p + new Vector3(1.6f, -fallSpeed, 0) * dt;
                ball.Rotate(0, 0, -160 * dt, Space.World);
                if (p.y > home.y - 30) return;
                state = State.Gone;
                Game.I.cam.Shake(.4f, .6f);
                Game.I.Sound("os");
                gameObject.SetActive(false);
            }
        }

        IEnumerator Wake()
        {
            state = State.Rolling;
            Game.I.Sound("porte");
            Game.I.cam.Shake(.25f, .9f);
            Game.I.QuickLine("boule");
            yield break;
        }

        IEnumerator BackHome(float wait)
        {
            state = State.Gone;
            yield return new WaitForSeconds(wait);
            transform.position = home; fallSpeed = 0;
            state = State.Waiting;
        }
    }
}
