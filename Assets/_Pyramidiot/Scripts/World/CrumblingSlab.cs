using System.Collections;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Dalle fragile : elle tremble, tombe, puis revient toute seule un peu plus tard.</summary>
    [RequireComponent(typeof(StoneBlock))]
    public class CrumblingSlab : MonoBehaviour
    {
        public float patience = .85f, absence = 2.6f;
        Vector3 home;
        float half;
        bool busy;

        void Start() { home = transform.position; half = GetComponent<StoneBlock>().size.x * .5f; }
        void OnDisable() { if (busy) { busy = false; transform.position = home; transform.localScale = Vector3.one; GetComponent<Collider>().enabled = true; } }

        void Update()
        {
            if (busy || !Game.I || Game.I.Frozen) return;
            var h = Game.I.hero;
            var d = h.transform.position - home;
            if (h.Grounded && Mathf.Abs(d.x) < half + .4f && Mathf.Abs(d.y) < .3f) StartCoroutine(Fall());
        }

        IEnumerator Fall()
        {
            busy = true;
            Game.I.Sound("craque");
            for (float t = 0; t < patience; t += Time.deltaTime)
            {
                transform.position = home + new Vector3(Mathf.Sin(t * 70) * .05f, Mathf.Sin(t * 53) * .03f, 0);
                if (Random.value < .2f) Fx.Dust(home + new Vector3(Random.Range(-half, half), -.8f, Random.Range(-1.4f, 1)), 2);
                yield return null;
            }
            var c = GetComponent<Collider>();
            c.enabled = false;
            float v = 0;
            for (float t = 0; t < absence; t += Time.deltaTime)
            {
                v += 30 * Time.deltaTime;
                if (transform.position.y > home.y - 40) transform.position += Vector3.down * v * Time.deltaTime;
                yield return null;
            }
            transform.position = home;
            c.enabled = true;
            for (float t = 0; t < 1; t += Time.deltaTime / .35f) { transform.localScale = Vector3.one * Mathf.Max(.01f, UiKit.Pop(t)); yield return null; }
            transform.localScale = Vector3.one;
            busy = false;
        }
    }
}
