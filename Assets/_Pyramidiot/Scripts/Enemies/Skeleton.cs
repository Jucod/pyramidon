using System.Collections;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>
    /// Squelette maladroit. Il prévient toujours avant de frapper. La torche l'arrête,
    /// l'épée et l'arc le font s'écrouler en petit tas d'os.
    /// </summary>
    public class Skeleton : Enemy
    {
        public GameObject prefab, weapon;
        Animator anim;
        string state;
        float nextAttack;
        bool attacking;
        Transform bang;

        void Reset() { hearts = 3; speed = 1.4f; chaseSpeed = 2.4f; sight = 7; radius = .6f; height = 2.1f; canStomp = false; coins = 4; }

        protected override void Build()
        {
            tint = new Color(.95f, .92f, .8f);
            var g = Instantiate(prefab, model, false);
            anim = g.GetComponentInChildren<Animator>();
            foreach (var t in g.GetComponentsInChildren<Transform>())
                if (t.name == "handslot.r" && weapon) Instantiate(weapon, t, false);
            bang = Shape.Group(transform, "Attention", new Vector3(0, 2.75f, 0));
            var m = Shape.Mat(Shape.Hex("#FFC93C"), .4f, 0, 2);
            Shape.Rod(bang, m, new Vector3(0, .22f, 0), new Vector3(0, .72f, 0), .17f);
            Shape.Ball(bang, m, new Vector3(0, .06f, 0), .19f);
            bang.gameObject.SetActive(false);
        }

        void Play(string s, float fade = .15f)
        {
            if (state == s) return;
            state = s;
            anim.CrossFadeInFixedTime(s, fade, 0);
        }

        protected override float Move(Hero hero, float dt)
        {
            if (attacking) return 0;
            float dx = hero.transform.position.x - transform.position.x;
            if (Sees(hero) && Mathf.Abs(dx) < 2.1f && !hero.Busy)
            {
                dir = dx > 0 ? 1 : -1;
                if (Time.time > nextAttack) StartCoroutine(Attack(hero));
                return 0;
            }
            return base.Move(hero, dt);
        }

        IEnumerator Attack(Hero hero)
        {
            attacking = true;
            Play("Taunt");
            bang.gameObject.SetActive(true);
            Game.I.Sound("os", .6f);
            yield return Wait(.85f);
            bang.gameObject.SetActive(false);
            if (Alive && Time.time > stunnedUntil)
            {
                Play("1H_Melee_Attack_Chop", .06f);
                yield return Wait(.38f);
                Game.I.Sound("epee", .5f);
                var d = hero.transform.position - transform.position;
                if (Alive && Time.time > stunnedUntil && d.x * dir > -.4f && Mathf.Abs(d.x) < 2.4f && Mathf.Abs(d.y) < 1.4f) hero.Hurt(transform.position.x);
                yield return Wait(.6f);
            }
            attacking = false;
            nextAttack = Time.time + 1.3f;
        }

        // Le temps s'arrête pour lui aussi pendant les énigmes.
        IEnumerator Wait(float s)
        {
            for (float t = 0; t < s; t += Time.deltaTime)
            {
                while (Game.I.Frozen) yield return null;
                yield return null;
            }
        }

        // Son corps ne fait pas mal : seul son coup annoncé compte.
        protected override bool Touches(Hero hero) => false;

        protected override void Animate(float moving, float dt)
        {
            if (attacking) return;
            if (Time.time < stunnedUntil) Play("Hit_A", .05f);
            else if (moving > 2) Play("Running_C");
            else if (moving > .1f) Play("Walking_D_Skeletons");
            else Play("Idle_Combat");
        }

        public override void Hit(int damage, int fromDir, HitKind kind)
        {
            bang.gameObject.SetActive(false);
            Game.I.Sound("os");
            if (kind == HitKind.Torch)
            {
                if (hearts <= 1) damage = 0;            // il faut l'épée pour l'écrouler
                stunnedUntil = Time.time + 1.2f;
            }
            base.Hit(damage, fromDir, kind);
            if (kind == HitKind.Torch) stunnedUntil = Time.time + 1.2f;
        }

        protected override IEnumerator Vanish(int fromDir)
        {
            Alive = false;
            state = null;
            Play("Death_C_Skeletons", .05f);
            yield return new WaitForSeconds(1.15f);
            Leave();
        }
    }
}
