using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Pyramidiot
{
    /// <summary>Titre, pause, questions oui ou non, fondu au noir et écran de fin.</summary>
    public class ScreenUI : MonoBehaviour
    {
        RectTransform title, pause, end, ask, logo;
        Image black, askIcon;
        TextMeshProUGUI endCoins, endTitle, askText;
        Button yes, no, home;
        bool leaving;
        float logoTime;

        /// <summary>Une question est posée ; Answer dit ce que l'enfant a choisi.</summary>
        public bool Asking { get; private set; }
        public bool Answer { get; private set; }

        public void Build(Transform canvas)
        {
            title = UiKit.Fill(canvas, "Titre");
            ask = UiKit.Fill(canvas, "Question");
            pause = UiKit.Fill(canvas, "Pause");
            end = UiKit.Fill(canvas, "Fin");
            black = UiKit.Paint(UiKit.Fill(canvas, "Noir"), new Color(.07f, .04f, .03f, 0));
            BuildAsk(); BuildPause(); BuildEnd();
            foreach (var r in new[] { ask, pause, end }) r.gameObject.SetActive(false);
        }

        static void Select(Button b) => EventSystem.current.SetSelectedGameObject(b.gameObject);

        // ------------------------------------------------------------ titre
        public void ShowTitle()
        {
            UiKit.Clear(title);
            logo = UiKit.Centered(title, "Logo", new Vector2(0, 300), new Vector2(1500, 300));
            const string name = "PYRAMIDIOT";
            string[] colors = { "#FFC93C", "#FF9F1C", "#FFC93C", "#FF7F3C", "#FFC93C", "#FF9F1C", "#FFC93C", "#FF7F3C", "#FFC93C", "#FF9F1C" };
            float[] w = { 128, 128, 134, 140, 158, 84, 138, 84, 146, 124 };
            float x = -632;
            for (int i = 0; i < name.Length; i++)
            {
                var c = UiKit.Centered(logo, "L", new Vector2(x + w[i] / 2, 0), new Vector2(230, 260));
                x += w[i];
                foreach (var o in new[] { new Vector2(0, -14), new Vector2(7, -5), new Vector2(-7, -5), new Vector2(7, 6), new Vector2(-7, 6), new Vector2(0, 9) })
                    UiKit.Text(c, "Contour", name[i].ToString(), 210, UiKit.Ink, o, new Vector2(230, 260));
                UiKit.Text(c, "Lettre", name[i].ToString(), 210, UiKit.Hex(colors[i]), Vector2.zero, new Vector2(230, 260));
            }
            bool saved = SaveData.Exists;
            var play = UiKit.BigButton(title, "Jouer", new Vector2(0, saved ? -250 : -300), new Vector2(640, 190), UiKit.Green, () => Leave(false));
            var again = saved ? UiKit.BigButton(title, "Nouvelle partie", new Vector2(0, -425), new Vector2(560, 112), UiKit.Blue, () => StartCoroutine(StartAgain())) : null;
            if (again) { Down(play, again); Down(null, again, play); }
            leaving = false;
            title.gameObject.SetActive(true);
            Select(play);
        }

        static void Down(Button from, Button to, Button up = null)
        {
            if (from) from.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = to };
            else to.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up };
        }

        void Leave(bool fresh)
        {
            if (leaving) return;
            leaving = true;
            Game.I.Play(fresh);
        }

        IEnumerator StartAgain()
        {
            if (leaving || Asking) yield break;
            yield return Ask("Tout recommencer ?", "question_recommencer", "coffre", false);
            if (Answer) Leave(true); else ShowTitle();
        }

        public void HideTitle() => title.gameObject.SetActive(false);

        void Update()
        {
            // Entrée marche déjà partout ; pour un enfant, la barre d'espace doit marcher aussi
            var on = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            if (on && on.activeInHierarchy && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                ExecuteEvents.Execute(on, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            if (!title.gameObject.activeSelf || !logo) return;
            if (!on && !Asking) Select(title.GetComponentInChildren<Button>());
            logoTime += Time.unscaledDeltaTime;
            for (int i = 0; i < logo.childCount; i++)
            {
                var c = (RectTransform)logo.GetChild(i);
                float t = logoTime * 2 - i * .12f;
                c.localScale = Vector3.one * Mathf.Max(.001f, UiKit.Pop(t) * (t > 0 ? 1 : 0));
                c.anchoredPosition = new Vector2(c.anchoredPosition.x, Mathf.Sin(logoTime * 2.2f + i * .5f) * 9);
                c.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(logoTime * 1.7f + i) * 2.5f);
            }
        }

        // ------------------------------------------------------------ une question : oui ou non
        void BuildAsk()
        {
            UiKit.Paint(UiKit.Fill(ask, "Voile"), new Color(.08f, .04f, .02f, .55f)).raycastTarget = true;
            var card = UiKit.Panel(ask, "Fond", new Vector2(0, 20), new Vector2(1180, 600), UiKit.Paper, UiKit.Gold, 12, .6f);
            askIcon = UiKit.Paint(UiKit.Centered(card, "Image", new Vector2(0, 175), Vector2.one * 190), Color.white, "coffre");
            askText = UiKit.Text(card, "Texte", "", 96, UiKit.Ink, new Vector2(0, 8), new Vector2(1080, 150));
            yes = UiKit.BigButton(card, "Oui !", new Vector2(-270, -178), new Vector2(470, 160), UiKit.Green, () => Reply(true));
            no = UiKit.BigButton(card, "Non", new Vector2(270, -178), new Vector2(470, 160), UiKit.Red, () => Reply(false));
        }

        void Reply(bool ok) { Answer = ok; Asking = false; }

        /// <summary>Pose une question et attend. « first » : la réponse déjà choisie.</summary>
        public IEnumerator Ask(string question, string voice, string icon, bool first = true)
        {
            Asking = true; Answer = false;
            askText.text = question;
            askIcon.sprite = UiKit.Icon(icon);
            ask.gameObject.SetActive(true);
            Game.I.sound.Say(voice);
            yield return null;                                 // l'appui qui a ouvert la question ne doit pas y répondre
            Select(first ? yes : no);
            while (Asking)
            {
                var on = EventSystem.current.currentSelectedGameObject;
                if (on != yes.gameObject && on != no.gameObject) Select(first ? yes : no);
                if (Controls.Pause) Reply(false);
                if (Controls.fake.HasValue && Controls.Confirm) Reply(true);
                yield return null;
            }
            ask.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------ pause
        void BuildPause()
        {
            UiKit.Paint(UiKit.Fill(pause, "Voile"), new Color(.08f, .04f, .02f, .7f)).raycastTarget = true;
            UiKit.Panel(pause, "Fond", Vector2.zero, new Vector2(900, 860), UiKit.Paper, UiKit.Gold, 12, .6f);
            UiKit.Text(pause, "Titre", "Pause", 120, UiKit.Ink, new Vector2(0, 318), new Vector2(800, 160));
            UiKit.BigButton(pause, "Reprendre", new Vector2(0, 150), new Vector2(620, 140), UiKit.Green, TogglePause);
            home = UiKit.BigButton(pause, "Village", new Vector2(0, -10), new Vector2(620, 120), UiKit.Hex("#8A5BC4"), () => { TogglePause(); Game.I.ToVillage(); });
            UiKit.BigButton(pause, "Menu", new Vector2(0, -155), new Vector2(620, 120), UiKit.Blue, () => { Time.timeScale = 1; Game.I.BackToTitle(); });
            UiKit.BigButton(pause, "Quitter", new Vector2(0, -300), new Vector2(620, 120), UiKit.Red, Application.Quit);
        }

        public void TogglePause()
        {
            bool on = !pause.gameObject.activeSelf;
            home.gameObject.SetActive(!Game.I.InVillage);
            pause.gameObject.SetActive(on);
            Time.timeScale = on ? 0 : 1;
            Game.I.Freeze(on);
            if (on) Select(pause.GetComponentInChildren<Button>());
        }

        // ------------------------------------------------------------ fondu
        public IEnumerator Fade(float to, float seconds)
        {
            float from = black.color.a;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / seconds)
            {
                black.color = new Color(.07f, .04f, .03f, Mathf.Lerp(from, to, t));
                yield return null;
            }
            black.color = new Color(.07f, .04f, .03f, to);
        }

        // ------------------------------------------------------------ fin d'une aventure
        void BuildEnd()
        {
            var card = UiKit.Panel(end, "Carte", new Vector2(0, 300), new Vector2(1250, 400), UiKit.Paper, UiKit.Gold, 14, .5f);
            endTitle = UiKit.Text(card, "Bravo", "", 140, UiKit.Ink, new Vector2(0, 80), new Vector2(1150, 180));
            UiKit.Paint(UiKit.Centered(card, "Piece", new Vector2(-150, -100), Vector2.one * 140), Color.white, "piece_or");
            endCoins = UiKit.Text(card, "Pieces", "", 120, UiKit.Red, new Vector2(80, -100), new Vector2(360, 150));
            UiKit.BigButton(end, "Au village !", new Vector2(590, -390), new Vector2(620, 150), UiKit.Green, () => end.gameObject.SetActive(false));
        }

        public IEnumerator TheEnd(World w)
        {
            endTitle.text = w == World.Castle ? "Bravo, chevalier !" : "Bravo, pharaon !";
            Game.I.hud.Show(false);
            end.gameObject.SetActive(true);
            Select(end.GetComponentInChildren<Button>());
            for (float t = 0; t < 1; t += Time.deltaTime / 1.6f)
            {
                endCoins.text = Mathf.RoundToInt(Game.I.Coins * t).ToString();
                yield return null;
            }
            endCoins.text = Game.I.Coins.ToString();
            while (end.gameObject.activeSelf)
            {
                if (Controls.fake.HasValue && Controls.Confirm) end.gameObject.SetActive(false);
                yield return null;
            }
        }
    }
}
