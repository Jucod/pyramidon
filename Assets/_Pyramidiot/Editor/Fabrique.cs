using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Pyramidiot.EditorTools
{
    /// <summary>Fabrique le jeu : pour Windows dans le dossier « Jeu », pour le téléphone dans « JeuWeb », à côté du projet.</summary>
    public static class Fabrique
    {
        static string Beside(string folder) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", folder));

        [MenuItem("Pyramidiot/3. Fabriquer le jeu Windows")]
        public static void Build() => Make(BuildTarget.StandaloneWindows64, Path.Combine(Beside("Jeu"), "Pyramidiot.exe"));

        /// <summary>Un site à ouvrir dans le navigateur du téléphone. Bien plus long à fabriquer que la version Windows.</summary>
        [MenuItem("Pyramidiot/5. Fabriquer la version pour navigateur")]
        public static void Web() => Make(BuildTarget.WebGL, Beside("JeuWeb"));

        /// <summary>Pareil, avec la sonde pour comprendre l'image (voir WebProbe).</summary>
        public static void WebTest(string folder) => Make(BuildTarget.WebGL, folder, BuildOptions.Development);

        static void Make(BuildTarget target, string path, BuildOptions options = BuildOptions.None)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = target,
                options = options
            });
            var s2 = report.summary;
            Debug.Log($"Pyramidiot : fabrication {s2.result}, {s2.totalSize / 1048576} Mo, {s2.totalErrors} erreurs, {s2.totalTime.TotalSeconds:0} s.");
        }
    }
}
