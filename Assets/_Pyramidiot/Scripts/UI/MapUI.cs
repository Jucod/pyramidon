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
    /// La carte d'une aventure : toutes les étapes empilées, du bas vers le haut. On choisit où aller,
    /// et l'on voit les trésors qui restent à trouver dans les salles déjà visitées.
    /// </summary>
    public class MapUI : MonoBehaviour
    {
        class Stage { public Button button; public Image fill, edge; public int step; public Room room; public Vector2 side; }

        RectTransform root, tower, marker, info, prizes;
        CanvasGroup group;
        TextMeshProUGUI title, kind;
        Button village;
        readonly List<Stage> stages = new List<Stage>();
        int reached, shown;
        bool chosen;

        public bool Open { get; private set; }
        /// <summary>L'étape choisie, ou -1 pour rentrer au village.</summary>
        public int Picked { get; private set; }

        public void Build(Transform canvas)
        {
            root = UiKit.Fill(canvas, "Carte");
            group = root.gameObject.AddComponent<CanvasGroup>();
            UiKit.Paint(UiKit.Fill(root, "Nuit"), UiKit.Hex("#1D1420")).raycastTarget = true;
            UiKit.Paint(UiKit.Centered(root, "Lueur", new Vector2(-400, -40), Vector2.one * 1700), new Color(1, .75f, .35f, .28f), "halo");
            tower = UiKit.Fill(root, "Etages");
            info = UiKit.Panel(root, "Panneau", new Vector2(520, 120), new Vector2(760, 560), UiKit.Paper, UiKit.Gold, 12, .6f);
            kind = UiKit.Text(info, "Genre", "", 70, UiKit.Red, new Vector2(0, 196), new Vector2(680, 90));
            title = UiKit.Text(info, "Nom", "", 92, UiKit.Ink, new Vector2(0, 68), new Vector2(680, 170));
            title.textWrappingMode = TextWrappingModes.Normal;
            prizes = UiKit.Centered(info, "Tresors", new Vector2(0, -130), new Vector2(680, 200));
            village = UiKit.BigButton(root, "Village", new Vector2(520, -330), new Vector2(480, 130), UiKit.Blue, () => Pick(-1));
            root.gameObject.SetActive(false);
        }

        void Pick(int step)
        {
            if (chosen || step > reached) return;
            chosen = true; Picked = step;
        }

        /// <summary>Montre la carte. Le chat saute de l'étape « from » à la dernière étape atteinte, puis on choisit.</summary>
        public IEnumerator Choose(World w, int from, int last)
        {
            var g = Game.I;
            Open = true; chosen = false; reached = Mathf.Max(last, g.Reached(w)); shown = -1;
            Draw(w);
            root.gameObject.SetActive(true);
            g.hud.Show(false);
            Vector2 a = stages[from].side, b = stages[last].side;
            marker.anchoredPosition = a;
            EventSystem.current.SetSelectedGameObject(stages[last].button.gameObject);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .3f) { group.alpha = t; yield return null; }
            group.alpha = 1;
            if (from != last)
            {
                g.Sound("saut");
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .7f)
                {
                    marker.anchoredPosition = Vector2.Lerp(a, b, Mathf.SmoothStep(0, 1, t)) + new Vector2(-Mathf.Sin(t * Mathf.PI) * 60, Mathf.Sin(t * Mathf.PI) * 50);
                    yield return null;
                }
                g.Sound("juste", .7f);
            }
            float ready = Time.unscaledTime;
            while (!chosen)
            {
                Look(b, ready);
                yield return null;
            }
            g.Sound("clic");
            for (float t = 1; t > 0; t -= Time.unscaledDeltaTime / .2f) { group.alpha = t; yield return null; }
            root.gameObject.SetActive(false);
            Open = false;
        }

        void Look(Vector2 rest, float ready)
        {
            var on = EventSystem.current.currentSelectedGameObject;
            if (!on || !on.activeInHierarchy) EventSystem.current.SetSelectedGameObject(on = stages[Mathf.Clamp(shown, 0, reached)].button.gameObject);
            var s = stages.FirstOrDefault(k => k.button.gameObject == on);
            if (s != null && s.step != shown) { shown = s.step; Describe(s); if (Time.unscaledTime > ready + .2f) Game.I.Sound("clic", .5f); }
            var to = s != null ? s.side : rest;
            marker.anchoredPosition = Vector2.Lerp(marker.anchoredPosition, to + Vector2.up * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4)) * 8, 12 * Time.unscaledDeltaTime);
            foreach (var k in stages) k.edge.color = k == s ? Color.white : UiKit.Ink;
            if (Controls.Pause) Pick(-1);
            if (Controls.fake.HasValue && Controls.Confirm && s != null) Pick(s.step);
        }

        // ------------------------------------------------------------ dessin
        void Draw(World w)
        {
            UiKit.Clear(tower); stages.Clear();
            bool castle = w == World.Castle;
            var g = Game.I;
            int first = g.First(w), n = g.Steps(w);
            var puzzles = Enumerable.Range(0, n).Where(i => !g.rooms[first + i].adventure).ToList();
            float y = -440;
            if (castle)
            {
                float top = y + Enumerable.Range(0, n).Sum(i => Height(g.rooms[first + i]) + 8);
                var roof = UiKit.Centered(tower, "Toit", new Vector2(-430, top + 78), new Vector2(560, 190));
                UiKit.Paint(roof, UiKit.Hex("#C0392B"), "queue").preserveAspect = false;
                roof.localRotation = Quaternion.Euler(0, 0, 180);
            }
            for (int i = 0; i < n; i++)
            {
                var room = g.rooms[first + i];
                float h = Height(room), width = castle ? 470 - (room.adventure ? 60 : 0) : 900 - 660f / (n - 1) * i;
                var r = UiKit.Centered(tower, room.title, new Vector2(-430, y + h / 2), new Vector2(width, h));
                y += h + 8;
                var s = new Stage { step = i, room = room, side = new Vector2(-430 - width / 2 - 74, y - h / 2 + 2) };
                s.edge = UiKit.Paint(UiKit.Fill(r, "Bord"), UiKit.Ink, "rond", 1.9f);
                var inside = UiKit.Fill(r, "Fond"); inside.offsetMin = Vector2.one * 6; inside.offsetMax = -Vector2.one * 6;
                bool open = i <= reached;
                s.fill = UiKit.Paint(inside, !open ? UiKit.Hex(castle ? "#56607A" : "#6E5236") : room.adventure ? UiKit.Hex("#7BC95E") : UiKit.Hex(castle ? "#C7D0E2" : "#F4C667"), "rond", 2.1f);
                if (!open) UiKit.Paint(UiKit.Centered(r, "Cadenas", Vector2.zero, Vector2.one * 46), new Color(1, 1, 1, .4f), "cadenas");
                else if (room.adventure) UiKit.Text(r, "Texte", "Aventure", 44, Color.white, Vector2.zero, new Vector2(width - 40, h - 8));
                else UiKit.Text(r, "Numero", i == 0 ? "Entrée" : room.number.ToString(), i == 0 ? 50 : 66, UiKit.Ink, Vector2.zero, new Vector2(width - 40, h - 6));
                int left = open ? Prizes(room).Count(p => !p.found) : 0;
                if (left > 0) UiKit.Paint(UiKit.Centered(r, "Reste", new Vector2(width / 2 - 50, 0), Vector2.one * 62), Color.white, "coffre");
                int step = i;
                s.button = UiKit.Clickable(r, () => Pick(step));
                s.button.interactable = open;
                stages.Add(s);
            }
            for (int i = 0; i <= reached && i < n; i++)
                stages[i].button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = i < reached ? stages[Mathf.Min(i + 1, n - 1)].button : null, selectOnDown = i > 0 ? stages[i - 1].button : village, selectOnRight = village };
            village.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = stages[Mathf.Min(reached, n - 1)].button, selectOnUp = stages[Mathf.Min(reached, n - 1)].button };
            marker = UiKit.Centered(tower, "Chat", Vector2.zero, Vector2.one * 118);
            UiKit.Picture(marker, "chat", Vector2.zero, 118);
        }

        static float Height(Room r) => r.adventure ? 74 : 104;

        struct Prize { public string icon; public bool found; }

        /// <summary>Les cadeaux cachés d'une salle : coffres magiques, cachettes et gros monstre.</summary>
        static List<Prize> Prizes(Room r)
        {
            var g = Game.I;
            var list = r.GetComponentsInChildren<PuzzleSpot>(true).Where(p => p.reward != Power.None).Select(p => new Prize { icon = Icon(p.reward), found = g.Done(p.id) }).ToList();
            list.AddRange(r.GetComponentsInChildren<TreasureChest>(true).Where(t => !string.IsNullOrEmpty(t.id)).Select(t => new Prize { icon = "coffre", found = g.Done(t.id) }));
            return list;
        }

        static string Icon(Power p) => Wardrobe.For(p)?.icon ?? RewardUI.Describe(p, 1).sprite;

        void Describe(Stage s)
        {
            kind.text = s.room.adventure ? "Aventure !" : s.step == 0 ? "Entrée" : "Salle " + s.room.number;
            kind.color = s.room.adventure ? UiKit.Green : UiKit.Red;
            title.text = s.room.title;
            UiKit.Clear(prizes);
            var list = Prizes(s.room);
            for (int i = 0; i < list.Count; i++)
            {
                var r = UiKit.Centered(prizes, "Tresor", new Vector2((i - (list.Count - 1) / 2f) * 158, 0), new Vector2(144, 144));
                UiKit.Paint(r, UiKit.Sand, "rond", .9f);
                var pic = UiKit.Paint(UiKit.Centered(r, "Image", Vector2.zero, Vector2.one * 112), list[i].found ? Color.white : new Color(.2f, .12f, .08f, .3f), list[i].icon);
                if (list[i].found && list[i].icon == "coeur") pic.color = UiKit.Hex("#F2385A");
                if (!list[i].found) continue;
                var ok = UiKit.Centered(r, "Gagne", new Vector2(54, -54), Vector2.one * 56);
                UiKit.Paint(ok, UiKit.Green, "disque");
                UiKit.Paint(UiKit.Centered(ok, "Coche", Vector2.zero, Vector2.one * 36), Color.white, "coche");
            }
        }
    }
}
