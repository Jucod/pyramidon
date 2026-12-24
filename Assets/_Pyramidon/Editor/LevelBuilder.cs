using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Pyramidon.EditorTools
{
    /// <summary>
    /// Construit la scène du jeu. Ici la pyramide : le désert puis cinq salles.
    /// Le donjon du chevalier est dans LevelBuilder.Chateau.cs, le village dans LevelBuilder.Village.cs,
    /// les niveaux sans exercices dans LevelBuilder.Aventures.cs, et les mini-jeux dans LevelBuilder.MiniJeux.cs.
    /// Menu « Pyramidon > 2. Construire les salles ».
    /// Attention : relancer ce menu remplace les retouches faites à la main dans la scène.
    ///
    /// Repères : saut simple = 3,4 de haut et 6 de long ; double saut = 6 de haut et 11 de long ;
    /// lasso = trou de 10 à 12 avec un anneau au milieu, 7,5 au-dessus du sol.
    /// </summary>
    public static partial class LevelBuilder
    {
        const string ScenePath = "Assets/_Pyramidon/Scenes/Pyramidon.unity", Kay = "Assets/_Pyramidon/Art/KayKit/";

        static Transform room;
        static Room info;
        static System.Random dice;
        static string wall;

        /// <summary>Les matières d'un monde : mêmes salles, autre décor.</summary>
        class Theme
        {
            public World world;
            public string wall, floor, frieze, moving, gate, frame, bottom, prop;
            public Decor.Kind door;
            public string[] clutter;
        }

        static readonly Theme Egypt = new Theme
        {
            world = World.Pyramid, wall = "Mur", floor = "Sol", frieze = "Frise", moving = "PierreBleue", gate = "Fresque_b", frame = "PierreOr", bottom = "Sable", door = Decor.Kind.Door,
            clutter = new[] { "barrel_large", "barrel_small", "box_large", "box_small", "crates_stacked", "candle_triple", "trunk_large_A", "rubble_half", "jar", "jar", "coin_stack_medium" }
        };
        static Theme theme = Egypt;
        // petits objets et décors de mur, enlevés s'ils gênent une porte, une énigme ou un dieu
        static readonly List<(GameObject g, float x0, float x1)> clutter = new List<(GameObject, float, float)>(), onWall = new List<(GameObject, float, float)>();
        static readonly List<(float a, float b)> keepClear = new List<(float, float)>(), keepWallClear = new List<(float, float)>();

        [MenuItem("Pyramidon/2. Construire les salles")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var game = new GameObject("Jeu").AddComponent<Game>();
            game.sun = Sun();
            game.cam = MainCamera();
            game.hero = MakeHero();
            game.cat = new GameObject("Bastet").AddComponent<CatGuide>();
            Ambience();
            var rooms = new List<Room>();
            theme = Hamlet;
            rooms.Add(Village());
            theme = Egypt;
            rooms.AddRange(new[] { Desert(), Room1(), NileGarden(), Room2(), Maze(), Room3(), BoulderRun(), Room4(), Room5() });
            theme = Medieval;
            rooms.AddRange(new[] { Courtyard(), Cellar(), Forest(), Library(), TrainingCamp(), Ramparts(), Rooftops(), DragonTower() });
            theme = Egypt;
            game.rooms = rooms.ToArray();
            for (int i = 0; i < game.rooms.Length; i++) game.rooms[i].gameObject.SetActive(i == 0);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("Pyramidon : salles construites.");
        }

        // ============================================================ base
        static Light Sun()
        {
            var l = new GameObject("Soleil").AddComponent<Light>();
            l.type = LightType.Directional;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = .75f;
            return l;
        }

        static CameraRig MainCamera()
        {
            var g = new GameObject("Camera") { tag = "MainCamera" };
            var c = g.AddComponent<Camera>();
            c.fieldOfView = 34;
            c.nearClipPlane = .5f; c.farClipPlane = 320;
            c.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            g.AddComponent<AudioListener>();
            return g.AddComponent<CameraRig>();
        }

        static void Ambience()
        {
            var v = new GameObject("Ambiance").AddComponent<Volume>();
            v.isGlobal = true;
            v.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Pyramidon/Art/Ambiance.asset");
        }

        public static readonly string[] HeroPaints = { "Fille", "Ninja", "Fee", "ArmureOr", "ArmureDragon" };

        static Hero MakeHero()
        {
            var g = new GameObject("Heros");
            var cc = g.AddComponent<CharacterController>();
            cc.radius = .42f; cc.height = 1.9f; cc.center = new Vector3(0, .99f, 0);
            cc.stepOffset = .35f; cc.skinWidth = .04f; cc.minMoveDistance = 0; cc.slopeLimit = 50;
            var hero = g.AddComponent<Hero>();
            var visual = g.AddComponent<HeroVisual>();
            g.AddComponent<HeroCombat>();

            var pivot = new GameObject("Modele").transform;
            pivot.SetParent(g.transform, false);
            var m = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Heros/Rogue.fbx"), pivot);
            foreach (var n in new[] { "Rogue_Cape", "Knife_Offhand", "1H_Crossbow", "2H_Crossbow", "Knife", "Throwable" })
                m.GetComponentsInChildren<Transform>(true).First(t => t.name == n).gameObject.SetActive(false);
            var a = m.GetComponent<Animator>();
            if (!a) a = m.AddComponent<Animator>();
            a.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Pyramidon/Art/Animations/Heros.controller");
            a.applyRootMotion = false;
            foreach (var s in m.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;

            visual.anim = a; visual.model = pivot;
            visual.swordPrefab = Load<GameObject>("Heros/sword_1handed.fbx");
            visual.shieldPrefab = Load<GameObject>("Gardiens/shield_badge_color.fbx");
            visual.ropeMaterial = Mat("Corde");
            visual.suits = new[] { "Knight", "Mage", "Barbarian", "RogueHooded" }.Select(n => Load<GameObject>("Gardiens/" + n + ".fbx")).ToArray();
            visual.paints = HeroPaints.Select(Mat).ToArray();
            hero.visual = visual;
            return hero;
        }

        static T Load<T>(string p) where T : Object
        {
            var o = AssetDatabase.LoadAssetAtPath<T>(Kay + p);
            if (!o) Debug.LogError("Modèle introuvable : " + p);
            return o;
        }

        static Material Mat(string n) => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Pyramidon/Art/Materials/" + n + ".mat");

        // ============================================================ outils de construction
        static Room Begin(int number, string title, float x0, float x1)
        {
            dice = new System.Random(100 + number);
            wall = number == 0 ? theme.wall : theme.wall + "_" + number;
            clutter.Clear(); onWall.Clear(); keepClear.Clear(); keepWallClear.Clear();
            var g = new GameObject($"{(theme == Egypt ? "Pyramide" : theme == Hamlet ? "Village" : "Donjon")} {number} - {title}");
            room = g.transform;
            info = g.AddComponent<Room>();
            info.world = theme.world; info.number = number; info.title = title;
            info.spawn = new Vector3(0, .1f, 0);
            info.cameraX = new Vector2(x0, x1);
            return info;
        }

        static Room End(Room r)
        {
            foreach (var (g, x0, x1) in clutter) if (keepClear.Any(k => x1 > k.a && x0 < k.b)) Object.DestroyImmediate(g);
            foreach (var (g, x0, x1) in onWall) if (keepWallClear.Any(k => x1 > k.a && x0 < k.b)) Object.DestroyImmediate(g);
            return r;
        }

        static void Clear(float a, float b, bool alsoWall = false)
        {
            keepClear.Add((a, b));
            if (alsoWall) keepWallClear.Add((a, b));
        }

        static void Clutter(GameObject g, float halfWidth = .9f) => clutter.Add((g, g.transform.position.x - halfWidth, g.transform.position.x + halfWidth));
        static void OnWall(GameObject g, float halfWidth) => onWall.Add((g, g.transform.position.x - halfWidth, g.transform.position.x + halfWidth));

        static float Rnd(float a, float b) => a + (float)dice.NextDouble() * (b - a);

        static T New<T>(string name, float x, float y, float z = 0) where T : Component
        {
            var g = new GameObject(name);
            g.transform.SetParent(room, false);
            g.transform.position = new Vector3(x, y, z);
            return g.AddComponent<T>();
        }

        static StoneBlock Block(string name, float x, float y, float z, Vector3 size, string mat, bool solid = true, float bevel = .14f, float tile = 4)
        {
            var b = New<StoneBlock>(name, x, y, z);
            b.size = size; b.solid = solid; b.bevel = bevel; b.tile = tile;
            b.GetComponent<MeshRenderer>().sharedMaterial = Mat(mat);
            b.Rebuild();
            return b;
        }

        /// <summary>Sol de x0 à x1, dont le dessus est à la hauteur y. Descend très bas pour ne pas flotter.</summary>
        static void Floor(float x0, float x1, float y, bool props = true)
        {
            Block("Sol", (x0 + x1) / 2, y, .9f, new Vector3(x1 - x0, 16, 6.6f), theme.floor);
            Block("Rebord", (x0 + x1) / 2, y + .03f, -2.5f, new Vector3(x1 - x0 + .16f, .5f, .5f), theme.frieze, false, .06f, .5f);
            if (!props) return;
            for (float x = x0 + 1.6f; x < x1 - 1.4f; x += Rnd(3.2f, 6.5f))
            {
                var k = theme.clutter[dice.Next(theme.clutter.Length)];
                if (k == "jar") Clutter(Jar(x, y, 2.9f, false));
                else if (k == "rubble_half") Clutter(Prop(k, x + 1, y, 3.4f, Rnd(-20, 20), .45f), 2);
                else Clutter(Prop(k, x, y, Rnd(2.7f, 3.2f), Rnd(-35, 35), 1), 1.2f);
            }
        }

        static GameObject Prop(string model, float x, float y, float z, float yaw = 0, float scale = 1)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Donjon/" + model + ".fbx"), room);
            g.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, 180 + yaw, 0));
            g.transform.localScale = Vector3.one * scale;
            if (theme.prop != null)
                foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = Enumerable.Repeat(Mat(theme.prop), r.sharedMaterials.Length).ToArray();
            return g;
        }

        static GameObject Jar(float x, float y, float z = 0, bool breakable = true, int coins = 2)
        {
            var b = New<Breakable>("Vase", x, y, z);
            b.coins = coins;
            if (!breakable) b.gameObject.name = "Vase (decor)";
            b.enabled = true;
            if (!breakable) b.transform.localScale = Vector3.one * Rnd(.8f, 1.15f);
            return b.gameObject;
        }

        static void Coins(float x0, float x1, float y, int n, float arc = 0)
        {
            for (int i = 0; i < n; i++)
            {
                float k = n == 1 ? .5f : i / (n - 1f);
                New<Coin>("Piece", Mathf.Lerp(x0, x1, k), y + 1.1f + Mathf.Sin(k * Mathf.PI) * arc);
            }
        }

        static void Heart(float x, float y) => New<HeartPickup>("Coeur", x, y + 1.1f);

        static LassoRing Ring(float x, float y, float landRightX, float landRightY, float landLeftX, float landLeftY)
        {
            var r = New<LassoRing>("Anneau", x, y);
            r.landRight = new Vector3(landRightX, landRightY, 0);
            r.landLeft = new Vector3(landLeftX, landLeftY, 0);
            Block("Poutre", x, y + 1.1f, .8f, new Vector3(2.2f, .8f, 6.4f), "PierreBleue", false, .12f, 3);
            return r;
        }

        /// <summary>Trou à franchir au lasso entre deux sols.</summary>
        static void LassoGap(float x0, float y0, float x1, float y1)
        {
            float mid = (x0 + x1) / 2, top = Mathf.Max(y0, y1) + 7.4f;
            Ring(mid, top, x1 + 2, y1, x0 - 2, y0);
            Coins(mid - 2.4f, mid + 2.4f, Mathf.Max(y0, y1) + .6f, 4, -1.1f);
        }

        static Spider Spider(float x, float y, float patrol = 2.5f, string color = "#7A52B8")
        {
            var s = New<Spider>("Araignee", x, y);
            s.patrol = patrol; s.color = Shape.Hex(color); s.hearts = 1; s.coins = 2;
            return s;
        }

        static void ThreadSpider(float x, float y, float drop = 4)
        {
            var s = Spider(x, y, .1f, "#2F8FB0");
            s.name = "Araignee sur son fil";
            s.onThread = true; s.drop = drop; s.sight = 0;
        }

        static void Scorpion(float x, float y, float patrol = 3)
        {
            var s = New<Scorpion>("Scorpion", x, y);
            s.patrol = patrol; s.hearts = 2; s.speed = 1.5f; s.chaseSpeed = 2.7f; s.radius = .8f; s.height = 1; s.coins = 3;
        }

        static void Skeleton(float x, float y, float patrol = 3)
        {
            var s = New<Skeleton>("Squelette", x, y);
            s.patrol = patrol; s.hearts = 3; s.speed = 1.4f; s.chaseSpeed = 2.4f; s.sight = 7; s.radius = .6f; s.height = 2.1f; s.canStomp = false; s.coins = 4;
            s.prefab = SkeletonPrefab();
            s.weapon = Load<GameObject>("Squelettes/Skeleton_Blade.fbx");
        }

        static GameObject SkeletonPrefab()
        {
            const string path = "Assets/_Pyramidon/Art/KayKit/Squelettes/Squelette.prefab";
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (p) return p;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Squelettes/Skeleton_Minion.fbx"));
            var a = g.GetComponent<Animator>();
            if (!a) a = g.AddComponent<Animator>();
            a.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Pyramidon/Art/Animations/Squelette.controller");
            a.applyRootMotion = false;
            p = PrefabUtility.SaveAsPrefabAsset(g, path);
            Object.DestroyImmediate(g);
            return p;
        }

        static MovingPlatform Platform(float x, float y, Vector3 travel, float seconds, float width = 4, bool signal = false)
        {
            var b = Block("Plateforme mobile", x, y, 0, new Vector3(width, .9f, 3.4f), theme.moving, true, .16f, 3);
            Block("Frise", x, y - .2f, -1.66f, new Vector3(width - .3f, .5f, .16f), theme.frieze, false, .05f, .5f).transform.SetParent(b.transform, true);
            var m = b.gameObject.AddComponent<MovingPlatform>();
            m.travel = travel; m.seconds = seconds; m.waitForSignal = signal;
            return m;
        }

        static void Hint(string scene, float x, float y, Power needs = Power.None)
        {
            var h = New<HintZone>("Conseil - " + scene, x, y + 2);
            h.scene = scene; h.needs = needs;
        }

        static void Checkpoint(float x, float y) => New<CheckpointZone>("Point de reprise", x, y + 2);

        static GameObject Light(float x, float y, float z = 4.1f, float intensity = 8)
        {
            var g = Prop("torch_mounted", x, y, z + .35f, 0, 1.3f);
            var t = New<WallTorch>("Flamme", x, y + .75f, z - .12f);
            t.intensity = intensity;
            t.transform.SetParent(g.transform, true);
            return g;
        }

        static Decor Deco(Decor.Kind k, float x, float y, float z, float height = 9, float yaw = 0)
        {
            var d = New<Decor>(k.ToString(), x, y, z);
            d.gameObject.SetActive(false);
            d.kind = k; d.height = height;
            d.transform.rotation = Quaternion.Euler(0, yaw, 0);
            d.gameObject.SetActive(true);
            return d;
        }

        static GameObject Fresco(float x, float y, float size, bool b)
        {
            return Block("Fresque", x, y + size, 4.35f, new Vector3(size, size, .5f), b ? "Fresque_b" : "Fresque_a", false, .1f, size).gameObject;
        }

        /// <summary>Murs du fond, colonnes, torches et fresques. « ground » donne la hauteur du sol selon x.</summary>
        static void BackWall(float x0, float x1, System.Func<float, float> ground)
        {
            const float w = 16;
            for (float x = x0; x < x1; x += w)
                Block("Mur", x + w / 2, ground(x + w / 2) + 20, 6.4f, new Vector3(w + .1f, 44, 3), wall, false, .05f, 6.5f);
            int i = 0;
            for (float x = x0 + 5; x < x1; x += 11, i++)
            {
                float y = ground(x);
                if (i % 3 != 2) OnWall(Deco(Decor.Kind.Column, x, y - 8, 4.4f, 20).gameObject, 1.4f);
                float mid = x + 5.5f, ym = ground(mid);
                if (i % 2 == 0) { OnWall(Fresco(mid, ym + 1.6f, 5.2f, i % 4 == 0), 2.6f); OnWall(Light(mid - 3.5f, ym + 3.4f), .6f); }
                else
                {
                    OnWall(Light(mid, ym + 3.6f), .6f);
                    string[] banners = { "banner_patternA_yellow", "banner_patternB_blue", "banner_patternC_red" };
                    OnWall(Prop(banners[i / 2 % 3], mid + 2.6f, ym + 2.2f, 4.7f, 0, 1.25f), 1);
                    OnWall(Prop(banners[i / 2 % 3], mid - 2.6f, ym + 2.2f, 4.7f, 0, 1.25f), 1);
                }
                if (i % 3 == 1) OnWall(Deco(Decor.Kind.LightShaft, mid, ym - 1, 2.6f, 13).gameObject, 2);
            }
            // sable tout en bas des trous
            Block("Sable au fond", (x0 + x1) / 2, Mathf.Min(ground(x0), 0) - 8.2f, 1, new Vector3(x1 - x0 + 40, 3, 14), "Sable", false, .1f, 7);
        }

        /// <summary>Coffre magique : deux exercices si on a envie, un cadeau dedans.</summary>
        static PuzzleSpot Tablet(int number, float x, float y, Power reward, int count = 2)
        {
            Clear(x - 2.4f, x + 2.4f);
            var p = New<PuzzleSpot>("Coffre magique", x, y, 1.6f);
            p.id = "coffre" + number; p.room = number; p.count = count; p.reward = reward; p.reach = 1.5f;
            Block("Socle", x, y + .3f, 1.75f, new Vector3(2.7f, .6f, 1.7f), theme.frame, false, .1f, 3);
            Prop("chest_gold", x, y + .3f, 1.75f, 0, 1.15f).transform.SetParent(p.transform, true);
            return p;
        }

        /// <summary>Un trésor bien caché en hauteur : il faut revenir avec les ailes.</summary>
        static void Secret(string id, float x, float y, float up = 5.2f, int coins = 15)
        {
            var b = Block("Cachette", x, y + up, .3f, new Vector3(3.6f, .9f, 3.4f), theme.floor, true, .14f, 3);
            Block("Frise", x, y + up - .2f, -1.44f, new Vector3(3.4f, .5f, .16f), theme.frieze, false, .05f, .5f);
            var c = New<TreasureChest>("Tresor cache", x, y + up, .6f);
            c.id = "secret_" + id; c.coins = coins; c.scene = "secret";
            Prop("chest", x, y + up, .6f, 0, 1).transform.SetParent(c.transform, true);
            keepWallClear.Add((x - 2, x + 2));
        }

        /// <summary>« outside » : dehors, pas de grand mur au-dessus de la porte.</summary>
        static Gate GateAt(float x, float y, bool outside = false)
        {
            var b = Block("Porte de pierre", x, y + 5, 0, new Vector3(1.5f, 5, 4.4f), theme.gate, true, .12f, 5);
            float over = outside ? 7 : 16;
            Block("Linteau", x, y + 5 + over, .5f, new Vector3(2.6f, over, 5.6f), wall, true, .14f, 6);
            // un seul montant, derrière : devant, il cacherait le héros quand il passe la porte
            Block("Montant", x, y + 5.2f, 2.9f, new Vector3(2.4f, 5.2f, .7f), theme.frame, false, .1f, 3);
            Block("Frise", x, y + 5.7f, -2.4f, new Vector3(2.8f, .6f, .5f), theme.frieze, false, .06f, .6f);
            return b.gameObject.AddComponent<Gate>();
        }

        /// <summary>Grande salle d'un dieu : statue, colonnes, lumière et trois énigmes.</summary>
        static PuzzleSpot Shrine(int number, God god, float x, float y, Power reward, bool finale = false)
        {
            var s = New<GodStatue>("Dieu " + god, x + 1.5f, y, 2.75f);
            s.gameObject.SetActive(false);
            s.god = god;
            s.transform.rotation = Quaternion.Euler(0, 192, 0);
            s.gameObject.SetActive(true);
            var p = New<PuzzleSpot>("Enigmes du dieu", x, y);
            p.id = "dieu" + number; p.room = number; p.count = 3; p.god = s; p.reward = reward; p.coins = 10; p.reach = 1.2f; p.finale = finale;
            Checkpoint(x - 4.5f, y);
            // le dieu est encadré par deux fresques et deux colonnes
            Clear(x - 8.5f, x + 11, true);
            Fresco(x - 4.6f, y + 1.6f, 5.6f, true); Fresco(x + 7.6f, y + 1.6f, 5.6f, false);
            foreach (float dx in new[] { -8.6f, 11.6f }) Deco(Decor.Kind.Column, x + dx, y - 8, 4.2f, 20);
            foreach (float dx in new[] { -5.2f, 7.8f })
            {
                Prop("candle_triple", x + dx * .72f, y, 1.9f);
                Light(x + (dx < 0 ? -1.55f : 4.55f), y + 3.6f, 4.1f, 9);
            }
            var shaft = Deco(Decor.Kind.LightShaft, x + 1.5f, y, 3.6f, 13);
            shaft.color = new Color(1, .85f, .5f, .3f);
            Prop("chest_gold", x + 5.4f, y, 2.5f, -25);
            return p;
        }

        static void Exit(float x, float y, PuzzleSpot needs = null)
        {
            Clear(x - 3.6f, x + 8, true);
            Deco(theme.door, x, y, 2.4f);
            var e = New<ExitZone>("Sortie", x, y + 2);
            e.size = new Vector2(1.8f, 5); e.needs = needs;
            Block("Mur de fin", x + 6.5f, y + 26, .9f, new Vector3(5, 42, 7), wall, true, .1f, 6.5f);
        }

        static void Entrance(float x, float y)
        {
            Clear(x - 8, x + 3.6f, true);
            Deco(theme.door, x, y, 2.4f);
            Block("Mur de debut", x - 7, y + 26, .9f, new Vector3(5, 42, 7), wall, true, .1f, 6.5f);
        }

        static void Target(float x, float y, UnityEngine.Events.UnityAction act)
        {
            var t = New<ArrowTarget>("Cible", x, y + 1.25f, .4f);
            UnityEventTools.AddPersistentListener(t.onHit, act);
        }

        /// <summary>Pont qui monte du vide quand la cible est touchée. Baissé, il est assez bas pour qu'on ne puisse pas y rester coincé.</summary>
        static void Bridge(float x0, float x1, float y, float targetX, float targetY)
        {
            var p = Platform((x0 + x1) / 2, y - 14, new Vector3(0, 14, 0), 2, x1 - x0 - .1f, true);
            p.name = "Pont";
            Target(targetX, targetY, p.Signal);
        }

        static void Mood(string ambient, string fog, string key, float intensity, float density)
        {
            info.ambient = Shape.Hex(ambient); info.fog = Shape.Hex(fog); info.keyLight = Shape.Hex(key);
            info.keyIntensity = intensity; info.fogDensity = density;
        }

        // ============================================================ le désert
        static Room Desert()
        {
            var r = Begin(0, "Le désert", -2, 50);
            r.outside = true;
            r.music = "musique_soleil"; r.scene = "desert";
            Mood("#8C98B8", "#FFE3B8", "#FFEBC2", 1.45f, .0030f);
            r.sky = Mat("Ciel");

            Block("Sable", 25, 0, 6, new Vector3(150, 6, 30), "Sable", true, .2f, 9);
            Block("Sable devant", 25, -.8f, -15, new Vector3(150, 4, 14), "Sable", false, .2f, 9);
            var far = Block("Grand desert", 40, -1.2f, 110, new Vector3(520, 4, 180), "Sable", false, .2f, 14);
            foreach (var (x, z, h) in new[] { (48f, 82f, 58f), (-26f, 150f, 40f), (128f, 170f, 46f) })
            {
                var py = Deco(Decor.Kind.Pyramid, x, -2, z, h);
                py.stone = Mat("Mur");
                py.gameObject.SetActive(false); py.gameObject.SetActive(true);
            }
            foreach (var (x, y, z, h) in new[] { (-14f, 40f, 170f, 5f), (6f, 31f, 200f, 4f), (92f, 44f, 190f, 6f), (120f, 33f, 210f, 4.5f), (-60f, 34f, 200f, 5f) })
                Deco(Decor.Kind.Cloud, x, y, z, h);
            foreach (var (x, z, h) in new[] { (-12f, 26f, 5f), (18f, 30f, 6f), (70f, 28f, 6f), (-40f, 50f, 11f), (105f, 48f, 12f), (4f, 60f, 9f) })
                Deco(Decor.Kind.Dune, x, -2, z, h, x * 7);
            foreach (var (x, z, h) in new[] { (-6f, 6f, 5.5f), (-3.4f, 8f, 4.4f), (12f, 9f, 6f), (22f, 7f, 5f), (30f, 11f, 6.6f) })
                Deco(Decor.Kind.Palm, x, 0, z, h, x * 31);

            Block("Bord gauche", -8, 9, 1, new Vector3(4, 12, 6), "Mur", true, .2f, 5);
            Coins(4, 8, 0, 3);
            Hint("sauter", 10, 0);
            Block("Bloc", 14.5f, 1.3f, .6f, new Vector3(3, 3, 4.5f), "Sol");
            Block("Bloc", 18.2f, 2.7f, .6f, new Vector3(3.2f, 4.5f, 4.5f), "Sol");
            Coins(14.5f, 18.2f, 1.9f, 3, .8f);
            Jar(24, 0, 0, true, 3);
            Jar(25.6f, 0, 0, true, 3);
            Hint("torche", 29, 0);
            Spider(35, 0, 2.4f);

            // l'entrée du temple
            foreach (float x in new[] { 36.2f, 59.8f }) { Deco(Decor.Kind.Obelisk, x, 0, 7f, 10); }
            foreach (float x in new[] { 43.6f, 52.4f }) { Deco(Decor.Kind.Cat, x, 0, 3.2f, 1, 180); }
            Block("Facade", 48, 11, 9, new Vector3(20, 14, 6), "Mur", false, .3f, 6);
            Block("Corniche", 48, 12.2f, 8.4f, new Vector3(21.5f, 1.4f, 7.4f), "PierreOr", false, .3f, 4);
            Block("Frise", 48, 11.1f, 5.9f, new Vector3(20.2f, .9f, .4f), "Frise", false, .06f, .9f);
            Fresco(42.5f, 1.8f, 5.6f, true); Fresco(53.5f, 1.8f, 5.6f, false);
            foreach (var t in Object.FindObjectsByType<StoneBlock>().Where(b => b.name == "Fresque" && b.transform.parent == room))
                t.transform.position += Vector3.forward * 1.5f;
            foreach (float x in new[] { 45.2f, 50.8f }) Light(x, 3.4f, 4.9f, 4);
            Deco(Decor.Kind.Door, 48, 0, 5.2f, 9);
            var e = New<ExitZone>("Entrer dans la pyramide", 48, 2);
            e.size = new Vector2(1.8f, 5);
            Block("Bord droit", 60, 9, 1, new Vector3(4, 12, 6), "Mur", true, .2f, 5);
            return End(r);
        }

        // ============================================================ salle 1 : le lasso
        static Room Room1()
        {
            var r = Begin(1, "La salle de Khépri", 2, 131);
            Mood("#6B5348", "#2A1812", "#FFDDB0", 1.0f, .010f);
            BackWall(-16, 148, x => x < 26 ? 0 : x < 60 ? 2 : 5.5f);
            Entrance(-1.5f, 0);
            Floor(-10, 16, 0);
            Jar(5, 0); Jar(6.4f, 0);
            Spider(12, 0, 2.4f);
            Coins(16.3f, 18.7f, .6f, 3, 1);
            Floor(19, 25, 1, false);
            Coins(25.4f, 27.6f, 1.6f, 3, 1);
            Floor(28, 34, 2, false);
            Spider(31.5f, 2, 1.6f);
            Floor(37, 58, 2);
            Checkpoint(39, 2);
            Spider(42.5f, 2, 2.2f, "#C2508E");
            Tablet(1, 47.5f, 2, Power.Hat);
            Jar(55, 2); Heart(56.6f, 2);
            Floor(60.5f, 64, 4, false); Coins(61.4f, 63, 4, 2);
            Floor(66.5f, 71, 5.5f, false);
            ThreadSpider(68.8f, 5.5f);
            Floor(73.5f, 85, 5.5f);
            Scorpion(79.5f, 5.5f, 2.6f);
            Platform(88.5f, 5.5f, new Vector3(5.5f, 0, 0), 2.8f);
            Coins(89, 94, 6, 4, .8f);
            Floor(97.5f, 114, 5.5f);
            Shrine(1, God.Khepri, 105, 5.5f, Power.Lasso);
            Hint("lasso", 111, 5.5f, Power.Lasso);
            Secret("khepri", 55, 2);
            LassoGap(114, 5.5f, 125, 6);
            Floor(125, 142, 6);
            Coins(128, 131, 6, 3);
            Exit(135, 6);
            return End(r);
        }

        // ============================================================ salle 2 : l'épée
        static Room Room2()
        {
            var r = Begin(2, "La salle d'Anubis", 2, 143);
            Mood("#5B5068", "#1B1526", "#E9DCFF", .95f, .010f);
            BackWall(-16, 160, x => x < 34 ? 0 : x < 71 ? 2 : x < 98 ? 7 : 9);
            Entrance(-1.5f, 0);
            Floor(-10, 11, 0);
            Spider(7, 0, 2.2f);
            LassoGap(11, 0, 22, 0);
            Floor(22, 31, 0);
            Scorpion(27, 0, 2.6f);
            LassoGap(31, 0, 41.5f, 2);
            Floor(41.5f, 68, 2);
            Checkpoint(43.5f, 2);
            ThreadSpider(47.5f, 2); ThreadSpider(51.5f, 2);
            Coins(46, 53, 2, 5);
            Scorpion(56.5f, 2, 2);
            Tablet(2, 61, 2, Power.Heart);
            Platform(71, 2, new Vector3(0, 5, 0), 2.8f, 5.8f);      // ascenseur collé aux deux bords : aucun trou où tomber
            Coins(71, 71, 6, 1);
            Floor(74, 84, 7);
            Jar(77, 7); Jar(78.4f, 7); Spider(80.5f, 7, 2);
            Floor(87, 90.5f, 8, false);
            Coins(84.6f, 86.6f, 7.8f, 2, .6f);
            Floor(93.5f, 97, 9, false); ThreadSpider(95.2f, 9, 3.6f);
            Floor(100, 124, 9);
            Shrine(2, God.Anubis, 107, 9, Power.Sword);
            Hint("epee", 113.5f, 9, Power.Sword);
            Skeleton(119, 9, 2.6f);
            Secret("anubis", 27, 0);
            LassoGap(124, 9, 135, 9);
            Floor(135, 154, 9);
            Skeleton(140.5f, 9, 2.4f);
            Exit(147, 9);
            return End(r);
        }

        // ============================================================ salle 3 : l'arc
        static Room Room3()
        {
            var r = Begin(3, "La salle de Thot", 2, 152);
            Mood("#4A6070", "#10202A", "#D6F2FF", .95f, .010f);
            BackWall(-16, 170, x => x < 58 ? .5f : x < 88 ? 2 : x < 99 ? 5 : 8);
            Entrance(-1.5f, 0);
            Floor(-10, 14, 0);
            Skeleton(9.5f, 0, 2.4f);
            Platform(17, 0, new Vector3(7, 0, 0), 3, 4);
            Coins(17.5f, 24, .6f, 5, .7f);
            Floor(27.5f, 38, 1);
            Scorpion(33, 1, 2.8f);
            LassoGap(38, 1, 48.5f, 1);
            Floor(48.5f, 55.5f, 1, false); Heart(52, 1);
            LassoGap(55.5f, 1, 66.5f, 2);
            Floor(66.5f, 86, 2);
            Checkpoint(68.5f, 2);
            Skeleton(73, 2, 2.4f);
            Tablet(3, 78.5f, 2, Power.Cape);
            Floor(88.5f, 92, 4, false); Coins(89.5f, 91, 4, 2);
            Floor(94.5f, 98, 6, false); ThreadSpider(96.2f, 6, 3.6f);
            Floor(100.5f, 133, 8);
            Scorpion(105.5f, 8, 2.5f); Jar(108.5f, 8);
            Shrine(3, God.Thot, 118, 8, Power.Bow);
            Hint("arc", 127, 8, Power.Bow);
            Secret("thot", 33, 1);
            Bridge(133, 143.5f, 8, 145, 8);
            Floor(143.5f, 163, 8);
            Spider(150.5f, 8, 1.8f, "#C2508E");
            Exit(156, 8);
            return End(r);
        }

        // ============================================================ salle 4 : les ailes
        static Room Room4()
        {
            var r = Begin(4, "La salle d'Horus", 2, 143);
            Mood("#70604A", "#2A1D0C", "#FFE6A8", 1.05f, .010f);
            BackWall(-16, 160, x => x < 38 ? 0 : x < 92 ? 1 : x < 134 ? 7 : 11.4f);
            Entrance(-1.5f, 0);
            Floor(-10, 31, 0);
            Skeleton(8.5f, 0, 2.4f);
            var gate = GateAt(23, 0);
            Target(20.4f, 0, gate.OpenUp);
            Scorpion(27, 0, 2.2f);
            LassoGap(31, 0, 41.5f, 1);
            Floor(41.5f, 51, 1);
            ThreadSpider(45, 1);
            Bridge(51, 61, 1, 62.6f, 1);
            Floor(61, 81, 1);
            Checkpoint(64, 1);
            Skeleton(67.5f, 1, 2.2f);
            Tablet(4, 73, 1, Power.Heart);
            Platform(84.2f, 1, new Vector3(5, 0, 0), 2.6f);
            Platform(94.9f, 1, new Vector3(0, 6, 0), 3, 4);
            Coins(85, 89, 1.6f, 4, .6f);
            Floor(97, 131, 7);
            Skeleton(101.5f, 7, 2.6f); Spider(106, 7, 1.8f);
            Shrine(4, God.Horus, 117, 7, Power.Wings);
            Hint("ailes", 124.5f, 7, Power.Wings);
            Secret("horus", 12.5f, 0);
            Coins(129, 132.6f, 10.6f, 4, 1.4f);
            Floor(131, 154, 11.9f);
            Exit(147, 11.9f);
            return End(r);
        }

        // ============================================================ salle 5 : le soleil
        static Room Room5()
        {
            var r = Begin(5, "La salle de Râ", 2, 140);
            r.music = "musique_soleil";
            Mood("#806048", "#3A1C0A", "#FFD98A", 1.2f, .009f);
            BackWall(-16, 160, x => x < 40 ? 0 : x < 80 ? 1 : x < 88 ? 5.5f : x < 96 ? 10 : 14);
            Entrance(-1.5f, 0);
            Floor(-10, 10, 0);
            Coins(11.5f, 16.5f, 1.8f, 5, 2);
            Floor(18, 28, 0);
            Skeleton(23.5f, 0, 2.6f);
            LassoGap(28, 0, 38.5f, 1);
            Floor(38.5f, 45, 1);
            Bridge(45, 55, 1, 56.8f, 1);
            Floor(55, 79, 1);
            Checkpoint(58, 1);
            Skeleton(62, 1, 2); Scorpion(66.5f, 1, 1.8f);
            Tablet(5, 71, 1, Power.Heart);
            Floor(81.5f, 86.5f, 5.5f, false); Coins(83, 85, 5.5f, 2);
            Floor(89, 94, 10, false); ThreadSpider(91.8f, 10, 3.6f);
            Floor(96.5f, 104.5f, 14, false); Heart(101, 14);
            Platform(107.5f, 14, new Vector3(5.5f, 0, 0), 2.7f);
            Coins(108, 113, 14.6f, 4, .7f);
            Secret("ra", 63.5f, 1, 8.4f, 25);
            Floor(116.5f, 150, 14);
            Tomb("sarcophage_ra", 121.4f, 14, 3.1f, 2);
            Jar(126.6f, 14, 0, true, 4);
            Deco(Decor.Kind.Obelisk, 145, 14, 3.4f, 6);
            Shrine(5, God.Ra, 134, 14, Power.Crown, true);
            Block("Mur de fin", 153, 40, .9f, new Vector3(5, 42, 7), wall, true, .1f, 6.5f);
            return End(r);
        }
    }
}
