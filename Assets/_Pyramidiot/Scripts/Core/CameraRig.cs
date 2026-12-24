using UnityEngine;

namespace Pyramidiot
{
    /// <summary>
    /// Dans les salles, caméra de côté : elle suit le héros en douceur et regarde un peu devant lui.
    /// Dans le village et le labyrinthe, elle le suit de plus haut, comme dans un jeu d'aventure.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public float distance = 21, heightOffset = 2.9f, lookAhead = 2.6f, pitch = 7;
        public Camera Camera { get; private set; }

        Vector3 target, velocity;
        Vector3? focus;
        float focusDistance, focusPitch, currentPitch, pitchSpeed, currentDistance, distSpeed, ahead, shake, shakeTime, groundY;

        void Awake()
        {
            Camera = GetComponent<Camera>();
            currentDistance = distance;
        }

        static bool Above => Game.I && Game.I.Room && Game.I.FreeWalk;
        float Distance => Above ? Game.I.Room.walkDistance : distance;
        float Pitch => Above ? Game.I.Room.walkPitch : pitch;

        public void Focus(Vector3 point, float dist) => Focus(point, dist, Above ? 14 : pitch);
        public void Focus(Vector3 point, float dist, float tilt) { focus = point; focusDistance = dist; focusPitch = tilt; }
        public void Release() => focus = null;
        public void Shake(float power, float seconds = .3f) { shake = Mathf.Max(shake, power); shakeTime = Mathf.Max(shakeTime, seconds); }

        Vector3 Wanted()
        {
            if (focus.HasValue) return focus.Value;
            var h = Game.I.hero;
            if (Above)
            {
                var r = Game.I.Room;
                return new Vector3(Mathf.Clamp(h.transform.position.x, r.cameraX.x, r.cameraX.y), 1.2f, Mathf.Clamp(h.transform.position.z, r.cameraZ.x, r.cameraZ.y));
            }
            // la hauteur ne bouge pas à chaque petit saut
            if (h.Grounded || h.Swinging || h.transform.position.y < groundY - .5f || h.transform.position.y > groundY + 4.5f)
                groundY = Mathf.MoveTowards(groundY, h.transform.position.y, 14 * Time.deltaTime);
            ahead = Mathf.MoveTowards(ahead, h.Facing * lookAhead, 5 * Time.deltaTime);
            var limits = Game.I.Room ? Game.I.Room.cameraX : new Vector2(-9999, 9999);
            return new Vector3(Mathf.Clamp(h.transform.position.x + ahead, limits.x, limits.y), groundY + heightOffset, 0);
        }

        public void Snap()
        {
            groundY = Game.I.hero.transform.position.y;
            ahead = Game.I.hero.Facing * lookAhead;
            target = Wanted();
            velocity = Vector3.zero;
            currentDistance = focus.HasValue ? focusDistance : Distance;
            currentPitch = focus.HasValue ? focusPitch : Pitch;
            Apply();
        }

        void LateUpdate()
        {
            if (!Game.I || !Game.I.hero) return;
            target = Vector3.SmoothDamp(target, Wanted(), ref velocity, focus.HasValue ? .45f : .2f);
            currentDistance = Mathf.SmoothDamp(currentDistance, focus.HasValue ? focusDistance : Distance, ref distSpeed, .45f);
            currentPitch = Mathf.SmoothDamp(currentPitch, focus.HasValue ? focusPitch : Pitch, ref pitchSpeed, .45f);
            Apply();
        }

        void Apply()
        {
            var r = Quaternion.Euler(currentPitch, 0, 0);
            var p = target - r * Vector3.forward * currentDistance;
            if (shakeTime > 0)
            {
                shakeTime -= Time.deltaTime;
                p += (Vector3)Random.insideUnitCircle * shake;
                if (shakeTime <= 0) shake = 0;
            }
            transform.SetPositionAndRotation(p, r);
        }
    }
}
