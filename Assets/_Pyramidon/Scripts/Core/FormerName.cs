#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>
    /// Le jeu s'est appelé « Pyramidiot » pendant sa première journée, et Windows range les parties au nom du jeu.
    /// Au premier lancement sous le nouveau nom, on reprend la partie et le carnet commencés sous l'ancien.
    /// L'ancienne partie n'est pas effacée.
    /// </summary>
    static class FormerName
    {
        const string Old = "Pyramidiot", Moved = "pyramidon.repris";

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegGetValueW(IntPtr root, string folder, string name, uint kinds, IntPtr kind, byte[] data, ref int size);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bring()
        {
            if (PlayerPrefs.HasKey(Moved)) return;
            try
            {
                if (!SaveData.Exists && Read("pyramidiot.partie_h4149159224") is string game) SaveData.Restore(game);
                string from = Path.Combine(Application.persistentDataPath, "..", "..", Old, Old, "carnet.csv");
                if (File.Exists(from) && !File.Exists(Progress.Path)) File.Copy(from, Progress.Path);
            }
            catch (Exception x) { Debug.LogWarning("Ancienne partie non reprise : " + x.Message); return; }
            PlayerPrefs.SetInt(Moved, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Unity écrit les textes en UTF-8, terminés par un zéro.</summary>
        static string Read(string name)
        {
            var user = new IntPtr(unchecked((int)0x80000001));      // HKEY_CURRENT_USER
            const uint binary = 8;
            int size = 0;
            if (RegGetValueW(user, $@"Software\{Old}\{Old}", name, binary, IntPtr.Zero, null, ref size) != 0 || size < 3) return null;
            var data = new byte[size];
            return RegGetValueW(user, $@"Software\{Old}\{Old}", name, binary, IntPtr.Zero, data, ref size) == 0 ? Encoding.UTF8.GetString(data, 0, size).TrimEnd('\0') : null;
        }
    }
}
#endif
