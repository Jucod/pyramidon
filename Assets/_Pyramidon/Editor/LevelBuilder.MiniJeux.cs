using System.Collections.Generic;
using UnityEditor.Events;
using UnityEngine;

namespace Pyramidon.EditorTools
{
    /// <summary>Les mini-jeux : le labyrinthe à la torche, le camp des chevaliers, l'étang et la table des puzzles.</summary>
    public static partial class LevelBuilder
    {
        /// <summary>
        /// Le plan du labyrinthe, du nord au sud. # mur, . sol, S départ, E sarcophage,
        /// T torche au mur (il faut un mur au-dessus), C coffre, J vase, o pièce.
        /// </summary>
        static readonly string[] MazeMap =
        {
            "###############",
            "#Co.#oo.T.#TET#",
            "###.#.###o#...#",
            "#T.o#.#oJo##.##",
            "#.###.#.###T..#",
            "#oT..o#.oo#.#o#",
            "#.#####.#.#.#.#",
            "#.ooT.#.#oT.#J#",
            "###.#o#.#####.#",
            "#ST.#..oT..oT.#",
            "###############"
        };

        static Room Maze()
        {
            const float tile = 3, tall = 2.4f;
            int rows = MazeMap.Length, cols = MazeMap[0].Length;
            var r = Begin(0, "Le labyrinthe", 0, 0);
            r.adventure = true; r.scene = "labyrinthe"; r.music = "musique_enigme";
            r.free = true; r.walkPitch = 56; r.walkDistance = 25;
            r.cameraX = new Vector2(12, (cols - 1) * tile - 12); r.cameraZ = new Vector2(-(rows - 1) * tile + 6, -6);
            Mood("#34345C", "#0D0B1A", "#8F9CFF", .16f, .008f);

            Vector3 At(int c, int row) => new Vector3(c * tile, 0, -row * tile);
            Block("Sol", (cols - 1) * tile / 2, 0, -(rows - 1) * tile / 2, new Vector3(cols * tile, 1, rows * tile), "Sol", true, .1f, 6);
            var maze = New<TorchMaze>("Labyrinthe", 0, 0);
            maze.map = MazeMap; maze.tile = tile;

            for (int row = 0; row < rows; row++)
                for (int c = 0; c < cols; c++)
                {
                    char k = MazeMap[row][c];
                    var p = At(c, row);
                    if (k == '#')
                    {
                        int end = c;
                        while (end + 1 < cols && MazeMap[row][end + 1] == '#') end++;
                        float mid = (c + end) / 2f * tile, w = (end - c + 1) * tile, h = row == 0 ? 5 : tall;
                        Block("Mur", mid, h, p.z, new Vector3(w, h, tile), "Mur", false, .16f, 5);
                        // le mur invisible monte bien plus haut : même avec des ailes, on ne passe pas par-dessus
                        var solid = New<BoxCollider>("Obstacle", mid, 6, p.z);
                        solid.size = new Vector3(w, 14, tile);
                        // une frise là où le mur se voit
                        for (int i = c; i <= end; i++)
                            if (row + 1 < rows && MazeMap[row + 1][i] != '#') Block("Frise", i * tile, h - .22f, p.z - tile / 2 - .04f, new Vector3(tile, .5f, .14f), "Frise", false, .05f, .5f);
                        c = end;
                        continue;
                    }
                    if (k == 'S') r.spawn = p + new Vector3(0, .1f, 0);
                    else if (k == 'o') New<Coin>("Piece", p.x, 1.1f, p.z);
                    else if (k == 'J') Jar(p.x, 0, p.z, true, 5);
                    else if (k == 'T')
                    {
                        float face = p.z + tile / 2;
                        Prop("torch_mounted", p.x, .75f, face - .45f, 0, 1.3f);
                        New<MazeTorch>("Torche", p.x, 1.5f, face - .92f).transform.SetParent(maze.transform, true);
                    }
                    else if (k == 'C')
                    {
                        var chest = New<TreasureChest>("Grand coffre", p.x, 0, p.z + .4f);
                        chest.id = "tresor_laby"; chest.coins = 20;
                        Prop("chest_gold", p.x, 0, p.z + .4f, 0, 1.2f).transform.SetParent(chest.transform, true);
                    }
                    else if (k == 'E')
                    {
                        var s = Tomb("sarcophage_laby", p.x, 0, p.z + .35f, 1);
                        s.passage = true; s.once = false; s.reach = 2.3f;
                    }
                }
            return End(r);
        }

        /// <summary>Un sarcophage à ouvrir en rangeant ses scarabées.</summary>
        static Sarcophagus Tomb(string id, float x, float y, float z, int level)
        {
            var s = New<Sarcophagus>("Sarcophage", x, y, z);
            s.id = id; s.rule = "sarcophage"; s.level = level; s.icon = "scarabee_or"; s.coins = 12; s.once = true; s.sign = new Vector3(0, 5.6f, 0);
            if (info.free) { var c = New<BoxCollider>("Obstacle", x, 2.5f, z + .6f); c.size = new Vector3(3, 5, 1.2f); }
            Clear(x - 2.6f, x + 2.6f, true);
            return s;
        }

        // ============================================================ donjon : le camp des chevaliers
        static Room TrainingCamp()
        {
            var r = Adventure("Le camp des chevaliers", 2, 143, "camp");
            r.outside = true;
            Medieval.clutter = CellarThings;
            Mood("#9FB2D0", "#DCEBFA", "#FFF0D2", 1.35f, .0032f);
            r.sky = Mat("Ciel");
            Block("Prairie", 75, -5, 34, new Vector3(420, 3, 78), "Herbe", false, .1f, 9);
            Hills(-8, "#86C878", "#9CCBB0");
            StoneDeco(Decor.Kind.Castle, 66, -5, 46, 30, "MurChateau");
            foreach (var (x, y, z, h) in new[] { (-14f, 34f, 150f, 5f), (40f, 42f, 170f, 5f), (96f, 36f, 150f, 6f), (150f, 44f, 180f, 5f) }) Deco(Decor.Kind.Cloud, x, y, z, h);
            for (int i = 0; i < 18; i++) Deco(Decor.Kind.Tree, -14 + i * 10.4f + i * 5 % 4, -3.6f, 15 + i * 7 % 9, 11 + i * 3 % 5, i * 53);

            Entrance(-1.5f, 0);
            Lawn(-10, 44, 0);
            Tent(-5.6f, 0);
            // les bombes de Robin
            Friend("robin", "RogueHooded", 1.6f, 0, 2.6f, 1.15f, "Interact", false, "1H_Crossbow");
            var bombs = Launcher(Siege.Look.Bombs, "bombes", 5.4f, 0);
            bombs.gate = GateAt(27, 0, true);
            Checkpoint(30, 0);
            Slime(34.5f, 0, 2.2f, "#4FA8E0");
            Coins(38, 40, 0, 2);
            // la tour de bois
            Bounce(Pyramidon.Spring.Look.Drum, 41.5f, 1.1f, 7);
            Lawn(44, 56, 6);
            Checkpoint(46, 6);
            Bat(50, 6, 2);
            Climb(56, 6, 6, true);
            Lawn(56, 66, 12);
            Checkpoint(58, 12);
            Barrel(61.5f, 12); Barrel(63, 12);
            foreach (float x in new[] { 68.8f, 73.4f }) { Slab(x, 12); Coins(x, x, 12, 1); }
            Lawn(76.2f, 84, 11);
            Checkpoint(78, 11); Heart(80, 11);
            Lawn(86.6f, 91, 6); Coins(87.6f, 90, 6, 2);
            Lawn(93.6f, 172, 0);
            // le trébuchet d'Olaf
            Checkpoint(96, 0);
            Friend("olaf", "Barbarian", 99.6f, 0, 2.8f, 1.2f, "Interact", false, "1H_Axe");
            Launcher(Siege.Look.Trebuchet, "trebuchet", 102.4f, 0).gate = GateAt(133, 0, true);
            Checkpoint(136, 0);
            Skeleton(140, 0, 1.6f);
            Treasure("tresor_camp", 147, 0);
            Secret("camp", 36, 0, 6.4f);
            Exit(155, 0);
            r.cameraX = new Vector2(2, 151);
            return End(r);
        }

        static Siege Launcher(Siege.Look look, string id, float x, float y)
        {
            var s = New<Siege>(look == Siege.Look.Bombs ? "Lancer de bombes" : "Trebuchet", x, y);
            s.look = look; s.id = s.rule = id; s.auto = true; s.reach = .9f; s.coins = 10;
            Clear(x - 4, x + 22);
            return s;
        }

        static void Tent(float x, float y)
        {
            var d = Deco(Decor.Kind.Camp, x, y, 7.5f, 6);
            d.transform.localScale = Vector3.one * .9f;
        }

        // ============================================================ village et rivière
        static void Pond(float x, float z)
        {
            Patch(x, z, 8.2f, "SolChateau", .06f);
            Patch(x, z, 7, "Eau", .09f);
            Solid(x, z, 3);
            var f = New<Fishing>("Etang", x, 0, z - 4.1f);
            f.id = f.rule = "peche"; f.record = "La pêche"; f.icon = "hamecon"; f.replay = true; f.coins = 3; f.reach = 1.7f;
            f.cast = new Vector3(0, .1f, 3.7f); f.pond = 3.4f; f.sign = new Vector3(0, 4, 0);
        }

        /// <summary>Un coin de pêche au bord d'une rivière, en vue de côté.</summary>
        static void River(float x, float y, float water)
        {
            var f = New<Fishing>("Coin de peche", x, y);
            f.id = "peche_nil"; f.record = ""; f.rule = "peche"; f.icon = "hamecon"; f.replay = true; f.coins = 3; f.reach = 1.2f;
            f.cast = new Vector3(1.6f, water - y, 6.6f); f.sign = new Vector3(0, 3.8f, 0);
        }

        static void PuzzleStand(float x, float z)
        {
            var t = New<PictureTable>("Table des puzzles", x, 0, z);
            t.id = "table_puzzle"; t.rule = "puzzle"; t.icon = "puzzle"; t.replay = true; t.coins = 6; t.reach = 2.9f; t.sign = new Vector3(0, 3.6f, 0);
            var c = New<BoxCollider>("Obstacle", x, 1, z); c.size = new Vector3(3.2f, 4, 2.1f);
        }
    }
}
