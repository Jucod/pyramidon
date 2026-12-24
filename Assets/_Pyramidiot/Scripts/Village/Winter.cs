using UnityEngine;

namespace Pyramidiot
{
    /// <summary>En décembre et en janvier, il neige doucement sur le village.</summary>
    public class Winter : MonoBehaviour
    {
        ParticleSystem flakes;
        void Start() { int m = System.DateTime.Now.Month; if (m == 12 || m == 1) flakes = Fx.Snow(transform); }
        void Update() { if (flakes && Game.I) flakes.transform.position = Game.I.cam.transform.position + new Vector3(0, 7, 17); }
    }
}
