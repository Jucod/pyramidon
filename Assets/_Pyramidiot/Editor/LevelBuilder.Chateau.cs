using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Pyramidiot.EditorTools
{
    /// <summary>
    /// Le donjon du chevalier : la cour, les caves, la bibliothèque, les remparts et la tour du dragon.
    /// Il n'y a pas de lasso ici : saut simple jusqu'aux bottes magiques de Merlin, double saut ensuite.
    /// </summary>
    public static partial class LevelBuilder
    {
        static readonly Theme Medieval = new Theme
        {
            world = World.Castle, wall = "MurChateau", floor = "SolChateau", frieze = "FriseChateau", moving = "Bois", gate = "Bois", frame = "SolChateau", bottom = "Eau", prop = "Donjon", door = Decor.Kind.Arch,
            clutter = new[] { "barrel_large", "barrel_small", "keg_decorated", "box_large", "box_small_decorated", "crates_stacked", "candle_triple", "barrel_small_stack", "trunk_large_A", "stool", "coin_stack_medium" }
        };

        static readonly string[] CellarThings = { "barrel_large", "barrel_large_decorated", "keg_decorated", "barrel_small_stack", "crates_stacked", "box_small_decorated", "rubble_half", "candle_triple" };
        static readonly string[] LibraryThings = { "chair", "stool", "candle_triple", "trunk_medium_A", "box_small_decorated", "table_medium_decorated_A" };
        static readonly string[] TreasureThings = { "coin_stack_large", "coin_stack_medium", "chest", "chest_gold", "trunk_large_A", "candle_triple", "coin_stack_small" };

        // ============================================================ habitants
        static void Bat(float x, float y, float patrol = 3, string color = "#6A5BA8")
        {
            var b = New<Bat>("Chauve-souris", x, y);
            b.patrol = patrol; b.color = Shape.Hex(color); b.hearts = 1; b.speed = 1.7f; b.chaseSpeed = 2.1f; b.radius = .6f; b.height = 1; b.coins = 2;
        }

        static void Slime(float x, float y, float patrol = 2.4f, string color = "#5ACC6B")
        {
            var s = New<Slime>("Gluant", x, y);
            s.patrol = patrol; s.color = Shape.Hex(color); s.hearts = 1; s.speed = 2.4f; s.chaseSpeed = 3.1f; s.sight = 5; s.radius = .7f; s.height = 1.05f; s.coins = 2;
        }

        static Guardian Friend(string id, string model, float x, float y, float z, float size, string gesture, bool resting, params string[] inHand)
        {
            var g = New<Guardian>("Ami " + id, x, y, z);
            g.transform.rotation = Quaternion.Euler(0, 188, 0);
            var m = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Gardiens/" + model + ".fbx"), g.transform);
            m.transform.localScale = Vector3.one * size;
            string[] things = { "1H_Sword", "1H_Sword_Offhand", "2H_Sword", "Badge_Shield", "Rectangle_Shield", "Round_Shield", "Spike_Shield", "1H_Wand", "2H_Staff", "Spellbook", "Spellbook_open", "1H_Axe", "1H_Axe_Offhand", "2H_Axe", "Barbarian_Round_Shield", "Mug", "1H_Crossbow", "2H_Crossbow", "Knife", "Knife_Offhand", "Throwable" };
            foreach (var t in m.GetComponentsInChildren<Transform>(true).Where(t => things.Contains(t.name))) t.gameObject.SetActive(inHand.Contains(t.name));
            var a = m.GetComponent<Animator>();
            if (!a) a = m.AddComponent<Animator>();
            a.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Pyramidiot/Art/Animations/Gardiens.controller");
            a.applyRootMotion = false;
            foreach (var s in m.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
            g.id = id; g.anim = a; g.size = size; g.gesture = gesture; g.resting = resting;
            return g;
        }

        // ============================================================ décor
        static void Barrel(float x, float y, int coins = 2)
        {
            var b = New<Breakable>("Tonneau a casser", x, y);
            b.coins = coins;
            var p = Prop("barrel_small", x, y, 0, Rnd(0, 90), 1.15f);
            p.transform.SetParent(b.transform, true);
        }

        static GameObject Tapestry(float x, float y, float size, bool b)
        {
            var g = Block("Tapisserie", x, y + size, 4.72f, new Vector3(size, size, .2f), b ? "Tapisserie_b" : "Tapisserie_a", false, .04f, size).gameObject;
            Block("Tringle", x, y + size + .28f, 4.62f, new Vector3(size + .8f, .22f, .3f), "Bois", false, .08f, 3).transform.SetParent(g.transform, true);
            return g;
        }

        static GameObject Glass(float x, float y, float height) => Deco(Decor.Kind.Window, x, y, 4.62f, height).gameObject;

        static void Shelves(float x, float y, float width, float height, float z = 4.35f)
        {
            var b = Block("Bibliotheque", x, y + height, z, new Vector3(width + .5f, height, 1), "Bois", false, .08f, 4);
            var d = Deco(Decor.Kind.Books, x, y + height - .25f, z - .52f, height - .4f);
            d.gameObject.SetActive(false); d.width = width; d.gameObject.SetActive(true);
            OnWall(b.gameObject, width / 2 + .3f); OnWall(d.gameObject, width / 2 + .3f);
        }

        /// <summary>Meuble plein de livres sur lequel on peut sauter. « y » est la hauteur du dessus.</summary>
        static void Bookcase(float x, float y, float width = 3.4f)
        {
            const float h = 14;
            Block("Meuble a livres", x, y, .6f, new Vector3(width, h, 4), "Bois", true, .1f, 4);
            Block("Dessus", x, y + .04f, .6f, new Vector3(width + .3f, .34f, 4.3f), "Bois", false, .1f, 3);
            var d = Deco(Decor.Kind.Books, x, y - .4f, -1.42f, 10);
            d.gameObject.SetActive(false); d.width = width - .4f; d.gameObject.SetActive(true);
        }

        enum Style { Cellar, Library, Tower }

        /// <summary>Murs du fond du château. Chaque salle a son genre.</summary>
        static void CastleWall(float x0, float x1, System.Func<float, float> ground, Style style)
        {
            const float w = 16;
            for (float x = x0; x < x1; x += w)
                Block("Mur", x + w / 2, ground(x + w / 2) + 20, 6.4f, new Vector3(w + .1f, 44, 3), wall, false, .05f, 6.5f);
            int i = 0;
            for (float x = x0 + 5; x < x1; x += 11, i++)
            {
                float y = ground(x), mid = x + 5.5f, ym = ground(mid);
                OnWall(Deco(Decor.Kind.Pillar, x, y - 8, 4.2f, 21).gameObject, 1.4f);
                switch (style)
                {
                    case Style.Cellar:
                        if (i % 2 == 0)
                        {
                            var c = Deco(Decor.Kind.Crystals, mid - 2.4f, ym - .1f, 3.9f, 2.6f);
                            Recolor(c, i % 4 == 0 ? "#4FC3E8" : "#C46BEB");
                            OnWall(c.gameObject, 1.6f);
                            OnWall(Light(mid + 2.2f, ym + 3.4f), .6f);
                        }
                        else
                        {
                            OnWall(Light(mid, ym + 3.8f), .6f);
                            OnWall(Prop("banner_shield_" + (i % 4 == 1 ? "red" : "blue"), mid + 2.7f, ym + 2.2f, 4.75f, 0, 1.25f), 1);
                            OnWall(Prop("banner_shield_" + (i % 4 == 1 ? "red" : "blue"), mid - 2.7f, ym + 2.2f, 4.75f, 0, 1.25f), 1);
                        }
                        break;
                    case Style.Library:
                        if (i % 3 == 2)
                        {
                            OnWall(Glass(mid, ym + 1.8f, 7.2f), 2);
                            OnWall(Deco(Decor.Kind.LightShaft, mid + .4f, ym - 1, 2.6f, 13).gameObject, 2);
                        }
                        else
                        {
                            Shelves(mid, ym, 6.6f, i % 3 == 0 ? 7.2f : 6);
                            OnWall(Light(mid, ym + (i % 3 == 0 ? 8.4f : 7.2f), 4.1f, 7), .6f);
                        }
                        break;
                    default:
                        if (i % 3 == 0) OnWall(Glass(mid, ym + 1.6f, 7.6f), 2);
                        else OnWall(Tapestry(mid, ym + 1.6f, 5.4f, i % 3 == 1), 2.8f);
                        OnWall(Light(mid - 3.6f, ym + 3.6f), .6f); OnWall(Light(mid + 3.6f, ym + 3.6f), .6f);
                        break;
                }
                if (style != Style.Cellar && i % 2 == 1) Deco(Decor.Kind.Chandelier, x + 1, y + 9.2f, 1.6f, 16);
            }
            Block("Eau au fond", (x0 + x1) / 2, Mathf.Min(ground(x0), 0) - 8.2f, 1, new Vector3(x1 - x0 + 40, 3, 14), "Eau", false, .1f, 7);
        }

        static void Recolor(Decor d, string color)
        {
            d.gameObject.SetActive(false);
            d.color = Shape.Hex(color);
            d.gameObject.SetActive(true);
        }

        /// <summary>L'endroit où un ami pose ses trois énigmes.</summary>
        static PuzzleSpot Meeting(int number, Speaker who, float x, float y, Power reward, bool walls = true, bool finale = false)
        {
            var p = New<PuzzleSpot>("Enigmes de " + who.Id, x, y);
            p.id = "dieu" + (10 + number); p.room = 10 + number; p.count = 3; p.god = who; p.reward = reward; p.coins = 10; p.reach = 1.2f; p.finale = finale;
            Checkpoint(x - 4.5f, y);
            Clear(x - 8.5f, x + 11, true);
            foreach (float dx in new[] { -5.2f, 7.8f }) Prop("candle_triple", x + dx * .72f, y, 1.9f);
            Prop("chest_gold", x + 5.4f, y, 2.5f, -25);
            if (!walls) return p;
            Tapestry(x - 4.6f, y + 1.6f, 5.4f, number % 2 == 0); Tapestry(x + 7.6f, y + 1.6f, 5.4f, number % 2 == 1);
            foreach (float dx in new[] { -8.6f, 11.6f }) Deco(Decor.Kind.Pillar, x + dx, y - 8, 4.2f, 21);
            foreach (float dx in new[] { -1.55f, 4.55f }) Light(x + dx, y + 3.6f, 4.1f, 9);
            Deco(Decor.Kind.LightShaft, x + 1.5f, y, 3.6f, 13).color = new Color(1, .85f, .5f, .3f);
            return p;
        }

        /// <summary>Rangée de créneaux posée derrière le chemin.</summary>
        static void Battlement(float x0, float x1, float y, float z = 3.9f)
        {
            Block("Parapet", (x0 + x1) / 2, y + 1.1f, z, new Vector3(x1 - x0, 1.6f, .7f), "MurChateau", false, .08f, 5);
            for (float x = x0 + .8f; x < x1 - .5f; x += 2.1f) Block("Creneau", x, y + 2.1f, z, new Vector3(1.15f, 1.2f, .7f), "MurChateau", false, .1f, 5);
        }

        static void Rampart(float x0, float x1, float y, bool props = true)
        {
            Floor(x0, x1, y, props);
            Battlement(x0, x1, y);
        }

        static void Hills(float y, string near, string far)
        {
            foreach (var (x, z, h) in new[] { (-50f, 90f, 26f), (10f, 110f, 30f), (75f, 95f, 24f), (130f, 115f, 32f), (190f, 100f, 27f) }) Recolor(Deco(Decor.Kind.Hill, x, y, z, h), far);
            foreach (var (x, z, h) in new[] { (-20f, 55f, 12f), (45f, 60f, 13f), (100f, 58f, 11f), (155f, 62f, 14f) }) Recolor(Deco(Decor.Kind.Hill, x, y, z, h), near);
        }

        static Decor StoneDeco(Decor.Kind k, float x, float y, float z, float height, string mat)
        {
            var d = Deco(k, x, y, z, height);
            d.gameObject.SetActive(false); d.stone = Mat(mat); d.gameObject.SetActive(true);
            return d;
        }

        // ============================================================ la cour du château
        static Room Courtyard()
        {
            var r = Begin(0, "Le château", -2, 52);
            r.outside = true;
            r.music = "musique_troubadour"; r.scene = "chateau";
            Mood("#93A6C4", "#CFE6F5", "#FFF3D6", 1.4f, .0028f);
            r.sky = Mat("Ciel");

            Block("Pre", -8.5f, 0, 6, new Vector3(83, 6, 30), "Herbe", true, .2f, 9);
            Block("Pre", 83, 0, 6, new Vector3(80, 6, 30), "Herbe", true, .2f, 9);
            Block("Pre devant", -8.5f, -.8f, -15, new Vector3(83, 4, 14), "Herbe", false, .2f, 9);
            Block("Pre devant", 83, -.8f, -15, new Vector3(80, 4, 14), "Herbe", false, .2f, 9);
            Block("Douves", 38, -2.2f, 0, new Vector3(16, 3, 60), "Eau", false, .1f, 7);
            Block("Grand pre", 40, -1.4f, 115, new Vector3(520, 4, 188), "Herbe", false, .2f, 14);
            Hills(-3, "#7CC46A", "#8CC7A0");
            foreach (var (x, y, z, h) in new[] { (-14f, 38f, 170f, 5f), (6f, 30f, 200f, 4f), (92f, 44f, 190f, 6f), (120f, 33f, 210f, 4.5f), (-60f, 34f, 200f, 5f), (50f, 50f, 220f, 5f) })
                Deco(Decor.Kind.Cloud, x, y, z, h);
            foreach (var (x, z, h) in new[] { (-6f, 7f, 6f), (-2.6f, 9.5f, 5f), (11f, 9f, 6.4f), (17.5f, 12f, 7.4f), (24f, 8f, 5.6f), (29.5f, 13f, 6.6f), (-14f, 12f, 7f), (62f, 14f, 7f), (68f, 9f, 6f) })
                Deco(Decor.Kind.Tree, x, 0, z, h, x * 31);
            foreach (var (x, z, h) in new[] { (2.5f, 4.2f, 1.3f), (8.4f, 4.8f, 1.6f), (14.2f, 5.2f, 1.2f), (27.5f, 5f, 1.5f), (21.5f, 4.6f, 1.2f), (31.5f, 4.4f, 1.1f) }) Deco(Decor.Kind.Bush, x, 0, z, h);
            StoneDeco(Decor.Kind.Castle, 49, -.5f, 34, 27, "MurChateau");

            Block("Bord gauche", -8, 9, 1, new Vector3(4, 12, 6), "MurChateau", true, .2f, 5);
            Coins(7, 10.5f, 0, 3);
            Hint("sauter", 11.5f, 0);
            Block("Caisse", 15.5f, 1.3f, .6f, new Vector3(3, 3, 4), "Bois");
            Block("Caisse", 19.2f, 2.7f, .6f, new Vector3(3.2f, 4.5f, 4), "Bois");
            Coins(15.5f, 19.2f, 1.9f, 3, .8f);
            Barrel(23.4f, 0, 3); Barrel(25, 0, 3);
            Hint("torche", 24.2f, 0);
            Slime(29, 0, 2.2f);

            // le pont de bois au-dessus des douves
            Block("Pont de bois", 38, .1f, .8f, new Vector3(11.4f, .7f, 6), "Bois", true, .1f, 3);
            foreach (float z in new[] { 3.6f })
            {
                Block("Rambarde", 38, 1.35f, z, new Vector3(11, .24f, .24f), "Bois", false, .08f, 3);
                for (float x = 33; x <= 43.1f; x += 2) Block("Poteau", x, 1.5f, z, new Vector3(.34f, 1.6f, .34f), "Bois", false, .08f, 3);
            }
            Coins(34.5f, 41.5f, .1f, 4, .5f);

            // la grande porte, entre deux tours rondes
            foreach (float x in new[] { 41.4f, 54.6f }) StoneDeco(Decor.Kind.Tower, x, -3, 9.4f, 15, "MurChateau");
            Block("Facade", 48, 9.6f, 9, new Vector3(12, 12.6f, 5), "MurChateau", false, .2f, 6);
            Battlement(42.6f, 53.4f, 9.4f, 6.9f);
            Block("Bandeau", 48, 7.6f, 6.4f, new Vector3(8.8f, .9f, .3f), "FriseChateau", false, .06f, .9f);
            foreach (float x in new[] { 44.9f, 51.1f }) Light(x, 3.4f, 5.9f, 4);
            foreach (float x in new[] { 45.4f, 50.6f }) Prop(x < 48 ? "banner_shield_red" : "banner_shield_blue", x, 4.1f, 6.3f, 0, 1.1f);
            Deco(Decor.Kind.Arch, 48, 0, 5.7f);
            var e = New<ExitZone>("Entrer dans le donjon", 48, 2);
            e.size = new Vector2(1.8f, 5);
            Block("Bord droit", 60, 9, 1, new Vector3(4, 12, 6), "MurChateau", true, .2f, 5);
            return End(r);
        }

        // ============================================================ salle 1 : l'épée
        static Room Cellar()
        {
            var r = Begin(1, "Les caves", 2, 134);
            r.music = "musique_chateau";
            Medieval.clutter = CellarThings;
            Mood("#5C6684", "#141A2A", "#DDE6FF", 1.0f, .010f);
            CastleWall(-16, 152, x => x < 25 ? 0 : x < 60 ? 2 : x < 81 ? 3 : 8, Style.Cellar);
            Entrance(-1.5f, 0);
            Floor(-10, 15, 0);
            Barrel(4.6f, 0); Barrel(6, 0);
            Slime(10.5f, 0, 2.2f);
            Coins(15.4f, 17.6f, .6f, 3, 1);
            Floor(18, 24, 1, false);
            Coins(24.3f, 26.2f, 1.6f, 3, 1);
            Floor(26.5f, 33.5f, 2, false);
            Bat(30, 2, 2.2f);
            Floor(36.2f, 57, 2);
            Checkpoint(38, 2);
            Spider(41.5f, 2, 2.2f, "#C2508E");
            Tablet(11, 46.5f, 2, Power.Helmet);
            Barrel(54, 2); Heart(55.8f, 2);
            Platform(60.5f, 2, new Vector3(5.2f, 0, 0), 2.8f);
            Coins(60.5f, 66, 2.6f, 4, .8f);
            Floor(69, 80, 3);
            Slime(73.4f, 3, 1.8f, "#4FA8E0"); Slime(77.4f, 3, 1.4f, "#F08A3C");
            Floor(82.6f, 86.6f, 5.2f, false); Coins(83.6f, 85.6f, 5.2f, 2);
            Floor(89, 93, 7, false); ThreadSpider(91, 7);
            Floor(95.4f, 124, 8);
            Bat(99, 8, 2.6f);
            Meeting(1, Friend("olaf", "Barbarian", 111.5f, 8, 2.75f, 2.2f, "Interact", true, "Mug"), 110, 8, Power.Sword);
            Hint("epee", 117, 8, Power.Sword);
            Skeleton(121, 8, 2);
            Secret("olaf", 74.5f, 3);
            Coins(124.4f, 126.6f, 8.6f, 3, 1);
            Floor(127, 148, 8);
            Skeleton(132, 8, 2.2f);
            Exit(139.5f, 8);
            return End(r);
        }

        // ============================================================ salle 2 : les bottes magiques
        static Room Library()
        {
            var r = Begin(2, "La bibliothèque", 2, 140);
            r.music = "musique_chateau";
            Medieval.clutter = LibraryThings;
            Mood("#7A6A60", "#22160F", "#FFE4B8", 1.05f, .010f);
            CastleWall(-16, 160, x => x < 13 ? 0 : x < 30 ? 2 : x < 64 ? 4.5f : x < 85 ? 6 : x < 131 ? 10 : 14.4f, Style.Library);
            Entrance(-1.5f, 0);
            Floor(-10, 12.4f, 0);
            Bat(7.5f, 0, 2.6f);
            Bookcase(16.2f, 1.6f); Bookcase(21.6f, 3); Bookcase(27, 4);
            Coins(16.2f, 16.2f, 1.6f, 1); Coins(21.6f, 21.6f, 3, 1); Coins(27, 27, 4, 1);
            Floor(31, 54, 4.5f);
            Checkpoint(33, 4.5f);
            Skeleton(37.5f, 4.5f, 2.2f);
            Tablet(12, 44.5f, 4.5f, Power.Shield);
            Slime(52, 4.5f, 1.2f, "#C46BEB");
            Platform(57.4f, 4.5f, new Vector3(5.4f, 0, 0), 2.8f);
            Coins(57.5f, 63, 5.1f, 4, .8f);
            Floor(66, 74, 5.5f);
            Skeleton(70.5f, 5.5f, 2);
            Bookcase(78, 7.4f, 3.6f); ThreadSpider(78, 7.4f, 3.8f);
            Bookcase(83.4f, 9, 3.6f); Coins(82.6f, 84.2f, 9, 2);
            Floor(87.6f, 118, 10);
            Bat(91.5f, 10, 2.4f, "#B0568C"); Barrel(95, 10);
            Meeting(2, Friend("merlin", "Mage", 105.5f, 10, 2.75f, 2.2f, "Spellcast_Raise", true, "2H_Staff"), 104, 10, Power.Wings);
            Hint("bottes", 111, 10, Power.Wings);
            Secret("merlin", 41, 4.5f);
            Coins(119, 124.4f, 11.4f, 5, 1.6f);
            Floor(125.4f, 131, 10, false);
            Coins(129.6f, 132.4f, 13, 3, 1.2f);
            Floor(131, 153, 14.4f);
            Exit(145, 14.4f);
            return End(r);
        }

        // ============================================================ salle 3 : l'arc
        static Room Ramparts()
        {
            var r = Begin(3, "Les remparts", 2, 144);
            r.outside = true;
            r.music = "musique_troubadour";
            Medieval.clutter = CellarThings;
            Mood("#8C7F9E", "#F2B79A", "#FFD0A0", 1.25f, .0038f);
            r.sky = Mat("CielSoir");
            Hills(-34, "#6E8F6A", "#8E7FA0");
            Block("Lac", 70, -14, 60, new Vector3(420, 3, 150), "Eau", false, .1f, 14);
            foreach (var (x, y, z, h) in new[] { (-20f, 26f, 150f, 5f), (30f, 34f, 190f, 5f), (88f, 24f, 170f, 5f), (130f, 38f, 200f, 6f), (180f, 27f, 180f, 5f) }) Deco(Decor.Kind.Cloud, x, y, z, h);
            foreach (var (x, y, z, h) in new[] { (25f, -14f, 16f, 25f), (61f, -14f, 20f, 31f), (95f, -14f, 17f, 28f), (134f, -14f, 21f, 33f) }) StoneDeco(Decor.Kind.Tower, x, y, z, h, "MurChateau");

            // on sort d'une tour carrée
            Entrance(-1.5f, 0);
            Rampart(-10, 13, 0);
            Skeleton(8.6f, 0, 2.2f);
            Coins(14, 19, 1.4f, 5, 1.6f);
            Rampart(20, 30, 1);
            Bat(25, 1, 2.8f);
            Rampart(33, 38, 5, false); Coins(34.4f, 36.6f, 5, 2);
            Rampart(41, 64, 5);
            Checkpoint(43, 5);
            Skeleton(47.5f, 5, 2.2f);
            Tablet(13, 54, 5, Power.RedCape);
            Heart(62, 5);
            Platform(67.5f, 5, new Vector3(6, 0, 0), 2.8f);
            Coins(68, 73.5f, 5.6f, 4, .8f);
            Rampart(77.5f, 85, 5);
            Slime(81.5f, 5, 2, "#F08A3C");
            Coins(86, 91, 6.4f, 5, 1.6f);
            Rampart(92, 127, 6);
            Skeleton(96.5f, 6, 2); Bat(100.5f, 6, 2, "#B0568C");
            // un grand mur derrière Robin
            Block("Donjon carre", 112.5f, 22, 7, new Vector3(23, 40, 4), "MurChateau", false, .2f, 6.5f);
            Battlement(101.2f, 123.8f, 21.8f, 5.4f);
            Meeting(3, Friend("robin", "RogueHooded", 111.5f, 6, 2.75f, 2.1f, "Interact", true, "1H_Crossbow"), 110, 6, Power.Bow);
            Hint("arc", 119, 6, Power.Bow);
            Secret("robin", 52, 5);
            Bridge(127, 137.5f, 6, 139, 6);
            Rampart(137.5f, 160, 6);
            Bat(143.2f, 6, 1.6f);
            Exit(150, 6);
            return End(r);
        }

        // ============================================================ salle 4 : le dragon
        static Room DragonTower()
        {
            var r = Begin(4, "La tour du dragon", 2, 146);
            r.music = "musique_chateau";
            Medieval.clutter = TreasureThings;
            Mood("#7A5C6C", "#2A1018", "#FFD9A8", 1.15f, .009f);
            CastleWall(-16, 166, x => x < 14 ? 0 : x < 36 ? 1 : x < 43 ? 5.4f : x < 50 ? 9.8f : 14, Style.Tower);
            Entrance(-1.5f, 0);
            Floor(-10, 12, 0);
            Skeleton(8, 0, 2);
            Coins(13, 18.4f, 1.4f, 5, 1.6f);
            Floor(19.4f, 34, 1);
            var gate = GateAt(27.6f, 1);
            Clear(26, 29);
            Target(25, 1, gate.OpenUp);
            Slime(31.4f, 1, 1.6f, "#C46BEB");
            Floor(37, 41, 5.4f, false); ThreadSpider(39, 5.4f, 3.6f);
            Floor(44, 48, 9.8f, false); Coins(45, 47, 9.8f, 2);
            Floor(51, 75, 14);
            Checkpoint(53, 14);
            Skeleton(57, 14, 1.8f); Bat(61.5f, 14, 1.6f, "#C2508E");
            Tablet(14, 67, 14, Power.Heart);
            Platform(78.2f, 14, new Vector3(5.6f, 0, 0), 2.7f);
            Coins(78.4f, 83.6f, 14.6f, 4, .7f);
            Floor(87.5f, 94, 14.6f);
            Secret("dragon", 60, 14, 8.4f, 25);
            Bridge(94, 104, 14.6f, 105.6f, 14.6f);
            Floor(104, 160, 14.6f);
            Skeleton(109.5f, 14.6f, 2);
            Heart(114, 14.6f);

            // la salle au trésor
            var d = New<Dragon>("Dragon", 136, 14.6f, 2.6f);
            d.transform.rotation = Quaternion.Euler(0, 190, 0);
            foreach (var (x, z, h) in new[] { (122.5f, 3.5f, 1.5f), (127.8f, 3.6f, 2.1f), (143.5f, 3.4f, 2.4f), (149.5f, 3.2f, 1.8f) }) Deco(Decor.Kind.Treasure, x, 14.6f, z, h);
            foreach (float x in new[] { 119.5f, 121f }) Barrel(x, 14.6f, 4);
            Clear(118, 156);
            Meeting(4, d, 134, 14.6f, Power.KingCrown, true, true);
            Block("Mur de fin", 156, 41, .9f, new Vector3(5, 42, 7), wall, true, .1f, 6.5f);
            return End(r);
        }
    }
}
