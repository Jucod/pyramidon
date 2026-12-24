using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;

namespace Pyramidiot.EditorTools
{
    /// <summary>
    /// Les aventures : quatre niveaux sans aucun exercice, juste pour courir, grimper, rebondir et battre un gros monstre.
    /// Rebonds : un ressort de 6 fait monter de 6 et avancer d'environ 8.
    /// </summary>
    public static partial class LevelBuilder
    {
        // ============================================================ outils
        static Room Adventure(string title, float x0, float x1, string scene)
        {
            var r = Begin(0, title, x0, x1);
            r.adventure = true; r.scene = scene; r.music = "musique_aventure";
            return r;
        }

        /// <summary>Un sol couvert d'herbe, avec un peu de terre dessous.</summary>
        static void Lawn(float x0, float x1, float y)
        {
            Block("Sol", (x0 + x1) / 2, y, .9f, new Vector3(x1 - x0, 16, 6.6f), theme.floor);
            Block("Herbe", (x0 + x1) / 2, y + .05f, .9f, new Vector3(x1 - x0 + .3f, .8f, 6.9f), "Herbe", false, .22f, 9);
        }

        static void Bounce(Spring.Look look, float x, float y, float power)
        {
            var s = New<Spring>("Ressort", x, y);
            s.look = look; s.power = power;
            if (look != Pyramidiot.Spring.Look.Lotus) return;
            Coins(x, x, y + power * .55f, 1);
        }

        /// <summary>Une paroi à grimper. « wallX » est le bord du mur, à droite.</summary>
        static void Climb(float wallX, float y, float height, bool ladder)
        {
            var c = New<Climbable>(ladder ? "Echelle" : "Liane", wallX - .55f, y);
            c.height = height; c.ladder = ladder; c.side = 1;
            Coins(wallX - 1.1f, wallX - 1.1f, y + height * .5f, 1);
        }

        static void Slab(float x, float y, float width = 3.2f)
        {
            var b = Block("Dalle fragile", x, y, 0, new Vector3(width, .8f, 3.4f), theme == Egypt ? "Mur" : "Bois", true, .2f, 3);
            b.gameObject.AddComponent<CrumblingSlab>();
        }

        static void Ferry(float x, float y, float travel, float seconds)
        {
            var b = Block("Crocodile", x, y, 0, new Vector3(4, .5f, 2.4f), "Herbe", true, .1f, 3);
            b.GetComponent<MeshRenderer>().enabled = false;
            var m = b.gameObject.AddComponent<MovingPlatform>();
            m.travel = new Vector3(travel, 0, 0); m.seconds = seconds;
            b.gameObject.AddComponent<Crocodile>();
        }

        static void Treasure(string id, float x, float y, int coins = 25)
        {
            Clear(x - 3, x + 3);
            var c = New<TreasureChest>("Grand coffre", x, y, .9f);
            c.id = id; c.coins = coins;
            Prop("chest_gold", x, y, .9f, 0, 1.6f).transform.SetParent(c.transform, true);
            foreach (float dx in new[] { -2.6f, 2.6f }) Prop("coin_stack_large", x + dx, y, 2, 0, 1.1f);
        }

        static Boss Monster(string id, string label, float x, float y, float arena, float scale, int hearts)
        {
            Clear(x - arena - 1, x + arena + 1);
            var b = New<Boss>(label, x, y);
            b.id = id; b.label = label; b.arena = arena; b.scale = scale; b.hearts = hearts;
            b.speed = 0; b.chaseSpeed = 0; b.sight = 0; b.canStomp = false; b.coins = 0; b.treasure = 24;
            return b;
        }

        static GameObject WarriorPrefab()
        {
            const string path = "Assets/_Pyramidiot/Art/KayKit/Squelettes/GrosOs.prefab";
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (p) return p;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Squelettes/Skeleton_Warrior.fbx"));
            var a = g.GetComponent<Animator>();
            if (!a) a = g.AddComponent<Animator>();
            a.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Pyramidiot/Art/Animations/Squelette.controller");
            a.applyRootMotion = false;
            p = PrefabUtility.SaveAsPrefabAsset(g, path);
            Object.DestroyImmediate(g);
            return p;
        }

        // ============================================================ pyramide : le jardin du Nil
        static Room NileGarden()
        {
            var r = Adventure("Le jardin du Nil", 2, 154, "aventure");
            r.outside = true;
            Mood("#95A8C4", "#CDEBF2", "#FFF0CC", 1.42f, .0030f);
            r.sky = Mat("Ciel");
            Block("Le Nil", 75, -2.4f, 24, new Vector3(420, 3, 64), "Eau", false, .1f, 9);
            Block("Rive", 75, -1.6f, 86, new Vector3(520, 3, 70), "Sable", false, .3f, 12);
            foreach (var (x, z, h) in new[] { (20f, 120f, 46f), (96f, 140f, 58f), (170f, 125f, 42f) })
            { var py = Deco(Decor.Kind.Pyramid, x, -3, z, h); py.stone = Mat("Mur"); py.gameObject.SetActive(false); py.gameObject.SetActive(true); }
            foreach (var (x, y, z, h) in new[] { (-14f, 38f, 170f, 5f), (48f, 32f, 190f, 5f), (120f, 42f, 180f, 6f), (180f, 34f, 200f, 5f) }) Deco(Decor.Kind.Cloud, x, y, z, h);
            for (int i = 0; i < 15; i++) Deco(Decor.Kind.Palm, -14 + i * 13 + i * 7 % 5, -1.5f, 54 + i * 11 % 9, 9 + i % 3 * 1.6f, i * 47);
            foreach (var (x, y) in new[] { (4f, 0f), (38f, 1f), (54f, 9f), (128f, 1f), (146f, 3f), (150f, 3f) }) Deco(Decor.Kind.Palm, x, y, 3, 5.4f, x * 31);

            Entrance(-1.5f, 0);
            Lawn(-10, 13, 0);
            Spider(8.5f, 0, 2.2f);
            Coins(4.2f, 6.6f, 0, 3);
            River(1.6f, 0, -2.35f);
            Hint("rebond", 11, 0);
            // de lotus en lotus
            foreach (float x in new[] { 16.6f, 22.4f, 28.2f }) Bounce(Pyramidiot.Spring.Look.Lotus, x, -.3f, 5.5f);
            Lawn(32.5f, 45, 1);
            Checkpoint(34.5f, 1);
            Scorpion(38.5f, 1, 2.4f);
            Hint("grimper", 42.5f, 1);
            Climb(45, 1, 8, false);
            Lawn(45, 57, 9);
            Checkpoint(47, 9);
            Jar(50, 9, 0, true, 3); Jar(51.4f, 9, 0, true, 3);
            Spider(54, 9, 1.6f, "#C2508E");
            // les vieilles dalles
            foreach (float x in new[] { 59.8f, 64.4f, 69 }) { Slab(x, 9); Coins(x, x, 9, 1); }
            Lawn(72, 80, 9);
            Checkpoint(74, 9);
            Heart(77, 9);
            Lawn(82.6f, 86.6f, 5.4f); Coins(83.6f, 85.6f, 5.4f, 2);
            Lawn(89, 95, 1.6f); ThreadSpider(91.6f, 1.6f, 3.6f);
            // les crocodiles font le bac
            Ferry(99, .3f, 8, 3.4f); Coins(100, 106, .8f, 4, .8f);
            Ferry(113.6f, .3f, 7, 3.2f); Coins(115, 119, .8f, 3, .8f);
            Lawn(125, 133, 1);
            Checkpoint(127, 1);
            LassoGap(133, 1, 143.5f, 3);
            Lawn(143.5f, 170, 3);
            Skeleton(148, 3, 1.8f);
            Treasure("tresor_nil", 155, 3);
            Secret("nil", 40, 1, 6.2f);
            Exit(162, 3);
            return End(r);
        }

        // ============================================================ pyramide : la grosse boule
        static Room BoulderRun()
        {
            var r = Adventure("La grosse boule", 2, 150, "aventure");
            Mood("#70584A", "#2C1A10", "#FFDCA8", 1.05f, .010f);
            BackWall(-16, 176, x => x < 64 ? 0 : x < 84 ? -1.5f : -3);
            Entrance(-1.5f, 0);
            Floor(-10, 32, 0);
            Clear(2, 29);
            // l'épreuve de tir
            var range = New<ArcheryRange>("Tir a l'arc", 5, 0);
            range.gate = GateAt(29, 0);
            Floor(32, 60, 0, false);
            Checkpoint(35, 0);
            // la boule attend sur son perchoir
            Block("Perchoir", 38.5f, 5, 1, new Vector3(5.4f, 1.2f, 4.4f), theme.floor, false, .14f, 3);
            var ball = New<Boulder>("Grosse boule", 38.5f, 7.1f);
            ball.startX = 45; ball.endX = 103.9f;
            Coins(47, 58, 0, 5);
            foreach (float x in new[] { 52f, 56f }) Jar(x, 0);
            Floor(62.4f, 81, -1.5f, false);
            Coins(60, 62.4f, .4f, 2, .6f); Coins(66, 78, -1.5f, 5);
            foreach (float x in new[] { 69f, 74f }) Jar(x, -1.5f);
            Floor(83.4f, 102, -3, false);
            Coins(81, 83.4f, -.8f, 2, .6f); Coins(87, 99, -3, 5);
            foreach (float x in new[] { 90f, 95f }) Jar(x, -3);
            Coins(102.4f, 105.6f, -2.2f, 3, 1.1f);
            Floor(106, 172, -3);
            Checkpoint(109.5f, -3); Heart(111, -3);
            var king = Monster("scorpion", "Le roi scorpion", 124, -3, 8.5f, 2.6f, 12);
            king.radius = 1.7f; king.height = 2.6f; king.color = Shape.Hex("#E8593A");
            var gate = GateAt(137, -3);
            UnityEventTools.AddPersistentListener(king.onBeaten, gate.OpenUp);
            Treasure("tresor_boule", 145, -3);
            Secret("boule", 153, -3, 5.4f);
            Exit(161, -3);
            r.cameraX = new Vector2(2, 157);
            return End(r);
        }

        // ============================================================ donjon : la forêt enchantée
        static Room Forest()
        {
            var r = Adventure("La forêt enchantée", 2, 158, "aventure");
            r.outside = true;
            Medieval.clutter = CellarThings;
            Mood("#7FA08E", "#A9D9B4", "#F6FFD0", 1.25f, .0085f);
            Block("Sous-bois", 75, -5, 30, new Vector3(420, 3, 70), "Herbe", false, .1f, 9);
            Block("Mare", 112, -3.3f, 6, new Vector3(26, 1.5f, 14), "Eau", false, .1f, 7);
            for (int i = 0; i < 24; i++) Deco(Decor.Kind.Tree, -16 + i * 8.2f + i * 5 % 4, -3.6f, 13 + i * 7 % 13, 15 + i * 3 % 6, i * 53);
            for (int i = 0; i < 9; i++) Deco(Decor.Kind.LightShaft, 6 + i * 19, -4, 8, 22).color = new Color(.9f, 1, .6f, .13f);
            foreach (var (x, y) in new[] { (3.4f, 0f), (20f, 0f), (40.6f, 6f), (56f, 14f), (82f, 13f), (95f, 6f), (124f, 3f), (138f, 11f), (152f, 11f) })
            { Deco(Decor.Kind.Tree, x, y, 3.3f, 5.8f, x * 31); Deco(Decor.Kind.Bush, x + 3, y, 3.2f, 1.2f); Deco(Decor.Kind.Flowers, x + 5, y + .05f, 2.6f, 1); }

            Entrance(-1.5f, 0);
            Lawn(-10, 24, 0);
            Slime(8.5f, 0, 2.2f); Slime(14, 0, 1.6f, "#F08A3C");
            Hint("rebond", 18, 0);
            Bounce(Pyramidiot.Spring.Look.Mushroom, 21.6f, 1, 7);
            Coins(22.6f, 26.5f, 6.4f, 3, 1.6f);
            Lawn(26.4f, 34, 6);
            Bat(30.5f, 6, 2.2f);
            Lawn(36.8f, 52, 6);
            Checkpoint(38.5f, 6);
            Spider(43.5f, 6, 2);
            Hint("grimper", 48.6f, 6);
            Climb(52, 6, 8, true);
            Lawn(52, 63, 14);
            Checkpoint(54, 14);
            Barrel(58, 14); Barrel(59.5f, 14);
            // les planches pourries
            foreach (float x in new[] { 65.8f, 70.4f, 75 }) { Slab(x, 14); Coins(x, x, 14, 1); }
            Lawn(78, 87, 13);
            Slime(82.5f, 13, 2, "#C46BEB");
            Lawn(90, 100, 6.4f);
            Checkpoint(92, 6.4f);
            Bat(96, 6.4f, 2, "#B0568C");
            // les champignons de la mare
            foreach (float x in new[] { 103.4f, 109.2f, 115 }) { Bounce(Pyramidiot.Spring.Look.Mushroom, x, 1.2f, 6); Coins(x, x, 5, 1); }
            Lawn(119.6f, 133, 3);
            Checkpoint(121.6f, 3); Heart(123.4f, 3);
            Skeleton(127.8f, 3, 2);
            Climb(133, 3, 8, false);
            Lawn(133, 172, 11);
            Slime(139, 11, 2); Slime(143.5f, 11, 1.4f, "#4FA8E0");
            Treasure("tresor_foret", 151, 11);
            Secret("foret", 13, 0, 6.2f);
            Exit(161, 11);
            r.cameraX = new Vector2(2, 157);
            return End(r);
        }

        // ============================================================ donjon : les toits, la nuit
        static Room Rooftops()
        {
            var r = Adventure("Les toits du château", 2, 172, "aventure");
            r.outside = true;
            Medieval.clutter = CellarThings;
            Mood("#6C7CB4", "#26305E", "#C9D8FF", 1.15f, .0036f);
            r.sky = Mat("CielNuit");
            Hills(-34, "#3C5570", "#33406E");
            foreach (var (x, y, z, h) in new[] { (20f, -14f, 17f, 26f), (52f, -14f, 21f, 38f), (84f, -14f, 17f, 30f), (118f, -14f, 21f, 36f), (158f, -14f, 19f, 34f) }) StoneDeco(Decor.Kind.Tower, x, y, z, h, "MurChateau");
            var m = New<Decor>("Lune", 60, 62, 210); m.gameObject.SetActive(false); m.kind = Decor.Kind.Moon; m.height = 26; m.gameObject.SetActive(true);

            Entrance(-1.5f, 0);
            Rampart(-10, 18.4f, 0);
            Clear(12, 17);
            Bat(6.5f, 0, 2.2f);
            Bounce(Pyramidiot.Spring.Look.Drum, 14.4f, 1.1f, 8.6f);
            Coins(15.4f, 18.4f, 7.4f, 3, 1.2f);
            Rampart(18.4f, 28, 7);
            Skeleton(23.5f, 7, 2);
            // un grand trou : il faut le double saut
            Coins(29.5f, 34, 8.6f, 5, 1.8f);
            Rampart(35.5f, 48, 7.6f);
            Checkpoint(37.5f, 7.6f);
            Bat(42, 7.6f, 2.2f, "#C2508E");
            Climb(48, 7.6f, 8, true);
            Rampart(48, 58, 15.6f);
            Checkpoint(50, 15.6f);
            Barrel(53, 15.6f); Barrel(54.5f, 15.6f);
            // de tambour en tambour
            foreach (float x in new[] { 61.4f, 67.6f, 73.8f }) { Bounce(Pyramidiot.Spring.Look.Drum, x, 13.4f, 6.5f); Coins(x, x, 17.6f, 1); }
            Rampart(78.6f, 88, 15);
            Checkpoint(80.4f, 15); Heart(82, 15);
            Skeleton(84.8f, 15, 1.6f);
            foreach (float x in new[] { 91, 95.6f, 100.2f }) { Slab(x, 15); Coins(x, x, 15, 1); }
            // l'épreuve de tir au clair de lune
            Rampart(103.6f, 172, 15, false);
            Checkpoint(105.4f, 15);
            var range = New<ArcheryRange>("Tir a l'arc", 109, 15);
            range.harder = true; range.gate = GateAt(133, 15, true);
            Checkpoint(135.4f, 15);
            var bones = Monster("grosos", "Gros-Os", 147, 15, 8.5f, 2.3f, 14);
            bones.radius = 1.5f; bones.height = 4.2f; bones.prefab = WarriorPrefab(); bones.weapon = Load<GameObject>("Squelettes/Skeleton_Blade.fbx");
            var gate = GateAt(159, 15, true);
            UnityEventTools.AddPersistentListener(bones.onBeaten, gate.OpenUp);
            Treasure("tresor_toits", 165, 15);
            Secret("toits", 56, 15.6f, 5.4f);
            Rampart(172, 190, 15, false);
            Exit(173, 15);
            return End(r);
        }
    }
}
