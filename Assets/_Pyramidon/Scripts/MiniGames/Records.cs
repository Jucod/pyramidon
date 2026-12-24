using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>
    /// Les meilleurs scores des petits jeux. Rangés à part de la partie : « Nouvelle partie » ne les efface pas,
    /// et toute la famille peut jouer sur le même tableau, chacun avec son image.
    /// </summary>
    public static class Records
    {
        [Serializable] public class Score { public string game, who; public int points; }
        [Serializable] class Table { public List<Score> scores = new List<Score>(); public string last = "lapin"; }

        const string Key = "pyramidon.records";
        public const int Rows = 5;
        /// <summary>Les images entre lesquelles chacun choisit la sienne.</summary>
        public static readonly string[] Faces = { "lapin", "renard", "dragon", "grenouille", "singe", "hibou", "robot" };

        static Table table;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => table = null;

        static Table All => table ?? (table = JsonUtility.FromJson<Table>(PlayerPrefs.GetString(Key, "{}")) ?? new Table());

        /// <summary>L'image choisie la dernière fois.</summary>
        public static string Last => All.last;
        public static List<Score> Of(string game) => All.scores.Where(s => s.game == game).OrderByDescending(s => s.points).Take(Rows).ToList();
        public static int Best(string game) => Of(game).Select(s => s.points).FirstOrDefault();

        /// <summary>Range un score. Renvoie sa ligne s'il entre au tableau, sinon null.</summary>
        public static Score Add(string game, int points)
        {
            if (points <= 0) return null;
            var s = new Score { game = game, points = points, who = All.last };
            All.scores.Add(s);
            var kept = Of(game);
            All.scores.RemoveAll(o => o.game == game && !kept.Contains(o));
            Write();
            return kept.Contains(s) ? s : null;
        }

        public static void Sign(Score s, string who) { s.who = All.last = who; Write(); }

        static void Write()
        {
            if (Controls.fake.HasValue) return;                 // le testeur automatique n'entre pas au tableau
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(All));
            PlayerPrefs.Save();
        }
    }
}
