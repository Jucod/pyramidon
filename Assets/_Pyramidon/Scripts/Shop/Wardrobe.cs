using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>
    /// Tout ce qui se porte : ce qu'on achète à la boutique avec ses pièces, et ce qu'on gagne avec des exercices.
    /// Rien n'est obligatoire pour finir le jeu : c'est pour s'amuser.
    /// Pour ajouter un objet : une ligne dans Items, son dessin dans Model, sa phrase dans Outils/enigmes.py,
    /// puis le menu « Pyramidon > 4. Photographier la boutique » fabrique son image.
    /// </summary>
    public static class Wardrobe
    {
        public enum Place { Hat, Cape, Sword, Cat, Trail, Heart, Suit, Self }

        public class Item
        {
            public string id, name;
            public int price;
            /// <summary>Les tenues complètes se paient en étoiles : il faut faire des exercices.</summary>
            public bool inStars;
            public Place place;
            /// <summary>Si ça se gagne au lieu de s'acheter : la récompense qui le donne.</summary>
            public Power gift;
            public bool ForSale => gift == Power.None && place != Place.Self;
            /// <summary>Son image dans Resources/UI.</summary>
            public string icon;
        }

        public const int MaxHearts = 2;
        public static readonly Item[] Items =
        {
            // à la boutique
            Sale("noeud", "Le nœud du chat", 5, Place.Cat),
            Sale("casquette", "La casquette", 8, Place.Hat),
            Sale("fleurs", "La couronne de fleurs", 10, Place.Hat),
            Sale("lapin", "Les oreilles de lapin", 12, Place.Hat),
            Sale("pirate", "Le chapeau de pirate", 15, Place.Hat),
            Sale("coeur", "Un cœur en plus", 18, Place.Heart),
            Sale("cape_etoiles", "La cape étoilée", 22, Place.Cape),
            Sale("cape_arc", "La cape arc-en-ciel", 30, Place.Cape),
            Sale("laser", "L'épée laser", 35, Place.Sword),
            Sale("etoiles", "Les pas d'étoiles", 40, Place.Trail),
            // les tenues, en étoiles
            Suit("tenue_archer", "La tenue d'archer", 5), Suit("tenue_mage", "La robe de mage", 6), Suit("tenue_fee", "La robe de fée", 7), Suit("tenue_ninja", "La tenue de ninja", 8),
            Suit("tenue_viking", "La tenue de viking", 10), Suit("tenue_chevalier", "L'armure d'Arthur", 12), Suit("tenue_dragon", "L'armure du dragon", 15), Suit("tenue_or", "L'armure en or", 20),
            // soi-même
            Sale("garcon", "Un garçon", 0, Place.Self), Sale("fille", "Une fille", 0, Place.Self),
            // à gagner
            Gift("chapeau", "Le chapeau", Place.Hat, Power.Hat),
            Gift("cape", "La cape dorée", Place.Cape, Power.Cape),
            Gift("nemes", "La couronne de pharaon", Place.Hat, Power.Crown),
            Gift("casque", "Le casque", Place.Hat, Power.Helmet),
            Gift("cape_rouge", "La cape rouge", Place.Cape, Power.RedCape),
            Gift("couronne_roi", "La couronne du roi", Place.Hat, Power.KingCrown),
            Gift("viking", "Le casque viking", Place.Hat, Power.Viking, "objet_viking"),
            Gift("magicien", "Le chapeau magique", Place.Hat, Power.Wizard, "objet_magicien"),
            Gift("plume", "Le chapeau à plume", Place.Hat, Power.Feather, "objet_plume"),
        };

        static Item Sale(string id, string name, int price, Place place) => new Item { id = id, name = name, price = price, place = place, icon = place == Place.Heart ? "coeur" : "objet_" + id };
        static Item Suit(string id, string name, int stars) { var i = Sale(id, name, stars, Place.Suit); i.inStars = true; return i; }
        static Item Gift(string id, string name, Place place, Power gift, string icon = null) => new Item { id = id, name = name, place = place, gift = gift, icon = icon ?? id };

        static SaveData Data => Game.I.Data;
        /// <summary>L'habit que donne cette récompense, ou null.</summary>
        public static Item For(Power p) => p == Power.None ? null : Items.FirstOrDefault(i => i.gift == p);
        public static bool Has(Item i) => i.place == Place.Self || (i.place == Place.Heart ? Data.boughtHearts >= MaxHearts : Data.owned.Contains(i.id));
        static string Avatar => string.IsNullOrEmpty(Data.avatar) ? "garcon" : Data.avatar;
        public static bool Wears(Item i) => i.place == Place.Self ? Avatar == i.id : Data.worn.Contains(i.id);
        /// <summary>L'objet porté à cet endroit, ou null.</summary>
        public static string WornAt(Place p) => Items.FirstOrDefault(i => i.place == p && Wears(i))?.id;

        /// <summary>Un nouvel objet : on le met tout de suite.</summary>
        public static void Own(Item i)
        {
            if (i.place == Place.Heart) { Data.boughtHearts++; return; }
            if (!Data.owned.Contains(i.id)) Data.owned.Add(i.id);
            Wear(i, true);
        }

        /// <summary>Met ou enlève. Un seul chapeau à la fois !</summary>
        public static void Wear(Item i, bool on)
        {
            if (i.place == Place.Self) { Data.avatar = i.id; Game.I.SaveProgress(); return; }
            // une tenue se voit en entier : elle vient avec son chapeau et sa cape, qu'on peut changer ensuite
            foreach (var o in Items) if (o.place == i.place || on && i.place == Place.Suit && (o.place == Place.Hat || o.place == Place.Cape)) Data.worn.Remove(o.id);
            if (on) Data.worn.Add(i.id);
            Game.I.SaveProgress();
        }

        // ------------------------------------------------------------ les modèles
        static Material M(string hex, float smooth = .3f, float metal = 0, float glow = 0) => Shape.Mat(Shape.Hex(hex), smooth, metal, glow);

        /// <summary>Fabrique l'objet. Les chapeaux sont posés comme sur la tête du héros (le haut du crâne est vers y = 0,75).</summary>
        public static Transform Model(string id, Transform parent)
        {
            var t = Shape.Group(parent, id);
            switch (id)
            {
                case "casquette": Cap(t); break;
                case "fleurs": Flowers(t); break;
                case "lapin": Rabbit(t); break;
                case "pirate": Pirate(t); break;
                case "viking": Viking(t); break;
                case "magicien": Wizard(t); break;
                case "cape_etoiles": Cape(t, false); break;
                case "cape_arc": Cape(t, true); break;
                case "laser": Laser(t); break;
                case "noeud": Bow(t); break;
                case "plume": Feather(t); break;
            }
            return t;
        }

        static Mesh Dome(float r, float h, float open = 0)
        {
            var p = new Vector2[9];
            for (int i = 0; i < 9; i++)
            {
                float a = i / 8f * Mathf.PI * .5f;
                p[i] = new Vector2(Mathf.Cos(a) * r, open + Mathf.Sin(a) * h);
            }
            return MeshKit.Lathe(p, 32, true);
        }

        /// <summary>Une couture ou une bande qui passe par-dessus un dôme, d'un bord à l'autre.</summary>
        static void Arch(Transform t, Material m, float turn, float r, float h, float width)
        {
            var q = Quaternion.Euler(0, turn, 0);
            Vector3 last = q * new Vector3(r, 0, 0);
            for (int i = 1; i <= 14; i++)
            {
                float a = i / 14f * Mathf.PI;
                var p = q * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * h, 0);
                Shape.Rod(t, m, last, p, width);
                Shape.Ball(t, m, p, width);
                last = p;
            }
        }

        static void Cap(Transform t)
        {
            t.localPosition = new Vector3(0, .5f, -.02f); t.localRotation = Quaternion.Euler(-8, 0, 0);
            Material red = M("#E8412F", .35f), white = M("#FFF6E6", .3f), dark = M("#B82C1E", .35f);
            Shape.Add(t, Dome(.66f, .5f), red, Vector3.zero, Vector3.one);
            for (int i = 0; i < 3; i++) Arch(t, dark, i * 60, .665f, .505f, .035f);
            Shape.Add(t, MeshKit.Torus, dark, Vector3.zero, new Vector3(1.26f, 1.26f, .55f), new Vector3(90, 0, 0));
            Shape.Ball(t, white, new Vector3(0, .5f, 0), .15f);
            Shape.Ball(t, dark, new Vector3(0, .02f, .82f), new Vector3(1.05f, .1f, .95f), new Vector3(10, 0, 0));
            // une étoile devant
            var star = Shape.Group(t, "Etoile", new Vector3(0, .27f, .59f)); star.localRotation = Quaternion.Euler(-28, 0, 0);
            Star(star, .34f, M("#FFD23F", .5f, 0, .7f));
        }

        /// <summary>Petite étoile à cinq branches, tournée vers +Z.</summary>
        static void Star(Transform t, float size, Material m)
        {
            for (int i = 0; i < 5; i++)
                Shape.Add(t, MeshKit.Cone, m, Vector3.zero, new Vector3(size * .42f, size * .55f, size * .16f), new Vector3(0, 0, i * 72));
        }

        static void Flowers(Transform t)
        {
            t.localPosition = new Vector3(0, .6f, -.02f); t.localRotation = Quaternion.Euler(-9, 0, 0);
            Material leaf = M("#4FB35A"), stem = M("#3E7A3A"), heart = M("#FFD23F", .4f, 0, .3f);
            Shape.Add(t, MeshKit.Torus, stem, Vector3.zero, new Vector3(1.26f, 1.26f, 1), new Vector3(90, 0, 0));
            string[] c = { "#FF7EB0", "#FFFFFF", "#B98BFF", "#FF9F43", "#6EC6FF" };
            for (int i = 0; i < 11; i++)
            {
                float a = i * 360f / 11;
                var f = Shape.Group(t, "Fleur", Quaternion.Euler(0, a, 0) * new Vector3(0, .05f, .64f));
                f.localRotation = Quaternion.Euler(0, a, 0) * Quaternion.Euler(-18, 0, i * 25);
                var petal = M(c[i % 5], .35f, 0, .1f);
                for (int k = 0; k < 5; k++) Shape.Ball(f, petal, Quaternion.Euler(0, 0, k * 72) * new Vector3(0, .115f, 0), new Vector3(.15f, .19f, .07f), new Vector3(0, 0, k * 72));
                Shape.Ball(f, heart, new Vector3(0, 0, .035f), .12f);
                Shape.Ball(t, leaf, Quaternion.Euler(0, a + 16, 0) * new Vector3(0, -.04f, .64f), new Vector3(.24f, .11f, .06f), new Vector3(0, a + 16, 25));
            }
        }

        static void Rabbit(Transform t)
        {
            t.localPosition = new Vector3(0, .62f, -.04f);
            Material fur = M("#FFF9F2", .2f), pink = M("#FF9DBB", .3f), band = M("#FF6FA0", .4f);
            Shape.Add(t, MeshKit.Torus, band, new Vector3(0, -.36f, 0), new Vector3(1.32f, 1.24f, 1.1f));
            for (int s = -1; s <= 1; s += 2)
            {
                var ear = Shape.Group(t, "Oreille", new Vector3(s * .27f, .16f, 0));
                ear.localRotation = Quaternion.Euler(-8, 0, -s * 12);
                Shape.Ball(ear, fur, new Vector3(0, .42f, 0), new Vector3(.32f, .98f, .2f));
                Shape.Ball(ear, pink, new Vector3(0, .42f, .07f), new Vector3(.18f, .74f, .12f));
            }
        }

        static void Pirate(Transform t)
        {
            t.localPosition = new Vector3(0, .62f, 0); t.localRotation = Quaternion.Euler(-6, 0, 0);
            Material black = M("#2B2733", .25f), gold = M("#FFC93C", .7f, .5f), white = M("#FFF9EE", .4f, 0, .25f), dark = M("#17141C", .5f);
            Shape.Add(t, Dome(.58f, .46f), black, Vector3.zero, Vector3.one);
            // le bord relevé devant et derrière
            for (int s = -1; s <= 1; s += 2)
                for (int i = -12; i <= 12; i++)
                {
                    float k = i / 12f, h = Mathf.Lerp(.62f, .2f, Mathf.Abs(k));
                    var at = new Vector3(k * .92f, h * .5f - .1f, s * Mathf.Lerp(.62f, .12f, k * k));
                    Shape.Add(t, MeshKit.Block(new Vector3(.24f, h, .09f), .04f, 1), black, at, Vector3.one, new Vector3(s * 10, s * -k * 38, 0));
                    Shape.Ball(t, gold, at + new Vector3(0, h * .5f, 0), new Vector3(.24f, .1f, .14f), new Vector3(0, s * -k * 38, 0));
                }
            var skull = Shape.Group(t, "Crane", new Vector3(0, .24f, .7f));
            Shape.Rod(skull, white, new Vector3(-.24f, -.16f, 0), new Vector3(.24f, .1f, 0), .07f); Shape.Rod(skull, white, new Vector3(.24f, -.16f, 0), new Vector3(-.24f, .1f, 0), .07f);
            Shape.Ball(skull, white, new Vector3(0, .05f, .02f), new Vector3(.3f, .28f, .16f)); Shape.Ball(skull, white, new Vector3(0, -.09f, .02f), new Vector3(.17f, .13f, .13f));
            for (int s = -1; s <= 1; s += 2) Shape.Ball(skull, dark, new Vector3(s * .065f, .04f, .09f), new Vector3(.085f, .1f, .05f));
        }

        static void Viking(Transform t)
        {
            t.localPosition = new Vector3(0, .5f, -.03f); t.localRotation = Quaternion.Euler(-6, 0, 0);
            Material steel = M("#AEB9C9", .7f, .55f), gold = M("#FFB82E", .7f, .6f), horn = M("#FFF0D2", .4f);
            Shape.Add(t, Dome(.67f, .56f), steel, Vector3.zero, Vector3.one);
            Shape.Add(t, MeshKit.Torus, gold, new Vector3(0, .02f, 0), new Vector3(1.31f, 1.31f, 1.4f), new Vector3(90, 0, 0));
            Arch(t, gold, 90, .68f, .57f, .13f);
            Shape.Add(t, MeshKit.Block(new Vector3(.16f, .34f, .1f), .04f, 1), gold, new Vector3(0, -.1f, .66f), Vector3.one, new Vector3(6, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 last = new Vector3(s * .6f, .2f, 0);
                Shape.Ball(t, gold, last, new Vector3(.2f, .32f, .32f));
                for (int i = 1; i <= 7; i++)
                {
                    float a = i / 7f * 1.5f;
                    var p = new Vector3(s * (.6f + Mathf.Sin(a) * .5f), .2f + (1 - Mathf.Cos(a)) * .72f, 0);
                    Shape.Rod(t, horn, last, p, .27f - i * .031f);
                    Shape.Ball(t, horn, p, .27f - i * .031f);
                    last = p;
                }
            }
        }

        static void Wizard(Transform t)
        {
            t.localPosition = new Vector3(0, .66f, -.02f); t.localRotation = Quaternion.Euler(-8, 0, 0);
            Material blue = M("#4B3FA8", .3f), star = M("#FFD23F", .4f, 0, 1.1f), band = M("#FFB31F", .5f, .2f);
            Shape.Add(t, MeshKit.Lathe(new[] { new Vector2(.3f, -.03f), new Vector2(.9f, -.05f), new Vector2(.98f, -.01f), new Vector2(.9f, .03f), new Vector2(.5f, .05f) }, 32, true), blue, Vector3.zero, Vector3.one);
            Vector3 last = Vector3.zero;
            float r0 = .56f;
            // le cône se plie doucement vers l'arrière
            for (int i = 0; i < 8; i++)
            {
                float k = i / 8f, r1 = Mathf.Lerp(.56f, .04f, (i + 1) / 8f);
                var seg = Shape.Add(t, MeshKit.Lathe(new[] { new Vector2(r0 + .018f, -.06f), new Vector2(r1, .2f), new Vector2(0, .21f) }, 28, false), blue, last, Vector3.one, new Vector3(-k * 38, 0, k * 26));
                last += seg.localRotation * new Vector3(0, .19f, 0);
                r0 = r1;
            }
            Shape.Ball(t, star, last, .17f);
            Shape.Add(t, MeshKit.Lathe(new[] { new Vector2(.575f, .02f), new Vector2(.56f, .16f) }, 32, true), band, Vector3.zero, Vector3.one);
            foreach (var (a, y, r, s) in new[] { (0f, .36f, .43f, .3f), (55f, .26f, .5f, .22f), (-50f, .3f, .47f, .24f), (24f, .62f, .31f, .2f), (180f, .34f, .44f, .28f), (120f, .5f, .37f, .22f), (-120f, .46f, .38f, .24f) })
            {
                var g = Shape.Group(t, "Etoile", Quaternion.Euler(0, a, 0) * new Vector3(0, y, r));
                g.localRotation = Quaternion.Euler(0, a, 0) * Quaternion.Euler(-28, 0, 10);
                Star(g, s, star);
            }
        }

        /// <summary>Le chapeau vert de Robin, avec sa plume rouge.</summary>
        static void Feather(Transform t)
        {
            t.localPosition = new Vector3(0, .62f, -.02f); t.localRotation = Quaternion.Euler(-7, 0, 4);
            Material felt = M("#3E8E4B", .2f), dark = M("#2C6636", .2f), red = M("#E8412F", .4f, 0, .15f), white = M("#FFF6E6", .4f);
            Shape.Add(t, MeshKit.Lathe(new[] { new Vector2(.58f, -.04f), new Vector2(.6f, .16f), new Vector2(.42f, .42f), new Vector2(.16f, .56f), new Vector2(0, .58f) }, 32, true), felt, Vector3.zero, new Vector3(1, 1, 1.12f));
            // le bord remonte derrière et pointe devant
            Shape.Ball(t, dark, new Vector3(0, .0f, .3f), new Vector3(1.24f, .1f, 1.5f), new Vector3(8, 0, 0));
            for (int i = -4; i <= 4; i++) Shape.Add(t, MeshKit.Block(new Vector3(.3f, .24f, .06f), .03f, 1), dark, Quaternion.Euler(0, 180 + i * 24, 0) * new Vector3(0, .08f, .66f), Vector3.one, new Vector3(-8, 180 + i * 24, 0));
            var f = Shape.Group(t, "Plume", new Vector3(.5f, .12f, -.05f)); f.localRotation = Quaternion.Euler(-34, 0, -14);
            for (int i = 0; i < 6; i++) Shape.Ball(f, i == 5 ? white : red, new Vector3(0, .1f + i * .15f, -i * i * .012f), new Vector3(.05f, .3f, .2f - Mathf.Abs(i - 2.5f) * .02f), new Vector3(-i * 5, 0, 0));
        }

        static void Cape(Transform t, bool rainbow)
        {
            t.localPosition = new Vector3(0, .22f, -.26f);
            string[] c = { "#F2385A", "#FF9F1C", "#FFE14D", "#4CCB5F", "#3FA9F5", "#8E5BE8" };
            if (rainbow)
                for (int i = 0; i < 6; i++) Shape.Add(t, MeshKit.Block(new Vector3(.76f + i * .035f, .185f, .065f), .025f, 1), M(c[i], .35f, 0, .22f), new Vector3(0, -.06f - i * .172f, -.05f - i * .012f), Vector3.one);
            else
            {
                Shape.Add(t, MeshKit.Block(new Vector3(.82f, 1.02f, .06f), .03f, 1), M("#2A3FA0", .35f), new Vector3(0, -.48f, -.05f), Vector3.one);
                Shape.Add(t, MeshKit.Block(new Vector3(.85f, .1f, .08f), .03f, 1), M("#C9D6FF", .6f, .3f), new Vector3(0, -.96f, -.05f), Vector3.one);
                foreach (var (x, y, s) in new[] { (0f, -.34f, .46f), (-.24f, -.12f, .2f), (.26f, -.16f, .24f), (-.25f, -.62f, .26f), (.24f, -.68f, .2f), (0f, -.8f, .16f) })
                {
                    var g = Shape.Group(t, "Etoile", new Vector3(x, y, -.1f));
                    g.localRotation = Quaternion.Euler(0, 180, 8);
                    Star(g, s, M("#FFE066", .4f, 0, 1.2f));
                }
            }
        }

        static void Laser(Transform t)
        {
            Material hilt = M("#C9D3DE", .8f, .6f), dark = M("#2A2F3A", .4f), blade = M("#38FF7A", .2f, 0, 3.2f), core = M("#E9FFF0", .2f, 0, 3);
            Shape.Rod(t, dark, new Vector3(0, -.22f, 0), new Vector3(0, .2f, 0), .13f);
            foreach (float y in new[] { -.2f, -.06f, .08f, .22f }) Shape.Add(t, MeshKit.Cylinder, hilt, new Vector3(0, y, 0), new Vector3(.18f, .06f, .18f));
            Shape.Rod(t, blade, new Vector3(0, .28f, 0), new Vector3(0, 1.62f, 0), .15f);
            Shape.Rod(t, core, new Vector3(0, .28f, -.045f), new Vector3(0, 1.58f, -.045f), .07f);
        }

        static void Bow(Transform t)
        {
            Material red = M("#F0264A", .5f, 0, .12f), dark = M("#B3152F", .5f);
            for (int s = -1; s <= 1; s += 2)
            {
                Shape.Ball(t, red, new Vector3(s * .19f, .02f, 0), new Vector3(.36f, .29f, .15f), new Vector3(0, 0, s * 18));
                Shape.Ball(t, dark, new Vector3(s * .2f, .02f, .05f), new Vector3(.2f, .13f, .09f), new Vector3(0, 0, s * 18));
                Shape.Ball(t, red, new Vector3(s * .11f, -.19f, -.01f), new Vector3(.13f, .32f, .07f), new Vector3(0, 0, s * 24));
            }
            Shape.Ball(t, dark, new Vector3(0, .01f, .05f), new Vector3(.14f, .16f, .14f));
        }
    }
}
