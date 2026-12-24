using System.Linq;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>
    /// Un ami du château (Arthur, Olaf, Merlin, Robin). Il se repose assis par terre,
    /// se lève quand on arrive, et bouge les mains quand il parle.
    /// </summary>
    public class Guardian : Speaker
    {
        public string id = "arthur";
        public Animator anim;
        public float size = 2.2f;
        public bool resting = true;
        [Tooltip("Le geste qu'il fait en parlant")]
        public string gesture = "Interact";
        Transform head;
        string state;
        float busyUntil, nod;
        bool wasTalking;

        public override string Id => id;
        public override Vector3 Mouth => transform.position + Vector3.up * size * 2.15f;

        void Start()
        {
            head = GetComponentsInChildren<Transform>().First(t => t.name == "head");
            Play(resting ? "Sit_Floor_Idle" : "Idle", 0);
        }

        void Play(string s, float fade)
        {
            if (state == s) return;
            state = s;
            anim.CrossFadeInFixedTime(s, fade, 0);
        }

        public override void Wake()
        {
            if (!resting) return;
            resting = false;
            Play("Sit_Floor_StandUp", .1f);
            busyUntil = Time.time + 1.1f;
            Game.I.Sound("magie");
            Fx.Burst(transform.position + Vector3.up * size, new Color(1, .85f, .45f), 34, 8, .5f, 1.1f, 0);
        }

        void Update()
        {
            if (resting || Time.time < busyUntil) return;
            bool cheering = Game.I && Game.I.hero.visual.Cheering;
            if (cheering) Play("Cheer", .2f);
            else if (Talking && !wasTalking) { state = null; Play(gesture, .15f); busyUntil = Time.time + 1.15f; }
            else Play("Idle", .3f);
            wasTalking = Talking;
        }

        void LateUpdate()
        {
            // la tête suit la voix
            nod = Mathf.MoveTowards(nod, Talking ? 1 : 0, 5 * Time.deltaTime);
            if (head) head.localRotation *= Quaternion.Euler(Mathf.Sin(Time.time * 11) * 5 * nod, Mathf.Sin(Time.time * 3) * 5 * nod, 0);
        }
    }
}
