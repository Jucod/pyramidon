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
    /// La boutique, et l'armoire à la maison (les mêmes étagères, mais avec ses propres affaires). À gauche, le héros essaie ce qu'on regarde ; à droite, les objets.
    /// Pour acheter, on paie le compte juste avec des pièces et des billets : c'est un exercice de CP déguisé.
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        class Card { public Wardrobe.Item item; public RectTransform holder; public Button button; public Image edge, tick, icon, padlock; public TextMeshProUGUI price; public GameObject coin; }

        static readonly int[] Money = { 1, 2, 5, 10 };
        RectTransform root, shelf, pay, tray, side;
        TextMeshProUGUI purse, label, sum, payTitle, payPrice, heading;
        bool home;
        Image payIcon;
        Button leave, back, undo;
        readonly List<Card> cards = new List<Card>();
        readonly List<int> given = new List<int>();
        readonly Button[] money = new Button[4];
        Wardrobe.Item paying;
        GameObject looked;
        int tooMuch, shownPurse;
        float shake, quietUntil;
        bool busy;

        public bool Open { get; private set; }
        Game G => Game.I;

        // ------------------------------------------------------------ construction
        public void Build(Transform canvas)
        {
            root = UiKit.Fill(canvas, "Boutique");
            // un store rayé rouge et blanc, comme une vraie boutique
            side = UiKit.Centered(root, "Comptoir", new Vector2(330, 0), new Vector2(1200, 1080));
            UiKit.Panel(side, "Fond", new Vector2(0, -30), new Vector2(1180, 960), UiKit.Paper, UiKit.Ink, 10, .45f);
            for (int i = 0; i < 12; i++)
            {
                var s = UiKit.Centered(side, "Store", new Vector2(-550 + i * 100, 462), new Vector2(104, 130));
                UiKit.Paint(s, i % 2 == 0 ? UiKit.Red : Color.white, "rond", 1.1f);
            }
            var bar = UiKit.Centered(side, "Barre", new Vector2(0, 512), new Vector2(1240, 60));
            UiKit.Paint(bar, UiKit.Ink, "rond", 1.6f);

            shelf = UiKit.Fill(side, "Etagere");
            heading = UiKit.Text(shelf, "Titre", "", 84, UiKit.Ink, new Vector2(-250, 330), new Vector2(600, 110), TextAlignmentOptions.Left);
            var p = UiKit.Centered(side, "Bourse", new Vector2(420, 334), new Vector2(270, 96));
            UiKit.Paint(p, UiKit.Ink, "rond", 1);
            UiKit.Paint(UiKit.Centered(p, "Piece", new Vector2(-82, 0), Vector2.one * 76), Color.white, "piece_or");
            purse = UiKit.Text(p, "Nombre", "0", 60, Color.white, new Vector2(40, 0), new Vector2(170, 86));

            foreach (var i in Wardrobe.Items) cards.Add(MakeCard(i));
            var plate = UiKit.Centered(shelf, "Etiquette", new Vector2(-180, -432), new Vector2(740, 110));
            label = UiKit.Text(plate, "Texte", "", 58, UiKit.Ink, Vector2.zero, new Vector2(740, 110));
            leave = UiKit.BigButton(shelf, "Sortir", new Vector2(385, -432), new Vector2(350, 112), UiKit.Green, () => Open = false);

            BuildPay();
            root.gameObject.SetActive(false);
        }

        /// <summary>Range les cartes à montrer : ce qui est à vendre, ou ce qu'on possède.</summary>
        void Arrange()
        {
            var shown = cards.Where(c => home ? c.item.place != Wardrobe.Place.Heart && Wardrobe.Has(c.item) : c.item.ForSale).ToList();
            int cols = shown.Count > 12 ? 6 : 4;
            float s = cols == 4 ? 1 : .68f, w = 1096f / cols;
            foreach (var c in cards) c.holder.gameObject.SetActive(shown.Contains(c));
            for (int k = 0; k < shown.Count; k++)
            {
                shown[k].holder.anchoredPosition = new Vector2(-548 + w * (k % cols + .5f), (cols == 4 ? 172 : 190) - k / cols * 212 * (cols == 4 ? 1 : .8f));
                shown[k].holder.localScale = Vector3.one * s;
            }
            heading.text = home ? "Ton armoire" : "La boutique";
        }

        Card MakeCard(Wardrobe.Item item)
        {
            var c = new Card { item = item, holder = UiKit.Centered(shelf, "Case " + item.id, Vector2.zero, new Vector2(258, 200)) };
            var r = UiKit.Centered(c.holder, item.id, Vector2.zero, new Vector2(258, 200));
            c.edge = UiKit.Paint(UiKit.Fill(r, "Bord"), UiKit.Ink, "rond", .8f);
            var inside = UiKit.Fill(r, "Fond");
            inside.offsetMin = Vector2.one * 7; inside.offsetMax = -Vector2.one * 7;
            UiKit.Paint(inside, UiKit.Hex("#FFE2A6"), "rond", .9f);
            c.icon = UiKit.Paint(UiKit.Centered(r, "Image", new Vector2(0, 26), new Vector2(210, 126)), Color.white, item.icon);
            if (item.place == Wardrobe.Place.Heart) c.icon.color = UiKit.Hex("#F2385A");
            c.coin = UiKit.Paint(UiKit.Centered(r, "Piece", new Vector2(-36, -64), Vector2.one * 50), Color.white, "piece_or").gameObject;
            c.price = UiKit.Text(r, "Prix", item.price.ToString(), 50, UiKit.Ink, new Vector2(30, -64), new Vector2(90, 56));
            c.tick = UiKit.Paint(UiKit.Centered(r, "Coche", new Vector2(0, -64), new Vector2(190, 48)), UiKit.Green, "rond", 1.8f);
            UiKit.Text(c.tick.transform, "Texte", "", 34, Color.white, Vector2.zero, new Vector2(180, 46));
            c.padlock = UiKit.Paint(UiKit.Centered(r, "Cadenas", new Vector2(92, 62), Vector2.one * 48), UiKit.Ink, "cadenas");
            c.button = UiKit.Clickable(r, () => Choose(c));
            return c;
        }

        void BuildPay()
        {
            pay = UiKit.Fill(side, "Caisse");
            payIcon = UiKit.Paint(UiKit.Centered(pay, "Image", new Vector2(-455, 330), new Vector2(190, 150)), Color.white, "coeur");
            payTitle = UiKit.Text(pay, "Titre", "Ça coûte", 66, UiKit.Ink, new Vector2(-170, 332), new Vector2(360, 100));
            var tag = UiKit.Centered(pay, "Prix", new Vector2(130, 332), new Vector2(230, 118));
            UiKit.Paint(tag, UiKit.Red, "rond", 1);
            payPrice = UiKit.Text(tag, "Nombre", "", 88, Color.white, Vector2.zero, new Vector2(210, 110));

            tray = UiKit.Centered(pay, "Plateau", new Vector2(0, 90), new Vector2(1080, 310));
            UiKit.Paint(tray, UiKit.Sand, "rond", .6f);
            sum = UiKit.Text(pay, "Somme", "", 62, UiKit.Blue, new Vector2(0, -108), new Vector2(1060, 80));
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var r = UiKit.Centered(pay, "Monnaie", new Vector2(-405 + i * 270, -240), new Vector2(250, 172));
                UiKit.Paint(UiKit.Fill(r, "Fond"), UiKit.Hex("#FFE2A6"), "rond", .8f);
                UiKit.Picture(r, Pic(Money[i]), Vector2.zero, i < 2 ? 150 : 220);
                money[i] = UiKit.Clickable(r, () => Give(Money[k]));
            }
            undo = UiKit.BigButton(pay, "Enlever", new Vector2(-250, -420), new Vector2(420, 112), UiKit.Blue, Undo);
            back = UiKit.BigButton(pay, "Retour", new Vector2(250, -420), new Vector2(420, 112), UiKit.Hex("#8A5A3A"), () => ShowPay(null));
            pay.gameObject.SetActive(false);
        }

        static string Pic(int v) => (v < 5 ? "euro" : "billet") + v;

        // ------------------------------------------------------------ ouverture
        /// <summary>Ouvre la boutique (ou l'armoire) et attend qu'on en sorte.</summary>
        public IEnumerator Visit(bool atHome)
        {
            Open = true; busy = false; home = atHome;
            Arrange();
            root.gameObject.SetActive(true);
            G.hud.Show(false);
            G.hero.visual.posing = true;
            G.cam.Focus(G.hero.transform.position + new Vector3(2.15f, 1.45f, 0), 8.6f);
            G.Sound("porte", .4f);
            shownPurse = G.Coins;
            ShowPay(null);
            Refresh();
            // s'il peut s'offrir quelque chose de neuf, on le lui montre ; sinon le bouton « Continuer » est prêt
            var first = cards.FirstOrDefault(c => home ? c.holder.gameObject.activeSelf : c.item.ForSale && !Wardrobe.Has(c.item) && !Locked(c.item) && c.item.price <= G.Coins);
            Select(first != null ? first.button : leave);
            looked = null;
            string hello = home ? "armoire_bonjour" : "boutique_bonjour";
            quietUntil = Time.time + (G.FirstTime(hello) ? G.sound.Say(hello) : 0);
            for (float t = 0; t < 1; t += Time.deltaTime / .35f) { side.anchoredPosition = new Vector2(330 + 1500 * (1 - UiKit.Pop(t)), 0); yield return null; }
            side.anchoredPosition = new Vector2(330, 0);
            while (Open) yield return null;
            G.sound.Hush();
            G.hero.visual.Try(null); G.cat.Try(null);
            G.hero.visual.posing = false;
            G.hud.Show(true);
            root.gameObject.SetActive(false);
            G.SaveProgress();
        }

        static bool Locked(Wardrobe.Item i) => i.place == Wardrobe.Place.Sword && !Game.I.Has(Power.Sword);
        static void Select(Button b) => EventSystem.current.SetSelectedGameObject(b.gameObject);

        void Refresh()
        {
            foreach (var c in cards)
            {
                bool has = Wardrobe.Has(c.item), wears = Wardrobe.Wears(c.item), locked = Locked(c.item);
                c.tick.gameObject.SetActive(has);
                c.tick.color = wears || c.item.place == Wardrobe.Place.Heart ? UiKit.Green : UiKit.Blue;
                c.tick.GetComponentInChildren<TextMeshProUGUI>().text = c.item.place == Wardrobe.Place.Heart ? "Plein !" : wears ? "Je le porte" : "À moi";
                c.price.gameObject.SetActive(!has); c.coin.SetActive(!has);
                c.price.color = c.item.price <= G.Coins ? UiKit.Ink : UiKit.Hex("#B0533F");
                c.edge.color = wears ? UiKit.Green : UiKit.Ink;
                c.padlock.gameObject.SetActive(locked && !has);
                c.icon.color = new Color(c.icon.color.r, c.icon.color.g, c.icon.color.b, locked ? .45f : 1);
            }
        }

        // ------------------------------------------------------------ dans la boutique
        void Update()
        {
            if (!Open) return;
            shownPurse = Mathf.RoundToInt(Mathf.MoveTowards(shownPurse, G.Coins, Mathf.Max(1, 60 * Time.deltaTime)));
            purse.text = shownPurse.ToString();
            shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 2.4f);
            tray.anchoredPosition = new Vector2(Mathf.Sin(shake * 34) * 22 * shake, 90);

            var on = EventSystem.current.currentSelectedGameObject;
            if (!on || !on.activeInHierarchy) { Select(paying != null ? money[0] : leave); on = EventSystem.current.currentSelectedGameObject; }
            if (paying == null && on != looked)
            {
                looked = on;
                var c = cards.FirstOrDefault(k => k.button.gameObject == on);
                Show(c?.item);
                if (c == null && home && Game.I.Data.owned.Count == 0) label.text = "Elle est vide. Va gagner des cadeaux !";
            }
            if (Controls.fake.HasValue && Controls.Confirm) ExecuteEvents.Execute(on, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            if (busy) return;
            if (paying != null && Controls.Digit > 0) Give(Money[Controls.Digit - 1]);
            if (Controls.Pause) { if (paying != null) ShowPay(null); else Open = false; }
        }

        /// <summary>Le héros (ou le chat) essaie l'objet regardé.</summary>
        void Show(Wardrobe.Item i)
        {
            G.hero.visual.Try(i?.id); G.cat.Try(i?.id);
            if (i == null) { label.text = ""; return; }
            label.text = i.name;
            G.Sound("pas1", .4f);
            if (Time.time > quietUntil) G.sound.Say("objet_" + i.id);
        }

        void Choose(Card c)
        {
            if (busy) return;
            var i = c.item;
            if (Wardrobe.Has(i))
            {
                if (i.place == Wardrobe.Place.Heart) { G.sound.Say("boutique_plein"); label.text = "Tu as tous les cœurs !"; return; }
                Wardrobe.Wear(i, !Wardrobe.Wears(i));
                G.Sound("clic");
                if (!Wardrobe.Wears(i)) { G.hero.visual.Try(null); G.cat.Try(null); } else { G.hero.visual.Try(i.id); G.cat.Try(i.id); }
                Refresh();
            }
            else if (Locked(i)) { G.Sound("faux"); label.text = "Gagne d'abord l'épée !"; G.sound.Say("boutique_verrou"); }
            else if (i.price > G.Coins)
            {
                int missing = i.price - G.Coins;
                G.Sound("faux");
                label.text = missing > 1 ? $"Il te manque {missing} pièces." : "Il te manque 1 pièce.";
                G.sound.Say("boutique_manque");
            }
            else { G.Sound("clic"); ShowPay(i); }
        }

        // ------------------------------------------------------------ la caisse
        void ShowPay(Wardrobe.Item i)
        {
            var before = paying;
            paying = i;
            given.Clear(); tooMuch = 0;
            shelf.gameObject.SetActive(i == null);
            pay.gameObject.SetActive(i != null);
            if (i == null)
            {
                if (before != null) { looked = null; Select(cards.First(c => c.item == before).button); }
                return;
            }
            payIcon.sprite = UiKit.Icon(i.icon);
            payIcon.color = i.place == Wardrobe.Place.Heart ? UiKit.Hex("#F2385A") : Color.white;
            payPrice.text = i.price + " €";
            G.sound.Say("prix_" + i.price);
            Tray();
            Select(money[0]);
        }

        int Total => given.Sum();

        void Tray()
        {
            UiKit.Clear(tray);
            int n = given.Count, perRow = n > 6 ? Mathf.CeilToInt(n / 2f) : Mathf.Max(1, n), rows = n > 6 ? 2 : 1;
            float s = Mathf.Min(rows > 1 ? 136 : 210, 1000f / perRow - 10);
            for (int k = 0; k < n; k++)
            {
                int row = k / perRow, inRow = Mathf.Min(perRow, n - row * perRow);
                UiKit.Picture(tray, Pic(given[k]), new Vector2((k % perRow - (inRow - 1) / 2f) * (s + 10), ((rows - 1) / 2f - row) * (s + 8)), s);
            }
            if (n == 0) { UiKit.Text(tray, "Aide", "Mets le compte juste !", 70, new Color(.23f, .14f, .07f, .45f), Vector2.zero, new Vector2(980, 160)); sum.text = ""; }
            else sum.text = (n > 1 && n < 9 ? string.Join(" + ", given) + " = " : "") + $"<color=#D9402E>{Total}</color>";
        }

        void Give(int v)
        {
            if (busy || paying == null) return;
            given.Add(v);
            G.Sound("piece", .8f);
            Tray();
            if (Total == paying.price) StartCoroutine(Paid());
            else if (Total > paying.price) StartCoroutine(TooMuch());
        }

        void Undo()
        {
            if (busy || given.Count == 0) return;
            given.RemoveAt(given.Count - 1);
            Tray();
        }

        IEnumerator TooMuch()
        {
            busy = true;
            shake = 1;
            G.Sound("faux");
            G.sound.Say("boutique_trop");
            yield return new WaitForSeconds(1.1f);
            given.RemoveAt(given.Count - 1);
            Tray();
            busy = false;
            // après deux erreurs, on souffle la réponse : le bon bouton est déjà choisi
            if (++tooMuch >= 2) Select(money[System.Array.FindLastIndex(Money, m => m <= paying.price - Total)]);
        }

        IEnumerator Paid()
        {
            busy = true;
            sum.text = sum.text.Replace("#D9402E", "#2F9E57");
            yield return new WaitForSeconds(.35f);
            var i = paying;
            G.Sound("caisse");
            G.Spend(i.price);
            Wardrobe.Own(i);
            G.SaveProgress();
            if (i.place == Wardrobe.Place.Heart) G.RefreshHearts();
            G.hero.visual.Try(i.id); G.cat.Try(i.id);
            G.hero.visual.Pose("Cheer", 2.2f);
            Fx.Burst(G.hero.Chest + Vector3.up * .8f, new Color(1, .85f, .4f), 50, 7, .4f, 1.1f, .4f);
            yield return new WaitForSeconds(.5f);
            G.Sound("juste");
            G.sound.Say("boutique_bravo");
            yield return new WaitForSeconds(1.2f);
            Refresh();
            ShowPay(null);
            looked = cards.First(c => c.item == i).button.gameObject;      // ne pas répéter son nom
            label.text = "C'est à toi !";
            busy = false;
        }

        public void TestLeave() => leave.onClick.Invoke();
        public void TestPick(string id) { var c = cards.First(k => k.item.id == id); Select(c.button); c.button.onClick.Invoke(); }

        /// <summary>Pour le testeur automatique : achète un objet en payant avec les plus grosses pièces d'abord.</summary>
        public IEnumerator TestBuy(string id, bool mistake)
        {
            var c = cards.First(k => k.item.id == id);
            Select(c.button); yield return new WaitForSeconds(.6f);
            c.button.onClick.Invoke(); yield return new WaitForSeconds(.6f);
            if (mistake) { while (paying != null && Total <= paying.price && !busy) { Give(10); yield return new WaitForSeconds(.2f); } yield return new WaitForSeconds(1.6f); }
            while (paying != null && !busy) { Give(Money.Last(m => m <= paying.price - Total)); yield return new WaitForSeconds(.35f); }
            while (busy) yield return null;
        }
    }
}
