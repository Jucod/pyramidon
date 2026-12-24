using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Pyramidon.EditorTools
{
    /// <summary>
    /// Le village : c'est là qu'on revient toujours. On y marche dans toutes les directions.
    /// Au fond, l'entrée de la pyramide à gauche et celle du donjon à droite. Au milieu, la place et son sapin.
    /// </summary>
    public static partial class LevelBuilder
    {
        static readonly Theme Hamlet = new Theme { world = World.Village, wall = "MurChateau", floor = "SolChateau", frieze = "FriseChateau", moving = "Bois", gate = "Bois", frame = "SolChateau", bottom = "Herbe", prop = "Donjon", door = Decor.Kind.Arch, clutter = new[] { "barrel_small" } };

        static Room Village()
        {
            var r = Begin(0, "Le village", -19, 19);
            r.village = true; r.outside = true;
            r.cameraZ = new Vector2(-6, 13);
            r.spawn = new Vector3(0, .1f, -5.5f);
            r.fromPyramid = new Vector3(-18, .1f, 13); r.fromCastle = new Vector3(18, .1f, 13);
            r.titleView = new Vector3(0, 8.4f, 5); r.titleDistance = 49;
            r.music = "musique_village"; r.scene = "village";
            Mood("#9FB2D0", "#DCEBFA", "#FFF0D2", 1.35f, .0032f);
            r.sky = Mat("Ciel");

            // ------------------------------------------------ le terrain
            Block("Pre", 0, 0, 20, new Vector3(260, 6, 130), "Herbe", true, .2f, 9);
            Block("Sable", -62, .06f, 30, new Vector3(84, 6, 60), "Sable", false, .3f, 9);
            foreach (var (x, z, w) in new[] { (-26f, 21f, 15f), (-21f, 14f, 9f), (-30f, 11f, 10f) }) Patch(x, z, w, "Sable", .05f);
            Path(0, -9, 0, 3, 3.6f); Path(0, -1, -13, -1, 3.2f); Path(0, -1, 23, -1, 3.2f);
            Path(-13, -1, -25, -1.6f, 3); Path(-21, -1.4f, -26, -6.5f, 2.6f); Path(21, 11.6f, 24, 10.4f, 2.4f);
            Path(-3, 9, -18, 13.5f, 3.2f); Path(3, 9, 18, 13.5f, 3.2f);
            Path(-8.5f, 8.8f, -8.5f, 12, 2.4f); Path(8.5f, 8.8f, 8.5f, 12, 2.4f);
            Patch(0, 6, 13, "SolChateau", .07f);
            foreach (var (x, z) in new[] { (-34f, 4f), (34f, 4f) }) Wall(x, z, 2, 50);
            Wall(0, -12, 80, 2); Wall(0, 21, 80, 2);

            // ------------------------------------------------ la pyramide
            var py = Deco(Decor.Kind.Pyramid, -22, -1, 42, 25);
            py.stone = Mat("Mur"); py.gameObject.SetActive(false); py.gameObject.SetActive(true);
            Block("Facade", -18, 6.6f, 19.2f, new Vector3(10, 7, 4), "Mur", false, .25f, 6);
            Block("Corniche", -18, 7.4f, 18.9f, new Vector3(11, 1, 5), "PierreOr", false, .25f, 4);
            Deco(Decor.Kind.Door, -18, 0, 16.6f, 9);
            foreach (float x in new[] { -24.4f, -11.8f }) Deco(Decor.Kind.Obelisk, x, 0, 17.5f, 5.5f);
            foreach (float x in new[] { -21.6f, -14.4f }) Deco(Decor.Kind.Cat, x, 0, 15, 1, 180);
            foreach (var (x, z, h) in new[] { (-28.5f, 16f, 5.4f), (-30.5f, 12.5f, 4.6f), (-27.4f, 21f, 6f) }) Deco(Decor.Kind.Palm, x, 0, z, h, x * 31);
            Door("Entrée de la pyramide", Place.Kind.World, -18, 15.2f, 1.3f).world = World.Pyramid;

            // ------------------------------------------------ le donjon
            StoneDeco(Decor.Kind.Castle, 24, -.5f, 42, 23, "MurChateau");
            foreach (float x in new[] { 12.8f, 23.2f }) StoneDeco(Decor.Kind.Tower, x, -1, 19.5f, 9.5f, "MurChateau");
            Block("Facade", 18, 7.2f, 19.6f, new Vector3(9, 8, 3), "MurChateau", false, .2f, 6);
            Battlement(14, 22, 7, 18.2f);
            foreach (float x in new[] { 15.1f, 20.9f }) Prop(x < 18 ? "banner_shield_red" : "banner_shield_blue", x, 3.3f, 18, 0, 1);
            Deco(Decor.Kind.Arch, 18, 0, 17.3f);
            Door("Entrée du donjon", Place.Kind.World, 18, 15.4f, 1.3f).world = World.Castle;

            // ------------------------------------------------ la boutique et la maison du héros
            House(Decor.Kind.Shop, -8.5f, 15.6f);
            Door("Boutique", Place.Kind.Shop, -8.5f, 11.9f, 1.1f);
            House(Decor.Kind.Home, 8.5f, 15.6f);
            Door("Maison", Place.Kind.Home, 8.5f, 11.9f, 1.1f);

            // ------------------------------------------------ la place et le sapin
            Deco(Decor.Kind.FestiveTree, 0, 0, 7, 8.6f);
            Solid(0, 7, 2);
            Deco(Decor.Kind.Gifts, -2.6f, 0, 4.8f, 1);
            var gift = New<TreasureChest>("Cadeau sous le sapin", 2.6f, 0, 4.9f);
            gift.id = "cadeau_sapin"; gift.coins = 10; gift.scene = "cadeau";
            Prop("chest_gold", 2.6f, 0, 4.9f, -14).transform.SetParent(gift.transform, true);
            foreach (var (x, z) in new[] { (-4.6f, 1.2f), (4.6f, 1.2f), (-12f, 10f), (12f, 10f), (-19f, -3.4f), (18f, -3.4f) }) { Deco(Decor.Kind.Lamp, x, 0, z, 4); Solid(x, z, .35f); }

            // ------------------------------------------------ les habitants
            Friendly(Friend("arthur", "Knight", 3.6f, 0, -3.2f, 1.25f, "Interact", false, "1H_Sword", "Badge_Shield"), "", Power.Heart, null, new Vector3(0, 5.2f, .4f));
            // jamais de maison devant un passage : on ne verrait plus le héros
            House(Decor.Kind.Forge, 28.8f, 1.5f);
            Friendly(Friend("olaf", "Barbarian", 25, 0, -2.2f, 1.25f, "Interact", false, "1H_Axe"), "maths", Power.Viking, "dieu11", new Vector3(3.8f, 8.6f, 3.7f));
            House(Decor.Kind.School, 28.6f, 14.8f);
            Friendly(Friend("merlin", "Mage", 24, 0, 10.8f, 1.25f, "Spellcast_Raise", false, "2H_Staff"), "lecture", Power.Wizard, "dieu12", new Vector3(4.6f, 8.8f, 4));
            House(Decor.Kind.Camp, -28.5f, 1.5f);
            Friendly(Friend("robin", "RogueHooded", -24.6f, 0, -1.8f, 1.2f, "Interact", false, "1H_Crossbow"), "logique", Power.Feather, "dieu13", new Vector3(-3.9f, 7.2f, 3.3f));

            // ------------------------------------------------ le stand de tir
            var stand = New<ArcheryRange>("Stand de tir", -27, 0, -7.4f);
            stand.fair = true; stand.bonus = 5;
            var need = New<Place>("Stand sans arc", -27, 0, -7.4f); need.kind = Place.Kind.Bow; need.reach = 1.6f;
            for (float x = -22; x < -6; x += 4.2f) { var f = Deco(Decor.Kind.Fence, x, 0, -4.9f); f.gameObject.SetActive(false); f.width = 3.6f; f.gameObject.SetActive(true); }

            // ------------------------------------------------ la piste des bombes
            var bombs = Launcher(Siege.Look.Bombs, "bombes", 7.5f, 0);
            bombs.transform.position += Vector3.back * 7.6f;
            bombs.auto = false; bombs.replay = true; bombs.reach = 1.7f; bombs.coins = 5; bombs.icon = "bombe"; bombs.record = "Les bombes"; bombs.sign = new Vector3(0, 4, 0);
            Patch(17, -7.6f, 6, "Sable", .04f);

            // ------------------------------------------------ l'étang et la table des puzzles
            Pond(-12.4f, 4.5f);
            PuzzleStand(12.4f, 3.4f);

            // ------------------------------------------------ la nature
            foreach (var (x, z, h) in new[] { (33f, 8.4f, 6f), (-33f, -3f, 6f), (33.2f, -4f, 6f), (33f, 20f, 7f), (23.6f, 18.6f, 6f), (-32.6f, 7.6f, 5.6f), (2.6f, 21.5f, 7f), (-2.4f, 23f, 8f), (-35f, -6f, 7f), (35f, -9f, 7f) })
            { Deco(Decor.Kind.Tree, x, 0, z, h, x * 31); Solid(x, z, .6f); }
            foreach (var (x, z, h) in new[] { (-4.8f, 13.2f, 1.2f), (4.8f, 13.2f, 1.2f), (-12.4f, 13.2f, 1.1f), (12.2f, 13f, 1.1f), (22.6f, 14f, 1.2f), (-22f, 3.6f, 1.2f), (30f, -6f, 1.4f), (13.5f, 7.4f, 1.1f) }) Deco(Decor.Kind.Bush, x, 0, z, h);
            foreach (var (x, z) in new[] { (-3.4f, -3.4f), (-5.4f, 3.6f), (6f, 3.4f), (9.4f, -3.2f), (15f, -4f), (-6f, -9f), (4f, -9.4f), (22f, -9.6f), (-15f, 12.4f), (8.6f, 4f), (16.4f, 4.2f), (20.4f, 6.6f), (-20.4f, 6.8f) }) Deco(Decor.Kind.Flowers, x, 0, z, 1.1f);
            // les herbes hautes : on les coupe pour trouver des pièces
            foreach (var (x, z, n) in new[] { (3.6f, -8.6f, 2), (31.5f, -8f, 5), (16f, 7.6f, 5), (-5.6f, -7.8f, 7) }) Meadow(x, z, n);
            foreach (var (x, z) in new[] { (-5.2f, 14f), (-4.2f, 14.8f), (-18.4f, 2.6f), (24.6f, 2.8f) }) Cask(x, z);
            foreach (var (x, z, h) in new[] { (-70f, 110f, 26f), (0f, 120f, 24f), (70f, 112f, 28f) }) Recolor(Deco(Decor.Kind.Hill, x, -4, z, h), "#9CCBB0");
            foreach (var (x, z, h) in new[] { (-32f, 70f, 11f), (4f, 66f, 12f), (48f, 72f, 12f) }) Recolor(Deco(Decor.Kind.Hill, x, -3, z, h), "#86C878");
            foreach (var (x, y, z, h) in new[] { (-44f, 34f, 150f, 5f), (-6f, 42f, 170f, 5f), (38f, 36f, 150f, 6f), (80f, 44f, 190f, 5f) }) Deco(Decor.Kind.Cloud, x, y, z, h);
            New<Winter>("Neige", 0, 0);
            return End(r);
        }

        // ============================================================ outils du village
        static Place Door(string name, Place.Kind kind, float x, float z, float reach)
        {
            var p = New<Place>(name, x, 0, z);
            p.kind = kind; p.reach = reach;
            return p;
        }

        /// <summary>Un habitant qui fait la classe. « stars » : où flottent ses étoiles, par rapport à lui.</summary>
        static void Friendly(Guardian who, string genre, Power gift, string needs, Vector3 stars)
        {
            var at = who.transform.position;
            who.transform.rotation = Quaternion.Euler(0, 186, 0);
            var p = New<Place>("Classe de " + who.id, at.x, 0, at.z);
            p.kind = Place.Kind.Friend; p.who = who; p.genre = genre; p.gift = gift; p.needs = needs; p.reach = 2.9f; p.starsAt = stars;
            Solid(at.x, at.z, .7f).transform.SetParent(who.transform, true);
        }

        static void House(Decor.Kind k, float x, float z)
        {
            Deco(k, x, 0, z, 6);
            Solid(x, z, k == Decor.Kind.Camp ? 2.9f : 3);
        }

        /// <summary>Un obstacle invisible, rond.</summary>
        static CapsuleCollider Solid(float x, float z, float radius)
        {
            var c = New<CapsuleCollider>("Obstacle", x, 0, z);
            c.radius = radius; c.height = 8 + radius * 2; c.center = Vector3.up * 3;
            return c;
        }

        static void Wall(float x, float z, float w, float d)
        {
            var c = New<BoxCollider>("Bord du village", x, 0, z);
            c.size = new Vector3(w, 14, d);
        }

        /// <summary>Une dalle ronde posée sur l'herbe.</summary>
        static void Patch(float x, float z, float size, string mat, float up)
        {
            for (int i = 0; i < 3; i++)
            {
                var b = Block("Place", x, up + i * .004f, z, new Vector3(size * .87f, .5f, size * .5f), mat, false, .1f, 4);
                b.transform.rotation = Quaternion.Euler(0, i * 60, 0);
            }
        }

        static void Path(float x0, float z0, float x1, float z1, float width)
        {
            var d = new Vector3(x1 - x0, 0, z1 - z0);
            var b = Block("Chemin", (x0 + x1) / 2, .03f, (z0 + z1) / 2, new Vector3(width, .5f, d.magnitude + width * .6f), "SolChateau", false, .12f, 4);
            b.transform.rotation = Quaternion.LookRotation(d);
        }

        static void Meadow(float x, float z, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var p = Quaternion.Euler(0, i * 137, 0) * new Vector3(0, 0, .95f * Mathf.Sqrt(i));
                var g = New<TallGrass>("Herbes hautes", x + p.x * 1.3f, 0, z + p.z);
                g.GetComponent<Breakable>().coins = i % 2;
            }
        }

        static void Cask(float x, float z)
        {
            var b = New<Breakable>("Tonneau a casser", x, 0, z);
            b.coins = 2;
            var p = Prop("barrel_small", x, 0, z, Rnd(0, 90), 1.05f);
            p.transform.SetParent(b.transform, true);
        }
    }
}
