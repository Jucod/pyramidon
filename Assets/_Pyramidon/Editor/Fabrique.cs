using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Pyramidon.EditorTools
{
    /// <summary>Fabrique le jeu : pour Windows dans le dossier « Jeu », pour le téléphone dans « JeuWeb », à côté du projet.</summary>
    public static class Fabrique
    {
        const string Waiting = "Pyramidon.Fabrique";
        static string Beside(string folder) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", folder));

        [MenuItem("Pyramidon/3. Fabriquer le jeu Windows")]
        public static void Build() => Make(BuildTarget.StandaloneWindows64, Path.Combine(Beside("Jeu"), "Pyramidon.exe"));

        /// <summary>Un site à ouvrir dans le navigateur du téléphone. Bien plus long à fabriquer que la version Windows.</summary>
        [MenuItem("Pyramidon/5. Fabriquer la version téléphone")]
        public static void Web() => Make(BuildTarget.WebGL, Beside("JeuWeb"));

        /// <summary>Une application Android à installer (demande le module Android de Unity).</summary>
        [MenuItem("Pyramidon/6. Fabriquer l'application Android")]
        public static void Android() => Make(BuildTarget.Android, Beside("JeuAndroid/Pyramidon.apk"));

        /// <summary>Pareil, avec la sonde pour comprendre l'image (voir WebProbe).</summary>
        public static void WebTest(string folder) => Make(BuildTarget.WebGL, folder, BuildOptions.Development);

        /// <summary>
        /// Unity choisit les shaders d'après la plateforme active, pas d'après celle qu'on fabrique :
        /// sans ce changement, le téléphone reçoit ceux du PC et n'affiche aucun décor.
        /// </summary>
        static void Make(BuildTarget target, string path, BuildOptions options = BuildOptions.None)
        {
            if (EditorUserBuildSettings.activeBuildTarget != target)
            {
                SessionState.SetString(Waiting, $"{(int)target}|{(int)options}|{path}");
                EditorUserBuildSettings.SwitchActiveBuildTargetAsync(BuildPipeline.GetBuildTargetGroup(target), target);
                return;                                          // la suite se fait après la recompilation, dans Resume
            }
            if (target == BuildTarget.WebGL) ForPhones();
            if (target == BuildTarget.Android) ForAndroid();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = target,
                // sans cette ligne, Unity revient aux images pour PC, que le téléphone doit toutes déballer au démarrage
                subtarget = target == BuildTarget.WebGL ? (int)WebGLTextureSubtarget.ASTC : 0,
                options = options
            });
            var s2 = report.summary;
            Debug.Log($"Pyramidon : fabrication {s2.result}, {s2.totalSize / 1048576} Mo, {s2.totalErrors} erreurs, {s2.totalTime.TotalSeconds:0} s.");
        }

        [InitializeOnLoadMethod]
        static void Listen() => EditorApplication.delayCall += Resume;

        /// <summary>Reprend une fabrication mise en attente par le changement de plateforme.</summary>
        public static void Resume()
        {
            var order = SessionState.GetString(Waiting, "").Split('|');
            if (order.Length < 3 || EditorApplication.isCompiling || (int)EditorUserBuildSettings.activeBuildTarget != int.Parse(order[0])) return;
            SessionState.EraseString(Waiting);
            Make((BuildTarget)int.Parse(order[0]), order[2], (BuildOptions)int.Parse(order[1]));
        }

        static void ForPhones()
        {
            var web = NamedBuildTarget.WebGL;
            PlayerSettings.WebGL.template = "PROJECT:Pyramidon";
            PlayerSettings.SetIl2CppCodeGeneration(web, Il2CppCodeGeneration.OptimizeSize);      // plus léger, et bien plus rapide à fabriquer
            PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.High);
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;                // telephone.py l'annonce, le téléphone déplie tout seul
            PlayerSettings.WebGL.decompressionFallback = false;
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;            // le format d'images que lisent les puces de téléphone
        }

        static void ForAndroid()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, "com.jucod.pyramidon");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;               // tous les téléphones récents
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.High);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            EditorUserBuildSettings.buildAppBundle = false;
        }

        /// <summary>Les outils de l'éditeur (assistant, réseaux de neurones, scripts visuels) n'ont rien à faire dans les versions téléphone.</summary>
        class LeaveToolsOut : IFilterBuildAssemblies
        {
            static readonly string[] Tools = { "Unity.AI.", "Unity.InferenceEngine", "Unity.VisualScripting", "Unity.AppUI", "MCPForUnity", "Unity.Pipeline" };
            public int callbackOrder => 0;
            public string[] OnFilterAssemblies(BuildOptions options, string[] assemblies) =>
                EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL && EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android ? assemblies
                    : assemblies.Where(a => !Tools.Any(t => Path.GetFileName(a).StartsWith(t))).ToArray();
        }
    }
}
