using TMPro;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>La partie « village » du décor : maisonnettes, sapin de fête, réverbères, barrières.</summary>
    public partial class Decor
    {
        static Material Snow => Shape.Mat(Shape.Hex("#F7FBFF"), .35f, 0, .06f);
        static Material Cream => Shape.Mat(Shape.Hex("#FBEBCB"), .1f);

        void Village()
        {
            switch (kind)
            {
                case Kind.Home: Cottage(Cream, "#3E7FC4", "#F0C04A"); Sign("chapeau", null); break;
                case Kind.Shop: Cottage(Cream, "#E0503F", "#58B368"); Awning(); Sign("piece_or", null); break;
                case Kind.Forge: Cottage(Wall1, "#7A4A3A", "#E8903A"); Anvil(); Sign(null, "1 2 3"); break;
                case Kind.School: Cottage(Shape.Mat(Shape.Hex("#E7DDF6"), .1f), "#7B52C0", "#FFC93C"); Telescope(); Sign(null, "A B C"); break;
                case Kind.Camp: Tent(); break;
                case Kind.FestiveTree: FestiveTree(); break;
                case Kind.Lamp: Lamp(); break;
                case Kind.Fence: Fence(); break;
                case Kind.Flowers: Flowers(); break;
                case Kind.Gifts: Gifts(); break;
                case Kind.Moon: Shape.Ball(root, Shape.Mat(Shape.Hex("#FFF4C8"), .1f, 0, 1.3f), Vector3.zero, height); Shape.Ball(root, Shape.Mat(Shape.Hex("#FFE9A0"), .1f, 0, 1.1f), new Vector3(-.16f, .12f, -.42f) * height, height * .2f); break;
            }
        }

        /// <summary>Une maison ronde au toit pointu et enneigé. La porte est du côté de la caméra.</summary>
        void Cottage(Material walls, string roof, string door)
        {
            const float r = 2.7f;
            Material tiles = Shape.Mat(Shape.Hex(roof), .3f), edge = Shape.Mat(Shape.Hex(roof) * .78f, .3f);
            Shape.Add(root, MeshKit.Lathe(new[] { new Vector2(r * 1.1f, 0), new Vector2(r * 1.1f, .4f), new Vector2(r * 1.02f, .5f) }, 32, false), Wall2, Vector3.zero, Vector3.one);
            Shape.Add(root, MeshKit.Lathe(new[] { new Vector2(r, .3f), new Vector2(r * 1.03f, 1.6f), new Vector2(r * .97f, 3.3f), new Vector2(0, 3.3f) }, 36, true), walls, Vector3.zero, Vector3.one);
            // colombages
            for (int i = 0; i < 9; i++)
            {
                float a = 180 + (i - 4) * 40;
                if (i == 4) continue;
                Shape.Add(root, MeshKit.Block(new Vector3(.2f, 3, .16f), .05f, 3), Wood, Quaternion.Euler(0, a, 0) * new Vector3(0, 0, r * 1.02f) + Vector3.up * 1.8f, Vector3.one, new Vector3(0, a, 0));
            }
            // le toit, un peu courbé comme un chapeau
            Vector2[] shape = { new Vector2(0, 2.7f), new Vector2(r * 1.42f, 2.7f), new Vector2(r * 1.4f, 2.95f), new Vector2(r * 1.02f, 3.75f), new Vector2(r * .58f, 4.9f), new Vector2(r * .24f, 6.1f), new Vector2(0, 7) };
            Shape.Add(root, MeshKit.Lathe(shape, 32, true), tiles, Vector3.zero, Vector3.one);
            Shape.Add(root, MeshKit.Torus, edge, new Vector3(0, 2.82f, 0), new Vector3(r * 2.7f, 1.1f, r * 2.7f));
            // la neige sur la pointe
            Shape.Add(root, MeshKit.Lathe(new[] { new Vector2(r * .72f, 4.55f), new Vector2(r * .76f, 4.62f), new Vector2(r * .62f, 4.98f), new Vector2(r * .29f, 6.15f), new Vector2(0, 7.12f) }, 32, true), Snow, Vector3.zero, Vector3.one);
            for (int i = 0; i < 9; i++) Shape.Ball(root, Snow, Quaternion.Euler(0, i * 40 + 12, 0) * new Vector3(0, 4.55f, r * .71f), new Vector3(.95f, .5f + i % 3 * .2f, .45f), new Vector3(0, i * 40 + 12, 0));
            Shape.Ball(root, Gold, new Vector3(0, 7.2f, 0), .42f);
            // cheminée
            Shape.Add(root, MeshKit.Block(new Vector3(.75f, 1.9f, .75f), .08f, 3), Wall2, new Vector3(1.75f, 4.6f, .5f), Vector3.one);
            Shape.Add(root, MeshKit.Block(new Vector3(.95f, .28f, .95f), .1f, 3), Snow, new Vector3(1.75f, 5.6f, .5f), Vector3.one);
            // porte ronde
            Material leaf = Shape.Mat(Shape.Hex(door), .3f);
            Shape.Add(root, MeshKit.Block(new Vector3(1.9f, 2.0f, .3f), .1f, 3), Wood, new Vector3(0, 1.05f, -r * 1.02f), Vector3.one);
            Shape.Add(root, MeshKit.Cylinder, Wood, new Vector3(0, 2.02f, -r * 1.02f), new Vector3(1.9f, .3f, 1.9f), new Vector3(90, 0, 0));
            Shape.Add(root, MeshKit.Block(new Vector3(1.5f, 1.9f, .3f), .08f, 3), leaf, new Vector3(0, 1.0f, -r * 1.02f - .06f), Vector3.one);
            Shape.Add(root, MeshKit.Cylinder, leaf, new Vector3(0, 1.95f, -r * 1.02f - .06f), new Vector3(1.5f, .3f, 1.5f), new Vector3(90, 0, 0));
            Shape.Ball(root, Gold, new Vector3(.5f, 1.1f, -r * 1.02f - .26f), .2f);
            Shape.Add(root, MeshKit.Block(new Vector3(2.2f, .2f, 1), .06f, 3), Wall2, new Vector3(0, .1f, -r * 1.2f), Vector3.one);
            // fenêtres allumées
            for (int s = -1; s <= 1; s += 2)
            {
                var q = Quaternion.Euler(0, 180 + s * 44, 0);
                var w = Shape.Group(root, "Fenetre", q * new Vector3(0, 1.75f, r * 1.03f)); w.localRotation = q;
                Shape.Add(w, MeshKit.Cylinder, Wood, Vector3.zero, new Vector3(1.15f, .24f, 1.15f), new Vector3(90, 0, 0));
                Shape.Add(w, MeshKit.Cylinder, Lit, new Vector3(0, 0, .04f), new Vector3(.9f, .24f, .9f), new Vector3(90, 0, 0));
                Shape.Add(w, MeshKit.Block(new Vector3(.08f, .9f, .1f), .02f, 1), Wood, new Vector3(0, 0, .15f), Vector3.one);
                Shape.Add(w, MeshKit.Block(new Vector3(.9f, .08f, .1f), .02f, 1), Wood, new Vector3(0, 0, .15f), Vector3.one);
            }
        }

        /// <summary>Un grand panneau au-dessus de la porte : une image, ou trois signes faciles.</summary>
        void Sign(string icon, string text)
        {
            var s = Shape.Group(root, "Enseigne", new Vector3(0, 3.7f, -3.75f));
            Shape.Add(s, MeshKit.Block(new Vector3(text == null ? 1.7f : 2.7f, 1.35f, .2f), .16f, 3), Wood, Vector3.zero, Vector3.one);
            Shape.Add(s, MeshKit.Block(new Vector3(text == null ? 1.45f : 2.45f, 1.1f, .2f), .13f, 3), Shape.Mat(Shape.Hex("#FFF3D6"), .15f, 0, .12f), new Vector3(0, 0, -.05f), Vector3.one);
            if (icon != null)
            {
                var g = Shape.Group(s, "Image", new Vector3(0, 0, -.18f)).gameObject.AddComponent<SpriteRenderer>();
                g.sprite = UiKit.Icon(icon);
                if (g.sprite) g.transform.localScale = Vector3.one * 1.02f / g.sprite.bounds.size.y;
            }
            else
            {
                var t = Shape.Group(s, "Texte", new Vector3(0, 0, -.19f)).gameObject.AddComponent<TextMeshPro>();
                t.font = UiKit.Font; t.text = text; t.fontSize = 7.5f; t.textWrappingMode = TextWrappingModes.NoWrap; t.alignment = TextAlignmentOptions.Center; t.color = UiKit.Ink; t.fontStyle = FontStyles.Bold;
                t.rectTransform.sizeDelta = new Vector2(2.6f, 1.2f);
            }
        }

        /// <summary>L'auvent rayé de la boutique et son étal.</summary>
        void Awning()
        {
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 5; i++)
                    Shape.Add(root, MeshKit.Block(new Vector3(.36f, .12f, 1.5f), .05f, 1), i % 2 == 0 ? Roof : Snow, new Vector3(s * 2.45f + (i - 2) * .36f, 2.5f, -3.0f), Vector3.one, new Vector3(-22, 0, 0));
            foreach (float x in new[] { -2.45f, 2.45f })
            {
                Shape.Add(root, MeshKit.Block(new Vector3(1.9f, .75f, .8f), .1f, 3), Wood, new Vector3(x, .4f, -3.1f), Vector3.one);
                string[] c = { "#F2385A", "#FFC93C", "#58B368", "#3FA9F5" };
                for (int i = 0; i < 4; i++) Shape.Ball(root, Shape.Mat(Shape.Hex(c[i]), .7f), new Vector3(x - .62f + i * .42f, .93f, -3.2f), .4f);
            }
        }

        void Anvil()
        {
            var a = Shape.Group(root, "Enclume", new Vector3(2.9f, 0, -2.6f));
            Shape.Add(a, MeshKit.Cylinder, Wood, new Vector3(0, .35f, 0), new Vector3(.95f, .7f, .95f));
            Shape.Add(a, MeshKit.Block(new Vector3(.45f, .4f, .4f), .06f, 1), Iron, new Vector3(0, .85f, 0), Vector3.one);
            Shape.Add(a, MeshKit.Block(new Vector3(1.25f, .32f, .55f), .08f, 1), Iron, new Vector3(0, 1.15f, 0), Vector3.one);
            Shape.Add(a, MeshKit.Cone, Iron, new Vector3(.62f, 1.17f, 0), new Vector3(.32f, .55f, .42f), new Vector3(0, 0, -90));
            // le four, tout rouge
            var f = Shape.Group(root, "Four", new Vector3(-3, 0, -2.3f));
            Shape.Add(f, MeshKit.Lathe(new[] { new Vector2(.95f, 0), new Vector2(1, .9f), new Vector2(.6f, 1.6f), new Vector2(.35f, 2.4f), new Vector2(0, 2.4f) }, 20, true), Wall2, Vector3.zero, Vector3.one);
            Shape.Ball(f, Shape.Mat(Shape.Hex("#FF8A2A"), .2f, 0, 1.8f), new Vector3(0, .62f, -.72f), new Vector3(.8f, .75f, .5f));
        }

        void Telescope()
        {
            var t = Shape.Group(root, "Lunette", new Vector3(2.9f, 0, -2.6f));
            for (int i = 0; i < 3; i++) Shape.Rod(t, Wood, new Vector3(0, 1.3f, 0), Quaternion.Euler(0, i * 120, 0) * new Vector3(0, 0, .6f), .1f);
            Shape.Rod(t, Gold, new Vector3(-.5f, 1.1f, 0), new Vector3(.55f, 1.8f, -.1f), .34f);
            Shape.Rod(t, Shape.Mat(Shape.Hex("#7B52C0"), .4f), new Vector3(.3f, 1.63f, -.07f), new Vector3(.75f, 1.93f, -.12f), .46f);
            // une pile de gros livres
            string[] c = { "#E0503F", "#3E7FC4", "#58B368", "#FFC93C" };
            for (int i = 0; i < 4; i++) Shape.Add(root, MeshKit.Block(new Vector3(1.15f - i * .08f, .26f, .85f), .06f, 1), Shape.Mat(Shape.Hex(c[i]), .3f), new Vector3(-2.9f, .14f + i * .27f, -2.7f), Vector3.one, new Vector3(0, i * 17 - 20, 0));
        }

        /// <summary>La tente de Robin et son feu de camp.</summary>
        void Tent()
        {
            Material cloth = Shape.Mat(Shape.Hex("#4C9A52"), .15f), stripe = Shape.Mat(Shape.Hex("#EADFB4"), .15f), dark = Shape.Mat(Shape.Hex("#3A2A20"));
            Shape.Add(root, MeshKit.Lathe(new[] { new Vector2(3, 0), new Vector2(1.7f, 2.3f), new Vector2(.12f, 4.9f), new Vector2(0, 4.9f) }, 10, false), cloth, Vector3.zero, Vector3.one, new Vector3(0, 18, 0));
            for (int i = 0; i < 10; i += 2)
            {
                float a = i * 36 + 36;
                Shape.Rod(root, stripe, Quaternion.Euler(0, a, 0) * new Vector3(0, .05f, 3.02f), new Vector3(0, 4.9f, 0) + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, .1f), .16f);
            }
            Shape.Add(root, MeshKit.Cone, dark, new Vector3(0, 0, -1.72f), new Vector3(1.9f, 3, 1.5f));
            Pennant(root, new Vector3(0, 4.8f, 0), 1.5f, Shape.Hex("#E8412F"));
            for (int i = 0; i < 6; i++) Shape.Rod(root, Wood, new Vector3(2.8f, .1f, -3) + Quaternion.Euler(0, i * 60, 0) * new Vector3(0, 0, .55f), new Vector3(2.8f, .5f, -3), .17f);
            Shape.Ball(root, Shape.Mat(Shape.Hex("#FF9A2E"), .2f, 0, 1.8f), new Vector3(2.8f, .55f, -3), new Vector3(.45f, .8f, .45f));
            var s = Shape.Group(root, "Enseigne", new Vector3(-2.9f, 0, -2.5f));
            Shape.Rod(s, Wood, Vector3.zero, new Vector3(0, 2.2f, 0), .2f);
            Shape.Add(s, MeshKit.Block(new Vector3(2.5f, 1.1f, .2f), .14f, 3), Shape.Mat(Shape.Hex("#FFF3D6"), .15f, 0, .12f), new Vector3(0, 2.3f, -.12f), Vector3.one);
            Shape.Add(s, MeshKit.Cylinder, Shape.Mat(Shape.Hex("#E8412F"), .3f), new Vector3(-.75f, 2.3f, -.2f), new Vector3(.6f, .14f, .6f), new Vector3(90, 0, 0));
            Shape.Add(s, MeshKit.Block(new Vector3(.54f, .54f, .14f), .04f, 1), Shape.Mat(Shape.Hex("#3E7FC4"), .3f), new Vector3(0, 2.3f, -.2f), Vector3.one);
            Shape.Add(s, MeshKit.Cone, Shape.Mat(Shape.Hex("#58B368"), .3f), new Vector3(.75f, 2.02f, -.2f), new Vector3(.66f, .58f, .16f));
        }

        /// <summary>Le grand sapin de Noël de la place.</summary>
        void FestiveTree()
        {
            Material a = Shape.Mat(Shape.Hex("#2F8F4E"), .15f), b = Shape.Mat(Shape.Hex("#267A42"), .15f);
            float h = height;
            Shape.Add(root, MeshKit.Cylinder, Wood, new Vector3(0, h * .08f, 0), new Vector3(h * .12f, h * .18f, h * .12f));
            string[] c = { "#F2385A", "#FFC93C", "#3FA9F5", "#FF8FE0", "#FFFFFF" };
            for (int k = 0; k < 5; k++)
            {
                float y = h * (.13f + k * .165f), r = h * (.36f - k * .062f), tall = h * .3f;
                Shape.Add(root, MeshKit.Lathe(new[] { new Vector2(0, h * .03f), new Vector2(r * .8f, 0), new Vector2(r, h * .02f), new Vector2(r * .55f, tall * .5f), new Vector2(0, tall) }, 28, true), k % 2 == 0 ? a : b, new Vector3(0, y, 0), Vector3.one);
                int n = 12 - k * 2;
                for (int i = 0; i < n; i++)
                {
                    var q = Quaternion.Euler(0, i * 360f / n + k * 17, 0);
                    Shape.Ball(root, Snow, new Vector3(0, y + h * .025f, 0) + q * new Vector3(0, 0, r * .9f), new Vector3(h * .085f, h * .03f, h * .05f), new Vector3(0, i * 360f / n + k * 17, 0));
                    Shape.Ball(root, Shape.Mat(Shape.Hex(c[(i + k) % 5]), .8f, 0, .75f), new Vector3(0, y - h * .005f, 0) + q * new Vector3(0, 0, r), h * .042f);
                }
                // guirlande dorée
                Shape.Add(root, MeshKit.Torus, Shape.Mat(Shape.Hex("#FFD86B"), .7f, .3f, .5f), new Vector3(0, y + tall * .3f, 0), new Vector3(r * 1.52f, r * .5f, r * 1.52f), new Vector3(7, k * 60, 0));
            }
            var star = Shape.Group(root, "Etoile", new Vector3(0, h * 1.12f, 0)); star.localScale = Vector3.one * h * .16f;
            Place.Star(star, Shape.Mat(Shape.Hex("#FFD84A"), .8f, .1f, 2.2f));
        }

        void Gifts()
        {
            string[] c = { "#F2385A", "#3FA9F5", "#58B368", "#B35BE8", "#FF9A3C" };
            for (int i = 0; i < 5; i++)
            {
                float s = .75f + (i * 3 % 4) * .16f;
                var g = Shape.Group(root, "Cadeau", new Vector3((i - 2) * 1.25f, 0, (i % 2) * .8f - .3f)); g.localRotation = Quaternion.Euler(0, i * 37, 0);
                Shape.Add(g, MeshKit.Block(new Vector3(s, s * .85f, s), .06f, 1), Shape.Mat(Shape.Hex(c[i]), .4f), new Vector3(0, s * .43f, 0), Vector3.one);
                var ribbon = Shape.Mat(Shape.Hex(i % 2 == 0 ? "#FFE58A" : "#FFFFFF"), .6f, 0, .15f);
                Shape.Add(g, MeshKit.Block(new Vector3(s * .2f, s * .88f, s * 1.03f), .02f, 1), ribbon, new Vector3(0, s * .43f, 0), Vector3.one);
                Shape.Add(g, MeshKit.Block(new Vector3(s * 1.03f, s * .88f, s * .2f), .02f, 1), ribbon, new Vector3(0, s * .43f, 0), Vector3.one);
                for (int k = -1; k <= 1; k += 2) Shape.Ball(g, ribbon, new Vector3(k * s * .17f, s * .95f, 0), new Vector3(s * .34f, s * .22f, s * .16f), new Vector3(0, 0, k * 28));
            }
        }

        void Lamp()
        {
            Shape.Rod(root, Iron, Vector3.zero, new Vector3(0, 3.4f, 0), .16f);
            Shape.Add(root, MeshKit.Cylinder, Iron, new Vector3(0, .15f, 0), new Vector3(.6f, .3f, .6f));
            Shape.Ball(root, Shape.Mat(Shape.Hex("#FFD37A"), .4f, 0, 1.7f), new Vector3(0, 3.7f, 0), .62f);
            Shape.Add(root, MeshKit.Cone, Iron, new Vector3(0, 3.95f, 0), new Vector3(.85f, .45f, .85f));
            Shape.Ball(root, Snow, new Vector3(0, 4.2f, 0), new Vector3(.62f, .26f, .62f));
            Shape.Ball(root, Shape.Mat(Shape.Hex("#E8412F"), .5f), new Vector3(0, 3.05f, -.12f), new Vector3(.5f, .26f, .2f));
        }

        void Fence()
        {
            int n = Mathf.Max(2, Mathf.RoundToInt(width / 1.1f));
            for (int i = 0; i <= n; i++)
            {
                float x = (i / (float)n - .5f) * width;
                Shape.Add(root, MeshKit.Block(new Vector3(.24f, 1.25f, .24f), .07f, 3), Wood, new Vector3(x, .6f, 0), Vector3.one);
                Shape.Ball(root, Snow, new Vector3(x, 1.24f, 0), new Vector3(.34f, .2f, .34f));
            }
            foreach (float y in new[] { .5f, .92f }) Shape.Add(root, MeshKit.Block(new Vector3(width, .15f, .12f), .04f, 3), Wood, new Vector3(0, y, 0), Vector3.one);
        }

        void Flowers()
        {
            string[] c = { "#FF8FB1", "#FFE27A", "#FFFFFF", "#B79BFF" };
            Material stem = Shape.Mat(Shape.Hex("#3F9C52"), .15f);
            for (int i = 0; i < 9; i++)
            {
                var p = Quaternion.Euler(0, i * 137, 0) * new Vector3(0, 0, .28f * Mathf.Sqrt(i) * height);
                float h = .34f + i % 3 * .1f;
                Shape.Rod(root, stem, p, p + Vector3.up * h, .06f);
                Shape.Ball(root, Shape.Mat(Shape.Hex(c[i % 4]), .3f, 0, .12f), p + Vector3.up * h, new Vector3(.3f, .2f, .3f));
                Shape.Ball(root, Gold, p + Vector3.up * (h + .08f), .13f);
            }
        }
    }
}
