using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>Une partie : ce que l'enfant a gagné, acheté et réussi. Tout tient dans une seule ligne de PlayerPrefs.</summary>
    [Serializable]
    public class SaveData
    {
        const string Key = "pyramidon.partie";

        public int coins, hearts, boughtHearts;
        /// <summary>Niveau de chaque objet, rangé par numéro de Power (l'épée va jusqu'à 3).</summary>
        public int[] levels = new int[32];
        /// <summary>L'étape la plus loin atteinte dans la pyramide, puis dans le donjon.</summary>
        public int[] reached = new int[2];
        /// <summary>Énigmes réussies, coffres ouverts, monstres battus.</summary>
        public List<string> done = new List<string>();
        /// <summary>Phrases à ne dire qu'une fois.</summary>
        public List<string> said = new List<string>();
        /// <summary>« garcon », « fille », ou rien tant qu'on ne l'a pas demandé.</summary>
        public string avatar = "";
        /// <summary>Les étoiles déjà échangées contre des tenues.</summary>
        public int spentStars;
        public List<string> owned = new List<string>(), worn = new List<string>();

        public static bool Exists => PlayerPrefs.HasKey(Key);

        public static SaveData Load()
        {
            if (!Exists) return new SaveData();
            var d = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
            if (d.levels.Length < 32) Array.Resize(ref d.levels, 32);
            return d;
        }

        public void Write()
        {
            if (Controls.fake.HasValue) return;                 // le testeur automatique ne touche pas à la partie de l'enfant
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        /// <summary>Range telle quelle une partie venue d'ailleurs.</summary>
        public static void Restore(string game)
        {
            if (JsonUtility.FromJson<SaveData>(game) == null) return;
            PlayerPrefs.SetString(Key, game);
            PlayerPrefs.Save();
        }

        public static void Forget() { if (!Controls.fake.HasValue) PlayerPrefs.DeleteKey(Key); }
    }
}
