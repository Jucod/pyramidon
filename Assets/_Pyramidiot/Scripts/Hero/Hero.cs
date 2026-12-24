using System.Collections;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>
    /// Le petit explorateur : course, saut, lasso, lianes, chutes et coeurs.
    /// Tous les réglages sont indulgents : on peut sauter un peu trop tard ou un peu trop tôt,
    /// et une chute ramène simplement au dernier sol sûr.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Hero : MonoBehaviour
    {
        [Header("Course")]
        public float runSpeed = 7.2f;
        public float acceleration = 62, airAcceleration = 42;
        [Header("Saut")]
        public float jumpHeight = 3.4f;
        public float gravity = 34;
        public float coyoteTime = .14f, jumpBuffer = .17f;
        [Header("Vie")]
        public int maxHearts = 5;
        public HeroVisual visual;

        public int Hearts { get; private set; }
        public int Facing { get; private set; } = 1;
        /// <summary>Vers où il regarde : à droite ou à gauche dans les salles, partout dans le village.</summary>
        public Vector3 Heading { get; private set; } = Vector3.right;
        /// <summary>Vitesse au sol, en mètres par seconde.</summary>
        public float Speed => new Vector2(velocity.x, velocity.z).magnitude;
        public bool Grounded { get; private set; }
        public Vector3 Velocity => velocity;
        public bool Swinging { get; private set; }
        public bool Busy => Swinging || rescuing;
        public bool Climbing => climb;
        public Climbable Vine => climb;
        public Vector3 Chest => transform.position + Vector3.up * 1.1f;
        /// <summary>De 0 (il vient de parer un coup) à 1 (le bouclier est prêt).</summary>
        public float Shield => Mathf.Clamp01(1 - (shieldReadyAt - Time.time) / ShieldRest);

        CharacterController body;
        Vector3 velocity, safeSpot, lastPlatformPos;
        MovingPlatform platform;
        const float ShieldRest = 6;
        float shieldReadyAt, lastGrounded = -9, lastJumpPress = -9, invulnerableUntil, safeTimer, knockUntil, stepDistance;
        int wingBeats;                                            // coups d'aile déjà donnés pendant ce saut
        bool launched, rescuing, wasGrounded, jumping;
        Climbable climb;
        float climbAgainAt;
        Vector3? goal;
        static bool Strolling => Game.I.FreeWalk;
        /// <summary>Près de quelqu'un à qui parler, la barre d'espace ne fait pas sauter.</summary>
        [HideInInspector] public float talkUntil;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            Hearts = maxHearts;
        }

        public void Teleport(Vector3 p)
        {
            StopAllCoroutines();
            goal = null;
            Swinging = rescuing = launched = false;
            body.enabled = false;
            if (!Strolling) p.z = 0;
            transform.position = safeSpot = p;
            body.enabled = true;
            velocity = Vector3.zero;
            platform = null; climb = null;
            invulnerableUntil = shieldReadyAt = 0;
            Facing = 1; Heading = Strolling ? Vector3.back : Vector3.right;
            visual.ResetPose();
        }

        public void SetMaxHearts(int n) { maxHearts = n; Hearts = n; Game.I.hud.Refresh(); }
        public void HealAll() { Hearts = maxHearts; Game.I.hud.Refresh(); }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .033f);
            if (Swinging || rescuing) return;

            if (Strolling) { Stroll(dt); return; }
            bool free = !Game.I.Frozen;
            float wish = goal.HasValue ? Mathf.Clamp((goal.Value.x - transform.position.x) * 1.5f, -.7f, .7f) : free && Time.time > knockUntil ? Controls.Move : 0;
            if (free && Controls.Jump && !(Controls.Hop && Time.time < talkUntil)) lastJumpPress = Time.time;

            FollowPlatform();
            if (climb) { Climb(dt, free, wish); return; }
            var vine = free && Time.time > climbAgainAt && Time.time > knockUntil ? Climbable.At(transform.position) : null;
            // on s'accroche avec la flèche du haut, ou en sautant contre la liane
            if (vine && (Controls.Climb > .5f || !Grounded && wish * vine.side > .5f)) { Grab(vine); return; }

            // --- horizontal
            if (!launched && Time.time > knockUntil)
                velocity.x = Mathf.MoveTowards(velocity.x, wish * runSpeed, (Grounded ? acceleration : airAcceleration) * dt);
            if (Mathf.Abs(wish) > .1f) Facing = wish > 0 ? 1 : -1;
            Heading = Vector3.right * Facing;

            // --- saut
            if (Time.time - lastJumpPress < jumpBuffer)
            {
                if (Time.time - lastGrounded < coyoteTime) DoJump(false);
                else if (wingBeats < Game.I.Level(Power.Wings) && !Grounded && !launched) DoJump(true);
            }
            if (jumping && !Controls.JumpHeld && velocity.y > 5 && !launched && free) velocity.y = Mathf.MoveTowards(velocity.y, 5, 70 * dt);

            // --- gravité, un peu plus forte en descendant pour un saut net
            float g = gravity * (velocity.y < 0 && !launched ? 1.25f : 1);
            velocity.y = Mathf.Max(velocity.y - g * dt, -24);
            if (Grounded && velocity.y < 0) velocity.y = -4;

            var move = velocity * dt;
            move.z = -transform.position.z;
            var flags = body.Move(move);
            if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0) velocity.y = 0;
            if ((flags & CollisionFlags.Sides) != 0 && launched) launched = false;

            Grounded = body.isGrounded && velocity.y <= 0;
            if (Grounded)
            {
                lastGrounded = Time.time;
                launched = jumping = false; wingBeats = 0;
                if (!wasGrounded) Land();
                FindPlatform();
                RememberSafeSpot(dt);
                Footsteps(Mathf.Abs(velocity.x) * dt);
            }
            else platform = null;
            wasGrounded = Grounded;

            if (transform.position.y < Mathf.Max(Game.I.Room ? Game.I.Room.voidY : -99, safeSpot.y - 9)) FellInVoid();
            visual.Tick(this, dt);
        }

        void DoJump(bool wings)
        {
            lastJumpPress = -9; lastGrounded = -9;
            Grounded = false; jumping = true; platform = null;
            velocity.y = Mathf.Sqrt(2 * gravity * jumpHeight * (wings ? .85f : 1));
            if (wings) { wingBeats++; visual.FlapWings(); }
            Game.I.Sound(wings ? "saut2" : "saut");
            visual.Squash(-.18f);
            Fx.Dust(transform.position, wings ? 0 : 5);
        }

        void Land()
        {
            Game.I.Sound("atterrit", .6f);
            Fx.Dust(transform.position);
            visual.Squash(.22f);
        }

        void Footsteps(float d)
        {
            stepDistance += d;
            if (stepDistance < 2.1f) return;
            stepDistance = 0;
            Game.I.Sound("pas" + Random.Range(1, 4), .5f);
        }

        /// <summary>Un grand rebond, plus haut que tous les sauts (lotus, champignon, tambour).</summary>
        public void Launch(float metres)
        {
            velocity.y = Mathf.Sqrt(2 * gravity * metres);
            Grounded = wasGrounded = false; platform = null;
            jumping = launched = false; wingBeats = 0;
            lastGrounded = lastJumpPress = -9;
            visual.Squash(-.3f);
        }

        public void Face(int side) { Facing = side; Heading = Vector3.right * side; }

        /// <summary>Marche tout seul jusqu'à un endroit, pendant une scène.</summary>
        public IEnumerator WalkTo(Vector3 place)
        {
            goal = place;
            for (float t = 0; t < 2.2f && (Mathf.Abs(place.x - transform.position.x) > .15f || Strolling && Mathf.Abs(place.z - transform.position.z) > .15f); t += Time.deltaTime) yield return null;
            goal = null;
        }

        /// <summary>Se tourne vers quelqu'un (village).</summary>
        public void LookAt(Vector3 p)
        {
            p -= transform.position; p.y = 0;
            if (p.sqrMagnitude > .01f) Heading = p.normalized;
        }

        // ---------------------------------------------------------- la promenade dans le village
        void Stroll(float dt)
        {
            bool free = !Game.I.Frozen;
            var wish = Vector3.zero;
            if (goal.HasValue) { wish = goal.Value - transform.position; wish.y = 0; wish = Vector3.ClampMagnitude(wish * 1.5f, .7f); }
            else if (free) wish = Vector3.ClampMagnitude(new Vector3(Controls.Move, 0, Controls.Climb), 1);
            var flat = Vector3.MoveTowards(new Vector3(velocity.x, 0, velocity.z), wish * runSpeed, acceleration * dt);
            if (wish.magnitude > .1f) Heading = wish.normalized;
            if (free && Controls.Hop && Time.time > talkUntil && (Grounded || wingBeats < Game.I.Level(Power.Wings)))
            {
                velocity.y = Mathf.Sqrt(2 * gravity * jumpHeight * .6f);
                if (!Grounded) { wingBeats++; visual.FlapWings(); }
                Grounded = false;
                Game.I.Sound(wingBeats > 0 ? "saut2" : "saut");
                visual.Squash(-.18f);
            }
            velocity = new Vector3(flat.x, Mathf.Max(velocity.y - gravity * dt, -24), flat.z);
            if (Grounded && velocity.y < 0) velocity.y = -4;
            body.Move(velocity * dt);
            Grounded = body.isGrounded && velocity.y <= 0;
            if (Grounded)
            {
                wingBeats = 0;
                if (!wasGrounded) Land();
                Footsteps(flat.magnitude * dt);
            }
            wasGrounded = Grounded;
            if (transform.position.y < -6) Teleport(Game.I.Room.spawn);
            visual.Tick(this, dt);
        }

        /// <summary>Rattrapé par la grosse boule : tout plat, puis on repart au dernier point de reprise. Sans perdre de cœur.</summary>
        public void Caught()
        {
            if (rescuing) return;
            rescuing = true; climb = null;
            StartCoroutine(Flattened());
        }

        IEnumerator Flattened()
        {
            Fx.Poof(Chest, new Color(1, .85f, .4f));
            Game.I.cam.Shake(.3f, .4f);
            for (float t = 0; t < .7f; t += Time.deltaTime) { visual.Squash(.72f); yield return null; }
            yield return Game.I.screen.Fade(1, .3f);
            StartCoroutine(BackTo(Game.I.Room.checkpoint, "boule_oups"));
        }

        // ---------------------------------------------------------- lianes et échelles
        void Grab(Climbable c)
        {
            climb = c;
            Grounded = wasGrounded = launched = jumping = false; wingBeats = 0;
            platform = null; velocity = Vector3.zero;
            lastJumpPress = lastGrounded = -9;
            Facing = c.side;
            Game.I.Sound("accroche", .5f);
        }

        void Climb(float dt, bool free, float wish)
        {
            float up = free ? Controls.Climb : 0;
            if (Mathf.Abs(up) < .3f) up = wish * climb.side > .5f ? 1 : 0;        // pousser vers la paroi fait monter aussi
            if (free && Controls.Hop)
            {
                // saut en arrière, loin de la paroi
                int away = -climb.side;
                climb = null; climbAgainAt = Time.time + .35f;
                Facing = away; Heading = Vector3.right * away;
                velocity = new Vector3(away * 6.5f, Mathf.Sqrt(2 * gravity * 2.2f), 0);
                jumping = true;
                Game.I.Sound("saut");
                return;
            }
            var p = transform.position;
            float x = Mathf.MoveTowards(p.x, climb.transform.position.x, 6 * dt);
            body.Move(new Vector3(x - p.x, up * 5 * dt, -p.z));
            float y = transform.position.y;
            Footsteps(Mathf.Abs(y - p.y) * 1.6f);
            visual.ClimbPose(climb.side, Mathf.Abs(y - p.y), dt);
            if (y >= climb.Top && up > 0)
            {
                // arrivé en haut : petit bond du bon côté
                int side = climb.side;
                climb = null; climbAgainAt = Time.time + .5f;
                velocity = new Vector3(side * 4.2f, Mathf.Sqrt(2 * gravity * 1.5f), 0);
                launched = true;
                Game.I.Sound("saut");
            }
            else if (y < climb.transform.position.y + .05f && up < 0) { climb = null; climbAgainAt = Time.time + .4f; }
        }

        // ---------------------------------------------------------- plateformes mobiles
        void FindPlatform()
        {
            platform = null;
            if (Physics.SphereCast(transform.position + Vector3.up * .6f, .3f, Vector3.down, out var hit, .8f, ~0, QueryTriggerInteraction.Ignore))
                platform = hit.collider.GetComponentInParent<MovingPlatform>();
            if (platform) lastPlatformPos = platform.transform.position;
        }

        void FollowPlatform()
        {
            if (!platform) return;
            var d = platform.transform.position - lastPlatformPos;
            lastPlatformPos = platform.transform.position;
            if (d.sqrMagnitude > 0) body.Move(d);
        }

        void RememberSafeSpot(float dt)
        {
            safeTimer -= dt;
            if (safeTimer > 0 || platform) return;
            safeTimer = .2f;
            // il faut du sol des deux côtés : on ne revient jamais au bord d'un trou
            var p = transform.position + Vector3.up * .5f;
            foreach (float x in new[] { -1.3f, 1.3f })
                if (!Physics.Raycast(p + Vector3.right * x, Vector3.down, out var h, 1.2f, ~0, QueryTriggerInteraction.Ignore)
                    || h.collider.GetComponentInParent<MovingPlatform>() || h.collider.GetComponent<CrumblingSlab>()) return;
            safeSpot = transform.position;
        }

        // ---------------------------------------------------------- lasso
        public bool TryLasso()
        {
            var ring = LassoRing.Best(this);
            if (!ring) { visual.LassoMiss(); return false; }
            StartCoroutine(Swing(ring));
            return true;
        }

        IEnumerator Swing(LassoRing ring)
        {
            Swinging = true; launched = false; platform = null;
            velocity = Vector3.zero;
            int dir = ring.transform.position.x >= transform.position.x ? 1 : -1;
            Facing = dir;
            Game.I.Sound("lasso");
            var hand = Vector3.up * 1.9f;
            for (float t = 0; t < 1; t += Time.deltaTime / .16f)
            {
                visual.Rope(transform.position + hand, Vector3.Lerp(transform.position + hand, ring.Hook, t));
                visual.SwingPose(this, 0);
                yield return null;
            }
            Game.I.Sound("accroche");
            ring.Ping();

            // On monte d'abord sous l'anneau, puis on se balance comme une pendule.
            Vector3 pivot = ring.Hook, start = transform.position;
            float len = Mathf.Clamp(Vector3.Distance(start + hand, pivot), 3.2f, 5.2f);
            float a0 = Mathf.Clamp(Mathf.Atan2(pivot.x - start.x, pivot.y - start.y - hand.y), -1.05f, 1.05f);
            if (Mathf.Abs(a0) < .5f) a0 = .5f * dir;
            body.enabled = false;
            for (float t = 0; t < 1; t += Time.deltaTime / .95f)
            {
                float a = -a0 * Mathf.Cos(t * Mathf.PI) * (t < .5f ? 1 : .92f);
                var target = pivot + new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0) * len - hand;
                transform.position = Vector3.Lerp(start, target, Mathf.SmoothStep(0, 1, t * 3.2f));
                visual.Rope(transform.position + hand, pivot);
                visual.SwingPose(this, a);
                yield return null;
            }
            var p = transform.position; p.z = 0;
            transform.position = p;
            body.enabled = true;
            visual.Rope(Vector3.zero, Vector3.zero);
            Swinging = false; Grounded = wasGrounded = false; launched = true; jumping = false; wingBeats = 0;
            velocity = Ballistic(p, ring.Landing(dir), gravity);
            Game.I.Sound("saut2");
        }

        /// <summary>Vitesse de départ pour atterrir exactement sur la cible.</summary>
        static Vector3 Ballistic(Vector3 from, Vector3 to, float g)
        {
            float top = Mathf.Max(from.y, to.y) + 1.3f;
            float up = Mathf.Sqrt(2 * g * (top - from.y));
            float time = up / g + Mathf.Sqrt(2 * (top - to.y) / g);
            return new Vector3((to.x - from.x) / time, up, 0);
        }

        // ---------------------------------------------------------- bobos
        public void Hurt(float fromX)
        {
            if (Time.time < invulnerableUntil || Busy || Game.I.Frozen) return;
            int dir = transform.position.x >= fromX ? 1 : -1;
            if (Game.I.Has(Power.Shield) && Shield >= 1)
            {
                // le bouclier pare un coup tout seul, puis se repose un petit moment
                shieldReadyAt = Time.time + ShieldRest;
                invulnerableUntil = Time.time + 1.4f;
                velocity.x = dir * 5; knockUntil = Time.time + .15f;
                Game.I.Sound("accroche");
                visual.ShieldBlock(fromX);
                return;
            }
            Hearts--;
            invulnerableUntil = Time.time + 1.8f;
            velocity = new Vector3(dir * 7, 9, 0);
            knockUntil = Time.time + .3f;
            launched = false; Grounded = false; climb = null; climbAgainAt = Time.time + .5f;
            Game.I.Sound("touche");
            Game.I.cam.Shake(.25f);
            visual.Hurt(1.8f);
            Game.I.hud.Refresh();
            if (Hearts <= 0) StartCoroutine(OutOfHearts());
        }

        /// <summary>Petit rebond après avoir sauté sur une bestiole.</summary>
        public void Bounce()
        {
            velocity.y = Mathf.Sqrt(2 * gravity * 2.2f);
            wingBeats = 0; Grounded = false; jumping = false;
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + .25f);
        }

        IEnumerator OutOfHearts()
        {
            rescuing = true;
            yield return Game.I.screen.Fade(1, .35f);
            var spot = Game.I.Room.checkpoint;
            StartCoroutine(BackTo(spot, "coeurs"));
        }

        public void FellInVoid()
        {
            if (rescuing) return;
            rescuing = true;
            StartCoroutine(Fall());
        }

        IEnumerator Fall()
        {
            yield return Game.I.screen.Fade(1, .22f);
            StartCoroutine(BackTo(safeSpot, "vide"));
        }

        IEnumerator BackTo(Vector3 spot, string scene)
        {
            body.enabled = false;
            transform.position = spot;
            body.enabled = true;
            velocity = Vector3.zero; climb = null;
            if (Hearts <= 0) HealAll();
            invulnerableUntil = Time.time + 2;
            visual.ResetPose();
            Game.I.cam.Snap();
            yield return Game.I.screen.Fade(0, .3f);
            rescuing = false;
            Game.I.QuickLine(scene);
        }
    }
}
