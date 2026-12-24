using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pyramidon
{
    /// <summary>Bulle de dialogue en très grosses lettres. Les mots apparaissent au rythme de la voix.</summary>
    public class BubbleUI : MonoBehaviour
    {
        RectTransform area, bubble, tail, next;
        TextMeshProUGUI text, who, nextText;
        CanvasGroup group;
        Vector3 anchor;

        /// <summary>Qui parle en ce moment (« bastet », « anubis »...), sinon null.</summary>
        public string Speaker { get; private set; }

        static string Name(string id)
        {
            switch (id)
            {
                case "khepri": return "Khépri";
                case "ra": return "Râ";
                case "scorpion": return "Le roi scorpion";
                case "grosos": return "Gros-Os";
                default: return char.ToUpper(id[0]) + id.Substring(1);
            }
        }

        public void Build(Transform canvas)
        {
            area = UiKit.Fill(canvas, "Bulles");
            group = area.gameObject.AddComponent<CanvasGroup>();
            tail = UiKit.Centered(area, "Queue", Vector2.zero, new Vector2(74, 84));
            UiKit.Paint(tail, UiKit.Ink, "queue");
            bubble = UiKit.Panel(area, "Bulle", Vector2.zero, new Vector2(1100, 270), Color.white, UiKit.Ink, 9, .55f);
            text = UiKit.Text(bubble, "Texte", "", 82, UiKit.Ink, new Vector2(0, -4), new Vector2(1010, 224));
            text.textWrappingMode = TextWrappingModes.Normal;
            var plate = UiKit.Centered(bubble, "Nom", new Vector2(-370, 136), new Vector2(290, 74));
            UiKit.Paint(plate, UiKit.Red, "rond", 1.3f);
            who = UiKit.Text(plate, "Texte", "", 42, Color.white, Vector2.zero, new Vector2(270, 66));
            next = UiKit.Centered(bubble, "Suite", new Vector2(430, -128), new Vector2(210, 62));
            UiKit.Paint(next, UiKit.Green, "rond", 1.5f);
            nextText = UiKit.Text(next, "Texte", "espace", 36, Color.white, Vector2.zero, new Vector2(190, 56));
            area.gameObject.SetActive(false);
        }

        void Place()
        {
            var s = Game.I.cam.Camera.WorldToViewportPoint(anchor);
            var size = ((RectTransform)area.parent).rect.size;
            var p = new Vector2((s.x - .5f) * size.x, (s.y - .5f) * size.y);
            float x = Mathf.Clamp(p.x, -size.x / 2 + 600, size.x / 2 - 600);
            float y = Mathf.Clamp(p.y + 250, -size.y / 2 + 330, size.y / 2 - 200);
            bubble.anchoredPosition = new Vector2(x, y);
            tail.anchoredPosition = new Vector2(Mathf.Clamp(p.x, x - 430, x + 430), y - 160);
        }

        public IEnumerator Say(Line line, Vector3 speakerPos, bool wait)
        {
            Speaker = line.qui;
            anchor = speakerPos;
            who.text = Name(line.qui);
            who.transform.parent.GetComponent<Image>().color = line.qui == "bastet" ? UiKit.Hex("#6B4FA0") : UiKit.Red;
            text.text = line.texte;
            text.maxVisibleWords = 0;
            area.gameObject.SetActive(true);
            next.gameObject.SetActive(false);
            Place();
            float len = Mathf.Max(.8f, Game.I.sound.Say(line.voix) - .5f);
            text.ForceMeshUpdate();
            int words = Mathf.Max(1, text.textInfo.wordCount);
            yield return null;

            for (float t = 0; t < len; t += Time.deltaTime)
            {
                group.alpha = Mathf.Clamp01(t * 8);
                bubble.localScale = Vector3.one * Mathf.Lerp(.6f, 1, UiKit.Pop(t * 4.5f));
                text.maxVisibleWords = Mathf.CeilToInt(words * Mathf.Clamp01(t / len * 1.15f) + .01f);
                if (wait && t > .3f && (Controls.Confirm || Clicked())) break;         // les pressés peuvent passer
                yield return null;
            }
            bubble.localScale = Vector3.one; group.alpha = 1;
            text.maxVisibleWords = 999;

            if (wait)
            {
                nextText.text = Controls.Fingers ? "suite" : "espace";
                next.gameObject.SetActive(true);
                yield return null;
                for (float t = 0; !Controls.Confirm && !Clicked(); t += Time.deltaTime)
                {
                    next.localScale = Vector3.one * (1 + Mathf.Sin(t * 5) * .06f);
                    yield return null;
                }
                Game.I.sound.Play("clic");
            }
            else yield return new WaitForSeconds(1.6f);
            Hide();
        }

        static bool Clicked()
        {
            var p = UnityEngine.InputSystem.Pointer.current;          // la souris ou le doigt
            return p != null && p.press.wasPressedThisFrame;
        }

        public void Follow(Vector3 p) { anchor = p; if (area.gameObject.activeSelf) Place(); }

        public void Hide()
        {
            Speaker = null;
            area.gameObject.SetActive(false);
            Game.I.sound.Hush();
        }
    }
}
