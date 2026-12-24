using System.Collections;
using System.Linq;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>
    /// Ce qu'on peut gagner en faisant des exercices. L'épée, l'arc et les ailes se gagnent plusieurs fois :
    /// chaque fois, ils deviennent plus forts. Les chapeaux et les capes vont dans l'armoire (voir Wardrobe).
    /// Les numéros sont enregistrés dans la sauvegarde : on ajoute toujours à la fin.
    /// </summary>
    public enum Power { None, Lasso, Sword, Bow, Wings, Hat, Cape, Crown, Heart, Shield, Helmet, RedCape, KingCrown, Viking, Wizard, Feather }

    /// <summary>
    /// Chef d'orchestre : le village, les salles, l'équipement, les dialogues, la sauvegarde.
    /// Tout le reste passe par Game.I.
    /// </summary>
    [DefaultExecutionOrder(-100)]                              // le jeu se réveille avant les salles
    public class Game : MonoBehaviour
    {
        public static Game I { get; private set; }

        public Hero hero;
        public CatGuide cat;
        public CameraRig cam;
        public Light sun;
        [Tooltip("Les modèles des salles : le village, puis la pyramide, puis le donjon. On joue toujours dans une copie.")]
        public Room[] rooms;

        [HideInInspector] public AudioHub sound;
        [HideInInspector] public HudUI hud;
        [HideInInspector] public BubbleUI bubble;
        [HideInInspector] public PuzzleUI puzzle;
        [HideInInspector] public RewardUI reward;
        [HideInInspector] public ScreenUI screen;
        [HideInInspector] public ShopUI shop;
        [HideInInspector] public MapUI map;
        [HideInInspector] public TouchUI touch;
        [HideInInspector] public BoardUI board;
        [HideInInspector] public RecordUI records;

        public SaveData Data { get; private set; }
        public Room Room { get; private set; }
        /// <summary>Numéro de la salle dans la liste « rooms ».</summary>
        public int Index { get; private set; } = -1;
        public World World => Room ? Room.world : World.Village;
        public bool InVillage => World == World.Village;
        /// <summary>On marche dans toutes les directions, vu d'en haut : au village et dans le labyrinthe.</summary>
        public bool FreeWalk => InVillage || Room.free;
        public bool Playing { get; private set; }
        public bool Frozen => freeze > 0 || !Playing;
        /// <summary>Un écran est ouvert par-dessus le jeu.</summary>
        public bool Modal => shop.Open || map.Open || screen.Asking || records.Open;

        int freeze;
        Coroutine quick;
        bool leaving;
        /// <summary>On est en train de changer de salle.</summary>
        public bool Leaving => leaving;
        const int BaseHearts = 4;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => I = null;

        void Awake()
        {
            I = this;
            foreach (var r in rooms) r.gameObject.SetActive(false);      // avant qu'elles ne se construisent : une seule salle existe à la fois
            Data = SaveData.Load();
            Application.targetFrameRate = 60;
            sound = gameObject.AddComponent<AudioHub>();
            gameObject.AddComponent<UiRoot>().Build(this);
        }

        void Start()
        {
            OpenRoom(0, Room0Spawn);
            cam.Focus(rooms[0].titleView, rooms[0].titleDistance);
            cam.Snap();
            cat.Snap();
            sound.Music(Room.music);
            screen.ShowTitle();
        }

        Vector3 Room0Spawn => rooms[0].spawn;

        void Update()
        {
            Controls.Read();
            if (Controls.Pause && Playing && !Modal && !MiniGame.Active) screen.TogglePause();
        }

        // ------------------------------------------------------------ les salles
        /// <summary>Numéro de la première salle d'un monde dans la liste « rooms ».</summary>
        public int First(World w) => System.Array.FindIndex(rooms, r => r.world == w);
        /// <summary>Nombre d'étapes d'un monde, arrivée comprise.</summary>
        public int Steps(World w) => rooms.Count(r => r.world == w);
        public int Reached(World w) => Data.reached[(int)w];
        public bool Finished(World w) => Done(w == World.Castle ? "fin_chateau" : "fin_pyramide");

        // ------------------------------------------------------------ l'équipement
        public int Level(Power p) => p == Power.Heart ? Data.hearts : Data.levels[(int)p];
        public bool Has(Power p) => Level(p) > 0;
        public static int MaxLevel(Power p) => p == Power.Sword ? 3 : p == Power.Bow || p == Power.Wings ? 2 : 1;

        public void Gain(Power p)
        {
            var clothes = Wardrobe.For(p);
            if (p == Power.Heart) Data.hearts++;
            else Data.levels[(int)p] = Mathf.Min(MaxLevel(p), Data.levels[(int)p] + 1);
            if (clothes != null) Wardrobe.Own(clothes);
            if (p == Power.Heart) RefreshHearts();
            hero.visual.Refresh();
            hud.Refresh();
        }

        public int Coins => Data.coins;

        public void AddCoins(int n)
        {
            Data.coins += n;
            sound.Play("piece", .7f, .1f);
            hud.Refresh();
        }

        /// <summary>Une étoile par classe réussie au village et par gardien des aventures, moins celles déjà échangées contre des tenues.</summary>
        public int Stars => Mathf.Max(0, Count("etoile_") + Count("dieu") - Data.spentStars);
        public void SpendStars(int n) { Data.spentStars += n; SaveProgress(); hud.Refresh(); }

        public void Spend(int n) { Data.coins = Mathf.Max(0, Data.coins - n); SaveProgress(); hud.Refresh(); }
        public void RefreshHearts() => hero.SetMaxHearts(BaseHearts + Data.hearts + Data.boughtHearts);

        // ------------------------------------------------------------ la mémoire de la partie
        public int Count(string start) => Data.done.Count(d => d.StartsWith(start));
        public bool Done(string id) => !string.IsNullOrEmpty(id) && Data.done.Contains(id);
        public void Mark(string id) { if (!string.IsNullOrEmpty(id) && !Done(id)) { Data.done.Add(id); SaveProgress(); } }
        /// <summary>Vrai la première fois seulement.</summary>
        public bool FirstTime(string key) { if (Data.said.Contains(key)) return false; Data.said.Add(key); return true; }
        public void SaveProgress() => Data.Write();
        void OnApplicationQuit() { if (Playing) SaveProgress(); }
        void OnApplicationPause(bool away) { if (away && Playing) SaveProgress(); }

        public void Sound(string name, float volume = 1) => sound.Play(name, volume);
        public void Freeze(bool on) => freeze = Mathf.Max(0, freeze + (on ? 1 : -1));

        // ------------------------------------------------------------ aller d'une salle à l'autre
        /// <summary>Depuis le titre : continue la partie, ou en commence une nouvelle.</summary>
        public void Play(bool fresh)
        {
            if (leaving) return;                               // deux appuis rapides ne lancent qu'une partie
            if (fresh) { SaveData.Forget(); Data = new SaveData(); }
            StartCoroutine(Travel(0));
        }

        /// <summary>Une porte du village : on choisit une étape déjà atteinte, ou on entre pour la première fois.</summary>
        public IEnumerator EnterWorld(World w)
        {
            Freeze(true);
            int step = 0;
            if (Reached(w) > 0) { yield return map.Choose(w, Reached(w), Reached(w)); step = map.Picked; }
            Freeze(false);
            if (step >= 0) StartCoroutine(Travel(First(w) + step));
        }

        /// <summary>La sortie d'une salle : la carte montre où l'on est, et l'on continue ou l'on rentre au village.</summary>
        public void NextRoom()
        {
            if (!leaving && Index + 1 < rooms.Length && rooms[Index + 1].world == World) StartCoroutine(Onward());
        }

        IEnumerator Onward()
        {
            var w = World;
            int step = Index - First(w) + 1;
            Freeze(true);
            StopQuickLine();
            Data.reached[(int)w] = Mathf.Max(Data.reached[(int)w], step);
            SaveProgress();
            Sound("porte");
            hero.visual.Pose("Cheer", 1.2f);
            yield return map.Choose(w, step - 1, step);
            Freeze(false);
            yield return Travel(map.Picked < 0 ? 0 : First(w) + map.Picked);
        }

        public void ToVillage() { if (!leaving) StartCoroutine(Travel(0)); }

        /// <summary>Va directement dans une salle, avec l'équipement qu'on y aurait (essais).</summary>
        public void JumpTo(int index)
        {
            Data = new SaveData { avatar = "garcon" };
            if (index > 0)
            {
                Gain(Power.Sword); Data.done.Add("arthur");
                for (int i = First(rooms[index].world); i < index; i++)
                    foreach (var s in rooms[i].GetComponentsInChildren<PuzzleSpot>(true)) { Gain(s.reward); Data.done.Add(s.id); }
                Data.reached[(int)rooms[index].world] = index - First(rooms[index].world);
            }
            StartCoroutine(Travel(index));
        }

        IEnumerator Travel(int index)
        {
            leaving = true;
            var from = Index;
            StopQuickLine();
            if (Playing) Sound("porte");
            yield return screen.Fade(1, .45f);
            Playing = false; freeze = 0;
            screen.HideTitle();
            var arrival = rooms[index].spawn;
            if (index == 0 && from > 0) arrival = rooms[from].world == World.Castle ? rooms[0].fromCastle : rooms[0].fromPyramid;
            OpenRoom(index, arrival);
            sound.Music(Room.music);
            RefreshHearts();
            hero.visual.Refresh();
            hud.Show(true);
            cam.Release();
            yield return null;
            yield return null;                                 // laisse les blocs et les collisions se poser
            hero.Teleport(arrival);
            cat.Snap();
            cam.Snap();
            Playing = true; leaving = false;
            SaveProgress();
            hud.Announce(Room.title);
            yield return screen.Fade(0, .6f);
            if (InVillage && Data.avatar == "") yield return shop.Meet();
            // une petite scène la première fois, ou une phrase en passant dans les aventures
            if (!string.IsNullOrEmpty(Room.scene)) { if (Room.adventure) QuickLine(Room.scene); else if (FirstTime("salle_" + Room.scene)) yield return PlayScene(Room.scene); }
        }

        void OpenRoom(int index, Vector3 at)
        {
            if (Room) Destroy(Room.gameObject);
            if (Room) Room.gameObject.SetActive(false);
            Index = index;
            Room = Instantiate(rooms[index]);
            Room.name = rooms[index].name;
            Room.gameObject.SetActive(true);
            Room.Enter(sun, cam.GetComponent<Camera>());
            hero.Teleport(at);
            if (Lighten.On) StartCoroutine(MergeSoon(Room));
        }

        static IEnumerator MergeSoon(Room room)
        {
            yield return null;                                 // le décor vient de se construire
            if (room) Lighten.Merge(room);
        }

        // ------------------------------------------------------------ dialogues
        Vector3 MouthOf(string who)
        {
            if (who == "bastet") return cat.transform.position + Vector3.up * (FreeWalk ? 3.1f : 1.1f);      // vu d'en haut, au-dessus de la tête du héros
            var someone = Room.GetComponentsInChildren<Speaker>().FirstOrDefault(g => g.Id == who);
            if (someone) return someone.Mouth + Vector3.up * 1.1f;
            var boss = Room.GetComponentsInChildren<Boss>().FirstOrDefault(b => b.id == who);
            return boss ? boss.Mouth + Vector3.up * 1.1f : hero.Chest;
        }

        public IEnumerator PlayScene(string key)
        {
            StopQuickLine();
            Freeze(true);
            foreach (var line in PuzzleBank.SceneLines(key))
                yield return bubble.Say(line, MouthOf(line.qui), true);
            Freeze(false);
        }

        /// <summary>Une petite phrase qui n'arrête pas le jeu.</summary>
        public void QuickLine(string key)
        {
            StopQuickLine();
            var lines = PuzzleBank.SceneLines(key);
            if (lines.Length > 0) quick = StartCoroutine(Quick(lines[0]));
        }

        void StopQuickLine()
        {
            if (quick == null) return;
            StopCoroutine(quick);
            quick = null;
            bubble.Hide();
        }

        IEnumerator Quick(Line line)
        {
            yield return bubble.Say(line, MouthOf(line.qui), false);
            quick = null;
        }

        void LateUpdate()
        {
            if (bubble.Speaker != null) bubble.Follow(MouthOf(bubble.Speaker));
        }

        // ------------------------------------------------------------ la grande fête
        public IEnumerator Finale()
        {
            bool castle = World == World.Castle;
            sound.Music(castle ? "musique_troubadour" : "musique_soleil");
            var spot = hero.transform.position;
            cam.Focus(spot + new Vector3(0, 4.2f, 0), 26);
            var rain = Fx.GoldRain(spot + Vector3.up * 13, 26, 90);
            hero.visual.FaceCamera();
            hero.visual.Pose("Cheer", 60);
            for (int i = 0; i < 6; i++)
            {
                var p = spot + new Vector3(Random.Range(-9f, 9f), Random.Range(4f, 9f), 1);
                Fx.Burst(p, Color.HSVToRGB(Random.value, .6f, 1), 45, 9, .6f, 1.5f, .4f);
                Sound("cible", .6f);
                yield return new WaitForSeconds(.45f);
            }
            yield return PlayScene(castle ? "fin_chateau" : "fin");
            // au donjon, on recule un peu : le dragon doit rester visible sous la carte
            if (castle) cam.Focus(spot + new Vector3(0, 4.9f, 0), 20); else cam.Focus(spot + new Vector3(0, 3.1f, 0), 14);
            Mark(castle ? "fin_chateau" : "fin_pyramide");
            yield return screen.TheEnd(World);
            if (rain) Destroy(rain.gameObject);
            Freeze(false);
            ToVillage();
        }

        public void BackToTitle()
        {
            if (Playing) SaveProgress();
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }
    }
}
