using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pyramidiot
{
    /// <summary>Petites briques d'interface : panneaux ronds, grosses lettres, images.</summary>
    public static class UiKit
    {
        public static readonly Color Ink = Hex("#3B2412"), Paper = Hex("#FFF3D6"), Sand = Hex("#F0CE8E"), Gold = Hex("#FFC93C"),
            Blue = Hex("#1F6F8B"), Green = Hex("#3FA65A"), Red = Hex("#D9402E"), Night = Hex("#2A1A12");

        static TMP_FontAsset font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => font = null;

        /// <summary>
        /// Écriture ronde proche de celle de l'école (le « a » d'écolier), fournie par Windows.
        /// Sur un autre système, l'écriture par défaut prend le relais.
        /// </summary>
        public static TMP_FontAsset Font
        {
            get
            {
                if (font) return font;
                font = TMP_FontAsset.CreateFontAsset("Comic Sans MS", "Bold", 90);
                if (!font) font = TMP_Settings.defaultFontAsset;
                return font;
            }
        }

        public static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;
        public static Sprite Icon(string name) => Resources.Load<Sprite>("UI/" + name);

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var g = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)g.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        static readonly Vector2 Mid = new Vector2(.5f, .5f);
        public static RectTransform Centered(Transform parent, string name, Vector2 pos, Vector2 size) => Rect(parent, name, Mid, Mid, pos, size);

        public static RectTransform Fill(Transform parent, string name)
        {
            var r = Centered(parent, name, Vector2.zero, Vector2.zero);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        public static Image Paint(RectTransform r, Color c, string sprite = null, float corner = 1)
        {
            var i = r.gameObject.AddComponent<Image>();
            i.color = c;
            i.raycastTarget = false;
            if (sprite != null)
            {
                i.sprite = Icon(sprite);
                if (sprite.StartsWith("rond")) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = corner; }
                else i.preserveAspect = true;
            }
            return i;
        }

        /// <summary>Panneau de papyrus avec un bord doré et une ombre.</summary>
        public static RectTransform Panel(Transform parent, string name, Vector2 pos, Vector2 size, Color fill, Color border, float edge = 10, float corner = .8f)
        {
            var r = Centered(parent, name, pos, size);
            var shadow = Fill(r, "Ombre");
            shadow.offsetMin = new Vector2(0, -12); shadow.offsetMax = new Vector2(0, -12);
            Paint(shadow, new Color(.1f, .05f, .02f, .45f), "rond", corner);
            Paint(Fill(r, "Bord"), border, "rond", corner);
            var inside = Fill(r, "Fond");
            inside.offsetMin = Vector2.one * edge; inside.offsetMax = -Vector2.one * edge;
            Paint(inside, fill, "rond", corner * 1.2f);
            return r;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string value, float size, Color color, Vector2 pos, Vector2 box, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var r = Centered(parent, name, pos, box);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Font;
            t.text = value;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.enableAutoSizing = true;
            t.fontSizeMax = size; t.fontSizeMin = size * .4f;
            t.wordSpacing = 12;                 // les mots bien détachés aident à lire
            return t;
        }

        public static Image Picture(Transform parent, string dessin, Vector2 pos, float size)
        {
            var i = Centered(parent, dessin, pos, Vector2.one * size).gameObject.AddComponent<Image>();
            i.sprite = PuzzleBank.Picture(dessin);
            i.preserveAspect = true;
            i.raycastTarget = false;
            return i;
        }

        // ------------------------------------------------------------ boutons
        /// <summary>Un bouton que le doigt, la souris, les flèches et la barre d'espace choisissent pareil.</summary>
        public static Button Clickable(RectTransform r, System.Action act)
        {
            var hit = Paint(Fill(r, "Zone"), new Color(1, 1, 1, .001f));
            hit.raycastTarget = true;
            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = hit;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => act());
            r.gameObject.AddComponent<Breathe>();
            var e = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            e.callback.AddListener(_ => EventSystem.current.SetSelectedGameObject(r.gameObject));
            r.gameObject.AddComponent<EventTrigger>().triggers.Add(e);
            return b;
        }

        public static Button BigButton(Transform p, string text, Vector2 pos, Vector2 size, Color color, System.Action act)
        {
            var r = Panel(p, text, pos, size, color, Ink, 9, .85f);
            Text(r, "Texte", text, size.y * .52f, Color.white, Vector2.zero, size - new Vector2(46, 20));
            return Clickable(r, () => { Game.I.Sound("clic"); act(); });
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) { t.GetChild(i).gameObject.SetActive(false); Object.Destroy(t.GetChild(i).gameObject); }
        }

        /// <summary>Petit rebond d'apparition : 0 vers 1 en dépassant un peu.</summary>
        public static float Pop(float t)
        {
            t = Mathf.Clamp01(t) - 1;
            return 1 + 2.7f * t * t * t + 1.7f * t * t;
        }
    }

    /// <summary>Le bouton choisi grossit un peu.</summary>
    public class Breathe : MonoBehaviour
    {
        void Update()
        {
            bool on = EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * (on ? 1.08f + Mathf.Sin(Time.unscaledTime * 5) * .02f : 1), 12 * Time.unscaledDeltaTime);
        }
    }
}
