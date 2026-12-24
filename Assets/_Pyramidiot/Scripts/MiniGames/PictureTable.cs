using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pyramidiot
{
    /// <summary>
    /// La table des puzzles. L'image est coupée en morceaux mélangés : on en choisit deux, ils changent de place.
    /// Un morceau bien placé ne bouge plus. À chaque victoire, une autre image, puis un peu plus de morceaux.
    /// </summary>
    public class PictureTable : MiniGame
    {
        public const int Pictures = 6;
        class Tile { public RectTransform rect; public Image edge; public Button button; public int home, at; }

        readonly List<Tile> tiles = new List<Tile>();
        Tile first, second;
        int cols, rows;
        float robotAt;

        public override bool Fingers => false;
        static Texture2D Image(int i) => Resources.Load<Texture2D>("Puzzles/puzzle_" + (i + 1));

        protected override void Start()
        {
            // une petite table avec quatre morceaux de couleur dessus
            Material wood = Shape.Mat(Shape.Hex("#A8703C"), .25f), dark = Shape.Mat(Shape.Hex("#7A4C28"), .25f);
            Shape.Add(transform, MeshKit.Block(new Vector3(3.2f, .26f, 2.1f), .1f, 2), wood, new Vector3(0, 1.1f, 0), Vector3.one);
            foreach (float x in new[] { -1.3f, 1.3f }) foreach (float z in new[] { -.75f, .75f }) Shape.Rod(transform, dark, new Vector3(x, 0, z), new Vector3(x, 1.05f, z), .24f);
            string[] c = { "#F2585A", "#3FA9F5", "#FFC93C", "#5CC24A" };
            for (int i = 0; i < 4; i++)
            {
                var p = Shape.Group(transform, "Morceau", new Vector3((i % 2 - .5f) * .86f + (i == 3 ? .5f : 0), 1.3f, (i / 2 - .5f) * -.86f - (i == 3 ? .1f : 0)));
                p.localRotation = Quaternion.Euler(0, i == 3 ? 24 : 0, 0);
                var m = Shape.Mat(Shape.Hex(c[i]), .4f, 0, .1f);
                Shape.Add(p, MeshKit.Block(new Vector3(.8f, .14f, .8f), .05f, 1), m, Vector3.zero, Vector3.one);
                Shape.Add(p, MeshKit.Cylinder, m, new Vector3(i % 2 == 0 ? .42f : 0, 0, i % 2 == 0 ? 0 : -.42f), new Vector3(.32f, .13f, .32f));
            }
            base.Start();
        }

        protected override IEnumerator Play()
        {
            G.cam.Focus(transform.position + new Vector3(0, 1.9f, 0), 14);
            yield return Explain();
            int wins = G.Count("puzzle_"), pic = wins % Pictures;
            cols = wins < 3 ? 3 : 4; rows = wins < 1 ? 2 : 3;
            yield return G.board.Show(true);
            G.sound.Music("musique_enigme");
            Lay(Image(pic));
            G.board.Title("Regarde bien l'image !", "jeu_regarde");
            for (float t = 0; t < 2.6f && !(left |= G.board.Quit); t += Time.unscaledDeltaTime) yield return null;
            if (!left) yield return Mix();
            if (!left) G.board.Title("Refais l'image !", "jeu_puzzle");
            robotAt = Time.unscaledTime + 1;
            while (!left && tiles.Any(t => t.at != t.home))
            {
                left |= G.board.Quit;
                if (second != null) yield return Swap();
                yield return null;
            }
            if (!left)
            {
                won = true;
                G.Mark("puzzle_" + (wins + 1));
                G.Sound("juste");
                foreach (var t in tiles) StartCoroutine(Hop(t));
                yield return new WaitForSecondsRealtime(1.6f);
            }
            G.sound.Music(G.Room.music);
            yield return G.board.Show(false);
        }

        Vector2 Spot(int i)
        {
            float w = 900f / cols, h = 675f / rows;
            return new Vector2(-210 + (i % cols - (cols - 1) / 2f) * w, ((rows - 1) / 2f - i / cols) * h);
        }

        void Lay(Texture2D picture)
        {
            tiles.Clear(); first = second = null;
            var area = G.board.Area;
            UiKit.Paint(UiKit.Centered(area, "Cadre", new Vector2(-210, 0), new Vector2(940, 715)), UiKit.Ink, "rond", 1.4f);
            for (int i = 0; i < cols * rows; i++)
            {
                var size = new Vector2(900f / cols, 675f / rows);
                var holder = UiKit.Centered(area, "Case " + i, Spot(i), size);
                var r = UiKit.Centered(holder, "Morceau " + i, Vector2.zero, size);
                var edge = UiKit.Paint(UiKit.Fill(r, "Bord"), UiKit.Paper, "rond", 3);
                var inside = UiKit.Fill(r, "Image");
                inside.offsetMin = Vector2.one * 7; inside.offsetMax = -Vector2.one * 7;
                var raw = inside.gameObject.AddComponent<RawImage>();
                raw.texture = picture; raw.raycastTarget = false;
                raw.uvRect = new Rect((float)(i % cols) / cols, 1 - (float)(i / cols + 1) / rows, 1f / cols, 1f / rows);
                var t = new Tile { rect = holder, edge = edge, home = i, at = i };
                t.button = UiKit.Clickable(r, () => Choose(t));
                t.button.interactable = false;
                tiles.Add(t);
            }
            // le modèle, en petit, reste toujours visible
            UiKit.Paint(UiKit.Centered(area, "Cadre du modele", new Vector2(490, 150), new Vector2(424, 322)), UiKit.Gold, "rond", 1.6f);
            var model = UiKit.Centered(area, "Modele", new Vector2(490, 150), new Vector2(400, 300)).gameObject.AddComponent<RawImage>();
            model.texture = picture; model.raycastTarget = false;
            UiKit.Text(area, "Texte", "Le modèle", 56, UiKit.Ink, new Vector2(490, -60), new Vector2(400, 80));
        }

        IEnumerator Mix()
        {
            int n = tiles.Count;
            var to = Enumerable.Range(0, n).ToArray();
            // aucun morceau ne reste à sa place
            for (int guard = 0; guard < 200 && to.Where((k, i) => k == i).Any(); guard++) to = to.OrderBy(_ => Random.value).ToArray();
            G.Sound("pouf");
            for (int i = 0; i < n; i++) { tiles[i].at = to[i]; StartCoroutine(BoardUI.Slide(tiles[i].rect, Spot(to[i]), .6f, 40)); }
            yield return new WaitForSecondsRealtime(.75f);
            foreach (var t in tiles) { bool ok = t.at == t.home; t.button.interactable = !ok; if (ok) t.edge.color = UiKit.Green; }
            Select();
        }

        void Choose(Tile t)
        {
            if (second != null || t.at == t.home) return;
            G.Sound("clic");
            if (first == t) { t.edge.color = UiKit.Paper; first = null; }
            else if (first == null) { first = t; t.edge.color = UiKit.Gold; t.rect.SetAsLastSibling(); }
            else second = t;
        }

        IEnumerator Swap()
        {
            Tile a = first, b = second;
            (a.at, b.at) = (b.at, a.at);
            a.rect.SetAsLastSibling();
            StartCoroutine(BoardUI.Slide(b.rect, Spot(b.at), .3f));
            yield return BoardUI.Slide(a.rect, Spot(a.at), .32f, 30);
            bool good = false;
            foreach (var t in new[] { a, b })
            {
                bool ok = t.at == t.home;
                t.edge.color = ok ? UiKit.Green : UiKit.Paper;
                t.button.interactable = !ok;
                if (ok) { good = true; StartCoroutine(Hop(t)); }
            }
            G.Sound(good ? "piece" : "atterrit", .8f);
            first = second = null;
            Select();
        }

        /// <summary>Choisit un morceau encore à placer, le plus près possible du dernier.</summary>
        void Select()
        {
            var on = EventSystem.current.currentSelectedGameObject;
            var was = tiles.FirstOrDefault(t => t.button.gameObject == on);
            var spot = was != null ? was.rect.anchoredPosition : new Vector2(-900, 900);
            var t2 = tiles.Where(t => t.button.interactable).OrderBy(t => (t.rect.anchoredPosition - spot).sqrMagnitude).FirstOrDefault();
            if (t2 != null) EventSystem.current.SetSelectedGameObject(t2.button.gameObject);
        }

        static IEnumerator Hop(Tile t)
        {
            for (float k = 0; k < 1 && t.rect; k += Time.unscaledDeltaTime / .4f) { t.rect.localScale = Vector3.one * (1 + Mathf.Sin(k * Mathf.PI) * .09f); yield return null; }
            if (t.rect) t.rect.localScale = Vector3.one;
        }

        public override void Robot(ref Controls.Fake f)
        {
            if (Time.unscaledTime < robotAt || second != null || !tiles.Any(t => t.button && t.button.interactable)) return;
            robotAt = Time.unscaledTime + .4f;
            if (first == null) Choose(tiles.First(t => t.at != t.home));
            else Choose(tiles.First(t => t.at == first.home));
        }
    }
}
