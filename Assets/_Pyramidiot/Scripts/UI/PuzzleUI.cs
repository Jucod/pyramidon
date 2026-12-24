using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pyramidiot
{
    /// <summary>
    /// L'écran des énigmes : une consigne en grosses lettres, lue à voix haute, et de gros boutons.
    /// Se tromper ne coûte rien : le mauvais choix s'efface et un indice apparaît.
    /// </summary>
    public class PuzzleUI : MonoBehaviour
    {
        class Choice
        {
            public RectTransform rect;
            public Image fill, edge;
            public bool dead;
            public int index;
        }

        RectTransform root, panel, stage, answers, progress, hintBox;
        CanvasGroup group;
        TextMeshProUGUI title, hintText, formula;       // formula : le mot ou le calcul à compléter
        RectTransform hole;                              // la case vide d'une suite
        Exercise current;
        readonly List<Choice> choices = new List<Choice>();
        int picked = -1, cursor = -1;
        bool open;

        public Exercise Current => open ? current : null;
        /// <summary>Répondre par le code (testeur automatique).</summary>
        public void Answer(int index) => picked = index;

        public void Build(Transform canvas)
        {
            root = UiKit.Fill(canvas, "Enigme");
            group = root.gameObject.AddComponent<CanvasGroup>();
            UiKit.Paint(UiKit.Fill(root, "Voile"), new Color(.09f, .05f, .03f, .62f));
            panel = UiKit.Panel(root, "Papyrus", new Vector2(0, -8), new Vector2(1500, 930), UiKit.Paper, UiKit.Gold, 14, .55f);
            var band = UiKit.Centered(panel, "Bandeau", new Vector2(0, 368), new Vector2(1420, 142));
            UiKit.Paint(band, UiKit.Blue, "rond", .8f);
            title = UiKit.Text(band, "Consigne", "", 74, Color.white, new Vector2(50, 0), new Vector2(1150, 126));
            var speaker = UiKit.Centered(band, "Ecouter", new Vector2(-635, 0), new Vector2(112, 112));
            UiKit.Paint(speaker, UiKit.Gold, "disque").raycastTarget = true;
            UiKit.Paint(UiKit.Centered(speaker, "Icone", new Vector2(2, 0), new Vector2(66, 66)), UiKit.Ink, "son");
            OnClick(speaker, () => Game.I.sound.Say(current?.voix));
            progress = UiKit.Centered(panel, "Avancement", new Vector2(0, 478), new Vector2(500, 80));
            stage = UiKit.Centered(panel, "Scene", new Vector2(0, 90), new Vector2(1380, 420));
            answers = UiKit.Centered(panel, "Reponses", new Vector2(0, -280), new Vector2(1380, 260));
            hintBox = UiKit.Panel(root, "Indice", new Vector2(0, -480), new Vector2(1000, 96), UiKit.Gold, UiKit.Ink, 6, .9f);
            hintText = UiKit.Text(hintBox, "Texte", "", 48, UiKit.Ink, Vector2.zero, new Vector2(950, 84));
            hintBox.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
        }

        static void OnClick(RectTransform r, System.Action act)
        {
            var t = r.gameObject.AddComponent<EventTrigger>();
            var e = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            e.callback.AddListener(_ => act());
            t.triggers.Add(e);
        }

        // ------------------------------------------------------------ déroulement
        public IEnumerator Run(List<Exercise> list)
        {
            open = true;
            current = list[0];
            root.gameObject.SetActive(true);
            UiKit.Clear(stage); UiKit.Clear(answers);
            title.text = "";
            DrawProgress(list.Count, 0);
            for (float t = 0; t < 1; t += Time.deltaTime / .35f)
            {
                group.alpha = t;
                panel.localScale = Vector3.one * Mathf.Lerp(.7f, 1, UiKit.Pop(t));
                yield return null;
            }
            group.alpha = 1; panel.localScale = Vector3.one;

            for (int i = 0; i < list.Count; i++)
            {
                yield return Ask(list[i]);
                DrawProgress(list.Count, i + 1);
                yield return new WaitForSeconds(.55f);
            }

            for (float t = 1; t > 0; t -= Time.deltaTime / .25f)
            {
                group.alpha = t;
                yield return null;
            }
            root.gameObject.SetActive(false);
            open = false;
        }

        IEnumerator Ask(Exercise e)
        {
            current = e;
            hintBox.gameObject.SetActive(false);
            title.text = e.consigne;
            DrawStage(e);
            DrawChoices(e);
            Game.I.sound.Say(e.voix);
            picked = -1; cursor = -1;
            int tries = 0;
            yield return null;                       // l'appui précédent ne doit pas répondre
            while (true)
            {
                ReadKeys();
                if (picked < 0 || picked >= choices.Count || choices[picked].dead) { picked = -1; yield return null; continue; }
                var c = choices[picked];
                bool good = picked == e.bonne;
                picked = -1;
                if (good)
                {
                    Progress.Record(e, tries);
                    Game.I.sound.Play("juste");
                    int k = Random.Range(0, PuzzleBank.Bravos.Length);
                    title.text = PuzzleBank.Bravos[k];
                    Complete(e);
                    yield return Celebrate(c);
                    Game.I.sound.Say("bravo_" + (k + 1));
                    yield return new WaitForSeconds(.95f);
                    yield break;
                }
                tries++;
                c.dead = true;
                Game.I.sound.Play("faux");
                int r = Random.Range(0, PuzzleBank.Retries.Length);
                hintText.text = string.IsNullOrEmpty(e.indice) ? PuzzleBank.Retries[r] : e.indice;
                hintBox.gameObject.SetActive(true);
                yield return Shake(c);
                Game.I.sound.Say("essai_" + (r + 1));
                cursor = -1;
            }
        }

        void ReadKeys()
        {
            if (Controls.Digit > 0) picked = Controls.Digit - 1;
            if (Controls.MenuStep != 0)
            {
                for (int i = 0; i < choices.Count; i++)
                {
                    cursor = cursor < 0 ? (Controls.MenuStep > 0 ? 0 : choices.Count - 1) : (cursor + Controls.MenuStep + choices.Count) % choices.Count;
                    if (!choices[cursor].dead) break;
                }
                Game.I.sound.Play("clic", .5f);
            }
            if (Controls.Confirm && cursor >= 0) picked = cursor;
            for (int i = 0; i < choices.Count; i++)
            {
                bool on = i == cursor && !choices[i].dead;
                choices[i].edge.color = on ? UiKit.Red : UiKit.Ink;
                choices[i].rect.localScale = Vector3.Lerp(choices[i].rect.localScale, Vector3.one * (on ? 1.09f : 1), 14 * Time.deltaTime);
            }
        }

        // ------------------------------------------------------------ réponses
        void DrawChoices(Exercise e)
        {
            UiKit.Clear(answers);
            choices.Clear();
            int n = e.choix.Length;
            float w = Mathf.Min(390, 1300f / n - 30), step = w + 44;
            for (int i = 0; i < n; i++)
            {
                int index = i;
                var r = UiKit.Centered(answers, "Choix" + (i + 1), new Vector2((i - (n - 1) / 2f) * step, 0), new Vector2(w, 236));
                var shadow = UiKit.Fill(r, "Ombre");
                shadow.offsetMin = new Vector2(0, -12); shadow.offsetMax = new Vector2(0, -12);
                UiKit.Paint(shadow, new Color(.35f, .2f, .08f, .4f), "rond", .8f);
                var edge = UiKit.Paint(UiKit.Fill(r, "Bord"), UiKit.Ink, "rond", .8f);
                var inside = UiKit.Fill(r, "Fond");
                inside.offsetMin = Vector2.one * 7; inside.offsetMax = -Vector2.one * 7;
                var fill = UiKit.Paint(inside, UiKit.Sand, "rond", .9f);
                fill.raycastTarget = true;
                string v = e.choix[i];
                if (v.StartsWith("img:")) UiKit.Picture(r, v.Substring(4), Vector2.zero, 196);
                else UiKit.Text(r, "Valeur", v, 132, UiKit.Ink, Vector2.zero, new Vector2(w - 40, 210));
                // petit chiffre dans le coin : on peut aussi répondre au clavier
                var badge = UiKit.Centered(r, "Touche", new Vector2(-w / 2 + 14, 104), new Vector2(54, 54));
                UiKit.Paint(badge, UiKit.Blue, "disque");
                UiKit.Text(badge, "N", (i + 1).ToString(), 34, Color.white, Vector2.zero, new Vector2(50, 50));
                OnClick(inside, () => picked = index);
                choices.Add(new Choice { rect = r, fill = fill, edge = edge, index = i });
            }
        }

        IEnumerator Celebrate(Choice c)
        {
            c.fill.color = Color.Lerp(UiKit.Green, Color.white, .35f);
            c.edge.color = UiKit.Green;
            var rays = UiKit.Centered(answers, "Rayons", c.rect.anchoredPosition, Vector2.one * 640);
            var img = UiKit.Paint(rays, new Color(1, .82f, .25f, .9f), "rayons");
            rays.SetAsFirstSibling();
            var sparks = new List<(RectTransform, Vector2)>();
            for (int i = 0; i < 16; i++)
            {
                var s = UiKit.Centered(answers, "Etincelle", c.rect.anchoredPosition, Vector2.one * Random.Range(26, 56));
                UiKit.Paint(s, Color.Lerp(UiKit.Gold, UiKit.Red, Random.value * .5f), "halo");
                float a = i * Mathf.PI / 8 + Random.value * .3f;
                sparks.Add((s, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(500, 900)));
            }
            for (float t = 0; t < 1; t += Time.deltaTime / .6f)
            {
                c.rect.localScale = Vector3.one * (1 + Mathf.Sin(t * Mathf.PI) * .22f);
                rays.localRotation = Quaternion.Euler(0, 0, t * 60);
                img.color = new Color(1, .82f, .25f, .9f * (1 - t));
                foreach (var (r, v) in sparks)
                {
                    r.anchoredPosition += (v * (1 - t) + Vector2.down * 500 * t) * Time.deltaTime;
                    r.localScale = Vector3.one * (1 - t);
                }
                yield return null;
            }
            c.rect.localScale = Vector3.one;
        }

        IEnumerator Shake(Choice c)
        {
            c.fill.color = new Color(.82f, .76f, .66f, .6f);
            c.edge.color = new Color(.5f, .42f, .34f, .5f);
            var p = c.rect.anchoredPosition;
            for (float t = 0; t < 1; t += Time.deltaTime / .4f)
            {
                c.rect.anchoredPosition = p + Vector2.right * Mathf.Sin(t * 32) * 16 * (1 - t);
                yield return null;
            }
            c.rect.anchoredPosition = p;
            c.rect.gameObject.AddComponent<CanvasGroup>().alpha = .45f;
        }

        void DrawProgress(int total, int done)
        {
            UiKit.Clear(progress);
            for (int i = 0; i < total; i++)
            {
                var r = UiKit.Centered(progress, "Scarabee", new Vector2((i - (total - 1) / 2f) * 108, 0), Vector2.one * 92);
                UiKit.Paint(r, i < done ? UiKit.Gold : UiKit.Hex("#8C6A48"), "disque");
                var p = UiKit.Picture(r, Game.I.World == World.Castle ? "bouclier" : "scarabee", Vector2.zero, 66);
                p.color = i < done ? Color.white : new Color(.25f, .17f, .1f, .55f);
            }
        }

        // ------------------------------------------------------------ dessin de l'énigme
        void DrawStage(Exercise e)
        {
            UiKit.Clear(stage);
            formula = null; hole = null;
            switch (e.visuel)
            {
                case "objets": Grid(stage, e.objets[0], e.nombre, Vector2.zero, 150, 5); break;
                case "addition":
                    Grid(stage, e.objets[0], e.nombre, new Vector2(-370, 60), 118, 3);
                    Grid(stage, e.objets[0], e.nombre2, new Vector2(370, 60), 118, 3);
                    UiKit.Text(stage, "Plus", "+", 180, UiKit.Red, new Vector2(0, 70), new Vector2(200, 220));
                    formula = UiKit.Text(stage, "Calcul", e.texte, 96, UiKit.Ink, new Vector2(0, -160), new Vector2(900, 110));
                    break;
                case "complement": Complement(e); break;
                case "dizaines": Tens(e.nombre, e.nombre2); break;
                case "suite": Sequence(e); break;
                case "mot":
                    Card(e.objets[0], new Vector2(-440, 0), 360);
                    formula = UiKit.Text(stage, "Mot", Hole(e.texte), 190, UiKit.Ink, new Vector2(205, 0), new Vector2(860, 300));
                    break;
                case "image": Card(e.objets[0], Vector2.zero, 390); break;
                case "pieces": Coins(e.objets); break;
                case "probleme": Problem(e); break;
                default:
                    formula = UiKit.Text(stage, "Texte", Hole(e.texte), e.texte.Length > 14 ? 120 : 220, UiKit.Ink, Vector2.zero, new Vector2(1340, 380));
                    break;
            }
        }

        /// <summary>La partie effacée devient un trou coloré bien visible.</summary>
        static string Hole(string t) => t.Replace("_", "<color=#D9402E>__</color>");

        /// <summary>Une fois trouvé, on montre le mot, le calcul ou la suite en entier : c'est là qu'on apprend.</summary>
        void Complete(Exercise e)
        {
            string answer = e.choix[e.bonne];
            if (e.visuel == "dizaines")
            {
                foreach (RectTransform cube in stage) cube.anchoredPosition += Vector2.left * 230;      // on fait de la place
                UiKit.Text(stage, "Calcul", $"{e.nombre * 10} + {e.nombre2} = <color=#2F9E57>{answer}</color>", 84, UiKit.Ink, new Vector2(430, 0), new Vector2(500, 200));
            }
            else if (hole)
            {
                float s = hole.sizeDelta.x;
                UiKit.Clear(hole);
                hole.GetComponent<Image>().color = UiKit.Green;
                if (answer.StartsWith("img:")) UiKit.Picture(hole, answer.Substring(4), Vector2.zero, s * .8f);
                else UiKit.Text(hole, "Valeur", answer, s * .56f, Color.white, Vector2.zero, Vector2.one * s * .92f);
            }
            else if (formula && !answer.StartsWith("img:"))
                formula.text = e.texte.Replace(e.texte.Contains("_") ? "_" : "?", "<color=#2F9E57><noparse>" + answer + "</noparse></color>");
        }

        /// <summary>La monnaie : des pièces d'un et deux euros, les unes à côté des autres.</summary>
        void Coins(string[] pics)
        {
            int perRow = pics.Length > 6 ? (pics.Length + 1) / 2 : pics.Length, rows = pics.Length > 6 ? 2 : 1;
            float s = Mathf.Min(rows > 1 ? 185 : 260, 1300f / perRow - 16);
            for (int i = 0; i < pics.Length; i++)
            {
                int row = i / perRow, inRow = Mathf.Min(perRow, pics.Length - row * perRow);
                UiKit.Picture(stage, pics[i], new Vector2((i % perRow - (inRow - 1) / 2f) * (s + 16), ((rows - 1) / 2f - row) * (s + 14)), s);
            }
        }

        void Card(string pic, Vector2 pos, float size)
        {
            var r = UiKit.Centered(stage, "Carte", pos, Vector2.one * size);
            UiKit.Paint(r, UiKit.Sand, "rond", .7f);
            UiKit.Picture(r, pic, Vector2.zero, size * .82f);
        }

        /// <summary>Rangées de 5, comme sur les doigts de la main.</summary>
        static void Grid(Transform parent, string pic, int n, Vector2 center, float size, int perRow)
        {
            int rows = (n + perRow - 1) / perRow;
            for (int i = 0; i < n; i++)
            {
                int row = i / perRow, inRow = Mathf.Min(perRow, n - row * perRow);
                var p = center + new Vector2((i % perRow - (inRow - 1) / 2f) * size * 1.14f, ((rows - 1) / 2f - row) * size * 1.12f);
                UiKit.Picture(parent, pic, p, size);
            }
        }

        void Complement(Exercise e)
        {
            int total = e.nombre2, perRow = total > 10 ? 10 : 5;
            float s = total > 10 ? 112 : 128;
            for (int i = 0; i < total; i++)
            {
                int row = i / perRow, rows = (total + perRow - 1) / perRow;
                var r = UiKit.Centered(stage, "Case", new Vector2((i % perRow - (perRow - 1) / 2f) * (s + 10), 70 + ((rows - 1) / 2f - row) * (s + 10)), Vector2.one * s);
                bool full = i < e.nombre;
                UiKit.Paint(r, full ? UiKit.Sand : UiKit.Hex("#E9D3A6"), full ? "rond" : "rond_bord", 1.2f);
                if (full) UiKit.Picture(r, e.objets[0], Vector2.zero, s * .8f);
            }
            formula = UiKit.Text(stage, "Calcul", e.texte, 92, UiKit.Ink, new Vector2(0, -160), new Vector2(900, 104));
        }

        void Tens(int tens, int units)
        {
            // barres de dix cubes et cubes isolés, comme en classe
            const float c = 33;
            float width = tens * 62 + (units > 0 ? 210 : 0), x = -width / 2 + 24;
            for (int t = 0; t < tens; t++, x += 62)
                for (int i = 0; i < 10; i++)
                    UiKit.Paint(UiKit.Centered(stage, "Cube", new Vector2(x, (i - 4.5f) * (c + 3)), new Vector2(44, c)), i % 2 == 0 ? UiKit.Blue : UiKit.Hex("#2A86A6"), "rond", 3.2f);
            x += 50;
            for (int i = 0; i < units; i++)
                UiKit.Paint(UiKit.Centered(stage, "Unite", new Vector2(x + i % 2 * 62, (i / 2 - 2f) * 58), new Vector2(48, 48)), UiKit.Red, "rond", 3f);
        }

        void Sequence(Exercise e)
        {
            int n = e.objets.Length;
            float s = Mathf.Min(225, 1330f / n - 18);
            for (int i = 0; i < n; i++)
            {
                var r = UiKit.Centered(stage, "Case", new Vector2((i - (n - 1) / 2f) * (s + 18), 0), Vector2.one * s);
                string v = e.objets[i];
                bool missing = v == "?";
                if (missing) hole = r;
                UiKit.Paint(r, missing ? UiKit.Red : UiKit.Sand, "rond", .9f);
                if (v.StartsWith("img:")) UiKit.Picture(r, v.Substring(4), Vector2.zero, s * .8f);
                else UiKit.Text(r, "Valeur", v, s * .56f, missing ? Color.white : UiKit.Ink, Vector2.zero, Vector2.one * s * .92f);
            }
        }

        void Problem(Exercise e)
        {
            // la consigne est longue : on montre les objets pour s'aider
            if (e.nombre2 > 100)
            {
                int groups = e.nombre2 - 100;
                for (int g = 0; g < groups; g++)
                {
                    var p = new Vector2((g - (groups - 1) / 2f) * 440, 0);
                    UiKit.Paint(UiKit.Centered(stage, "Coffre", p, new Vector2(410, 330)), UiKit.Sand, "rond", .8f);
                    Grid(stage, e.objets[0], e.nombre, p, 108, 3);
                }
            }
            else if (e.nombre2 > 0)
            {
                Grid(stage, e.objets[0], e.nombre, new Vector2(-350, 0), 120, 5);
                Grid(stage, e.objets[0], e.nombre2, new Vector2(420, 0), 120, 3);
            }
            else Grid(stage, e.objets[0], e.nombre, Vector2.zero, e.nombre > 10 ? 104 : 140, e.nombre > 10 ? 10 : 5);
        }
    }

    /// <summary>
    /// Garde une trace des réponses, pour voir ce qui est acquis et ce qui coince.
    /// Le carnet est un simple fichier texte sur ce PC.
    /// </summary>
    public static class Progress
    {
        public static string Path => System.IO.Path.Combine(Application.persistentDataPath, "carnet.csv");

        public static void Record(Exercise e, int mistakes)
        {
            if (Controls.fake.HasValue) return;                 // pas les essais du testeur automatique
            try
            {
                if (!System.IO.File.Exists(Path)) System.IO.File.WriteAllText(Path, "\uFEFFdate;salle;genre;consigne;detail;erreurs\n");
                System.IO.File.AppendAllText(Path, $"{System.DateTime.Now:yyyy-MM-dd HH:mm};{e.salle};{e.genre};{e.consigne};{e.texte};{mistakes}\n");
            }
            catch (System.Exception x) { Debug.LogWarning("Carnet non écrit : " + x.Message); }
        }
    }
}
