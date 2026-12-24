using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Pyramidon
{
    /// <summary>Cible à toucher avec l'arc. Prévient quelque chose quand elle est touchée.</summary>
    public class ArrowTarget : MonoBehaviour
    {
        public static readonly List<ArrowTarget> All = new List<ArrowTarget>();
        public UnityEvent onHit = new UnityEvent();
        public bool Done { get; private set; }
        Transform disc;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => All.Clear();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            disc = Shape.Group(transform, "Disque");
            string[] c = { "#F7EBCF", "#D9402E", "#F7EBCF", "#D9402E", "#FFC93C" };
            for (int i = 0; i < 5; i++)
                Shape.Add(disc, MeshKit.Cylinder, Shape.Mat(Shape.Hex(c[i]), .35f, 0, i == 4 ? 1.5f : 0), new Vector3(0, 0, -.02f * i),
                    new Vector3(1.9f - i * .37f, .16f + i * .05f, 1.9f - i * .37f), new Vector3(-90, 0, 0));
            disc.localRotation = Quaternion.Euler(0, 28, 0);
        }

        public void Strike()
        {
            if (Done) return;
            Done = true;
            Game.I.Sound("cible");
            Fx.Burst(transform.position, new Color(1, .8f, .3f), 26, 7, .45f, .8f);
            Game.I.cam.Shake(.12f);
            StartCoroutine(Spin());
            onHit.Invoke();
        }

        IEnumerator Spin()
        {
            for (float t = 0; t < 1; t += Time.deltaTime / 1.1f)
            {
                float k = 1 - Mathf.Pow(1 - t, 3);
                disc.localRotation = Quaternion.Euler(0, 28 + k * 720, 0);
                disc.localScale = Vector3.one * (1 + Mathf.Sin(t * Mathf.PI) * .25f);
                yield return null;
            }
        }

        void Update()
        {
            if (Done || !Game.I || !disc) return;
            disc.localPosition = Vector3.up * Mathf.Sin(Time.time * 2) * .08f;
            var h = Game.I.hero;
            float dx = Mathf.Abs(transform.position.x - h.transform.position.x);
            if (Game.I.Has(Power.Bow) && dx < 14 && Mathf.Abs(transform.position.y - h.Chest.y) < 1.8f)
                Game.I.hud.Hint(this, transform.position + Vector3.up * 1.7f, Controls.BowKey, "arc");
        }
    }
}
