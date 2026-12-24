using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Plateforme qui va et vient entre son point de départ et « travel ».</summary>
    [DefaultExecutionOrder(-50)]
    public class MovingPlatform : MonoBehaviour
    {
        public Vector3 travel = new Vector3(6, 0, 0);
        public float seconds = 3.5f, offset;
        [Tooltip("Si coché, la plateforme attend un signal, puis fait un seul trajet.")]
        public bool waitForSignal;
        Vector3 home;
        float time, trip;
        bool moving;

        void Start() => home = transform.position;

        public void Signal()
        {
            if (moving) return;
            moving = true;
            Game.I.Sound("porte");
        }

        void Update()
        {
            if (waitForSignal)
            {
                if (!moving || trip >= 1) return;
                trip = Mathf.Min(1, trip + Time.deltaTime / seconds);
                transform.position = home + travel * Mathf.SmoothStep(0, 1, trip);
                return;
            }
            if (Game.I && Game.I.Frozen) return;
            time += Time.deltaTime;
            float k = Mathf.PingPong(time / seconds + offset, 1);
            transform.position = home + travel * Mathf.SmoothStep(0, 1, k);
        }
    }
}
