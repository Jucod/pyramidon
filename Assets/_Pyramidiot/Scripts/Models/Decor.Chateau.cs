using UnityEngine;

namespace Pyramidiot
{
    /// <summary>La partie « château » du décor : piliers, vitraux, tours, arbres, lustres, trésor.</summary>
    public partial class Decor
    {
        static Material Wall1 => Shape.Mat(Shape.Hex("#A9B3C6"), .15f);
        static Material Wall2 => Shape.Mat(Shape.Hex("#8893AA"), .15f);
        static Material Roof => Shape.Mat(Shape.Hex("#C8433A"), .3f);
        static Material Wood => Shape.Mat(Shape.Hex("#8A5A33"), .15f);
        static Material Iron => Shape.Mat(Shape.Hex("#4A5262"), .55f, .5f);
        static Material Lit => Shape.Mat(Shape.Hex("#FFB547"), .2f, 0, .8f);

        void Chateau()
        {
            switch (kind)
            {
                case Kind.Pillar: Pillar(); break;
                case Kind.Window: Window(); break;
                case Kind.Arch: Arch(); break;
                case Kind.Tower: Tower(root, Vector3.zero, height * .2f, height, stone); break;
                case Kind.Castle: Castle(); break;
                case Kind.Tree: Tree(); break;
                case Kind.Bush: Bush(); break;
                case Kind.Chandelier: Chandelier(); break;
                case Kind.Crystals: Crystals(); break;
                case Kind.Flag: Pennant(root, Vector3.zero, height, color); break;
                case Kind.Hill: Shape.Add(root, MeshKit.Sphere, Shape.Mat(color, .05f), Vector3.zero, new Vector3(height * 4.2f, height, height * 2.2f)); break;
                case Kind.Treasure: Treasure(); break;
                case Kind.Books: Books(); break;
            }
        }

        void Pillar()
        {
            Shape.Add(root, MeshKit.Block(new Vector3(2.3f, .6f, 2.3f), .1f, 3), Wall2, new Vector3(0, .3f, 0), Vector3.one);
            Shape.Add(root, MeshKit.Block(new Vector3(1.9f, .4f, 1.9f), .1f, 3), Wall1, new Vector3(0, .8f, 0), Vector3.one);
            float h = height - 2.4f;
            var shaft = MeshKit.Lathe(new[] { new Vector2(.72f, 0), new Vector2(.72f, h) }, 8, false);
            Shape.Add(root, shaft, Wall1, new Vector3(0, .9f, 0), Vector3.one, new Vector3(0, 22.5f, 0));
            // une bague de pierre tous les quelques mètres
            for (float y = 3.4f; y < h; y += 3.4f)
                Shape.Add(root, MeshKit.Lathe(new[] { new Vector2(.72f, 0), new Vector2(.86f, .1f), new Vector2(.86f, .26f), new Vector2(.72f, .36f) }, 8, false), Wall2, new Vector3(0, y, 0), Vector3.one, new Vector3(0, 22.5f, 0));
            Shape.Add(root, MeshKit.Lathe(new[] { new Vector2(.72f, 0), new Vector2(1.05f, .55f), new Vector2(1.3f, .95f), new Vector2(0, .95f) }, 8, false), Wall2, new Vector3(0, h + .7f, 0), Vector3.one, new Vector3(0, 22.5f, 0));
            Shape.Add(root, MeshKit.Block(new Vector3(2.2f, .5f, 2.2f), .08f, 3), Wall1, new Vector3(0, height - .4f, 0), Vector3.one);
        }

        /// <summary>Vitrail lumineux en ogive.</summary>
        void Window()
        {
            float w = height * .42f;
            string[] c = { "#E8483F", "#F6B73C", "#3E8FE0", "#39B27A", "#9A5BD8" };
            // cadre de pierre
            for (int s = -1; s <= 1; s += 2) Shape.Add(root, MeshKit.Block(new Vector3(.4f, height * .66f, .6f), .08f, 3), Wall1, new Vector3(s * w * .5f, height * .33f, 0), Vector3.one);
            Shape.Add(root, MeshKit.Block(new Vector3(w + .9f, .4f, .9f), .08f, 3), Wall1, Vector3.zero, Vector3.one);
            const int n = 7;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = Arc(i / (float)n, w, s), b = Arc((i + 1f) / n, w, s);
                    Shape.Rod(root, Wall1, a, b, .46f);
                }
            // carreaux de couleur, coupés par la forme de l'ogive
            const int cols = 4;
            int rows = Mathf.RoundToInt(height / w * cols);
            float cw = w / cols, ch = height / rows;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    var p = new Vector3((x - (cols - 1) / 2f) * cw, (y + .5f) * ch, .05f);
                    if (p.y > height * .66f && Mathf.Abs(p.x) > HalfWidth((p.y - height * .66f) / (height * .34f), w) - .1f) continue;
                    int k = (Mathf.Abs(2 * x - cols + 1) / 2 + y + (y / 3)) % 5;
                    Shape.Add(root, MeshKit.Block(new Vector3(cw - .07f, ch - .07f, .12f), .03f, 1), Shape.Mat(Shape.Hex(c[k]), .6f, 0, .34f), p, Vector3.one);
                }
            Shape.Add(root, MeshKit.Block(new Vector3(w * .98f, height * .72f, .06f), .02f, 1), Iron, new Vector3(0, height * .36f, .12f), Vector3.one);
        }

        static float HalfWidth(float k, float w) => w * .5f * Mathf.Sqrt(Mathf.Max(0, 1 - k * k * .98f));
        Vector3 Arc(float k, float w, int side) => new Vector3(side * HalfWidth(k, w), height * (.66f + .34f * k), 0);

        /// <summary>Porte de château : arche de pierre, battants de bois ouverts, lumière chaude au fond.</summary>
        void Arch()
        {
            const int n = 9;
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 4; i++)
                    Shape.Add(root, MeshKit.Block(new Vector3(1.0f + (i % 2) * .22f, .88f, 1.3f), .1f, 3), i % 2 == 0 ? Wall1 : Wall2, new Vector3(s * 2.15f, .45f + i * .9f, 0), Vector3.one);
                // les deux battants, ouverts vers nous
                var leaf = Shape.Group(root, "Battant", new Vector3(s * 1.7f, 0, -.5f));
                leaf.localRotation = Quaternion.Euler(0, s * 72, 0);
                for (int i = 0; i < 3; i++) Shape.Add(leaf, MeshKit.Block(new Vector3(.5f, 3.9f + (2 - i) * .22f, .2f), .05f, 2), i % 2 == 0 ? Wood : Shape.Mat(Shape.Hex("#75492A"), .15f), new Vector3(-s * (.28f + i * .5f), 2 + (2 - i) * .11f, 0), Vector3.one);
                foreach (float y in new[] { .9f, 2.9f }) Shape.Add(leaf, MeshKit.Block(new Vector3(1.5f, .24f, .28f), .04f, 1), Iron, new Vector3(-s * .78f, y, 0), Vector3.one);
            }
            for (int i = 0; i < n; i++)
            {
                float a = (i + .5f) / n * 180;
                var r = Quaternion.Euler(0, 0, a);
                Shape.Add(root, MeshKit.Block(new Vector3(1.05f, .82f, 1.3f), .1f, 3), i % 2 == 0 ? Wall1 : Wall2, new Vector3(0, 3.5f, 0) + r * new Vector3(2.15f, 0, 0), Vector3.one, new Vector3(0, 0, a));
            }
            Material glow = Shape.Mat(Shape.Hex("#FFCB7A"), .1f, 0, 1.15f);
            Shape.Add(root, MeshKit.Block(new Vector3(3.4f, 3.6f, .2f), .05f, 3), glow, new Vector3(0, 1.8f, .45f), Vector3.one);
            Shape.Add(root, MeshKit.Cylinder, glow, new Vector3(0, 3.5f, .55f), new Vector3(3.4f, .2f, 3.4f), new Vector3(-90, 0, 0));
            // blason au-dessus
            Shape.Ball(root, Shape.Mat(Shape.Hex("#FFC93C"), .7f, .6f), new Vector3(0, 5.75f, -.66f), new Vector3(1.0f, 1.15f, .2f));
            Shape.Ball(root, Shape.Mat(Shape.Hex("#C8433A"), .4f), new Vector3(0, 5.75f, -.74f), new Vector3(.74f, .88f, .2f));
        }

        static void Tower(Transform p, Vector3 at, float r, float h, Material skin, bool roof = true)
        {
            var t = Shape.Group(p, "Tour", at);
            var m = skin ? skin : Wall1;
            var body = MeshKit.Lathe(new[] { new Vector2(r * 1.12f, 0), new Vector2(r, h * .08f), new Vector2(r * .96f, h * .84f), new Vector2(r * 1.2f, h * .90f), new Vector2(r * 1.2f, h), new Vector2(0, h) }, 24, false);
            // les pierres gardent leur vraie taille, tout autour de la tour
            const float tile = 5;
            var uv = body.uv;
            float around = Mathf.Max(1, Mathf.Round(2 * Mathf.PI * r / tile));
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(uv[i].x * around, uv[i].y / tile);
            body.uv = uv;
            body.RecalculateTangents();
            Shape.Add(t, body, m, Vector3.zero, Vector3.one);
            for (int i = 0; i < 10; i++)
                Shape.Add(t, MeshKit.Block(new Vector3(r * .42f, r * .42f, r * .3f), r * .04f, 3), Wall2, new Vector3(0, h + r * .18f, 0) + Quaternion.Euler(0, i * 36, 0) * new Vector3(0, 0, r * 1.06f), Vector3.one, new Vector3(0, i * 36, 0));
            // petites fenêtres allumées, tournées vers nous
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0, 180 + (i - 1) * 38, 0);
                Shape.Ball(t, Lit, new Vector3(0, h * (.36f + (i % 2) * .26f), 0) + q * new Vector3(0, 0, r * .97f), new Vector3(r * .3f, r * .62f, r * .14f), new Vector3(0, 180 + (i - 1) * 38, 0));
            }
            if (!roof) return;
            Shape.Add(t, MeshKit.Lathe(new[] { new Vector2(0, 0), new Vector2(r * 1.36f, 0), new Vector2(r * .62f, r * 1.35f), new Vector2(0, r * 3) }, 24, true), Roof, new Vector3(0, h + r * .3f, 0), Vector3.one);
            Pennant(t, new Vector3(0, h + r * 3.2f, 0), r * 1.3f, Shape.Hex("#FFC93C"));
        }

        static void Pennant(Transform p, Vector3 at, float h, Color c)
        {
            Shape.Rod(p, Wood, at, at + Vector3.up * h, h * .06f);
            Shape.Ball(p, Shape.Mat(Shape.Hex("#FFC93C"), .7f, .6f), at + Vector3.up * h, h * .12f);
            Shape.Add(p, MeshKit.Cone, Shape.Mat(c, .2f), at + new Vector3(h * .03f, h * .78f, 0), new Vector3(h * .42f, h * .85f, h * .05f), new Vector3(0, 0, -90));
        }

        /// <summary>Un grand château entier, pour le fond du paysage.</summary>
        void Castle()
        {
            float u = height / 10;
            var m = stone ? stone : Wall1;
            void Box(Vector3 size, Vector3 pos)
            {
                Shape.Add(root, MeshKit.Block(size * u, .08f * u, 5), m, pos * u + Vector3.up * size.y * u * .5f, Vector3.one);
                int n = Mathf.RoundToInt(size.x / .8f);
                for (int i = 0; i < n; i++)
                    Shape.Add(root, MeshKit.Block(new Vector3(.42f, .42f, .42f) * u, .04f * u, 5), Wall2, (pos + new Vector3((i - (n - 1) / 2f) * size.x / n, size.y + .2f, -size.z * .5f + .25f)) * u, Vector3.one);
            }
            Box(new Vector3(15, 3.4f, 1.4f), new Vector3(0, 0, 0));
            Box(new Vector3(6.4f, 6.4f, 3.4f), new Vector3(0, 0, 3));
            Box(new Vector3(3.4f, 9, 2.6f), new Vector3(-.6f, 0, 4.4f));
            foreach (var (x, z, r, h) in new[] { (-7.4f, 0f, 1.15f, 5.4f), (7.4f, 0f, 1.15f, 5.4f), (-3.6f, 2.4f, .95f, 7.6f), (3.6f, 2.4f, .95f, 7.2f), (1.9f, 4.6f, .8f, 9.6f) })
                Tower(root, new Vector3(x, 0, z) * u, r * u, h * u, m);
            for (int i = 0; i < 5; i++) Shape.Ball(root, Lit, new Vector3((i - 2) * 1.15f, 4.7f, 1.28f) * u, new Vector3(.36f, .7f, .1f) * u);
        }

        void Tree()
        {
            Material a = Shape.Mat(Shape.Hex("#4FB35A"), .15f), b = Shape.Mat(Shape.Hex("#3F9C52"), .15f), c = Shape.Mat(Shape.Hex("#6CC765"), .15f);
            float h = height;
            Shape.Rod(root, Wood, new Vector3(0, -.2f, 0), new Vector3(h * .02f, h * .5f, 0), h * .13f);
            Shape.Rod(root, Wood, new Vector3(0, h * .3f, 0), new Vector3(h * .17f, h * .5f, 0), h * .07f);
            Shape.Ball(root, b, new Vector3(0, h * .66f, 0), new Vector3(h * .66f, h * .56f, h * .6f));
            Shape.Ball(root, a, new Vector3(-h * .2f, h * .56f, -h * .08f), h * .4f);
            Shape.Ball(root, a, new Vector3(h * .22f, h * .58f, -h * .08f), h * .42f);
            Shape.Ball(root, c, new Vector3(h * .03f, h * .82f, -h * .06f), h * .4f);
            for (int i = 0; i < 5; i++) Shape.Ball(root, Shape.Mat(Shape.Hex("#E8433A"), .6f), new Vector3((i - 2) * h * .12f, h * (.56f + (i * 7 % 3) * .1f), -h * .29f), h * .055f);
        }

        void Bush()
        {
            Material a = Shape.Mat(Shape.Hex("#4FB35A"), .15f), b = Shape.Mat(Shape.Hex("#3F9C52"), .15f);
            Shape.Ball(root, b, new Vector3(-height * .5f, height * .25f, 0), height * .8f);
            Shape.Ball(root, a, new Vector3(0, height * .35f, 0), height);
            Shape.Ball(root, b, new Vector3(height * .5f, height * .22f, 0), height * .75f);
            string[] f = { "#FF8FB1", "#FFE27A", "#FFFFFF" };
            for (int i = 0; i < 6; i++) Shape.Ball(root, Shape.Mat(Shape.Hex(f[i % 3]), .3f, 0, .15f), new Vector3((i - 2.5f) * height * .24f, height * (.4f + (i % 2) * .22f), -height * .42f), height * .13f);
        }

        /// <summary>Lustre en roue de charrette, suspendu à sa chaîne.</summary>
        void Chandelier()
        {
            Shape.Rod(root, Iron, Vector3.zero, Vector3.up * height, .07f);
            Shape.Add(root, MeshKit.Torus, Wood, Vector3.zero, new Vector3(3, 3, 1.6f), new Vector3(90, 0, 0));
            for (int i = 0; i < 4; i++) Shape.Rod(root, Iron, Quaternion.Euler(0, i * 90, 0) * new Vector3(1.45f, 0, 0), new Vector3(0, 1.5f, 0), .05f);
            for (int i = 0; i < 8; i++)
            {
                var p = Quaternion.Euler(0, i * 45, 0) * new Vector3(1.5f, .12f, 0);
                Shape.Add(root, MeshKit.Cylinder, Shape.Mat(Shape.Hex("#FFF4DC"), .3f), p, new Vector3(.2f, .42f, .2f));
                Shape.Ball(root, Shape.Mat(Shape.Hex("#FFB13C"), .2f, 0, 3), p + Vector3.up * .54f, new Vector3(.13f, .26f, .13f));
            }
        }

        void Crystals()
        {
            for (int i = 0; i < 6; i++)
            {
                float a = (i - 2.5f) * 17, h = height * (.55f + .45f * Mathf.Abs(Mathf.Sin(i * 2.3f + 1)));
                var m = Shape.Mat(i % 2 == 0 ? color : Color.Lerp(color, Color.white, .35f), .9f, 0, .75f);
                var c = Shape.Add(root, MeshKit.Lathe(new[] { new Vector2(h * .12f, 0), new Vector2(h * .16f, h * .7f), new Vector2(0, h) }, 6, false), m, new Vector3((i - 2.5f) * height * .16f, -.1f, (i % 2) * .3f), Vector3.one, new Vector3(0, i * 25, -a));
                c.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>
        /// Rangées de livres de toutes les couleurs, à plaquer devant un meuble de bois.
        /// Les livres d'une même couleur ne font qu'une seule forme : c'est bien plus léger à afficher.
        /// </summary>
        void Books()
        {
            string[] c = { "#C8433A", "#2E7DB8", "#3F9C52", "#E0A32E", "#7A4FA8", "#E9DFC8" };
            var piles = new System.Collections.Generic.List<CombineInstance>[c.Length];
            for (int i = 0; i < c.Length; i++) piles[i] = new System.Collections.Generic.List<CombineInstance>();
            var cube = MeshKit.Block(Vector3.one, .08f, 1);
            var r = new System.Random(Mathf.RoundToInt(transform.position.x * 13 + transform.position.y * 7));
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            int rows = Mathf.Max(1, Mathf.RoundToInt(height / 1.25f));
            float step = height / rows;
            for (int row = 0; row < rows; row++)
            {
                float y = -height + row * step + .12f;
                Shape.Add(root, MeshKit.Block(new Vector3(width, .14f, .5f), .03f, 2), Wood, new Vector3(0, y - .06f, 0), Vector3.one);
                for (float x = -width / 2 + .18f; x < width / 2 - .3f;)
                {
                    if (R(0, 1) < .12f) { x += R(.25f, .5f); continue; }                // un trou de temps en temps
                    float w = R(.13f, .27f), h = step * R(.58f, .84f);
                    piles[r.Next(c.Length)].Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(new Vector3(x + w / 2, y + h / 2, R(-.04f, .06f)), Quaternion.Euler(0, 0, R(0, 1) < .12f ? 9 : 0), new Vector3(w, h, .36f)) });
                    x += w + .02f;
                }
            }
            for (int i = 0; i < c.Length; i++)
            {
                if (piles[i].Count == 0) continue;
                var m = new Mesh { name = "Livres", hideFlags = HideFlags.DontSave };
                m.CombineMeshes(piles[i].ToArray());
                Shape.Add(root, m, Shape.Mat(Shape.Hex(c[i]), .25f), Vector3.zero, Vector3.one);
            }
        }

        /// <summary>Montagne de pièces d'or, de coupes et de pierres précieuses.</summary>
        void Treasure()
        {
            Material gold = Shape.Mat(Shape.Hex("#FFD24A"), .6f, .2f, .14f), gold2 = Shape.Mat(Shape.Hex("#F0A928"), .4f, .15f, .08f);
            Shape.Ball(root, gold2, new Vector3(0, 0, 0), new Vector3(height * 2.6f, height * 1.7f, height * 1.5f));
            var r = new System.Random(Mathf.RoundToInt(transform.position.x * 10));
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            for (int i = 0; i < 70; i++)
            {
                float a = R(0, Mathf.PI * 2), k = Mathf.Sqrt(R(0, 1));
                var p = new Vector3(Mathf.Cos(a) * k * height * 1.32f, 0, Mathf.Sin(a) * k * height * .76f);
                p.y = Mathf.Sqrt(Mathf.Max(0, 1 - k * k)) * height * .85f;
                Shape.Add(root, MeshKit.Cylinder, i % 3 == 0 ? gold2 : gold, p, new Vector3(.42f, .07f, .42f), new Vector3(R(-35, 35), R(0, 360), R(-35, 35)));
            }
            string[] c = { "#E0314A", "#2E9BE6", "#2FBF71", "#A85BE8" };
            for (int i = 0; i < 9; i++)
            {
                float x = R(-1, 1);
                Shape.Add(root, MeshKit.Gem, Shape.Mat(Shape.Hex(c[i % 4]), .92f, .1f, .6f), new Vector3(x * height * 1.05f, Mathf.Sqrt(1 - x * x * .8f) * height * .72f, -height * R(.25f, .5f)), Vector3.one * R(.4f, .65f), new Vector3(R(-20, 20), R(0, 90), R(-20, 20)));
            }
            var cup = MeshKit.Lathe(new[] { new Vector2(0, 0), new Vector2(.3f, 0), new Vector2(.08f, .12f), new Vector2(.08f, .4f), new Vector2(.34f, .62f), new Vector2(.4f, 1), new Vector2(.32f, 1), new Vector2(0, .6f) }, 20, true);
            Shape.Add(root, cup, gold, new Vector3(-height * .5f, height * .62f, -height * .3f), Vector3.one * .9f, new Vector3(0, 0, 14));
            Shape.Add(root, cup, gold, new Vector3(height * .75f, height * .42f, -height * .35f), Vector3.one * .8f, new Vector3(0, 0, -24));
        }
    }
}
