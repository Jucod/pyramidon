using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pyramidiot
{
    /// <summary>
    /// Un sarcophage fermé par des scarabées d'or. On les range du plus petit au plus grand et il s'ouvre :
    /// une gentille momie se réveille et donne son trésor.
    /// </summary>
    public class Sarcophagus : MiniGame
    {
        [Tooltip("1 : jusqu'à 10 ; 2 : jusqu'à 20 ; 3 : jusqu'à 100")]
        public int level = 1;
        public int rounds = 2;
        [Tooltip("Il cache un passage : c'est la sortie du labyrinthe")]
        public bool passage;
        Transform lid, glow;
        Mummy mummy;
        readonly List<int> order = new List<int>();
        readonly Dictionary<int, (RectTransform rect, Image edge, Button button)> bugs = new Dictionary<int, (RectTransform, Image, Button)>();
        int next, errors, picked = -1;
        float robotAt;

        public override bool Fingers => false;

        protected override void Start()
        {
            Material gold = Shape.Mat(Shape.Hex("#FFC02E"), .75f, .35f, .12f), blue = Shape.Mat(Shape.Hex("#2468B4"), .5f), red = Shape.Mat(Shape.Hex("#D9502E"), .4f),
                skin = Shape.Mat(Shape.Hex("#E9A85C"), .4f), dark = Shape.Mat(Shape.Hex("#2A1A2E"), .1f), ink = Shape.Mat(Shape.Hex("#1C1420"), .8f), white = Shape.Mat(Color.white, .8f, 0, .2f);
            // la caisse, debout contre le mur
            foreach (float x in new[] { -1.32f, 1.32f }) Shape.Add(transform, MeshKit.Block(new Vector3(.34f, 4.7f, 1.3f), .1f, 2), gold, new Vector3(x, 2.35f, .5f), Vector3.one);
            foreach (float y in new[] { .16f, 4.6f }) Shape.Add(transform, MeshKit.Block(new Vector3(2.9f, .36f, 1.3f), .1f, 2), gold, new Vector3(0, y, .5f), Vector3.one);
            Shape.Add(transform, MeshKit.Block(new Vector3(2.5f, 4.4f, .2f), .05f, 2), dark, new Vector3(0, 2.35f, 1), Vector3.one);
            glow = Shape.Add(transform, MeshKit.Block(new Vector3(2.2f, 4.1f, .1f), .05f, 2), Shape.Mat(Shape.Hex("#FFD76A"), .2f, 0, 2.2f), new Vector3(0, 2.35f, .92f), Vector3.zero);
            // le couvercle, avec le dessin d'un pharaon endormi
            lid = Shape.Group(transform, "Couvercle", new Vector3(-1.15f, 0, .05f));
            var f = Shape.Group(lid, "Pharaon", new Vector3(1.15f, .35f, 0));
            var body = MeshKit.Lathe(new[] { new Vector2(0, 0), new Vector2(.6f, 0), new Vector2(.68f, .25f), new Vector2(.62f, .55f), new Vector2(.86f, 1.6f), new Vector2(1.08f, 2.35f), new Vector2(.95f, 2.72f), new Vector2(.5f, 2.95f), new Vector2(0, 3) }, 32, true);
            Shape.Add(f, body, blue, Vector3.zero, new Vector3(1, 1, .42f));
            for (int i = 0; i < 5; i++) Shape.Add(f, MeshKit.Torus, i % 2 == 0 ? gold : red, new Vector3(0, .35f + i * .3f, 0), new Vector3(1.22f + i * .115f, .56f + i * .045f, .9f), new Vector3(90, 0, 0));
            Shape.Ball(f, gold, new Vector3(0, 3.15f, .02f), new Vector3(1.75f, 1.75f, .8f));
            for (int s = -1; s <= 1; s += 2)
            {
                Shape.Ball(f, gold, new Vector3(s * .68f, 2.72f, -.1f), new Vector3(.5f, 1.1f, .5f), new Vector3(0, 0, s * 10));
                Shape.Rod(f, skin, new Vector3(s * .78f, 1.95f, -.34f), new Vector3(-s * .3f, 2.2f, -.5f), .24f);
                Shape.Ball(f, white, new Vector3(s * .24f, 3.12f, -.5f), new Vector3(.3f, .16f, .1f));
                Shape.Ball(f, ink, new Vector3(s * .24f, 3.1f, -.53f), new Vector3(.32f, .07f, .1f));
            }
            Shape.Ball(f, skin, new Vector3(0, 3.05f, -.22f), new Vector3(1.05f, 1.15f, .62f));
            Shape.Ball(f, red, new Vector3(0, 2.8f, -.52f), new Vector3(.26f, .09f, .1f));
            Shape.Rod(f, blue, new Vector3(0, 2.6f, -.42f), new Vector3(0, 2.15f, -.52f), .17f);
            // les trois scarabées de la serrure
            for (int i = 0; i < 3; i++) Beetle(f, new Vector3((i - 1) * .5f, 1.35f, -.42f), .32f, gold);
            var m = Shape.Group(transform, "Momie", new Vector3(0, .3f, .55f));
            mummy = m.gameObject.AddComponent<Mummy>();
            m.gameObject.SetActive(false);
            base.Start();
        }

        public static void Beetle(Transform p, Vector3 at, float size, Material m)
        {
            var b = Shape.Group(p, "Scarabee", at); b.localScale = Vector3.one * size;
            Shape.Ball(b, m, Vector3.zero, new Vector3(.95f, 1.2f, .6f));
            Shape.Ball(b, m, new Vector3(0, .62f, -.05f), new Vector3(.6f, .42f, .4f));
            Shape.Rod(b, Shape.Mat(Shape.Hex("#8A5A12"), .5f), new Vector3(0, -.55f, -.28f), new Vector3(0, .45f, -.3f), .06f);
            for (int s = -1; s <= 1; s += 2) for (int i = -1; i <= 1; i++) Shape.Rod(b, m, new Vector3(s * .4f, i * .3f, 0), new Vector3(s * .78f, i * .48f, 0), .1f);
        }

        protected override void AlreadyWon()
        {
            base.AlreadyWon();
            lid.localRotation = Quaternion.Euler(0, 118, 0);
            glow.localScale = Vector3.one;
            mummy.gameObject.SetActive(true);
        }

        protected override IEnumerator Play()
        {
            G.cam.Focus(transform.position + new Vector3(0, 2.7f, 0), 15);
            yield return Explain();
            yield return G.board.Show(true);
            G.sound.Music("musique_enigme");
            for (int r = 0; r < rounds && !left; r++) yield return Round(r);
            G.sound.Music(G.Room.music);
            yield return G.board.Show(false);
            if (left) yield break;
            won = true;
            yield return OpenUp();
        }

        IEnumerator Round(int r)
        {
            int n = Mathf.Min(5, (level == 1 ? 3 : 4) + r), top = level == 1 ? 10 : level == 2 ? 20 : 100;
            var set = new HashSet<int>();
            while (set.Count < n) { int k = Random.Range(1, top); if (set.All(o => Mathf.Abs(o - k) > (level == 3 ? 3 : 0))) set.Add(k); }
            order.Clear(); order.AddRange(set.OrderBy(k => k));
            var mixed = set.OrderBy(_ => Random.value).ToList();
            if (mixed.SequenceEqual(order)) mixed.Reverse();
            next = errors = 0; picked = -1; bugs.Clear();

            var area = G.board.Area;
            UiKit.Clear(area);
            float gap = Mathf.Min(270, 1340f / n);
            var slots = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                // les places montent comme un escalier : petit en bas, grand en haut
                slots[i] = new Vector2((i - (n - 1) / 2f) * gap, 120 + i * 34);
                float h = 150 + i * 34;
                var step = UiKit.Centered(area, "Marche", new Vector2(slots[i].x, slots[i].y - 110 - (h - 120) / 2), new Vector2(gap - 12, h - 60));
                UiKit.Paint(step, UiKit.Sand, "rond", 1.2f);
                UiKit.Paint(UiKit.Centered(area, "Place", slots[i], Vector2.one * 190), new Color(.23f, .14f, .07f, .16f), "disque");
            }
            for (int i = 0; i < n; i++)
            {
                int k = mixed[i];
                var holder = UiKit.Centered(area, "Case " + k, new Vector2((i - (n - 1) / 2f) * gap, -245), Vector2.one * 220);
                var b = UiKit.Centered(holder, "Scarabee " + k, Vector2.zero, Vector2.one * 220);
                var edge = UiKit.Paint(UiKit.Centered(b, "Lueur", Vector2.zero, Vector2.one * 330), new Color(1, .8f, .2f, 0), "halo");
                UiKit.Paint(UiKit.Centered(b, "Image", Vector2.zero, Vector2.one * 230), Color.white, "scarabee_or");
                UiKit.Text(b, "Nombre", k.ToString(), 88, UiKit.Ink, new Vector2(0, -22), new Vector2(150, 110));
                var button = UiKit.Clickable(b, () => { if (picked < 0) picked = k; });
                bugs[k] = (holder, edge, button);
            }
            if (r == 0) G.board.Title("Du plus petit au plus grand !", "jeu_ranger");
            Select(mixed[0]);
            robotAt = Time.unscaledTime + 1.5f;

            while (next < n)
            {
                if (left |= G.board.Quit) yield break;
                Glow();
                if (picked < 0) { yield return null; continue; }
                int k = picked;
                var bug = bugs[k];
                G.sound.Say("nombre_" + k);
                if (k == order[next])
                {
                    G.Sound("piece");
                    bug.button.interactable = false;
                    bug.edge.color = new Color(1, .8f, .2f, 0);
                    bug.rect.SetAsLastSibling();
                    yield return BoardUI.Slide(bug.rect, slots[next], .35f, 60);
                    G.Sound("atterrit", .6f);
                    next++; errors = 0;
                    var rest = mixed.Where(o => bugs[o].button.interactable).ToList();
                    if (rest.Count > 0) Select(rest[0]);
                }
                else
                {
                    errors++;
                    G.Sound("faux", .7f);
                    yield return BoardUI.Shake(bug.rect);
                }
                picked = -1;
                robotAt = Time.unscaledTime + .5f;
            }
            G.Sound("juste");
            yield return new WaitForSecondsRealtime(.9f);
        }

        /// <summary>Après deux erreurs, le bon scarabée se met à briller.</summary>
        void Glow()
        {
            foreach (var b in bugs) b.Value.edge.color = new Color(1, .75f, .1f, errors > 1 && b.Key == order[next] ? .55f + Mathf.Sin(Time.unscaledTime * 6) * .35f : 0);
        }

        void Select(int k) => EventSystem.current.SetSelectedGameObject(bugs[k].button.gameObject);

        IEnumerator OpenUp()
        {
            G.cam.Shake(.15f, 1);
            G.Sound("porte");
            var light = Shape.Group(transform, "Lumiere", new Vector3(0, 2.6f, -1.6f)).gameObject.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1, .8f, .4f); light.range = 14; light.shadows = LightShadows.None;
            mummy.gameObject.SetActive(true);
            for (float t = 0; t < 1; t += Time.deltaTime / 1.3f)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                lid.localRotation = Quaternion.Euler(0, 118 * k, 0);
                glow.localScale = new Vector3(1, 1, 1) * Mathf.Clamp01(k * 1.4f);
                light.intensity = k * 26;
                if (Random.value < .4f) Fx.Dust(transform.position + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(.2f, 4), -.4f), 2);
                yield return null;
            }
            G.Sound("magie");
            Fx.Burst(transform.position + new Vector3(0, 2.6f, -.6f), new Color(1, .85f, .4f), 60, 8, .5f, 1.2f, .2f);
            yield return mummy.StepOut();
            yield return G.PlayScene("momie");
            for (float t = 1; t > .25f; t -= Time.deltaTime) { light.intensity = t * 26; yield return null; }
            if (passage) G.QuickLine("passage");
        }

        protected override void Update()
        {
            base.Update();
            if (!passage || !Closed || running || !G || !G.Playing || G.Frozen || G.Modal) return;
            var h = G.hero;
            var d = h.transform.position - transform.position; d.y = 0;
            if (d.magnitude > reach || !h.Grounded) return;
            h.talkUntil = Time.time + .1f;
            G.hud.Hint(this, transform.position + sign, "espace", "fleche");
            if (Controls.Hop) { passage = false; G.NextRoom(); }
        }

        public override void Robot(ref Controls.Fake f)
        {
            if (!G.board.Open || next >= order.Count || Time.unscaledTime < robotAt || picked >= 0) return;
            robotAt = Time.unscaledTime + 1;
            picked = errors == 0 && next == 1 ? order[order.Count - 1] : order[next];          // une petite erreur exprès
        }
    }

    /// <summary>La momie du sarcophage : toute ronde, un peu endormie, très gentille.</summary>
    public class Mummy : Speaker
    {
        Transform body, head;
        Transform[] arms;
        float wave;
        public override string Id => "momie";
        public override Vector3 Mouth => transform.position + Vector3.up * 2.5f;
        public override void Wake() { }

        void Awake()
        {
            Material cloth = Shape.Mat(Shape.Hex("#F6EBD2"), .15f), fold = Shape.Mat(Shape.Hex("#D8C49A"), .15f), night = Shape.Mat(Shape.Hex("#3A2B3E"), .2f), pink = Shape.Mat(Shape.Hex("#F59BA0"), .3f);
            transform.localRotation = Quaternion.Euler(0, 180, 0);
            body = Shape.Group(transform, "Corps");
            Shape.Ball(body, cloth, new Vector3(0, .95f, 0), new Vector3(1.2f, 1.5f, .95f));
            for (int s = -1; s <= 1; s += 2) Shape.Rod(body, cloth, new Vector3(s * .28f, .6f, 0), new Vector3(s * .3f, .08f, .06f), .42f);
            for (int i = 0; i < 4; i++) Shape.Add(body, MeshKit.Torus, fold, new Vector3(0, .5f + i * .3f, 0), new Vector3(1.02f + (i % 3 == 0 ? -.12f : .08f), .82f, .42f), new Vector3(90 + (i % 2 == 0 ? 9 : -9), 0, 0));
            head = Shape.Group(body, "Tete", new Vector3(0, 2.1f, 0));
            Shape.Ball(head, cloth, Vector3.zero, new Vector3(1.35f, 1.2f, 1.15f));
            Shape.Ball(head, night, new Vector3(0, .04f, .3f), new Vector3(1.1f, .5f, .72f));
            Shape.Eyes(head, new Vector3(0, .05f, .58f), .46f, .34f);
            for (int i = 0; i < 3; i++) Shape.Add(head, MeshKit.Torus, fold, new Vector3(0, i == 0 ? -.34f : .3f + i * .07f, 0), new Vector3(1.12f - i * .12f, .96f - i * .1f, .42f), new Vector3(90 + i * 11 - 9, 0, i * 9));
            for (int s = -1; s <= 1; s += 2) Shape.Ball(head, pink, new Vector3(s * .42f, -.22f, .47f), new Vector3(.2f, .12f, .1f));
            Shape.Rod(head, cloth, new Vector3(.5f, .4f, -.1f), new Vector3(.95f, .75f, -.2f), .16f);
            arms = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1;
                arms[i] = Shape.Group(body, "Bras", new Vector3(s * .55f, 1.35f, 0));
                Shape.Rod(arms[i], cloth, Vector3.zero, new Vector3(s * .28f, -.62f, .12f), .3f);
                Shape.Ball(arms[i], cloth, new Vector3(s * .3f, -.7f, .14f), .36f);
            }
        }

        public IEnumerator StepOut()
        {
            wave = Time.time + 6;
            Vector3 from = transform.localPosition, to = new Vector3(.9f, 0, -1.3f);
            for (float t = 0; t < 1; t += Time.deltaTime / 1.1f)
            {
                transform.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t)) + Vector3.up * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3)) * .16f;
                yield return null;
            }
        }

        void Update()
        {
            float w = Time.time;
            body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(w * 2.2f) * 3);
            head.localRotation = Quaternion.Euler(Talking ? Mathf.Sin(w * 11) * 6 : 0, Mathf.Sin(w * .9f) * 9, Mathf.Sin(w * 1.4f) * 5);
            arms[0].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(w * 2) * 6);
            arms[1].localRotation = Quaternion.Euler(0, 0, Time.time < wave || Talking ? 118 + Mathf.Sin(w * 9) * 20 : -Mathf.Sin(w * 2) * 6);
        }
    }
}
