using System.Collections;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Lourde porte de pierre qui se lève quand l'énigme est résolue.</summary>
    public class Gate : MonoBehaviour
    {
        public float rise = 5.2f;
        public bool Open { get; private set; }

        public void OpenUp()
        {
            if (Open) return;
            Open = true;
            StartCoroutine(Rise());
        }

        IEnumerator Rise()
        {
            Game.I.Sound("porte");
            Game.I.cam.Shake(.18f, 1.2f);
            var from = transform.position;
            for (float t = 0; t < 1; t += Time.deltaTime / 1.6f)
            {
                transform.position = from + new Vector3(Mathf.Sin(t * 90) * .03f, rise * Mathf.SmoothStep(0, 1, t), 0);
                if (Random.value < .25f) Fx.Dust(from + new Vector3(Random.Range(-.6f, .6f), Random.Range(0, .3f), Random.Range(-1.5f, 1.5f)), 2);
                yield return null;
            }
            transform.position = from + Vector3.up * rise;
        }
    }
}
