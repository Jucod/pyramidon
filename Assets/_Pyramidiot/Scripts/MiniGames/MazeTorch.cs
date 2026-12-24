using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Une torche éteinte au mur. Elle s'allume pour de bon quand le héros passe tout près.</summary>
    public class MazeTorch : MonoBehaviour
    {
        public float reach = 2.7f, intensity = 15, range = 11;
        public bool Lit { get; private set; }
        Light glow;
        float power, seed;

        void Start() => seed = transform.position.x * 1.7f + transform.position.z;

        void Update()
        {
            if (!Game.I || !Game.I.Playing) return;
            if (!Lit)
            {
                var d = Game.I.hero.Chest - transform.position; d.y = 0;
                if (d.magnitude < reach && !Physics.Linecast(Game.I.hero.Chest, transform.position + Vector3.back * .5f, ~0, QueryTriggerInteraction.Ignore)) Ignite();
                return;
            }
            power = Mathf.MoveTowards(power, 1, Time.deltaTime * 1.6f);
            glow.intensity = intensity * power * (.85f + Mathf.PerlinNoise(Time.time * 3.5f, seed) * .3f);
        }

        void Ignite()
        {
            Lit = true;
            Fx.Flame(transform, Vector3.zero, 1.25f);
            var g = Shape.Group(transform, "Lumiere", new Vector3(0, .8f, -1.1f));
            glow = g.gameObject.AddComponent<Light>();
            glow.type = LightType.Point; glow.color = new Color(1, .66f, .34f); glow.range = range; glow.intensity = 0; glow.shadows = LightShadows.None;
            Fx.Burst(transform.position, new Color(1, .7f, .3f), 24, 4, .4f, .7f, -.1f);
            Game.I.Sound("torche");
            Coin.Drop(transform.position + Vector3.back * .8f);
        }
    }
}
