using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>
    /// Base des bestioles : elles vont et viennent, repèrent le héros, le suivent un peu,
    /// et disparaissent dans un petit nuage. Jamais de sang, jamais de mort.
    /// </summary>
    public abstract class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> All = new List<Enemy>();

        [Tooltip("Distance parcourue de chaque côté du point de départ")]
        public float patrol = 3;
        public float speed = 1.8f, chaseSpeed = 3.2f, sight = 6;
        public int hearts = 1;
        public float radius = .7f, height = 1.2f;
        public bool canStomp = true;
        public int coins = 2;
        public Color tint = new Color(.8f, .6f, 1f);

        public bool Alive { get; protected set; } = true;
        public virtual Vector3 Center => transform.position + Vector3.up * height * .5f;

        protected Vector3 home;
        protected int dir = -1;
        protected float stunnedUntil, phase;
        protected Transform model;
        protected Vector3 push;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => All.Clear();

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        protected virtual void Start()
        {
            home = transform.position;
            phase = Random.value * 10;
            model = Shape.Group(transform, "Modele");
            Build();
        }

        protected abstract void Build();
        protected abstract void Animate(float moving, float dt);

        protected virtual void Update()
        {
            if (!Alive) return;
            float dt = Mathf.Min(Time.deltaTime, .033f), moved = 0;
            var hero = Game.I.hero;
            if (!Game.I.Frozen)
            {
                if (Time.time > stunnedUntil) moved = Move(hero, dt);
                transform.position += push * dt;
                push = Vector3.MoveTowards(push, Vector3.zero, 30 * dt);
                ClampToZone();
                if (Time.time > stunnedUntil && Touches(hero)) hero.Hurt(transform.position.x);
            }
            var look = Quaternion.Euler(0, dir > 0 ? 122 : 238, 0);
            model.localRotation = Quaternion.RotateTowards(model.localRotation, look, 500 * dt);
            Animate(moved, dt);
        }

        protected bool Sees(Hero hero)
        {
            var d = hero.transform.position - transform.position;
            return Mathf.Abs(d.x) < sight && Mathf.Abs(d.y) < 2.2f && Mathf.Abs(hero.transform.position.x - home.x) < patrol + 3;
        }

        protected virtual float Move(Hero hero, float dt)
        {
            float v = speed;
            if (Sees(hero) && !hero.Busy)
            {
                float dx = hero.transform.position.x - transform.position.x;
                if (Mathf.Abs(dx) > .2f) dir = dx > 0 ? 1 : -1;
                v = chaseSpeed;
            }
            else if (transform.position.x > home.x + patrol - .05f) dir = -1;
            else if (transform.position.x < home.x - patrol + .05f) dir = 1;
            transform.position += Vector3.right * dir * v * dt;
            return v;
        }

        void ClampToZone()
        {
            var p = transform.position;
            p.x = Mathf.Clamp(p.x, home.x - patrol, home.x + patrol);
            transform.position = p;
        }

        protected virtual bool Touches(Hero hero)
        {
            var d = hero.Chest - Center;
            return Mathf.Abs(d.x) < radius + .3f && Mathf.Abs(d.y) < height * .5f + .75f && hero.Velocity.y > -6;
        }

        public virtual void Hit(int damage, int fromDir, HitKind kind)
        {
            if (!Alive) return;
            hearts -= damage;
            push = Vector3.right * fromDir * 9;
            stunnedUntil = Time.time + .7f;
            Fx.Burst(Center, new Color(1, .85f, .4f), 8, 5, .4f, .35f, 0);
            if (hearts <= 0) StartCoroutine(Vanish(fromDir));
            else { Game.I.Sound("pouf", .6f); StartCoroutine(Flinch()); }
        }

        IEnumerator Flinch()
        {
            for (float t = 0; t < 1; t += Time.deltaTime / .25f)
            {
                float k = Mathf.Sin(t * Mathf.PI) * .35f;
                model.localScale = new Vector3(1 + k, 1 - k, 1 + k);
                yield return null;
            }
            model.localScale = Vector3.one;
        }

        protected virtual IEnumerator Vanish(int fromDir)
        {
            Alive = false;
            Game.I.Sound("cri", .7f);
            var from = transform.position;
            for (float t = 0; t < 1; t += Time.deltaTime / .38f)
            {
                transform.position = from + new Vector3(fromDir * t * 2.2f, Mathf.Sin(t * Mathf.PI) * 1.4f, 0);
                model.Rotate(0, 0, -fromDir * 900 * Time.deltaTime, Space.World);
                model.localScale = Vector3.one * (1 - t * .5f);
                yield return null;
            }
            Leave();
        }

        protected void Leave()
        {
            Game.I.Sound("pouf");
            Fx.Poof(Center, tint);
            for (int i = 0; i < coins; i++) Coin.Drop(Center);
            gameObject.SetActive(false);
        }
    }
}
