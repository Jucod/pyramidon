using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>Tout ce qui se voit sur le héros : animations, objets en main, chapeau, corde, ailes.</summary>
    public class HeroVisual : MonoBehaviour
    {
        public Animator anim;
        public Transform model;
        public GameObject swordPrefab, shieldPrefab;
        public Material ropeMaterial;
        [Tooltip("Les personnages à qui l'on emprunte les tenues complètes, et leurs autres couleurs")]
        public GameObject[] suits;
        public Material[] paints;

        Transform handL, handR, head, chest, armR, armL;
        Transform torch, sword, bow, hat, crown, cape, wingL, wingR, wings;
        Transform helmet, kingCrown, redCape, shield;                        // les cadeaux du château
        readonly Transform[] boots = new Transform[2], bootWings = new Transform[4];
        float shieldFlash;
        Light torchLight;
        LineRenderer rope;
        HeroBody body;
        string baseState;
        float yaw = 115, squash, squashSpeed, blinkUntil, lockBaseUntil, wingTime, showBowUntil, tilt, seed;
        Vector3 ropeTarget;
        bool roping;
        int climbSide;
        float climbPhase, climbUntil;
        Vector3 aim;                                                       // direction de l'arc pendant l'épreuve de tir

        void Awake()
        {
            var bones = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            handL = bones["handslot.l"]; handR = bones["handslot.r"];
            head = bones["head"]; chest = bones["chest"]; armR = bones["upperarm.r"]; armL = bones["upperarm.l"];
            body = new HeroBody(model, suits, paints);
            seed = Random.value * 10;
            BuildTorch(); BuildSword(); BuildBow(); BuildHat(); BuildCrown(); BuildWings(); BuildRope();
            cape = BuildCape(Shape.Mat(Shape.Hex("#E8A91C"), .55f, .35f), Shape.Mat(Shape.Hex("#1F6F8B")));
            redCape = BuildCape(Shape.Mat(Shape.Hex("#C8202F"), .3f), Shape.Mat(Shape.Hex("#FFC93C"), .6f, .5f));
            BuildHelmet(); BuildShield(); BuildBoots(bones["foot.l"], bones["foot.r"]);
            kingCrown = Shape.Group(head, "Couronne du roi", new Vector3(0, .84f, 0));
            Dragon.KingCrown(kingCrown, Shape.Mat(Shape.Hex("#FFC93C"), .8f, .75f), .46f);
        }

        void Start()
        {
            // les habits gagnés sont déjà fabriqués ici, ceux de la boutique le sont quand on les essaie
            bought["chapeau"] = hat; bought["casque"] = helmet; bought["nemes"] = crown;
            bought["couronne_roi"] = kingCrown; bought["cape"] = cape; bought["cape_rouge"] = redCape;
            Refresh();
        }

        // ------------------------------------------------------------ les achats de la boutique
        /// <summary>Le héros se montre sous tous les angles (boutique).</summary>
        public bool posing;
        string trying;
        readonly Dictionary<string, Transform> bought = new Dictionary<string, Transform>();
        ParticleSystem trail;

        /// <summary>Essaie un objet sans l'acheter ; null pour arrêter.</summary>
        public void Try(string id) { trying = id; Refresh(); }

        /// <summary>L'objet à montrer à cet endroit : celui qu'on essaie, sinon celui qu'on porte.</summary>
        string Wearing(Wardrobe.Place p)
        {
            foreach (var i in Wardrobe.Items) if (i.id == trying && i.place == p) return i.id;
            return Wardrobe.WornAt(p);
        }

        /// <summary>Allume le bon objet et éteint les autres. Vrai s'il y en a un.</summary>
        bool Dress(Wardrobe.Place p, Transform where, bool allowed = true)
        {
            string id = allowed ? Wearing(p) : null;
            foreach (var i in Wardrobe.Items)
            {
                if (i.place != p) continue;
                if (i.id == id && !bought.ContainsKey(id)) bought[id] = Wardrobe.Model(id, where);
                if (bought.TryGetValue(i.id, out var t)) t.gameObject.SetActive(i.id == id);
            }
            return id != null;
        }

        /// <summary>Montre les objets gagnés et les habits choisis.</summary>
        public void Refresh()
        {
            var g = Game.I;
            int swordLevel = g.Level(Power.Sword);
            bool bowOut = Time.time < showBowUntil, shieldOn = g.Has(Power.Shield);
            bool laser = Dress(Wardrobe.Place.Sword, handR, (swordLevel > 0 || trying == "laser") && !bowOut), armed = swordLevel > 0 || laser;
            Attach(torch, armed ? handL : handR, Vector3.zero, Vector3.zero);
            sword.gameObject.SetActive(swordLevel > 0 && !bowOut && !laser);
            Forge(swordLevel);
            bow.gameObject.SetActive(bowOut);
            string suit = Wearing(Wardrobe.Place.Suit);
            bool whole = suit != null && suit == trying;                    // une tenue qu'on essaie se montre avec son chapeau et sa cape
            bool hatOn = Dress(Wardrobe.Place.Hat, head, !whole), capeOn = Dress(Wardrobe.Place.Cape, chest, !whole);
            body.Show(Wearing(Wardrobe.Place.Self) == "fille", suit, hatOn, capeOn);
            HasBoots = g.Done("dieu12"); HasWings = g.Has(Power.Wings) && (g.Done("dieu4") || !HasBoots);
            foreach (var b in boots) b.gameObject.SetActive(HasBoots);
            // la main gauche ne tient qu'une chose : le bouclier remplace la torche, mais la lumière reste
            shield.gameObject.SetActive(shieldOn && !bowOut);
            torch.gameObject.SetActive(!shieldOn && (armed || !bowOut));
            bool stars = Wearing(Wardrobe.Place.Trail) != null;
            if (stars && !trail) trail = Fx.StarTrail(transform);
            if (trail) { var e = trail.emission; e.enabled = stars; }
            Attach(torchLight.transform, shieldOn ? chest : torch, new Vector3(0, 1.1f, 0), Vector3.zero);
        }

        /// <summary>Les ailes d'Horus dans le dos, les bottes de Merlin aux pieds : on peut avoir les deux.</summary>
        bool HasBoots, HasWings;
        int forged;
        ParticleSystem blaze;

        /// <summary>L'épée change d'allure à chaque niveau : simple, en feu, puis en or.</summary>
        void Forge(int level)
        {
            if (forged == level) return;
            forged = level;
            if (blaze) Destroy(blaze.gameObject);
            foreach (var r in sword.GetComponentsInChildren<MeshRenderer>())
            {
                if (steel == null) steel = r.sharedMaterials;
                r.sharedMaterials = level < 3 ? steel : System.Array.ConvertAll(steel, _ => Shape.Mat(Shape.Hex("#FFC93C"), .85f, .55f, .55f));
            }
            if (level > 1) blaze = Fx.Flame(sword, new Vector3(0, .85f, 0), level == 2 ? .6f : .35f);
        }
        Material[] steel;

        /// <summary>Une fête est en cours (cadeau, victoire).</summary>
        public bool Cheering => Time.time < lockBaseUntil;

        static void Attach(Transform t, Transform parent, Vector3 pos, Vector3 euler)
        {
            if (t.parent == parent) return;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(euler);
        }

        // ------------------------------------------------------------ chaque image
        public void Tick(Hero h, float dt)
        {
            string want;
            if (h.Grounded) want = h.Speed > .6f ? "Running_A" : "Idle";
            else want = "Jump_Idle";
            if (Time.time > lockBaseUntil) Play(want, h.Grounded ? .12f : .08f);
            anim.SetFloat("vitesse", Mathf.Max(.6f, h.Speed / h.runSpeed * 1.15f));
            Turn(h.Facing, dt);
            tilt = Mathf.Lerp(tilt, 0, 12 * dt);
        }

        void Turn(int facing, float dt)
        {
            // on tourne toujours en montrant son visage à la caméra
            float target = posing ? 170 + Mathf.Sin(Time.time * 1.1f) * 42 : Time.time < lockBaseUntil ? 172 : facing > 0 ? 118 : 242;      // pendant une fête, face à nous
            if (Game.I.FreeWalk && !posing && Time.time > lockBaseUntil)
            {
                var to = Game.I.hero.Heading;
                yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 900 * dt);
            }
            else yaw = Mathf.MoveTowards(Mathf.Repeat(yaw, 360), target, 900 * dt);
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, .033f);
            squashSpeed += (-squash * 420 - squashSpeed * 24) * dt;
            squash += squashSpeed * dt;
            model.localScale = new Vector3(1 + squash * .5f, 1 - squash, 1 + squash * .5f);
            model.localRotation = Quaternion.Euler(0, 0, tilt) * Quaternion.Euler(0, yaw, 0);

            bool visible = Time.time > blinkUntil || Mathf.Repeat(Time.time, .16f) < .1f;
            foreach (var r in body.Shown) r.enabled = visible;

            if (roping)
            {
                Aim(armR, handR, ropeTarget);
                Aim(armL, handL, ropeTarget);
                DrawRope();
            }
            if (Time.time < climbUntil)
            {
                // une main après l'autre
                for (int s = 0; s < 2; s++)
                {
                    float w = Mathf.Sin(climbPhase + s * Mathf.PI) * .42f;
                    var to = transform.position + new Vector3(climbSide * .5f, 2.05f + w, s == 0 ? -.35f : .2f);
                    if (s == 0) Aim(armR, handR, to); else Aim(armL, handL, to);
                }
                yaw = climbSide > 0 ? 78 : 282;
                model.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(climbPhase) * 5) * Quaternion.Euler(0, yaw, 0);
            }
            if (aim.sqrMagnitude > .1f)
            {
                Aim(armR, handR, armR.position + aim * 3 + Vector3.back * .4f);
                Aim(armL, handL, armL.position + aim * 3 + Vector3.back * .6f);
                bow.SetPositionAndRotation(handR.position, Quaternion.LookRotation(Vector3.forward, aim));
            }

            torchLight.intensity = 2.6f + Mathf.PerlinNoise(Time.time * 5, seed) * 1.6f;

            wingTime = Mathf.MoveTowards(wingTime, 0, dt);
            float open = Mathf.Sin(Mathf.Clamp01(wingTime / .7f) * Mathf.PI);
            wings.gameObject.SetActive(wingTime > 0 && HasWings);
            float flap = Mathf.Sin(wingTime * 26) * 34;
            wingL.localRotation = Quaternion.Euler(0, 0, flap); wingR.localRotation = Quaternion.Euler(0, 0, -flap);
            wings.localScale = Vector3.one * Mathf.Max(.01f, open * 1.6f);

            if (HasBoots)
                for (int i = 0; i < 4; i++)
                {
                    float beat = wingTime > 0 ? Mathf.Sin(wingTime * 30) * 40 : Mathf.Sin(Time.time * 3 + i) * 6;
                    bootWings[i].localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? 1 : -1) * (18 + beat));
                    bootWings[i].localScale = Vector3.one * (1 + open * 1.4f);
                }
            shieldFlash = Mathf.MoveTowards(shieldFlash, 0, dt * 2.6f);
            shield.localScale = Vector3.one * (1 + Mathf.Sin(shieldFlash * Mathf.PI) * .7f);

            cape.localRotation = redCape.localRotation = Quaternion.Euler(12 + Mathf.Sin(Time.time * 6) * 6 + Game.I.hero.Speed * 5, 0, 0);
            foreach (var id in new[] { "cape_etoiles", "cape_arc" }) if (bought.TryGetValue(id, out var c)) c.localRotation = cape.localRotation;
            if (showBowUntil > 0 && Time.time > showBowUntil) { showBowUntil = 0; Refresh(); }
        }

        static void Aim(Transform arm, Transform hand, Vector3 target)
        {
            arm.rotation = Quaternion.FromToRotation(hand.position - arm.position, target - arm.position) * arm.rotation;
        }

        void Play(string state, float fade)
        {
            if (baseState == state) return;
            baseState = state;
            anim.CrossFadeInFixedTime(state, fade, 0);
        }

        public void PlayUpper(string state) => anim.CrossFadeInFixedTime(state, .05f, 1, 0);

        /// <summary>Joue une animation de tout le corps pendant un moment (fête, cadeau...).</summary>
        public void Pose(string state, float seconds)
        {
            baseState = null;
            lockBaseUntil = 0;
            Play(state, .12f);
            lockBaseUntil = Time.time + seconds;
        }

        public void ResetPose()
        {
            roping = false; rope.enabled = false;
            if (aim != Vector3.zero) AimBow(Vector3.zero);
            tilt = 0; lockBaseUntil = 0; squash = squashSpeed = 0;
            baseState = null;
            yaw = 118;
            Play("Idle", 0);
        }

        /// <summary>Se tourne vers la caméra (1) ou reprend son profil (0).</summary>
        public void FaceCamera() => yaw = 172;

        public void Squash(float amount) { squash = amount; squashSpeed = 0; }

        public void Hurt(float seconds)
        {
            blinkUntil = Time.time + seconds;
            PlayUpper("Hit_A");
            Squash(.3f);
        }

        /// <summary>Le bouclier grossit et brille en parant un coup.</summary>
        public void ShieldBlock(float fromX)
        {
            shieldFlash = 1;
            PlayUpper("Hit_A");
            var side = Mathf.Sign(fromX - transform.position.x);
            Fx.Burst(transform.position + new Vector3(side * .8f, 1.2f, -.3f), new Color(.6f, .85f, 1f), 26, 7, .5f, .5f, 0);
        }

        public void FlapWings()
        {
            wingTime = .7f;
            Fx.Burst(transform.position + Vector3.up * .3f, new Color(.4f, .85f, 1f), 16, 4, .4f, .6f, .2f);
        }

        /// <summary>Pose de grimpeur, face à la paroi.</summary>
        public void ClimbPose(int side, float moved, float dt)
        {
            climbSide = side; climbUntil = Time.time + .05f;
            climbPhase += moved * 2.6f;
            Play("Jump_Idle", .1f);
        }

        /// <summary>Vise avec l'arc dans cette direction ; Vector3.zero pour le ranger.</summary>
        public void AimBow(Vector3 direction)
        {
            bool start = aim == Vector3.zero, stop = direction == Vector3.zero;
            aim = direction;
            showBowUntil = stop ? 0 : Time.time + .5f;
            if (stop) { bow.localPosition = Vector3.zero; bow.localRotation = Quaternion.identity; }
            if (start || stop) Refresh();
        }

        public void ShowBow()
        {
            showBowUntil = Time.time + .55f;
            Refresh();
        }

        // ------------------------------------------------------------ corde
        public void Rope(Vector3 from, Vector3 to)
        {
            roping = (to - from).sqrMagnitude > .01f;
            rope.enabled = roping;
            ropeTarget = to;
        }

        public void SwingPose(Hero h, float angle)
        {
            Play("Jump_Idle", .08f);
            tilt = Mathf.Lerp(tilt, angle * Mathf.Rad2Deg * .8f, 10 * Time.deltaTime);
            Turn(h.Facing, Time.deltaTime);
        }

        void DrawRope()
        {
            var a = (handR.position + handL.position) * .5f;
            const int n = 14;
            rope.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                float k = i / (n - 1f);
                rope.SetPosition(i, Vector3.Lerp(a, ropeTarget, k) + Vector3.down * Mathf.Sin(k * Mathf.PI) * .12f);
            }
        }

        public void LassoMiss() => StartCoroutine(Twirl());

        IEnumerator Twirl()
        {
            Game.I.Sound("lasso", .6f);
            PlayUpper("Throw");
            rope.enabled = true;
            for (float t = 0; t < .4f; t += Time.deltaTime)
            {
                if (roping) yield break;
                rope.positionCount = 20;
                for (int i = 0; i < 20; i++)
                {
                    float a = i / 19f * Mathf.PI * 2 + t * 22;
                    rope.SetPosition(i, transform.position + new Vector3(Mathf.Cos(a) * .9f, 2.9f + Mathf.Sin(a) * .15f, Mathf.Sin(a) * .5f));
                }
                yield return null;
            }
            if (!roping) rope.enabled = false;
        }

        // ------------------------------------------------------------ fabrication
        void BuildTorch()
        {
            torch = Shape.Group(handR, "Torche");
            var wood = Shape.Mat(Shape.Hex("#7A4A24"));
            Shape.Rod(torch, wood, new Vector3(0, -.28f, 0), new Vector3(0, .5f, 0), .1f);
            Shape.Add(torch, MeshKit.Cylinder, Shape.Mat(Shape.Hex("#D9A021"), .6f, .7f), new Vector3(0, .42f, 0), new Vector3(.2f, .14f, .2f));
            Shape.Ball(torch, Shape.Mat(Shape.Hex("#FF8A2A"), .2f, 0, 3), new Vector3(0, .62f, 0), .17f);
            Fx.Flame(torch, new Vector3(0, .62f, 0), .55f);
            var g = Shape.Group(torch, "Lumiere", new Vector3(0, 1.1f, 0));
            torchLight = g.gameObject.AddComponent<Light>();
            torchLight.type = LightType.Point;
            torchLight.color = new Color(1, .67f, .36f);
            torchLight.range = 11;
            torchLight.shadows = LightShadows.None;
        }

        void BuildSword()
        {
            sword = Instantiate(swordPrefab, handR, false).transform;
            sword.name = "Epee";
            sword.localPosition = Vector3.zero;
            sword.localRotation = Quaternion.identity;
        }

        void BuildBow()
        {
            bow = Shape.Group(handR, "Arc");
            var wood = Shape.Mat(Shape.Hex("#A8652A"));
            var gold = Shape.Mat(Shape.Hex("#E5B22E"), .7f, .8f);
            Vector3 last = Vector3.zero;
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.Lerp(-1.15f, 1.15f, i / 10f);
                var p = new Vector3(Mathf.Sin(a) * .72f, Mathf.Cos(a) * .55f - .55f, 0);
                if (i > 0) Shape.Rod(bow, i == 5 || i == 6 ? gold : wood, last, p, .085f);
                last = p;
            }
            Shape.Rod(bow, Shape.Mat(Color.white), new Vector3(-.66f, -.33f, 0), new Vector3(.66f, -.33f, 0), .02f);
        }

        void BuildHat()
        {
            hat = Shape.Group(head, "Chapeau", new Vector3(0, .73f, -.02f));
            hat.localRotation = Quaternion.Euler(-7, 0, 0);
            var felt = Shape.Mat(Shape.Hex("#9A5F2C"), .15f);
            var brim = MeshKit.Lathe(new[] { new Vector2(.3f, -.02f), new Vector2(.62f, -.03f), new Vector2(.82f, .04f), new Vector2(.84f, .07f), new Vector2(.6f, .03f), new Vector2(.3f, .04f) }, 32, true);
            Shape.Add(hat, brim, felt, Vector3.zero, new Vector3(1, 1, 1.05f));
            var top = MeshKit.Lathe(new[] { new Vector2(.53f, 0), new Vector2(.52f, .2f), new Vector2(.45f, .40f), new Vector2(.3f, .47f), new Vector2(0, .43f) }, 32, true);
            Shape.Add(hat, top, felt, Vector3.zero, Vector3.one);
            var band = MeshKit.Lathe(new[] { new Vector2(.545f, .02f), new Vector2(.55f, .08f), new Vector2(.535f, .15f) }, 32, true);
            Shape.Add(hat, band, Shape.Mat(Shape.Hex("#4A2A14")), Vector3.zero, Vector3.one);
        }

        void BuildCrown()
        {
            // némès de pharaon : coiffe rayée bleu et or, avec le cobra
            crown = Shape.Group(head, "Couronne", new Vector3(0, .52f, -.02f));
            Material gold = Shape.Mat(Shape.Hex("#FFC93C"), .75f, .75f), blue = Shape.Mat(Shape.Hex("#1F5FA8"), .5f);
            // un dôme lisse, découpé en bandes de couleur
            const int bands = 9;
            for (int i = 0; i < bands; i++)
            {
                var p = new Vector2[5];
                for (int k = 0; k < 5; k++)
                {
                    float a = (i + k / 4f) / bands * Mathf.PI * .5f;
                    p[k] = new Vector2(Mathf.Cos(a) * .64f, Mathf.Sin(a) * .5f);
                }
                Shape.Add(crown, MeshKit.Lathe(p, 32, true), i % 2 == 0 ? gold : blue, Vector3.zero, Vector3.one);
            }
            Shape.Add(crown, MeshKit.Torus, gold, new Vector3(0, .02f, 0), new Vector3(1.22f, 1.22f, 1), new Vector3(90, 0, 0));
            // les deux pans de tissu qui tombent sur les épaules
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 7; i++)
                    Shape.Add(crown, MeshKit.Block(new Vector3(.17f + i * .012f, .095f, .52f - i * .02f), .03f, 1), i % 2 == 0 ? blue : gold,
                        new Vector3(s * (.6f + i * .008f), -.05f - i * .088f, -.1f), Vector3.one);
            Shape.Rod(crown, gold, new Vector3(0, .1f, .56f), new Vector3(0, .42f, .68f), .11f);
            Shape.Ball(crown, gold, new Vector3(0, .45f, .7f), new Vector3(.18f, .13f, .2f));
            Shape.Ball(crown, Shape.Mat(Shape.Hex("#E03A2E"), .8f, 0, 1.5f), new Vector3(0, .2f, .63f), .1f);
        }

        Transform BuildCape(Material cloth, Material hem)
        {
            var c = Shape.Group(chest, "Cape", new Vector3(0, .22f, -.26f));
            Shape.Add(c, MeshKit.Block(new Vector3(.78f, .95f, .06f), .03f, 1), cloth, new Vector3(0, -.45f, -.05f), Vector3.one);
            Shape.Add(c, MeshKit.Block(new Vector3(.8f, .1f, .08f), .03f, 1), hem, new Vector3(0, -.88f, -.05f), Vector3.one);
            return c;
        }

        /// <summary>Casque rond de chevalier, ouvert sur le visage, avec un plumet rouge.</summary>
        void BuildHelmet()
        {
            helmet = Shape.Group(head, "Casque", new Vector3(0, .50f, -.03f));
            helmet.localRotation = Quaternion.Euler(-6, 0, 0);
            Material steel = Shape.Mat(Shape.Hex("#B9C4D6"), .72f, .55f), gold = Shape.Mat(Shape.Hex("#FFC93C"), .75f, .7f), red = Shape.Mat(Shape.Hex("#E03A3A"), .25f);
            var p = new Vector2[8];
            for (int i = 0; i < 8; i++)
            {
                float a = i / 7f * Mathf.PI * .5f;
                p[i] = new Vector2(Mathf.Cos(a) * .67f, Mathf.Sin(a) * .56f);
            }
            Shape.Add(helmet, MeshKit.Lathe(p, 32, true), steel, Vector3.zero, Vector3.one);
            Shape.Add(helmet, MeshKit.Torus, gold, new Vector3(0, .02f, 0), new Vector3(1.29f, 1.29f, 1.05f), new Vector3(90, 0, 0));
            // la nuque et les joues, sans cacher les yeux
            for (int i = -4; i <= 4; i++)
            {
                float a = 180 + i * 27;
                Shape.Add(helmet, MeshKit.Block(new Vector3(.34f, .5f, .08f), .035f, 1), steel, Quaternion.Euler(0, a, 0) * new Vector3(0, -.2f, .62f), Vector3.one, new Vector3(0, a, 0));
            }
            Shape.Rod(helmet, gold, new Vector3(0, .5f, -.05f), new Vector3(0, .66f, -.07f), .12f);
            for (int i = 0; i < 6; i++)
                Shape.Ball(helmet, red, new Vector3(0, .74f + Mathf.Sin(i * .55f) * .16f - i * .03f, -.08f - i * .13f), new Vector3(.2f - i * .012f, .3f - i * .03f, .26f));
        }

        void BuildShield()
        {
            shield = Instantiate(shieldPrefab, handL, false).transform;
            shield.name = "Bouclier";
            shield.localPosition = Vector3.zero;
            shield.localRotation = Quaternion.identity;
        }

        /// <summary>Une cheville dorée et deux petites ailes blanches à chaque pied.</summary>
        void BuildBoots(Transform left, Transform right)
        {
            Material gold = Shape.Mat(Shape.Hex("#FFC93C"), .75f, .6f), white = Shape.Mat(Shape.Hex("#F4FBFF"), .4f, 0, .45f);
            for (int f = 0; f < 2; f++)
            {
                var foot = f == 0 ? left : right;
                boots[f] = Shape.Group(foot, "Botte magique");
                boots[f].rotation = transform.rotation;                         // droite, quel que soit l'os
                boots[f].position = foot.position + Vector3.up * .08f;
                Shape.Add(boots[f], MeshKit.Torus, gold, Vector3.zero, new Vector3(.34f, .34f, .7f), new Vector3(90, 0, 0));
                for (int s = 0; s < 2; s++)
                {
                    int side = s == 0 ? 1 : -1;
                    var w = Shape.Group(boots[f], "Ailette", new Vector3(side * .16f, .02f, -.06f));
                    for (int k = 0; k < 3; k++)
                    {
                        float a = side * (62 - k * 30);
                        Shape.Ball(w, white, Quaternion.Euler(0, 0, a) * new Vector3(side * (.2f - k * .03f), 0, 0), new Vector3(.4f - k * .07f, .12f, .05f), new Vector3(0, 0, a));
                    }
                    bootWings[f * 2 + s] = w;
                }
            }
        }

        void BuildWings()
        {
            wings = Shape.Group(chest, "Ailes", new Vector3(0, .15f, -.3f));
            wingL = Wing(-1); wingR = Wing(1);
            wings.gameObject.SetActive(false);
        }

        Transform Wing(int s)
        {
            var w = Shape.Group(wings, "Aile");
            string[] colors = { "#F2C230", "#2FA7B8", "#1F6F8B", "#D9402E" };
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(62, -30, i / 6f);
                var f = Shape.Ball(w, Shape.Mat(Shape.Hex(colors[i % 4]), .5f, 0, .9f),
                    Quaternion.Euler(0, 0, s * a) * new Vector3(s * (.95f - i * .05f), 0, 0), new Vector3(1.5f - i * .09f, .24f, .06f));
                f.localRotation = Quaternion.Euler(0, 0, s * a);
            }
            return w;
        }

        void BuildRope()
        {
            rope = new GameObject("Corde").AddComponent<LineRenderer>();
            rope.transform.SetParent(transform, false);
            rope.sharedMaterial = ropeMaterial;
            rope.widthMultiplier = .1f;
            rope.numCapVertices = 4;
            rope.textureMode = LineTextureMode.Tile;
            rope.enabled = false;
        }
    }
}
