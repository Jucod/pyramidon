using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Un coeur qui redonne un peu de vie.</summary>
    public class HeartPickup : MonoBehaviour
    {
        void Start()
        {
            var m = Shape.Mat(Shape.Hex("#F2385A"), .7f, 0, .8f);
            for (int s = -1; s <= 1; s += 2) Shape.Ball(transform, m, new Vector3(s * .17f, .12f, 0), new Vector3(.44f, .44f, .34f));
            Shape.Add(transform, MeshKit.Cone, m, new Vector3(0, .1f, 0), new Vector3(.68f, .55f, .34f), new Vector3(180, 0, 0));
        }

        void Update()
        {
            if (!Game.I) return;
            transform.localScale = Vector3.one * (1.1f + Mathf.Sin(Time.time * 5) * .1f);
            var h = Game.I.hero;
            if (h.Hearts >= h.maxHearts || Vector3.Distance(h.Chest, transform.position) > 1.4f) return;
            h.HealAll();
            Game.I.Sound("coeur");
            Fx.Burst(transform.position, new Color(1, .4f, .5f), 14, 4, .4f);
            Destroy(gameObject);
        }
    }
}
