using System.Collections;
using UnityEngine;

namespace Pyramidiot
{
    public enum HitKind { Torch, Sword, Arrow, Stomp }

    /// <summary>Boutons d'action : A pour la torche ou l'épée, Z pour le lasso, E pour l'arc.</summary>
    [RequireComponent(typeof(Hero))]
    public class HeroCombat : MonoBehaviour
    {
        public float swingReach = 2.5f, swingPause = .36f, bowPause = .55f;
        Hero hero;
        float nextSwing, nextShot;

        void Awake() => hero = GetComponent<Hero>();

        void Update()
        {
            if (Game.I.Frozen || hero.Busy) return;
            if (Controls.Lasso && Game.I.Has(Power.Lasso)) { if (Game.I.FreeWalk) hero.visual.LassoMiss(); else hero.TryLasso(); }
            else if (Controls.Attack && Time.time > nextSwing) StartCoroutine(Swing());
            else if (Controls.Bow && Game.I.Has(Power.Bow) && Time.time > nextShot) StartCoroutine(Shoot());
            if (!Game.I.FreeWalk) Stomp();
        }

        IEnumerator Swing()
        {
            nextSwing = Time.time + swingPause;
            int level = Game.I.Level(Power.Sword);
            bool sword = level > 0;
            hero.visual.PlayUpper(sword ? "1H_Melee_Attack_Slice_Diagonal" : "1H_Melee_Attack_Chop");
            Game.I.Sound(sword ? "epee" : "torche");
            yield return new WaitForSeconds(.1f);
            var at = hero.Chest + hero.Heading * 1.3f;
            Fx.Burst(at, level == 1 ? new Color(.75f, .9f, 1f) : level == 3 ? new Color(1, .88f, .35f) : new Color(1, .55f, .15f), sword ? 8 + level * 5 : 10, 5, .4f, .35f, 0);
            foreach (var e in Enemy.All.ToArray())
            {
                if (!e || !e.Alive) continue;
                var d = e.Center - hero.Chest;
                // généreux : ça touche aussi ce qui est collé dans le dos
                if (d.x * hero.Facing > -.9f && Mathf.Abs(d.x) < swingReach + e.radius && Mathf.Abs(d.y) < 1.9f)
                    e.Hit(1 + level, hero.Facing, sword ? HitKind.Sword : HitKind.Torch);
            }
            foreach (var b in Breakable.All.ToArray())
                if (b && Mathf.Abs(b.Center.x - at.x) < 1.7f && Mathf.Abs(b.Center.y - at.y) < 1.8f && (!Game.I.FreeWalk || Mathf.Abs(b.Center.z - at.z) < 1.7f)) b.Break();
        }

        IEnumerator Shoot()
        {
            nextShot = Time.time + bowPause;
            hero.visual.ShowBow();
            hero.visual.PlayUpper("1H_Ranged_Shoot");
            yield return new WaitForSeconds(.12f);
            Game.I.Sound("arc");
            Arrow.Fire(hero.Chest + hero.Heading * .9f + Vector3.up * .1f, hero.Heading);
        }

        void Stomp()
        {
            if (hero.Grounded || hero.Velocity.y > -2) return;
            var feet = transform.position;
            foreach (var e in Enemy.All)
            {
                if (!e || !e.Alive || !e.canStomp) continue;
                float dy = feet.y - e.transform.position.y;
                if (Mathf.Abs(feet.x - e.Center.x) < e.radius + .55f && dy > e.height * .45f && dy < e.height + .5f)
                {
                    e.Hit(1, hero.Facing, HitKind.Stomp);
                    hero.Bounce();
                    return;
                }
            }
        }
    }
}
