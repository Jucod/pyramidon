using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>
    /// La pêche. Espace pour lancer, on attend, et quand le bouchon plonge : espace !
    /// Un poisson raté revient toujours, et il laisse chaque fois plus de temps.
    /// </summary>
    public class Fishing : MiniGame
    {
        [Tooltip("Où tombe le bouchon, à partir du pêcheur")]
        public Vector3 cast = new Vector3(0, .1f, 4);
        public int wanted = 3;
        [Tooltip("Rayon de l'étang, pour poser des roseaux autour ; 0 au bord d'une rivière")]
        public float pond;

        class Fish { public string id; public int value, weight; }
        static readonly Fish[] All =
        {
            new Fish { id = "sardine", value = 1, weight = 5 }, new Fish { id = "carpe", value = 2, weight = 5 }, new Fish { id = "lune", value = 3, weight = 4 },
            new Fish { id = "chat", value = 2, weight = 4 }, new Fish { id = "etoile", value = 2, weight = 3 }, new Fish { id = "botte", value = 1, weight = 3 },
            new Fish { id = "canard", value = 2, weight = 2 }, new Fish { id = "or", value = 6, weight = 2 }
        };
        enum Moment { Rest, Wait, Bite, Show }
        Moment moment;
        string last;
        Transform rod, bob, shadow;
        LineRenderer line;
        int misses;

        Vector3 Water => transform.position + cast;
        Vector3 Tip => rod.TransformPoint(0, 3.1f, 0);

        protected override void Start()
        {
            Material wood = Shape.Mat(Shape.Hex("#8A5A30"), .2f), plank = Shape.Mat(Shape.Hex("#C08A4E"), .2f), green = Shape.Mat(Shape.Hex("#4FA84A"), .3f), brown = Shape.Mat(Shape.Hex("#8A5A30"), .2f);
            var s = Shape.Group(transform, "Pancarte", new Vector3(-2.7f, 0, 1.1f));
            Shape.Rod(s, wood, Vector3.zero, new Vector3(0, 2.1f, 0), .22f);
            Shape.Add(s, MeshKit.Block(new Vector3(2.3f, 1.35f, .2f), .09f, 3), plank, new Vector3(0, 2.35f, -.05f), Vector3.one);
            var fish = Shape.Group(s, "Poisson", new Vector3(.1f, 2.35f, -.3f));
            fish.localScale = Vector3.one * 1.05f; fish.localRotation = Quaternion.Euler(0, 180, 0);
            Model(fish, "carpe");
            if (pond > 0)
            {
                var reeds = Shape.Group(transform, "Roseaux");
                var r = new System.Random(5);
                for (int i = 0; i < 15; i++)
                {
                    float a = 35 + i * 19 + (float)r.NextDouble() * 9, h = 1 + (float)r.NextDouble() * .9f;
                    if (a > 325) break;
                    var at = cast + Quaternion.Euler(0, a + 180, 0) * Vector3.forward * (pond + .15f); at.y = 0;
                    if (i % 3 == 0) { Shape.Ball(reeds, Shape.Mat(Shape.Hex("#B9BFCC"), .2f), at + Vector3.up * .1f, new Vector3(1, .6f, .8f), new Vector3(0, a, 0)); continue; }
                    for (int k = -1; k <= 1; k++) Shape.Rod(reeds, green, at + new Vector3(k * .2f, 0, 0), at + new Vector3(k * .42f, h * (k == 0 ? 1 : .75f), .1f * k), .09f);
                    Shape.Ball(reeds, brown, at + Vector3.up * h, new Vector3(.18f, .5f, .18f));
                }
                foreach (var (x, z, size) in new[] { (-1.9f, .6f, 1.1f), (1.7f, 1.3f, .9f), (1.1f, -1.6f, .75f) })
                {
                    var pad = cast + new Vector3(x, .03f, z);
                    Shape.Add(reeds, MeshKit.Cylinder, Shape.Mat(Shape.Hex("#4DBB5F"), .4f), pad, new Vector3(size, .04f, size));
                    if (size > 1) for (int k = 0; k < 6; k++) Shape.Ball(reeds, Shape.Mat(Shape.Hex("#FFC2DD"), .4f, 0, .2f), pad + Quaternion.Euler(0, k * 60, 0) * new Vector3(0, .12f, .16f), new Vector3(.18f, .1f, .34f), new Vector3(-30, k * 60, 0));
                }
                Lighten.Weld(reeds);
            }
            base.Start();
        }

        protected override IEnumerator Play() => Angle(false);
        protected override IEnumerator Race() => Angle(true);

        /// <summary>La partie. En mode record, le bouchon plonge de moins en moins longtemps ; trop tôt ou trop tard, c'est fini.</summary>
        IEnumerator Angle(bool race)
        {
            var h = G.hero;
            var flat = new Vector3(cast.x, 0, cast.z);
            G.cam.Focus(transform.position + flat * .45f + Vector3.up * 1.6f, 15.5f, 22);
            yield return h.WalkTo(transform.position);
            h.LookAt(Water);
            Build();
            if (race) { yield return null; G.QuickLine("peche_record"); } else yield return Explain();
            var bucket = Bucket();
            int caught = 0; misses = 0;
            while ((race || caught < wanted) && !left)
            {
                // --- lancer
                moment = Moment.Rest;
                while (!race && !Press && !left) { G.hud.Hint(this, h.Chest + Vector3.up * 2.4f, "espace", "hamecon"); G.hud.Banner(this, "Poissons", caught / (float)wanted); Line(h.Chest + flat.normalized * 1.3f); yield return null; }
                if (left) break;
                yield return Cast();
                // --- attendre : l'ombre tourne, puis goûte
                moment = Moment.Wait;
                hasty = false; jumpy = race;
                yield return Swim(race ? Random.Range(1.1f, 3.4f) : Random.Range(1.6f, 3.2f), caught);
                jumpy = false;
                if (left) break;
                if (hasty) { shadow.gameObject.SetActive(false); G.Sound("plouf", .6f); yield return Reel(); break; }
                // --- ça mord !
                moment = Moment.Bite;
                G.Sound("mord");
                Fx.Burst(Water, new Color(.75f, .92f, 1), 26, 5, .4f, .6f, 1.1f);
                float window = race ? Mathf.Max(.38f, 1.5f * Mathf.Pow(.94f, caught)) : 1.7f + misses * .8f;
                bool got = false;
                for (float t = 0; t < window && !got && !left; t += Time.deltaTime)
                {
                    got = Press;
                    bob.position = Water + Vector3.down * (.35f + Mathf.Abs(Mathf.Sin(t * 16)) * .25f);
                    shadow.position = Water + new Vector3(Mathf.Sin(t * 14) * .3f, .02f, -.1f);
                    G.hud.Hint(this, Water + Vector3.up * 1.9f, "espace", "exclame"); if (race) ShowScore();
                    Line(bob.position); yield return null;
                }
                shadow.gameObject.SetActive(false);
                if (!got && race) { G.Sound("plouf", .6f); yield return Reel(); break; }
                if (!got) { misses++; G.Sound("plouf", .6f); G.QuickLine("peche_rate"); yield return Reel(); continue; }
                moment = Moment.Show;
                yield return race ? Toss(bucket, caught) : Catch(bucket, caught);
                caught++; misses = 0;
            }
            foreach (var t in new[] { rod, bob, shadow, bucket }) if (t) Destroy(t.gameObject);
            Destroy(line.gameObject);
            moment = Moment.Rest;
            won = !race && caught >= wanted;
        }

        // ------------------------------------------------------------ le matériel
        void Build()
        {
            Material wood = Shape.Mat(Shape.Hex("#A86F3A"), .4f), red = Shape.Mat(Shape.Hex("#F23B3B"), .7f, 0, .2f), white = Shape.Mat(Color.white, .7f, 0, .15f);
            var h = G.hero;
            rod = Shape.Group(transform, "Canne");
            Shape.Rod(rod, wood, Vector3.zero, new Vector3(0, 3.1f, 0), .1f);
            Shape.Rod(rod, Shape.Mat(Shape.Hex("#5B3A1E"), .3f), new Vector3(0, -.3f, 0), new Vector3(0, .35f, 0), .17f);
            Hold(0);
            bob = Shape.Group(transform, "Bouchon");
            Shape.Ball(bob, red, new Vector3(0, .1f, 0), .42f);
            Shape.Ball(bob, white, new Vector3(0, -.06f, 0), .4f);
            Shape.Rod(bob, white, new Vector3(0, .2f, 0), new Vector3(0, .5f, 0), .07f);
            shadow = Shape.Group(transform, "Ombre");
            var dark = Shape.Mat(Shape.Hex("#123A5C"), .1f);
            Shape.Add(shadow, MeshKit.Cylinder, dark, Vector3.zero, new Vector3(.75f, .02f, 1.5f));
            Shape.Add(shadow, MeshKit.Cylinder, dark, new Vector3(0, 0, -.95f), new Vector3(.62f, .02f, .45f));
            shadow.gameObject.SetActive(false);
            line = new GameObject("Fil").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = Shape.Mat(Color.white, .1f, 0, .4f);
            line.widthMultiplier = .035f; line.positionCount = 12; line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Line(h.Chest);
        }

        /// <summary>La canne penche vers l'eau ; « back » de 0 à 1 la ramène derrière l'épaule.</summary>
        void Hold(float back)
        {
            var h = G.hero;
            var to = new Vector3(cast.x, 0, cast.z).normalized;
            rod.position = h.transform.position + Vector3.up * 1.05f + to * .55f + Vector3.Cross(Vector3.up, to) * .35f;
            rod.rotation = Quaternion.LookRotation(to) * Quaternion.Euler(Mathf.Lerp(48, -50, back), 0, 0);
        }

        void Line(Vector3 end)
        {
            if (moment == Moment.Rest) bob.position = Tip + Vector3.down * 1.1f;
            var to = bob.position + Vector3.up * .45f;
            for (int i = 0; i < 12; i++) { float k = i / 11f; line.SetPosition(i, Vector3.Lerp(Tip, to, k) + Vector3.down * Mathf.Sin(k * Mathf.PI) * (moment == Moment.Wait ? .35f : .08f)); }
        }

        Transform Bucket()
        {
            var side = Vector3.Cross(Vector3.up, new Vector3(cast.x, 0, cast.z).normalized);
            var b = Shape.Group(transform, "Seau", -side * 1.5f + new Vector3(0, 0, -.1f));
            Shape.Add(b, MeshKit.Lathe(new[] { new Vector2(0, 0), new Vector2(.42f, 0), new Vector2(.6f, .85f), new Vector2(.65f, .85f), new Vector2(.65f, .92f), new Vector2(.54f, .92f), new Vector2(.4f, .1f), new Vector2(0, .1f) }, 24, true), Shape.Mat(Shape.Hex("#4E8FD8"), .6f), Vector3.zero, Vector3.one);
            Shape.Add(b, MeshKit.Cylinder, Shape.Mat(Shape.Hex("#7FD3F2"), .9f), new Vector3(0, .7f, 0), new Vector3(1.06f, .02f, 1.06f));
            return b;
        }

        // ------------------------------------------------------------ les gestes
        IEnumerator Cast()
        {
            G.hero.visual.PlayUpper("Throw");
            for (float t = 0; t < 1; t += Time.deltaTime / .28f) { Hold(Mathf.SmoothStep(0, 1, t)); Line(Tip); yield return null; }
            G.Sound("epee", .6f);
            var from = Tip;
            moment = Moment.Wait;
            for (float t = 0; t < 1; t += Time.deltaTime / .5f)
            {
                Hold(1 - Mathf.Clamp01(t * 2.4f));
                bob.position = Vector3.Lerp(from, Water, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2.2f;
                Line(bob.position); yield return null;
            }
            bob.position = Water;
            G.Sound("plouf");
            Fx.Burst(Water, new Color(.75f, .92f, 1), 20, 4, .35f, .6f, 1.2f);
        }

        IEnumerator Swim(float seconds, int n)
        {
            shadow.gameObject.SetActive(true);
            float turn = Random.Range(0, 360f);
            int nibbles = 0;
            for (float t = 0; t < seconds && !left; t += Time.deltaTime)
            {
                float k = t / seconds, r = Mathf.Lerp(2.1f, .45f, k);
                turn += (110 + n * 15) * Time.deltaTime;
                var at = Quaternion.Euler(0, turn, 0) * Vector3.forward * r;
                shadow.position = Water + at + Vector3.up * .02f;
                shadow.rotation = Quaternion.Euler(0, turn + 90 + Mathf.Sin(Time.time * 12) * 12, 0);
                shadow.localScale = Vector3.one * Mathf.Min(1, t * 2);
                float dip = 0;
                if (k > .55f && nibbles < 2) { if (nibbles == 0 || k > .8f) { nibbles++; dipAt = Time.time; G.Sound("clic", .4f); } }
                if (Time.time - dipAt < .22f) dip = Mathf.Sin((Time.time - dipAt) / .22f * Mathf.PI) * .22f;
                bob.position = Water + Vector3.up * (Mathf.Sin(Time.time * 3) * .05f - dip);
                Line(bob.position);
                if (jumpy) ShowScore();
                yield return null;
                if (jumpy && Press) { hasty = true; yield break; }
            }
        }
        float dipAt = -9;
        bool jumpy, hasty;                                     // en mode record, tirer trop tôt fait fuir le poisson

        /// <summary>Hop, vite dans le seau (mode record).</summary>
        IEnumerator Toss(Transform bucket, int n)
        {
            var f = Pick(n);
            last = f.id;
            score += f.id == "or" ? 3 : 1;
            G.Sound("plouf"); G.Sound("juste", .7f);
            Fx.Burst(Water, new Color(.75f, .92f, 1), 30, 7, .4f, .7f, 1.3f);
            var it = Shape.Group(transform, "Prise");
            Model(it, f.id);
            for (float t = 0; t < 1; t += Time.deltaTime / .7f)
            {
                Hold(Mathf.Sin(t * Mathf.PI) * .8f);
                it.position = Vector3.Lerp(Water, bucket.position + Vector3.up * .8f, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2.6f;
                it.rotation = Quaternion.Euler(0, t * 540, Mathf.Sin(t * 20) * 16);
                it.localScale = Vector3.one * Mathf.Lerp(1.5f, .5f, t);
                bob.position = Tip + Vector3.down * 1.1f; Line(bob.position); ShowScore();
                yield return null;
            }
            Fx.Burst(bucket.position + Vector3.up, f.id == "or" ? new Color(1, .85f, .3f) : new Color(.7f, 1, .9f), 14, 4, .3f, .6f, .4f);
            Destroy(it.gameObject);
            Hold(0);
        }

        IEnumerator Reel()
        {
            var from = bob.position;
            for (float t = 0; t < 1; t += Time.deltaTime / .4f) { Hold(t); bob.position = Vector3.Lerp(from, Tip + Vector3.down * 1.1f, t); Line(bob.position); yield return null; }
            Hold(0);
        }

        IEnumerator Catch(Transform bucket, int n)
        {
            var f = Pick(n);
            last = f.id;
            G.Sound("plouf"); G.Sound("juste", .8f);
            Fx.Burst(Water, new Color(.75f, .92f, 1), 40, 8, .45f, .8f, 1.3f);
            var it = Shape.Group(transform, "Prise");
            Model(it, f.id);
            Vector3 from = Water, top = G.hero.transform.position + new Vector3(2.5f, 1.7f, -.9f);      // à côté de lui : la bulle est au-dessus
            for (float t = 0; t < 1; t += Time.deltaTime / .75f)
            {
                Hold(Mathf.Clamp01(t * 1.6f) * .7f);
                it.position = Vector3.Lerp(from, top, Mathf.SmoothStep(0, 1, t)) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.4f;
                it.rotation = Quaternion.Euler(0, t * 720, Mathf.Sin(t * 20) * 16);
                bob.position = it.position; Line(bob.position); yield return null;
            }
            bool brandNew = G.FirstTime("poisson_" + f.id);
            G.hero.visual.Pose("Cheer", 2.2f);
            G.QuickLine("poisson_" + f.id);
            Fx.Burst(top, f.id == "or" ? new Color(1, .85f, .3f) : new Color(.7f, 1, .9f), 30, 6, .4f, .9f, 0);
            for (int i = 0; i < f.value + (brandNew ? 1 : 0); i++) Coin.Fly(top);
            for (float t = 0; t < 2.1f; t += Time.deltaTime)
            {
                it.position = top + Vector3.up * Mathf.Sin(t * 5) * .1f;
                it.rotation = Quaternion.Euler(0, 180 + Mathf.Sin(t * 2.2f) * 40, Mathf.Sin(t * 16) * 9);
                it.localScale = Vector3.one * 1.6f * UiKit.Pop(Mathf.Min(1, t * 3));
                bob.position = Tip + Vector3.down * 1.1f; Line(bob.position); Hold(.7f); yield return null;
            }
            for (float t = 0; t < 1; t += Time.deltaTime / .4f)
            {
                it.position = Vector3.Lerp(top, bucket.position + Vector3.up * .8f, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .8f;
                it.localScale = Vector3.one * Mathf.Lerp(1.6f, .5f, t); yield return null;
            }
            G.Sound("plouf", .5f);
            it.SetParent(bucket, true);
            it.localPosition = new Vector3((n - 1) * .25f, .85f, 0); it.localRotation = Quaternion.Euler(-60, 120 + n * 60, 0);
            Hold(0);
        }

        /// <summary>D'abord les prises jamais vues, sinon au hasard. Jamais deux fois la même de suite.</summary>
        Fish Pick(int n)
        {
            var some = All.Where(f => f.id != last && !(n == 0 && f.id == "botte")).ToList();
            var fresh = some.Where(f => !G.Data.said.Contains("poisson_" + f.id)).ToList();
            if (fresh.Count > 0 && Random.value < .7f) some = fresh;
            int k = Random.Range(0, some.Sum(f => f.weight));
            foreach (var f in some) if ((k -= f.weight) < 0) return f;
            return some[0];
        }

        // ------------------------------------------------------------ les prises (le nez vers +X)
        static void Model(Transform p, string id)
        {
            Material M(string c, float smooth = .75f, float glow = .12f) => Shape.Mat(Shape.Hex(c), smooth, 0, glow);
            void Swimmer(Material body, Material fin, Material belly, Vector3 size)
            {
                Shape.Ball(p, body, Vector3.zero, size);
                Shape.Ball(p, belly, new Vector3(size.x * .04f, -size.y * .14f, 0), size * .9f);
                for (int s = -1; s <= 1; s += 2) Shape.Ball(p, fin, new Vector3(-size.x * .6f, s * size.y * .22f, 0), new Vector3(size.x * .4f, size.y * .5f, .12f), new Vector3(0, 0, -s * 38));
                Shape.Ball(p, fin, new Vector3(-size.x * .05f, size.y * .5f, 0), new Vector3(size.x * .42f, size.y * .42f, .12f), new Vector3(0, 0, 18));
                for (int s = -1; s <= 1; s += 2)
                {
                    Shape.Ball(p, fin, new Vector3(.02f, -size.y * .16f, s * size.z * .52f), new Vector3(size.x * .26f, size.y * .2f, .1f), new Vector3(0, s * 30, 24));
                    Shape.Ball(p, M("#FFFFFF"), new Vector3(size.x * .3f, size.y * .16f, s * size.z * .36f), size.y * .34f);
                    Shape.Ball(p, M("#141018", .9f, 0), new Vector3(size.x * .34f, size.y * .17f, s * size.z * .47f), size.y * .2f);
                }
                Shape.Ball(p, M("#C2434B"), new Vector3(size.x * .48f, -size.y * .08f, 0), new Vector3(.08f, .1f, size.z * .4f));
            }
            switch (id)
            {
                case "sardine": Swimmer(M("#5FA8D8"), M("#2E6FA8"), M("#E8F4FB"), new Vector3(1.5f, .5f, .4f)); break;
                case "carpe":
                    Swimmer(M("#F4813A"), M("#D9502E"), M("#FFE3C2"), new Vector3(1.5f, .8f, .56f));
                    foreach (var (x, y) in new[] { (-.25f, .18f), (.1f, .26f) }) Shape.Ball(p, M("#FFFFFF"), new Vector3(x, y, 0), new Vector3(.34f, .2f, .5f));
                    break;
                case "lune":
                    Swimmer(M("#FFD23C"), M("#F29A2E"), M("#FFF4C8"), new Vector3(1.25f, 1.2f, 1.1f));
                    for (int i = 0; i < 16; i++) { var d = Quaternion.Euler(0, i * 137.5f, 0) * new Vector3(Mathf.Sin(.5f + i * .13f), Mathf.Cos(.5f + i * .13f), 0); Shape.Add(p, MeshKit.Cone, M("#F29A2E"), Vector3.Scale(d, new Vector3(.58f, .55f, .5f)), new Vector3(.12f, .2f, .12f), Quaternion.FromToRotation(Vector3.up, d).eulerAngles); }
                    break;
                case "chat":
                    Swimmer(M("#8A6A52"), M("#5E4636"), M("#D9C2A4"), new Vector3(1.5f, .66f, .7f));
                    for (int s = -1; s <= 1; s += 2) { Shape.Rod(p, M("#3E2C22"), new Vector3(.66f, -.04f, s * .12f), new Vector3(.98f, .14f, s * .5f), .05f); Shape.Rod(p, M("#3E2C22"), new Vector3(.66f, -.1f, s * .12f), new Vector3(.95f, -.22f, s * .46f), .05f); }
                    break;
                case "or":
                    Swimmer(Shape.Mat(Shape.Hex("#FFC02E"), .9f, .3f, .5f), Shape.Mat(Shape.Hex("#FFE58A"), .9f, .2f, .6f), Shape.Mat(Shape.Hex("#FFE9A8"), .9f, .2f, .5f), new Vector3(1.5f, .85f, .6f));
                    for (int i = -1; i <= 1; i++) Shape.Add(p, MeshKit.Cone, Shape.Mat(Shape.Hex("#FFE58A"), .9f, .2f, .8f), new Vector3(.36f + i * .13f, .4f, 0), new Vector3(.13f, .28f, .13f));
                    break;
                case "etoile":
                    for (int i = 0; i < 5; i++) { var d = Quaternion.Euler(0, 0, i * 72) * Vector3.up; Shape.Rod(p, M("#FF7FA5"), d * .1f, d * .72f, .4f); Shape.Ball(p, M("#FFC2D4"), d * .45f + new Vector3(0, 0, .19f), .1f); }
                    Shape.Ball(p, M("#FF7FA5"), Vector3.zero, new Vector3(.8f, .8f, .42f));
                    Shape.Eyes(p, new Vector3(0, .06f, .2f), .32f, .24f);
                    break;
                case "botte":
                    Shape.Rod(p, M("#5C8A4A", .6f, .05f), new Vector3(-.2f, -.2f, 0), new Vector3(-.2f, .6f, 0), .56f);
                    Shape.Ball(p, M("#5C8A4A", .6f, .05f), new Vector3(.12f, -.34f, 0), new Vector3(1.15f, .5f, .56f));
                    Shape.Add(p, MeshKit.Cylinder, M("#C9A25A", .4f, .05f), new Vector3(-.2f, .72f, 0), new Vector3(.68f, .16f, .68f));
                    Shape.Ball(p, M("#3A2A1C", .3f, 0), new Vector3(.12f, -.58f, 0), new Vector3(1.2f, .14f, .6f));
                    break;
                default:
                    Shape.Ball(p, M("#FFD53C"), Vector3.zero, new Vector3(1.2f, .75f, .85f));
                    Shape.Ball(p, M("#FFD53C"), new Vector3(-.55f, .22f, 0), new Vector3(.4f, .3f, .4f), new Vector3(0, 0, -30));
                    Shape.Ball(p, M("#FFD53C"), new Vector3(.38f, .52f, 0), .66f);
                    Shape.Ball(p, M("#F2762E"), new Vector3(.76f, .46f, 0), new Vector3(.36f, .15f, .34f));
                    for (int s = -1; s <= 1; s += 2) { Shape.Ball(p, M("#141018", .9f, 0), new Vector3(.58f, .62f, s * .2f), .12f); Shape.Ball(p, M("#F5BD28"), new Vector3(-.1f, .06f, s * .4f), new Vector3(.62f, .36f, .16f)); }
                    break;
            }
        }

        public override void Robot(ref Controls.Fake f)
        {
            if (moment == Moment.Rest && line && !G.records.Open && Random.value < .05f || moment == Moment.Bite && Random.value < .06f) f.jump = f.confirm = true;
        }
    }
}
