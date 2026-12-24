using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pyramidon
{
    /// <summary>
    /// Le tableau des meilleurs scores. Avant de jouer, il demande « pour s'amuser » ou « record » ;
    /// après un record, il montre le score et chacun signe avec son image.
    /// </summary>
    public class RecordUI : MonoBehaviour
    {
        public enum Reply { None, Fun, Record, Leave }

        RectTransform root, list, faces;
        CanvasGroup group;
        TextMeshProUGUI title, big;
        Button fun, record, leave;
        readonly List<Button> signs = new List<Button>();
        readonly List<Image> rings = new List<Image>();
        Image glow;
        Records.Score mine;
        string game;

        public bool Open { get; private set; }
        /// <summary>Ce que l'enfant a choisi.</summary>
        public Reply Answer { get; private set; }
        Game G => Game.I;

        public void Build(Transform canvas)
        {
            root = UiKit.Fill(canvas, "Records");
            group = root.gameObject.AddComponent<CanvasGroup>();
            UiKit.Paint(UiKit.Fill(root, "Voile"), new Color(.09f, .05f, .03f, .66f)).raycastTarget = true;
            var panel = UiKit.Panel(root, "Tableau", Vector2.zero, new Vector2(1600, 960), UiKit.Paper, UiKit.Gold, 14, .55f);
            var band = UiKit.Centered(panel, "Bandeau", new Vector2(0, 386), new Vector2(1520, 136));
            UiKit.Paint(band, UiKit.Blue, "rond", .8f);
            title = UiKit.Text(band, "Titre", "", 80, Color.white, Vector2.zero, new Vector2(1400, 120));

            // à gauche, les cinq meilleurs
            var frame = UiKit.Panel(panel, "Liste", new Vector2(-370, -70), new Vector2(760, 740), UiKit.Hex("#FFE2A6"), UiKit.Ink, 8, .7f);
            list = UiKit.Fill(frame, "Lignes");

            // à droite, les boutons, ou le score qu'on vient de faire
            glow = UiKit.Paint(UiKit.Centered(panel, "Halo", new Vector2(400, 190), Vector2.one * 520), new Color(1, .8f, .3f, .75f), "halo");
            big = UiKit.Text(panel, "Score", "", 210, UiKit.Red, new Vector2(400, 190), new Vector2(560, 220));
            fun = UiKit.BigButton(panel, "Pour s'amuser", new Vector2(400, 150), new Vector2(660, 168), UiKit.Green, () => Choose(Reply.Fun));
            record = UiKit.BigButton(panel, "Record !", new Vector2(400, -60), new Vector2(660, 168), UiKit.Hex("#E8842A"), () => Choose(Reply.Record));
            leave = UiKit.BigButton(panel, "Sortir", new Vector2(400, -345), new Vector2(420, 130), UiKit.Hex("#8A5A3A"), () => Choose(Reply.Leave));

            faces = UiKit.Centered(panel, "Images", new Vector2(400, -40), new Vector2(720, 240));
            UiKit.Text(faces, "Question", "Choisis ton image", 50, UiKit.Ink, new Vector2(0, 92), new Vector2(700, 64));
            for (int i = 0; i < Records.Faces.Length; i++)
            {
                string who = Records.Faces[i];
                var r = UiKit.Centered(faces, who, new Vector2((i - (Records.Faces.Length - 1) / 2f) * 102, -4), Vector2.one * 98);
                rings.Add(UiKit.Paint(UiKit.Fill(r, "Rond"), UiKit.Sand, "disque"));
                UiKit.Picture(r, who, Vector2.zero, 72);
                signs.Add(UiKit.Clickable(r, () => Sign(who)));
            }
            root.gameObject.SetActive(false);
        }

        void Choose(Reply r) { if (Open) Answer = r; }

        void Sign(string who)
        {
            if (mine == null) return;
            G.Sound("clic");
            Records.Sign(mine, who);
            Fill();
        }

        void Fill()
        {
            UiKit.Clear(list);
            var scores = Records.Of(game);
            string[] medals = { "#FFC93C", "#C9D3DE", "#D98F4E", "#E8CFA0", "#E8CFA0" };
            for (int i = 0; i < Records.Rows; i++)
            {
                var s = i < scores.Count ? scores[i] : null;
                var row = UiKit.Centered(list, "Ligne", new Vector2(0, 276 - i * 138), new Vector2(700, 124));
                UiKit.Paint(row, s != null && s == mine ? UiKit.Hex("#FFD65C") : new Color(1, 1, 1, s == null ? .28f : .6f), "rond", .9f);
                UiKit.Paint(UiKit.Centered(row, "Medaille", new Vector2(-282, 0), Vector2.one * 96), UiKit.Hex(medals[i]), "disque");
                UiKit.Text(row, "Rang", (i + 1).ToString(), 62, UiKit.Ink, new Vector2(-282, 0), Vector2.one * 90);
                if (s == null) { UiKit.Text(row, "Vide", "...", 60, new Color(.23f, .14f, .07f, .35f), new Vector2(40, 8), new Vector2(300, 90)); continue; }
                UiKit.Picture(row, s.who, new Vector2(-150, 0), 104);
                UiKit.Text(row, "Points", s.points.ToString(), 92, UiKit.Ink, new Vector2(120, 0), new Vector2(380, 116));
            }
            for (int i = 0; i < rings.Count; i++) rings[i].color = mine != null && Records.Faces[i] == mine.who ? UiKit.Green : UiKit.Sand;
        }

        static void Select(Button b) => EventSystem.current.SetSelectedGameObject(b.gameObject);

        /// <summary>Avant de jouer : pour s'amuser, ou pour battre le record ?</summary>
        public IEnumerator Ask(string id, string name)
        {
            game = id; mine = null;
            Buttons(false);
            title.text = name;
            yield return Show(fun, "records_choix");
        }

        /// <summary>Après un record : le score, le tableau, et on recommence ou pas.</summary>
        public IEnumerator Board(string id, int points)
        {
            game = id;
            int before = Records.Best(id);
            mine = Records.Add(id, points);
            bool best = mine != null && points > before;
            Buttons(true);
            faces.gameObject.SetActive(mine != null);
            big.text = points.ToString();
            title.text = best ? "Nouveau record !" : "Bien joué !";
            if (best) G.Sound("fanfare");
            yield return Show(record, best ? "records_nouveau" : "records_bravo");
        }

        void Buttons(bool after)
        {
            fun.gameObject.SetActive(!after);
            big.gameObject.SetActive(after); glow.gameObject.SetActive(after); faces.gameObject.SetActive(after);
            ((RectTransform)record.transform).anchoredPosition = after ? new Vector2(400, -215) : new Vector2(400, -90);
            ((RectTransform)record.transform).sizeDelta = after ? new Vector2(560, 150) : new Vector2(660, 190);
            ((RectTransform)leave.transform).anchoredPosition = after ? new Vector2(400, -372) : new Vector2(400, -330);
            record.GetComponentInChildren<TextMeshProUGUI>().text = after ? "Encore !" : "Record !";
        }

        IEnumerator Show(Button first, string voice)
        {
            Fill();
            Answer = Reply.None; Open = true;
            root.gameObject.SetActive(true);
            G.hud.Show(false);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .22f) { group.alpha = t; yield return null; }
            group.alpha = 1;
            G.sound.Say(voice);
            yield return null;                                 // l'appui qui a ouvert le tableau ne doit pas y répondre
            Select(first);
            while (Answer == Reply.None)
            {
                var on = EventSystem.current.currentSelectedGameObject;
                if (!on || !on.activeInHierarchy) Select(first);
                if (Controls.Pause) Answer = Reply.Leave;
                if (Controls.fake.HasValue && Controls.Confirm) ExecuteEvents.Execute(on, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                yield return null;
            }
            G.sound.Hush();
            for (float t = 1; t > 0; t -= Time.unscaledDeltaTime / .18f) { group.alpha = t; yield return null; }
            root.gameObject.SetActive(false);
            Open = false;
            G.hud.Show(true);
        }

        /// <summary>Pour le testeur automatique.</summary>
        public void Test(Reply r) => Choose(r);
    }
}
