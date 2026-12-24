using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Pyramidiot
{
    /// <summary>
    /// Le gros monstre d'une aventure : le roi des scorpions, ou le grand squelette si « prefab » est rempli.
    /// Il prévient, il fonce, puis il a la tête qui tourne : c'est là qu'il faut taper.
    /// Battu, il redevient tout petit et se sauve. Personne ne meurt.
    /// </summary>
    public class Boss : Scorpion
    {
        public string id = "scorpion", label = "Le roi scorpion";
        public GameObject prefab, weapon;
        public float scale = 2.4f, arena = 9;
        public int treasure = 25;
        public UnityEvent onBeaten = new UnityEvent();

        enum State { Asleep, Talking, Ready, Charging, Dizzy }
        State state;
        Animator anim;
        Transform body2, bang, stars;
        string clip;
        float timer;
        int full;
        bool Bones => prefab;
        public bool Dizzy => state == State.Dizzy;
        public bool Charging => state == State.Charging;
        public bool Fighting => Alive && state != State.Asleep;

        public Vector3 Mouth => transform.position + Vector3.up * (height + .6f);

        protected override void Start()
        {
            base.Start();
            full = hearts; patrol = arena;
            if (Game.I && Game.I.Done("monstre_" + id)) treasure = 6;       // déjà battu : un plus petit trésor
            Material yellow = Shape.Mat(Shape.Hex("#FFC93C"), .4f, 0, 2);
            bang = Shape.Group(transform, "Attention", new Vector3(0, height + 1.4f, 0));
            Shape.Rod(bang, yellow, new Vector3(0, .45f, 0), new Vector3(0, 1.4f, 0), .34f);
            Shape.Ball(bang, yellow, new Vector3(0, .1f, 0), .38f);
            stars = Shape.Group(transform, "Etoiles", new Vector3(0, height + .7f, 0));
            for (int i = 0; i < 5; i++) Shape.Add(stars, MeshKit.Gem, yellow, Quaternion.Euler(0, i * 72, 0) * new Vector3(0, 0, radius * .9f), Vector3.one * .5f);
            bang.gameObject.SetActive(false); stars.gameObject.SetActive(false);
        }

        protected override void Build()
        {
            // tout le modèle est agrandi d'un cran en dessous, pour garder les effets de « Enemy »
            body2 = Shape.Group(model, "Grand");
            if (Bones)
            {
                tint = new Color(.95f, .92f, .8f);
                var g = Instantiate(prefab, body2, false);
                anim = g.GetComponentInChildren<Animator>();
                foreach (var t in g.GetComponentsInChildren<Transform>()) if (t.name == "handslot.r" && weapon) Instantiate(weapon, t, false);
            }
            else
            {
                var root = model; model = body2;
                base.Build();
                model = root;
                var crown = Shape.Group(body2.GetChild(0), "Couronne", new Vector3(0, .34f, .22f));
                Dragon.KingCrown(crown, Shape.Mat(Shape.Hex("#FFC93C"), .8f, .75f), .24f);
            }
            body2.localScale = Vector3.one * scale;
        }

        void Play(string s, float fade = .15f)
        {
            if (!anim || clip == s) return;
            clip = s;
            anim.CrossFadeInFixedTime(s, fade, 0);
        }

        void Go(State s, float seconds)
        {
            state = s; timer = seconds;
            bang.gameObject.SetActive(s == State.Ready);
            stars.gameObject.SetActive(s == State.Dizzy);
        }

        protected override float Move(Hero hero, float dt)
        {
            float dx = hero.transform.position.x - transform.position.x;
            timer -= dt;
            if (state != State.Asleep) Game.I.hud.Banner(this, label, hearts / (float)full);
            switch (state)
            {
                case State.Asleep:
                    if (Mathf.Abs(dx) < arena + 1 && Mathf.Abs(hero.transform.position.y - home.y) < 3 && hero.Grounded && !hero.Busy) StartCoroutine(Meet());
                    return 0;
                case State.Ready:
                    if (Mathf.Abs(dx) > .3f) dir = dx > 0 ? 1 : -1;
                    if (Mathf.Abs(hero.transform.position.x - home.x) > arena + 3) timer = 1;      // il attend sagement que le héros revienne
                    if (timer > 0) return 0;
                    Game.I.Sound(Bones ? "epee" : "roule");
                    Go(State.Charging, 2.4f);
                    return 0;
                case State.Charging:
                    float v = hearts * 2 < full ? 8.6f : 7.2f;
                    transform.position += Vector3.right * dir * v * dt;
                    if (Random.value < .3f) Fx.Dust(transform.position, 3);
                    bool wall = Mathf.Abs(transform.position.x - home.x) >= arena - .05f && (transform.position.x > home.x) == dir > 0;
                    if (!wall && -dx * dir < 3.4f && timer > 0) return v;
                    Game.I.cam.Shake(.3f, .35f);
                    Game.I.Sound("os");
                    Go(State.Dizzy, 3.2f);
                    return 0;
                case State.Dizzy:
                    stars.localRotation = Quaternion.Euler(0, Time.time * 260, 0);
                    if (timer <= 0) Go(State.Ready, hearts * 2 < full ? .95f : 1.25f);
                    return 0;
            }
            return 0;
        }

        IEnumerator Meet()
        {
            Go(State.Talking, 0);
            var g = Game.I;
            dir = g.hero.transform.position.x > transform.position.x ? 1 : -1;
            g.Freeze(true);
            g.cam.Focus(Vector3.Lerp(transform.position, g.hero.transform.position, .4f) + Vector3.up * 3.4f, 22);
            g.Sound("dragon");
            g.cam.Shake(.2f, .8f);
            Play("Taunt");
            yield return new WaitForSeconds(.9f);
            yield return g.PlayScene(id);
            g.cam.Release();
            g.Freeze(false);
            clip = null;
            Go(State.Ready, 1.4f);
        }

        // seule la charge fait mal
        protected override bool Touches(Hero hero)
        {
            if (state != State.Charging) return false;
            var d = hero.Chest - Center;
            return Mathf.Abs(d.x) < radius * .8f + .3f && Mathf.Abs(d.y) < height * .5f + .5f;
        }

        protected override void Animate(float moving, float dt)
        {
            if (!Bones) { base.Animate(state == State.Ready ? 1.5f : moving, dt); body2.localRotation = Quaternion.Euler(0, 0, state == State.Dizzy ? Mathf.Sin(Time.time * 5) * 7 : 0); }
            else if (state == State.Talking) Play("Taunt");
            else if (state == State.Dizzy) { Play("Hit_A", .1f); body2.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 5) * 7); }
            else { body2.localRotation = Quaternion.identity; Play(moving > 1 ? "Running_C" : state == State.Ready ? "Taunt" : "Idle_Combat"); }
            if (bang.gameObject.activeSelf) bang.localScale = Vector3.one * (1 + Mathf.Sin(Time.time * 14) * .15f);
        }

        public override void Hit(int damage, int fromDir, HitKind kind)
        {
            if (!Alive || state == State.Asleep || state == State.Talking) return;
            bool dizzy = state == State.Dizzy;
            base.Hit(dizzy ? damage : 1, fromDir, kind);
            push *= .2f;
            stunnedUntil = Time.time + (dizzy ? .2f : .05f);
            if (Bones) { Game.I.Sound("os"); if (dizzy) clip = null; }
            if (dizzy) Fx.Burst(Center, new Color(1, .9f, .4f), 22, 8, .5f, .5f, 0);
        }

        protected override IEnumerator Vanish(int fromDir)
        {
            Alive = false;
            var g = Game.I;
            bang.gameObject.SetActive(false); stars.gameObject.SetActive(true);
            g.Freeze(true);
            g.cam.Focus(transform.position + Vector3.up * 3.2f, 19);
            g.cam.Shake(.35f, .7f);
            g.Sound("cible");
            for (int i = 0; i < 4; i++)
            {
                Fx.Burst(Center + (Vector3)Random.insideUnitCircle * 1.6f, new Color(1, .8f, .4f), 24, 8, .6f, .8f);
                yield return new WaitForSeconds(.16f);
            }
            yield return g.PlayScene(id + "_fini");
            // et hop, tout petit !
            g.Sound("pouf"); Fx.Poof(Center, tint);
            stars.gameObject.SetActive(false);
            for (float t = 0; t < 1; t += Time.deltaTime / .3f) { model.localScale = Vector3.one * Mathf.Lerp(1, .3f, t); yield return null; }
            for (int i = 0; i < treasure; i++) Coin.Drop(transform.position + Vector3.up * 1.6f, i % 12 == 11 ? 5 : 1);
            g.Sound("fanfare");
            g.hero.visual.Pose("Cheer", 1.8f);
            Play("Running_C");
            var from = transform.position;
            model.localRotation = Quaternion.Euler(0, 110, 0);
            for (float t = 0; t < 1; t += Time.deltaTime / 1.1f)
            {
                transform.position = from + new Vector3(t * 8, Mathf.Abs(Mathf.Sin(t * 14)) * .5f, 0);
                yield return null;
            }
            g.Sound("pouf"); Fx.Poof(transform.position + Vector3.up * .4f, tint);
            onBeaten.Invoke();
            g.Mark("monstre_" + id);
            g.cam.Release();
            g.Freeze(false);
            g.SaveProgress();
            gameObject.SetActive(false);
        }
    }
}
