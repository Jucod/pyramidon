using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Flamme de torche murale : particules et lumière qui vacille.</summary>
    public class WallTorch : MonoBehaviour
    {
        public float size = 1.1f, intensity = 8, range = 12;
        public Color color = new Color(1, .62f, .3f);
        Light glow;
        float seed;

        void Start()
        {
            seed = transform.position.x * 1.37f;
            Fx.Flame(transform, Vector3.zero, size);
            var g = Shape.Group(transform, "Lumiere", new Vector3(0, .5f, -1.3f));
            glow = g.gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = color;
            glow.range = range;
            glow.shadows = LightShadows.None;
        }

        void Update() => glow.intensity = intensity * (.8f + Mathf.PerlinNoise(Time.time * 3.5f, seed) * .4f);
    }
}
