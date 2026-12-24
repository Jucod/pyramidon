using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pyramidon
{
    /// <summary>Coeurs, pièces et objets gagnés, avec la touche qui les utilise.</summary>
    public class HudUI : MonoBehaviour
    {
        class Slot { public Power power; public TextMeshProUGUI letter; public Image icon, back; public GameObject key, padlock; public RectTransform rect; public string sprite; }

        RectTransform root, hearts, hint, belt, hintBadge, banner, bannerFill;
        TextMeshProUGUI coins, hintKey;
        Image hintIcon, hintArrow, hintArrow2;
        TextMeshProUGUI bannerText;
        int bannerFrame = -9;
        readonly List<Slot> slots = new List<Slot>();
        int hintFrame = -9, shownHearts = -1;
        float heartPop;

        public void Build(Transform canvas)
        {
            root = UiKit.Fill(canvas, "Tableau");
            hearts = UiKit.Rect(root, "Coeurs", new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -36), new Vector2(700, 90));

            purse = UiKit.Rect(root, "Bourse", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-44, -36), new Vector2(230, 90));
            UiKit.Paint(purse, new Color(.16f, .1f, .07f, .72f), "rond", 1);
            UiKit.Paint(UiKit.Centered(purse, "Piece", new Vector2(-66, 0), Vector2.one * 74), Color.white, "piece_or");
            coins = UiKit.Text(purse, "Nombre", "0", 56, Color.white, new Vector2(38, 0), new Vector2(120, 80));

            starBox = UiKit.Rect(root, "Etoiles", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-44, -138), new Vector2(180, 74));
            UiKit.Paint(starBox, new Color(.16f, .1f, .07f, .72f), "rond", 1.2f);
            UiKit.Picture(starBox, "etoile", new Vector2(-48, 1), 62);
            stars = UiKit.Text(starBox, "Nombre", "0", 46, Color.white, new Vector2(30, 0), new Vector2(96, 66));

            belt = UiKit.Fill(root, "Ceinture");
            AddSlot(0, Power.None, "torche", Controls.AttackKey);
            AddSlot(1, Power.Lasso, "lasso", Controls.LassoKey);
            AddSlot(2, Power.Bow, "arc", Controls.BowKey);
            AddSlot(3, Power.Wings, "ailes", "2x");
            AddSlot(4, Power.Shield, "bouclier", "");

            // le nom de l'endroit où l'on arrive
            place = UiKit.Rect(root, "Lieu", new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -150), new Vector2(1100, 130));
            UiKit.Paint(place, new Color(.16f, .1f, .07f, .72f), "rond", .8f);
            placeName = UiKit.Text(place, "Texte", "", 84, UiKit.Gold, Vector2.zero, new Vector2(1040, 116));
            place.gameObject.SetActive(false);

            hint = UiKit.Centered(root, "Astuce", Vector2.zero, new Vector2(170, 88));
            UiKit.Paint(hint, UiKit.Ink, "rond", 1.1f);
            hintBadge = UiKit.Centered(hint, "Touche", new Vector2(-40, 0), new Vector2(66, 66));
            hintBadgeImage = UiKit.Paint(hintBadge, Color.white, "rond", 2);
            hintKey = UiKit.Text(UiKit.Fill(hintBadge, "Case"), "Lettre", "Z", 50, UiKit.Ink, Vector2.zero, new Vector2(170, 62));
            hintArrow = UiKit.Paint(UiKit.Centered(hintBadge, "Haut", Vector2.zero, new Vector2(46, 46)), UiKit.Ink, "fleche");
            hintArrow2 = UiKit.Paint(UiKit.Centered(hintBadge, "Bas", new Vector2(34, 0), new Vector2(46, 46)), UiKit.Ink, "fleche");
            hintArrow2.transform.localRotation = Quaternion.Euler(0, 0, 180);

            // en haut au milieu : les cibles qui restent, ou les forces du gros monstre
            banner = UiKit.Rect(root, "Bandeau", new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -36), new Vector2(560, 92));
            UiKit.Paint(banner, new Color(.16f, .1f, .07f, .72f), "rond", 1);
            var gauge = UiKit.Centered(banner, "Jauge", new Vector2(0, -22), new Vector2(510, 30));
            UiKit.Paint(gauge, new Color(1, 1, 1, .2f), "rond", 3);
            bannerFill = UiKit.Rect(gauge, "Plein", new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(510, 30));
            UiKit.Paint(bannerFill, UiKit.Gold, "rond", 3);
            bannerText = UiKit.Text(banner, "Texte", "", 38, Color.white, new Vector2(0, 18), new Vector2(520, 50));
            banner.gameObject.SetActive(false);
            hintIcon = UiKit.Paint(UiKit.Centered(hint, "Icone", new Vector2(40, 0), new Vector2(66, 66)), Color.white, "lasso");
            hint.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
        }

        RectTransform place, starBox, purse;
        TextMeshProUGUI stars;
        Image hintBadgeImage;
        bool shownFingers;
        TextMeshProUGUI placeName;
        float placeUntil;

        /// <summary>Écrit le nom de l'endroit en grand pendant un moment.</summary>
        public void Announce(string name)
        {
            placeName.text = name;
            placeUntil = Time.time + 2.8f;
            place.sizeDelta = new Vector2(Mathf.Clamp(name.Length * 50 + 120, 420, 1100), 130);
        }

        void AddSlot(int i, Power p, string sprite, string key)
        {
            var r = UiKit.Rect(belt, "Objet", new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2((i - 2) * 136, 26), new Vector2(116, 116));
            var back = UiKit.Paint(r, new Color(.16f, .1f, .07f, .72f), "rond", .9f);
            var icon = UiKit.Paint(UiKit.Centered(r, "Icone", new Vector2(0, 2), new Vector2(82, 82)), Color.white, sprite);
            float wide = key.Length > 2 ? 78 : 50;
            var badge = UiKit.Centered(r, "Touche", new Vector2(44 - (wide - 50) * .3f, -44), new Vector2(wide, 50));
            UiKit.Paint(badge, Color.white, "rond", 2.4f);
            var letter = UiKit.Text(badge, "Lettre", key, 32, UiKit.Ink, Vector2.zero, new Vector2(wide - 4, 46));
            var padlock = UiKit.Centered(r, "Cadenas", Vector2.zero, new Vector2(46, 46));
            UiKit.Paint(padlock, new Color(1, 1, 1, .5f), "cadenas");
            slots.Add(new Slot { power = p, letter = letter, icon = icon, back = back, key = badge.gameObject, padlock = padlock.gameObject, rect = r, sprite = sprite });
        }

        public void Show(bool on) { root.gameObject.SetActive(on); Refresh(); }

        public void Refresh()
        {
            var g = Game.I;
            if (!g || !root) return;
            coins.text = g.Coins.ToString();
            purse.anchoredPosition = new Vector2(Controls.Fingers ? -160 : -44, -36);         // le bouton pause est dans le coin
            stars.text = g.Stars.ToString();
            starBox.gameObject.SetActive(g.InVillage && (g.Stars > 0 || g.Data.spentStars > 0));
            if (shownHearts != g.hero.Hearts * 100 + g.hero.maxHearts)
            {
                shownHearts = g.hero.Hearts * 100 + g.hero.maxHearts;
                heartPop = 1;
                UiKit.Clear(hearts);
                float s = g.hero.maxHearts > 9 ? .72f : 1;                 // beaucoup de cœurs : un peu plus petits
                for (int i = 0; i < g.hero.maxHearts; i++)
                {
                    var r = UiKit.Rect(hearts, "Coeur", new Vector2(0, .5f), new Vector2(.5f, .5f), new Vector2((38 + i * 80) * s, 0), Vector2.one * 80 * s);
                    UiKit.Paint(r, new Color(.16f, .08f, .06f, .8f), "coeur");
                    var inside = UiKit.Centered(r, "Plein", new Vector2(0, 1), Vector2.one * 62 * s);
                    UiKit.Paint(inside, i < g.hero.Hearts ? UiKit.Hex("#F2385A") : new Color(1, 1, 1, .12f), "coeur");
                }
            }
            foreach (var s in slots)
            {
                bool on = s.power == Power.None || g.Has(s.power);
                s.icon.gameObject.SetActive(on);
                s.key.SetActive(on && s.power != Power.Shield && (!Controls.Fingers || s.power == Power.Wings));        // le bouclier marche tout seul
                s.padlock.SetActive(!on);
                int level = g.Level(s.power == Power.None ? Power.Sword : s.power);
                if (s.power == Power.None) s.icon.sprite = UiKit.Icon(level == 0 ? "torche" : level == 1 ? "epee" : "epee" + level);
                if (s.power == Power.Bow) s.icon.sprite = UiKit.Icon(level > 1 ? "arc2" : "arc");
                if (s.power == Power.Wings) { s.icon.sprite = UiKit.Icon(g.Done("dieu12") && !g.Done("dieu4") ? "bottes" : "ailes"); s.letter.text = level + 1 + "x"; }
            }
        }

        public Vector3 SlotPosition(Power p)
        {
            foreach (var s in slots) if (s.power == p || p == Power.Sword && s.power == Power.None) return s.rect.position + Vector3.up * 58 * s.rect.lossyScale.y;
            return root.position;
        }

        /// <summary>Affiche la touche à presser à côté d'un objet, tant qu'on l'appelle.</summary>
        public void Hint(Object owner, Vector3 world, string key, string icon)
        {
            hintFrame = Time.frameCount;
            // « haut » et « hautbas » montrent des flèches, « espace » une longue touche
            bool up = key == "haut", both = key == "hautbas", lone = icon == null;
            // avec les doigts : une pastille verte pour le bouton vert, et juste l'image pour les autres boutons
            bool green = Controls.Fingers && key == "espace", bare = Controls.Fingers && !green && !up && !both && !lone;
            float w = green ? 66 : bare ? -30 : key == "espace" ? 176 : both ? 122 : 66;
            hintBadge.gameObject.SetActive(!bare);
            hintBadgeImage.color = green ? UiKit.Hex("#5CC24A") : Color.white;
            hintBadge.sizeDelta = new Vector2(w, 66);
            hint.sizeDelta = new Vector2(lone ? w + 24 : w + 104, 88);
            hintBadge.anchoredPosition = new Vector2(lone ? 0 : -40, 0);
            hintKey.text = up || both || green ? "" : key;
            hintArrow.gameObject.SetActive(up || both); hintArrow2.gameObject.SetActive(both);
            hintArrow.rectTransform.anchoredPosition = new Vector2(both ? -30 : 0, 0);
            hintIcon.gameObject.SetActive(!lone);
            if (!lone) { hintIcon.sprite = UiKit.Icon(icon); hintIcon.rectTransform.anchoredPosition = new Vector2(w * .5f + 9, 0); }
            var v = Game.I.cam.Camera.WorldToViewportPoint(world);
            var size = ((RectTransform)root.parent).rect.size;
            hint.anchoredPosition = new Vector2((v.x - .5f) * size.x, (v.y - .5f) * size.y);
        }

        /// <summary>Une jauge en haut de l'écran, tant qu'on l'appelle. k va de 0 à 1.</summary>
        public void Banner(Object owner, string text, float k)
        {
            bannerFrame = Time.frameCount;
            bannerText.text = text;
            bannerFill.sizeDelta = new Vector2(Mathf.Lerp(bannerFill.sizeDelta.x, Mathf.Max(30, 510 * Mathf.Clamp01(k)), .2f), 30);
        }

        void LateUpdate()
        {
            if (shownFingers != Controls.Fingers) { shownFingers = Controls.Fingers; Refresh(); }
            float left = placeUntil - Time.time;
            if (place.gameObject.activeSelf != left > 0) place.gameObject.SetActive(left > 0);
            if (left > 0) place.localScale = Vector3.one * Mathf.Min(UiKit.Pop((2.8f - left) * 3), Mathf.Clamp01(left * 5));
            bool big = Time.frameCount - bannerFrame <= 1;
            if (banner.gameObject.activeSelf != big) banner.gameObject.SetActive(big);
            bool on = Time.frameCount - hintFrame <= 1;
            if (hint.gameObject.activeSelf != on) hint.gameObject.SetActive(on);
            if (on) hint.localScale = Vector3.one * (1 + Mathf.Sin(Time.time * 6) * .06f);
            // le bouclier s'éteint après un coup, puis se rallume
            foreach (var s in slots)
                if (s.power == Power.Shield && Game.I.Has(Power.Shield))
                {
                    float k = Game.I.hero.Shield;
                    s.icon.color = new Color(1, 1, 1, k < 1 ? .25f + .3f * k : 1);
                    s.icon.transform.localScale = Vector3.one * (k < 1 ? .8f : 1);
                }
            heartPop = Mathf.MoveTowards(heartPop, 0, Time.deltaTime * 3);
            hearts.localScale = Vector3.one * (1 + Mathf.Sin(heartPop * Mathf.PI) * .12f);
        }
    }
}
