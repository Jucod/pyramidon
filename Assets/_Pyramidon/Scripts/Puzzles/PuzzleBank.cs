using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Pyramidon
{
    [Serializable] public class Exercise
    {
        public string id, genre, consigne, voix, visuel, texte, indice;
        public int salle, nombre, nombre2, bonne;
        public string[] objets, choix;
    }

    [Serializable] public class Line { public string qui, texte, voix; }
    [Serializable] public class Scene { public string cle; public Line[] lignes; }

    /// <summary>
    /// Énigmes et dialogues, lus dans Resources/Enigmes/enigmes.json.
    /// Ce fichier est fabriqué par Outils/enigmes.py : c'est là qu'on ajoute des exercices.
    /// </summary>
    public static class PuzzleBank
    {
        [Serializable] class File { public Exercise[] exercices; public Scene[] scenes; public string[] bravos, essais; }

        static File file;
        static readonly HashSet<string> seen = new HashSet<string>();
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() { file = null; seen.Clear(); sprites.Clear(); }

        static File Data => file ?? (file = JsonUtility.FromJson<File>(Resources.Load<TextAsset>("Enigmes/enigmes").text.Replace(" !", "\u00a0!").Replace(" ?", "\u00a0?")));

        public static Exercise[] All => Data.exercices;
        public static string[] Bravos => Data.bravos;
        public static string[] Retries => Data.essais;
        /// <summary>Les phrases d'une scène. Celles qui parlent des touches ont une seconde version pour les doigts.</summary>
        public static Line[] SceneLines(string key) =>
            ((Controls.Fingers ? Data.scenes.FirstOrDefault(s => s.cle == key + "_doigts") : null) ?? Data.scenes.FirstOrDefault(s => s.cle == key))?.lignes ?? Array.Empty<Line>();

        /// <summary>
        /// Choisit des exercices de la salle, en variant maths, logique et lecture,
        /// et en évitant ceux déjà vus dans la partie.
        /// </summary>
        public static List<Exercise> Pick(int room, int count)
        {
            var result = new List<Exercise>();
            var genres = new[] { "maths", "lecture", "logique" }.OrderBy(_ => UnityEngine.Random.value).ToList();
            for (int i = 0; i < count; i++)
            {
                string g = genres[i % genres.Count];
                var pool = All.Where(e => e.salle == room && e.genre == g && !result.Contains(e)).ToList();
                var fresh = pool.Where(e => !seen.Contains(e.id)).ToList();
                var from = fresh.Count > 0 ? fresh : pool;
                var e2 = from[UnityEngine.Random.Range(0, from.Count)];
                seen.Add(e2.id);
                result.Add(e2);
            }
            return result;
        }

        /// <summary>
        /// Des exercices pour la classe du village : une matière (ou un peu de tout), au niveau des salles déjà atteintes.
        /// La moitié vient de la salle la plus avancée, le reste révise.
        /// </summary>
        public static List<Exercise> Lesson(string genre, int count)
        {
            var g = Game.I;
            var known = new List<int>();
            foreach (var w in new[] { World.Pyramid, World.Castle })
                for (int i = 0; i <= g.Reached(w); i++)
                {
                    int n = g.rooms[g.First(w) + i].number;
                    if (n > 0) known.Add(n + (w == World.Castle ? 10 : 0));
                }
            if (known.Count == 0) known.Add(1);
            int Hard(int room) => room > 10 ? room - 10 : room;
            int top = known.Max(Hard);
            var genres = genre == "" ? new[] { "maths", "lecture", "logique" }.OrderBy(_ => UnityEngine.Random.value).ToArray() : new[] { genre };
            var result = new List<Exercise>();
            for (int i = 0; i < count; i++)
            {
                string want = genres[i % genres.Length];
                var from = All.Where(e => e.genre == want && known.Contains(e.salle) && !result.Contains(e) && (i % 2 == 0 || Hard(e.salle) == top)).ToList();
                if (from.Count == 0) from = All.Where(e => e.genre == want && known.Contains(e.salle) && !result.Contains(e)).ToList();
                var fresh = from.Where(e => !seen.Contains(e.id)).ToList();
                if (fresh.Count > 0) from = fresh;
                var pick = from[UnityEngine.Random.Range(0, from.Count)];
                seen.Add(pick.id); result.Add(pick);
            }
            return result.OrderBy(e => Hard(e.salle)).ToList();
        }

        public static Sprite Picture(string name)
        {
            if (sprites.TryGetValue(name, out var s)) return s;
            s = Resources.Load<Sprite>("Dessins/" + name);
            if (!s) Debug.LogWarning("Dessin introuvable : " + name);
            return sprites[name] = s;
        }
    }
}
