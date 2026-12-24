using System.Collections.Generic;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Vase ou caisse à casser. Il cache des pièces.</summary>
    public class Breakable : MonoBehaviour
    {
        public static readonly List<Breakable> All = new List<Breakable>();
        public int coins = 2;
        [Tooltip("Le bruit quand il casse, et la couleur des morceaux")]
        public string sound = "os";
        public Color bits = new Color(.85f, .5f, .28f, .9f);
        public Vector3 Center => transform.position + Vector3.up * .7f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => All.Clear();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            if (transform.childCount > 0) return;
            var clay = Shape.Mat(Shape.Hex("#C8743C"), .35f);
            var jar = MeshKit.Lathe(new[] { new Vector2(0, 0), new Vector2(.28f, 0), new Vector2(.52f, .4f), new Vector2(.55f, .72f), new Vector2(.36f, 1.08f), new Vector2(.24f, 1.2f), new Vector2(.34f, 1.36f), new Vector2(.24f, 1.36f), new Vector2(0, 1.2f) }, 24, true);
            Shape.Add(transform, jar, clay, Vector3.zero, Vector3.one);
            var band = MeshKit.Lathe(new[] { new Vector2(.555f, .56f), new Vector2(.57f, .64f), new Vector2(.555f, .74f) }, 24, true);
            Shape.Add(transform, band, Shape.Mat(Shape.Hex("#1F6F8B")), Vector3.zero, Vector3.one);
        }

        public void Break()
        {
            Game.I.Sound(sound);
            Fx.Burst(Center, bits, 16, 6, .4f, .7f, 1.4f, false);
            for (int i = 0; i < coins; i++) Coin.Drop(Center);
            Destroy(gameObject);
        }
    }
}
