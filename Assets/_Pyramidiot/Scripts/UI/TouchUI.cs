using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Pyramidiot
{
    /// <summary>
    /// Les commandes au doigt, pour jouer sur un téléphone ou une tablette : une manette ronde à gauche,
    /// de gros boutons à droite. Elles apparaissent au premier toucher, et ne gênent jamais au clavier.
    /// </summary>
    public class TouchUI : MonoBehaviour
    {
        RectTransform root, stick, knob;
        CanvasGroup group;
        GameObject lasso, bow;
        Image jumpIcon;
        bool wanted;

        public void Build(Transform canvas)
        {
            root = UiKit.Fill(canvas, "Doigts");
            group = root.gameObject.AddComponent<CanvasGroup>();
            // toute la moitié gauche sert de manette : elle se place sous le pouce
            var zone = UiKit.Rect(root, "Zone", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(860, 760));
            UiKit.Paint(zone, new Color(1, 1, 1, .001f)).raycastTarget = true;
            var pad = zone.gameObject.AddComponent<Pad>();
            stick = UiKit.Rect(zone, "Manette", Vector2.zero, new Vector2(.5f, .5f), new Vector2(230, 220), Vector2.one * 300);
            UiKit.Paint(stick, new Color(1, 1, 1, .28f), "disque");
            knob = UiKit.Centered(stick, "Boule", Vector2.zero, Vector2.one * 140);
            UiKit.Paint(knob, new Color(1, 1, 1, .8f), "disque");
            pad.stick = stick; pad.knob = knob; pad.home = stick.anchoredPosition;

            jumpIcon = Button("Sauter", new Vector2(-170, 170), 230, "#5CC24A", "saut", () => { Controls.touch.jump = true; }, held => Controls.touch.jumpHeld = held);
            Button("Frapper", new Vector2(-400, 130), 170, "#E8593A", "epee", () => Controls.touch.attack = true);
            lasso = Button("Lasso", new Vector2(-370, 330), 150, "#C98A3A", "lasso", () => Controls.touch.lasso = true).transform.parent.gameObject;
            bow = Button("Arc", new Vector2(-170, 390), 150, "#3E8FE0", "arc", () => Controls.touch.bow = true).transform.parent.gameObject;
            var pause = Button("Pause", new Vector2(-80, -80), 110, "#8A6A4A", null, () => Controls.touch.pause = true);
            var pr = (RectTransform)pause.transform.parent; pr.anchorMin = pr.anchorMax = Vector2.one;
            for (int s = -1; s <= 1; s += 2) UiKit.Paint(UiKit.Centered(pr, "Barre", new Vector2(s * 15, 0), new Vector2(16, 48)), Color.white, "rond", 4);
            pause.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
        }

        Image Button(string name, Vector2 pos, float size, string color, string icon, System.Action down, System.Action<bool> hold = null)
        {
            var r = UiKit.Rect(root, name, new Vector2(1, 0), new Vector2(.5f, .5f), pos, Vector2.one * size);
            var c = UiKit.Hex(color); c.a = .82f;
            UiKit.Paint(r, c, "disque").raycastTarget = true;
            var b = r.gameObject.AddComponent<Key>();
            b.down = down; b.hold = hold;
            return UiKit.Paint(UiKit.Centered(r, "Image", Vector2.zero, Vector2.one * size * .62f), Color.white, icon);
        }

        void Update()
        {
            var t = Touchscreen.current;
            if (t != null && t.primaryTouch.press.isPressed) wanted = true;
            var g = Game.I;
            bool on = wanted && g && g.Playing && (!g.Frozen || ArcheryRange.Active || MiniGame.Active && MiniGame.Active.Fingers) && !g.Modal;
            if (root.gameObject.activeSelf != on) { root.gameObject.SetActive(on); Controls.touch = default; }
            if (!on) return;
            lasso.SetActive(g.Has(Power.Lasso) && !g.FreeWalk);
            bow.SetActive(g.Has(Power.Bow));
            // près de quelqu'un, le gros bouton sert à parler
            jumpIcon.sprite = UiKit.Icon(Time.time < g.hero.talkUntil ? "bulle" : "saut");
        }

        /// <summary>Un bouton qui répond dès que le doigt se pose.</summary>
        class Key : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public System.Action down;
            public System.Action<bool> hold;
            public void OnPointerDown(PointerEventData e) { down(); hold?.Invoke(true); transform.localScale = Vector3.one * .88f; }
            public void OnPointerUp(PointerEventData e) { hold?.Invoke(false); transform.localScale = Vector3.one; }
            void OnDisable() => transform.localScale = Vector3.one;
        }

        class Pad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public RectTransform stick, knob;
            public Vector2 home;
            const float Radius = 105;

            Vector2 Local(PointerEventData e)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, null, out var p);
                return p;                                      // le coin bas gauche de la zone est à zéro
            }

            public void OnPointerDown(PointerEventData e) { stick.anchoredPosition = Vector2.Max(Local(e), Vector2.one * 150); OnDrag(e); }

            public void OnDrag(PointerEventData e)
            {
                var d = Vector2.ClampMagnitude(Local(e) - stick.anchoredPosition, Radius);
                knob.anchoredPosition = d;
                d /= Radius;
                Controls.touch.move = Mathf.Abs(d.x) < .22f ? 0 : Mathf.Sign(d.x) * Mathf.InverseLerp(.22f, .7f, Mathf.Abs(d.x));
                Controls.touch.climb = Mathf.Abs(d.y) < .3f ? 0 : Mathf.Sign(d.y) * Mathf.InverseLerp(.3f, .75f, Mathf.Abs(d.y));
            }

            public void OnPointerUp(PointerEventData e) => Rest();
            void OnDisable() => Rest();

            void Rest()
            {
                Controls.touch.move = Controls.touch.climb = 0;
                knob.anchoredPosition = Vector2.zero; stick.anchoredPosition = home;
            }
        }
    }
}
