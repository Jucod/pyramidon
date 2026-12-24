using UnityEngine;

namespace Pyramidon
{
    /// <summary>Une touffe d'herbes hautes à couper d'un coup d'épée. Elle se couche quand on passe dedans.</summary>
    [RequireComponent(typeof(Breakable))]
    public class TallGrass : MonoBehaviour
    {
        Transform look;
        float lean, phase;

        void Awake()
        {
            var b = GetComponent<Breakable>();
            b.sound = "herbe"; b.bits = new Color(.45f, .8f, .35f, .9f);
            phase = transform.position.x * 1.7f + transform.position.z;
            look = Shape.Group(transform, "Touffe");
            string[] c = { "#58B84E", "#74CF5C", "#469E48" };
            for (int i = 0; i < 11; i++)
            {
                var q = Quaternion.Euler(0, i * 137, 0);
                float r = .13f * Mathf.Sqrt(i), h = 1.25f - r * .8f + i % 3 * .16f;
                Shape.Add(look, MeshKit.Cone, Shape.Mat(Shape.Hex(c[i % 3]), .2f), q * new Vector3(0, 0, r), new Vector3(.24f, h, .15f), (q * Quaternion.Euler(12 + r * 42, 0, 0)).eulerAngles);
            }
            Lighten.Weld(look);
        }

        void Update()
        {
            if (!Game.I) return;
            var d = transform.position - Game.I.hero.transform.position; d.y = 0;
            lean = Mathf.MoveTowards(lean, d.magnitude < 1.1f ? 1 : 0, 5 * Time.deltaTime);
            var side = d.sqrMagnitude > .001f ? Vector3.Cross(Vector3.up, d.normalized) : Vector3.right;
            look.localRotation = Quaternion.AngleAxis(lean * 42, side) * Quaternion.Euler(Mathf.Sin(Time.time * 1.6f + phase) * 4, 0, Mathf.Sin(Time.time * 1.3f + phase) * 4);
        }
    }
}
