using System.Collections.Generic;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>On marche dessus et boing ! Un lotus sur l'eau, un champignon dans la forêt, un tambour sur les toits.</summary>
    public class Spring : MonoBehaviour
    {
        public enum Look { Lotus, Mushroom, Drum }
        public static readonly List<Spring> All = new List<Spring>();
        public Look look;
        [Tooltip("Hauteur du rebond, en mètres")]
        public float power = 7;
        public float radius = 1.35f;
        Transform top;
        float squash, squashSpeed, readyAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => All.Clear();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            top = Shape.Group(transform, "Dessus");
            if (look == Look.Lotus) Lotus(); else if (look == Look.Mushroom) Mushroom(); else Drum();
        }

        void Lotus()
        {
            Material leaf = Shape.Mat(Shape.Hex("#3FA65A"), .5f), a = Shape.Mat(Shape.Hex("#FF9CC2"), .4f, 0, .18f), b = Shape.Mat(Shape.Hex("#FFC9DD"), .4f, 0, .18f), gold = Shape.Mat(Shape.Hex("#FFD24A"), .4f, 0, .5f);
            Shape.Rod(transform, leaf, new Vector3(0, -9, .2f), new Vector3(0, -.2f, 0), .3f);
            Shape.Add(top, MeshKit.Cylinder, leaf, new Vector3(0, -.3f, 0), new Vector3(3.3f, .14f, 3.3f));
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 9; i++)
                {
                    var q = Quaternion.Euler(0, i * 40 + ring * 20, 0);
                    Shape.Ball(top, ring == 0 ? a : b, q * new Vector3(0, -.06f + ring * .08f, 1.05f - ring * .32f), new Vector3(.62f, .16f, 1.05f - ring * .2f), new Vector3(-24 - ring * 16, i * 40 + ring * 20, 0));
                }
            Shape.Ball(top, gold, new Vector3(0, .06f, 0), new Vector3(.8f, .3f, .8f));
        }

        void Mushroom()
        {
            Material red = Shape.Mat(Shape.Hex("#E2453C"), .5f), white = Shape.Mat(Shape.Hex("#FFF6E6"), .3f);
            Shape.Add(transform, MeshKit.Lathe(new[] { new Vector2(.62f, 0), new Vector2(.42f, .5f), new Vector2(.48f, .95f) }, 20, true), white, new Vector3(0, -.95f, 0), Vector3.one);
            Shape.Add(top, MeshKit.Lathe(new[] { new Vector2(0, -.26f), new Vector2(1.25f, -.3f), new Vector2(1.55f, -.16f), new Vector2(1.35f, .12f), new Vector2(.8f, .36f), new Vector2(0, .44f) }, 28, true), red, Vector3.zero, Vector3.one);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51.4f, r = i % 2 == 0 ? 1.05f : .55f;
                Shape.Ball(top, white, Quaternion.Euler(0, a, 0) * new Vector3(0, i % 2 == 0 ? .24f : .39f, r), new Vector3(.4f, .13f, .4f), new Vector3(i % 2 == 0 ? 22 : 8, a, 0));
            }
            Shape.Eyes(transform, new Vector3(0, -.5f, -.44f), .3f, .22f);
            var eyes = Shape.Group(transform, "Yeux"); eyes.localRotation = Quaternion.Euler(0, 180, 0);
            Shape.Eyes(eyes, new Vector3(0, -.5f, .42f), .3f, .24f);
        }

        void Drum()
        {
            Material red = Shape.Mat(Shape.Hex("#C8433A"), .3f), skin = Shape.Mat(Shape.Hex("#FFEFD0"), .4f), gold = Shape.Mat(Shape.Hex("#FFC93C"), .7f, .5f);
            Shape.Add(transform, MeshKit.Cylinder, red, new Vector3(0, -1.1f, 0), new Vector3(2.7f, 1.05f, 2.7f));
            foreach (float y in new[] { -1.12f, -.14f }) Shape.Add(transform, MeshKit.Torus, gold, new Vector3(0, y + .04f, 0), new Vector3(2.72f, 2.72f, 1.3f), new Vector3(90, 0, 0));
            for (int i = 0; i < 12; i++)
            {
                Vector3 P(float a, float y) => Quaternion.Euler(0, a, 0) * new Vector3(0, y, 1.37f);
                Shape.Rod(transform, gold, P(i * 30, -1.05f), P(i * 30 + (i % 2 == 0 ? 30 : -30), -.15f), .07f);
            }
            Shape.Add(top, MeshKit.Cylinder, skin, new Vector3(0, -.12f, 0), new Vector3(2.6f, .14f, 2.6f));
        }

        void Update()
        {
            squashSpeed += (-squash * 260 - squashSpeed * 11) * Mathf.Min(Time.deltaTime, .033f);
            squash += squashSpeed * Mathf.Min(Time.deltaTime, .033f);
            top.localScale = new Vector3(1 + squash * .3f, 1 - squash, 1 + squash * .3f);
            top.localPosition = new Vector3(0, -squash * .35f + (look == Look.Lotus ? Mathf.Sin(Time.time * 1.6f + transform.position.x) * .06f : 0), 0);
            if (!Game.I || Game.I.Frozen || Time.time < readyAt) return;
            var h = Game.I.hero;
            var d = h.transform.position - transform.position;
            if (h.Busy || h.Velocity.y > 1 || Mathf.Abs(d.x) > radius || d.y > .45f || d.y < -1.3f) return;      // marcher dedans suffit
            readyAt = Time.time + .25f;
            squash = .55f; squashSpeed = 0;
            h.Launch(power);
            Game.I.Sound("boing");
            Fx.Burst(transform.position + Vector3.up * .2f, look == Look.Lotus ? new Color(1, .7f, .85f) : new Color(1, .85f, .5f), 14, 5, .4f, .6f, .5f);
        }
    }
}
