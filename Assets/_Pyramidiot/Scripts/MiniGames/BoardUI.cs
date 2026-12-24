using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pyramidiot
{
    /// <summary>Le grand panneau des mini-jeux qui se jouent à plat : les scarabées et les puzzles.</summary>
    public class BoardUI : MonoBehaviour
    {
        RectTransform root;
        CanvasGroup group;
        TextMeshProUGUI title;
        string voice;

        public bool Open { get; private set; }
        /// <summary>La croix rouge a été touchée.</summary>
        public bool Quit { get; private set; }
        /// <summary>La zone de jeu, à remplir. 1400 de large, 740 de haut.</summary>
        public RectTransform Area { get; private set; }

        public void Build(Transform canvas)
        {
            root = UiKit.Fill(canvas, "Mini-jeu");
            group = root.gameObject.AddComponent<CanvasGroup>();
            UiKit.Paint(UiKit.Fill(root, "Voile"), new Color(.09f, .05f, .03f, .66f)).raycastTarget = true;
            var panel = UiKit.Panel(root, "Papyrus", new Vector2(0, -8), new Vector2(1560, 980), UiKit.Paper, UiKit.Gold, 14, .55f);
            var band = UiKit.Centered(panel, "Bandeau", new Vector2(0, 392), new Vector2(1480, 142));
            UiKit.Paint(band, UiKit.Blue, "rond", .8f);
            title = UiKit.Text(band, "Consigne", "", 70, Color.white, new Vector2(0, 0), new Vector2(1160, 126));
            var speaker = UiKit.Centered(band, "Ecouter", new Vector2(-665, 0), Vector2.one * 112);
            UiKit.Paint(speaker, UiKit.Gold, "disque");
            UiKit.Paint(UiKit.Centered(speaker, "Icone", new Vector2(2, 0), Vector2.one * 66), UiKit.Ink, "son");
            Plain(UiKit.Clickable(speaker, () => Game.I.sound.Say(voice)));
            var cross = UiKit.Centered(band, "Fermer", new Vector2(665, 0), Vector2.one * 100);
            UiKit.Paint(cross, UiKit.Red, "disque");
            for (int s = -1; s <= 1; s += 2) UiKit.Paint(UiKit.Centered(cross, "Trait", Vector2.zero, new Vector2(62, 15)), Color.white, "rond", 5).rectTransform.localRotation = Quaternion.Euler(0, 0, s * 45);
            Plain(UiKit.Clickable(cross, () => Quit = true));
            Area = UiKit.Centered(panel, "Jeu", new Vector2(0, -78), new Vector2(1400, 740));
            root.gameObject.SetActive(false);
        }

        /// <summary>Un bouton pour la souris et le doigt seulement : les flèches ne s'y perdent pas.</summary>
        static void Plain(Button b) => b.navigation = new Navigation { mode = Navigation.Mode.None };

        public void Title(string text, string voiceKey)
        {
            title.text = text; voice = voiceKey;
            Game.I.sound.Say(voiceKey);
        }

        /// <summary>Ferme tout de suite, sans fondu.</summary>
        public void Hide() { if (Open) { root.gameObject.SetActive(false); Open = false; } }

        public IEnumerator Show(bool on)
        {
            if (on) { UiKit.Clear(Area); Quit = false; Open = true; root.gameObject.SetActive(true); Game.I.hud.Show(false); }
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .25f) { group.alpha = on ? t : 1 - t; yield return null; }
            group.alpha = on ? 1 : 0;
            if (on) yield break;
            root.gameObject.SetActive(false); Open = false; Game.I.hud.Show(true);
        }

        /// <summary>Glisse un morceau vers sa place, en douceur.</summary>
        public static IEnumerator Slide(RectTransform r, Vector2 to, float seconds, float hop = 0)
        {
            var from = r.anchoredPosition;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / seconds)
            {
                r.anchoredPosition = Vector2.Lerp(from, to, Mathf.SmoothStep(0, 1, t)) + Vector2.up * Mathf.Sin(t * Mathf.PI) * hop;
                yield return null;
            }
            r.anchoredPosition = to;
        }

        public static IEnumerator Shake(RectTransform r)
        {
            var at = r.anchoredPosition;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .4f) { r.anchoredPosition = at + new Vector2(Mathf.Sin(t * 32) * 14 * (1 - t), 0); yield return null; }
            r.anchoredPosition = at;
        }
    }
}
