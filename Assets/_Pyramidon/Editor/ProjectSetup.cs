using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Pyramidon.EditorTools
{
    /// <summary>
    /// Prépare tout ce que le jeu utilise : textures, matériaux, animations, sons, rendu.
    /// Menu « Pyramidon > 1. Préparer le projet ». On peut le relancer sans risque.
    /// </summary>
    public static class ProjectSetup
    {
        public const string Root = "Assets/_Pyramidon/";
        const string Mats = Root + "Art/Materials/", ResMats = Root + "Resources/Materiaux/", Kay = Root + "Art/KayKit/", Tex = Root + "Art/Textures/", Anims = Root + "Art/Animations/";

        // Marque posée sur les fichiers déjà réglés, pour ne pas tout réimporter à chaque fois.
        const string Done = "pyramidiot 2";          // le premier nom du jeu : le changer obligerait à tout réimporter

        static bool Ready(AssetImporter i)
        {
            if (i.userData == Done) return true;
            i.userData = Done;
            return false;
        }

        [MenuItem("Pyramidon/1. Préparer le projet")]
        public static void Run()
        {
            foreach (var d in new[] { Mats, ResMats, Anims }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
            if (!Resources.Load("TMP Settings"))
                AssetDatabase.ImportPackage("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage", false);
            Textures(); Sounds(); Materials(); Models(); Controllers(); FriendsController(); Rendering(); Phone(); Player();
            AssetDatabase.SaveAssets();
            Debug.Log("Pyramidon : projet préparé.");
        }

        // ------------------------------------------------------------ textures et sons
        static IEnumerable<string> Files(string folder, string filter) =>
            AssetDatabase.FindAssets(filter, new[] { folder.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).Distinct();

        /// <summary>Règle les images et les textures nouvelles.</summary>
        internal static void Textures()
        {
            foreach (var p in Files(Root + "Resources/Dessins", "t:Texture2D").Concat(Files(Root + "Resources/UI", "t:Texture2D")))
            {
                var i = (TextureImporter)AssetImporter.GetAtPath(p);
                bool sliced = Path.GetFileName(p).StartsWith("rond");
                if (Ready(i)) continue;
                i.textureType = TextureImporterType.Sprite;
                i.spriteImportMode = SpriteImportMode.Single;
                i.mipmapEnabled = true;
                i.alphaIsTransparency = true;
                i.wrapMode = TextureWrapMode.Clamp;
                i.spriteBorder = sliced ? Vector4.one * 44 : Vector4.zero;
                var s = new TextureImporterSettings();
                i.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect;
                i.SetTextureSettings(s);
                i.SaveAndReimport();
            }
            foreach (var p in Files(Tex, "t:Texture2D"))
            {
                var i = (TextureImporter)AssetImporter.GetAtPath(p);
                if (Ready(i)) continue;
                bool normal = p.EndsWith("_n.png"), halo = p.EndsWith("halo.png"), sky = p.EndsWith("ciel.png");
                i.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                i.wrapMode = halo ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                i.alphaIsTransparency = halo;
                i.anisoLevel = 8;
                if (sky) { i.mipmapEnabled = false; i.textureCompression = TextureImporterCompression.Uncompressed; i.npotScale = TextureImporterNPOTScale.None; }
                i.SaveAndReimport();
            }
        }

        static void Sounds()
        {
            foreach (var p in Files(Root + "Resources", "t:AudioClip"))
            {
                var i = (AudioImporter)AssetImporter.GetAtPath(p);
                if (Ready(i)) continue;
                var s = i.defaultSampleSettings;
                bool music = p.Contains("musique"), voice = p.Contains("/Voix/");
                s.loadType = music ? AudioClipLoadType.Streaming : voice ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = music || voice ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
                s.quality = .72f;
                i.defaultSampleSettings = s;
                i.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------ matériaux
        static Material Mat(string path, string shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find(shader);
            return m;
        }

        static Texture2D T(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        static Material Lit(string path, Texture2D map, Texture2D normal, float smooth, float bump = 1)
        {
            var m = Mat(path, "Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap", map);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smooth);
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", bump);
            CoreUtils.SetKeyword(m, "_NORMALMAP", normal);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Glow(Material m, Color c, Texture2D map = null)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", c);
            m.SetTexture("_EmissionMap", map);
            EditorUtility.SetDirty(m);
        }

        static Material Particle(string path, bool additive)
        {
            var m = Mat(path, "Universal Render Pipeline/Particles/Unlit");
            m.SetTexture("_BaseMap", T(Tex + "halo.png"));
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", additive ? 2 : 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0);
            m.SetFloat("_Cull", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetColor("_BaseColor", additive ? new Color(1.6f, 1.6f, 1.6f, 1) : Color.white);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Materials()
        {
            Lit(ResMats + "Base.mat", null, null, .3f);
            Glow(Lit(ResMats + "BaseLueur.mat", null, null, .3f), Color.white);
            Particle(ResMats + "ParticuleLueur.mat", true);
            Particle(ResMats + "ParticulePoussiere.mat", false);
            Lit(Mats + "Mur.mat", T(Tex + "mur.png"), T(Tex + "mur_n.png"), .12f);
            // Chaque salle a sa couleur de murs, plus sombre que le chemin pour bien voir le héros.
            string[] tints = { "#C98F6A", "#8E7FB8", "#6FA3A8", "#C9A05E", "#C97B55" };
            for (int i = 0; i < tints.Length; i++)
            {
                ColorUtility.TryParseHtmlString(tints[i], out var tint);
                var wall = Lit(Mats + $"Mur_{i + 1}.mat", T(Tex + "mur.png"), T(Tex + "mur_n.png"), .1f, 1.3f);
                wall.SetColor("_BaseColor", tint);
            }
            // Pierres peintes : bleues pour ce qui bouge ou se tient au lasso, dorées pour les encadrements.
            foreach (var (n, c) in new[] { ("PierreBleue", "#5FB4C4"), ("PierreOr", "#F2BC55") })
            {
                ColorUtility.TryParseHtmlString(c, out var tint);
                Lit(Mats + n + ".mat", T(Tex + "sol.png"), T(Tex + "sol_n.png"), .35f).SetColor("_BaseColor", tint);
            }
            var frieze = Lit(Mats + "Frise.mat", T(Tex + "frise.png"), null, .3f);
            frieze.SetTextureScale("_BaseMap", new Vector2(.25f, 1));
            frieze.SetTextureOffset("_BaseMap", new Vector2(0, .5f));
            // --- le château : murs gris bleutés, une teinte par salle
            string[] greys = { "#FFFFFF", "#8E97B5", "#B79A86", "#C9B2B8", "#A8788C" };
            for (int i = 0; i < greys.Length; i++)
            {
                ColorUtility.TryParseHtmlString(greys[i], out var tint);
                Lit(Mats + (i == 0 ? "MurChateau.mat" : $"MurChateau_{i}.mat"), T(Tex + "mur_chateau.png"), T(Tex + "mur_chateau_n.png"), .1f, 1.2f).SetColor("_BaseColor", tint);
            }
            Lit(Mats + "SolChateau.mat", T(Tex + "sol_chateau.png"), T(Tex + "sol_chateau_n.png"), .2f);
            Lit(Mats + "Bois.mat", T(Tex + "bois.png"), T(Tex + "bois_n.png"), .2f);
            Lit(Mats + "Herbe.mat", T(Tex + "herbe.png"), T(Tex + "herbe_n.png"), .05f, .7f);
            var water = Lit(Mats + "Eau.mat", T(Tex + "eau.png"), T(Tex + "eau_n.png"), .55f);
            Glow(water, new Color(.05f, .16f, .22f));
            // sans l'éclat du soleil, qui donnait à l'eau l'air d'être du sable
            water.SetFloat("_SpecularHighlights", 0); water.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            var shields = Lit(Mats + "FriseChateau.mat", T(Tex + "bandeau.png"), null, .3f);
            shields.SetTextureScale("_BaseMap", new Vector2(.25f, 1));
            shields.SetTextureOffset("_BaseMap", new Vector2(0, .5f));
            foreach (var f in new[] { "a", "b" })
            {
                // une tapisserie entière par bloc : le motif est centré
                var tap = Lit(Mats + $"Tapisserie_{f}.mat", T(Tex + $"tapisserie_{f}.png"), null, .08f);
                tap.SetTextureOffset("_BaseMap", new Vector2(.5f, .5f));
            }
            foreach (var (n, file) in new[] { ("Chevalier", "Gardiens/knight_texture.png"), ("Mage", "Gardiens/mage_texture.png"), ("Barbare", "Gardiens/barbarian_texture.png"), ("Archer", "Gardiens/rogue_texture.png"), ("Donjon", "Donjon/dungeon_texture.png") })
                Lit(Mats + n + ".mat", T(Kay + file), null, .3f);
            var evening = Mat(Mats + "CielSoir.mat", "Skybox/Panoramic");
            evening.SetTexture("_MainTex", T(Tex + "ciel.png"));
            evening.SetFloat("_Exposure", .82f);
            evening.SetColor("_Tint", new Color(.66f, .40f, .44f, .5f));
            EditorUtility.SetDirty(evening);

            var night = Mat(Mats + "CielNuit.mat", "Skybox/Panoramic");
            night.SetTexture("_MainTex", T(Tex + "ciel.png"));
            night.SetFloat("_Exposure", .42f);
            night.SetColor("_Tint", new Color(.26f, .32f, .72f, .5f));
            EditorUtility.SetDirty(night);

            var sky = Mat(Mats + "Ciel.mat", "Skybox/Panoramic");
            sky.SetTexture("_MainTex", T(Tex + "ciel.png"));
            sky.SetFloat("_Exposure", 1);
            EditorUtility.SetDirty(sky);
            Lit(Mats + "Sol.mat", T(Tex + "sol.png"), T(Tex + "sol_n.png"), .2f);
            Lit(Mats + "Sable.mat", T(Tex + "sable.png"), T(Tex + "sable_n.png"), .05f, .7f);
            foreach (var f in new[] { "a", "b" })
                Glow(Lit(Mats + $"Fresque_{f}.mat", T(Tex + $"fresque_{f}.png"), T(Tex + $"fresque_{f}_n.png"), .25f), new Color(1, .55f, .2f) * .35f, T(Tex + $"fresque_{f}_e.png"));
            Lit(Mats + "Explorateur.mat", T(Kay + "Heros/explorateur_texture.png"), null, .25f);
            // les autres couleurs des tenues (fabriquées par Outils/tenues.py)
            foreach (var (n, file, shine) in new[] { ("Fille", "fille", .25f), ("Ninja", "ninja", .3f), ("Fee", "fee", .35f), ("ArmureOr", "or", .62f), ("ArmureDragon", "dragon", .5f) })
                Lit(Mats + n + ".mat", T(Kay + "Tenues/" + file + ".png"), null, shine);
            Lit(Mats + "Objets.mat", T(Kay + "Heros/rogue_texture.png"), null, .45f);
            Lit(Mats + "Squelette.mat", T(Kay + "Squelettes/skeleton_texture.png"), null, .3f);
            Lit(Mats + "Temple.mat", T(Kay + "Donjon/temple_texture.png"), null, .3f);
            var eyes = Lit(Mats + "YeuxSquelette.mat", null, null, .5f);
            eyes.SetColor("_BaseColor", new Color(.6f, 1, .75f));
            Glow(eyes, new Color(.35f, 1f, .6f) * 2.2f);
            var rope = Lit(Mats + "Corde.mat", null, null, .1f);
            rope.SetColor("_BaseColor", new Color(.80f, .56f, .28f));
        }

        // ------------------------------------------------------------ modèles
        static readonly string[] HeroClips = { "Idle", "Running_A", "Jump_Idle", "Hit_A", "Cheer", "1H_Melee_Attack_Chop", "1H_Melee_Attack_Slice_Diagonal", "1H_Ranged_Shoot", "Throw" };
        static readonly string[] BonesClips = { "Idle_Combat", "Walking_D_Skeletons", "Running_C", "Hit_A", "Taunt", "1H_Melee_Attack_Chop", "Death_C_Skeletons" };
        static readonly string[] FriendClips = { "Idle", "Interact", "Cheer", "Sit_Floor_Idle", "Sit_Floor_StandUp", "Spellcast_Raise", "2H_Melee_Idle" };
        static readonly HashSet<string> Loops = new HashSet<string> { "Sit_Floor_Idle", "2H_Melee_Idle", "Idle", "Running_A", "Jump_Idle", "Cheer", "Idle_Combat", "Walking_D_Skeletons", "Running_C" };

        static void Models()
        {
            Material M(string n) => AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat");
            Model(Kay + "Heros/Rogue.fbx", M("Explorateur"), HeroClips);
            Model(Kay + "Squelettes/Skeleton_Minion.fbx", M("Squelette"), BonesClips, M("YeuxSquelette"));
            foreach (var p in Files(Kay + "Donjon", "t:Model")) Model(p, M("Temple"), null);
            foreach (var p in Files(Kay + "Heros", "t:Model").Where(p => !p.EndsWith("Rogue.fbx"))) Model(p, M("Objets"), null);
            Model(Kay + "Squelettes/Skeleton_Blade.fbx", M("Squelette"), null);
            // les amis du château : mêmes os, donc les animations du chevalier servent à tous
            Model(Kay + "Gardiens/Knight.fbx", M("Chevalier"), FriendClips);
            Model(Kay + "Gardiens/Mage.fbx", M("Mage"), new string[0]);
            Model(Kay + "Gardiens/Barbarian.fbx", M("Barbare"), new string[0]);
            Model(Kay + "Gardiens/RogueHooded.fbx", M("Archer"), new string[0]);
            Model(Kay + "Gardiens/shield_badge_color.fbx", M("Chevalier"), null);
            Model(Kay + "Squelettes/Skeleton_Warrior.fbx", M("Squelette"), new string[0], M("YeuxSquelette"));
        }

        static void Model(string path, Material mat, string[] clips, Material glow = null)
        {
            var i = (ModelImporter)AssetImporter.GetAtPath(path);
            if (clips == null && !i.isReadable)                    // le décor est fusionné en cours de jeu sur téléphone (voir Lighten)
            {
                i.isReadable = true;
                if (i.userData == Done) { i.SaveAndReimport(); return; }
            }
            if (Ready(i)) return;
            foreach (var id in i.GetExternalObjectMap().Keys.ToList()) i.RemoveRemap(id);
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
                i.AddRemap(new AssetImporter.SourceAssetIdentifier(m), m.name == "Glow" && glow ? glow : mat);
            i.importCameras = i.importLights = false;
            if (clips == null)
            {
                i.importAnimation = false;
                i.animationType = ModelImporterAnimationType.None;
            }
            else
            {
                i.animationType = ModelImporterAnimationType.Generic;
                i.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                i.importAnimation = clips.Length > 0;
                var keep = i.defaultClipAnimations.Where(c => clips.Contains(c.name)).ToArray();
                foreach (var c in keep) c.loopTime = Loops.Contains(c.name);
                if (keep.Length > 0) i.clipAnimations = keep;
            }
            i.SaveAndReimport();
        }

        // ------------------------------------------------------------ animations
        static Dictionary<string, AnimationClip> Clips(string model) =>
            AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);

        static void Controllers()
        {
            var hero = Clips(Kay + "Heros/Rogue.fbx");
            var c = Fresh(Anims + "Heros.controller");
            c.AddParameter(new AnimatorControllerParameter { name = "vitesse", type = AnimatorControllerParameterType.Float, defaultFloat = 1 });
            var b = c.layers[0].stateMachine;
            foreach (var n in HeroClips)
            {
                var s = b.AddState(n);
                s.motion = hero[n];
                if (n == "Running_A") { s.speedParameter = "vitesse"; s.speedParameterActive = true; }
                if (n == "Idle") b.defaultState = s;
            }

            // Le haut du corps attaque pendant que les jambes courent.
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Kay + "Heros/Rogue.fbx");
            var maskPath = Anims + "HautDuCorps.mask";
            AssetDatabase.DeleteAsset(maskPath);
            var mask = new AvatarMask();
            mask.AddTransformPath(model.transform, true);
            for (int k = 0; k < mask.transformCount; k++) mask.SetTransformActive(k, mask.GetTransformPath(k).Contains("/chest"));
            AssetDatabase.CreateAsset(mask, maskPath);

            var machine = new AnimatorStateMachine { name = "Haut", hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(machine, c);
            var empty = machine.AddState("Vide");
            machine.defaultState = empty;
            foreach (var n in new[] { "1H_Melee_Attack_Chop", "1H_Melee_Attack_Slice_Diagonal", "1H_Ranged_Shoot", "Throw", "Hit_A" })
            {
                var s = machine.AddState(n);
                s.motion = hero[n];
                s.speed = n.Contains("Melee") ? 1.9f : 1.5f;
                var t = s.AddTransition(empty);
                t.hasExitTime = true; t.exitTime = .8f; t.duration = .15f;
            }
            c.AddLayer(new AnimatorControllerLayer { name = "Haut", defaultWeight = 1, avatarMask = mask, blendingMode = AnimatorLayerBlendingMode.Override, stateMachine = machine });

            var bones = Clips(Kay + "Squelettes/Skeleton_Minion.fbx");
            var k2 = Fresh(Anims + "Squelette.controller");
            foreach (var n in BonesClips)
            {
                var s = k2.layers[0].stateMachine.AddState(n);
                s.motion = bones[n];
                if (n == "Idle_Combat") k2.layers[0].stateMachine.defaultState = s;
            }
        }

        static void FriendsController()
        {
            var clips = Clips(Kay + "Gardiens/Knight.fbx");
            var c = Fresh(Anims + "Gardiens.controller");
            foreach (var n in FriendClips)
            {
                var s = c.layers[0].stateMachine.AddState(n);
                s.motion = clips[n];
                if (n == "Idle") c.layers[0].stateMachine.defaultState = s;
            }
        }

        static AnimatorController Fresh(string path)
        {
            AssetDatabase.DeleteAsset(path);
            return AnimatorController.CreateAnimatorControllerAtPath(path);
        }

        // ------------------------------------------------------------ rendu
        static T Effect<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (!p.TryGet<T>(out var e))
            {
                e = p.Add<T>(true);
                AssetDatabase.AddObjectToAsset(e, p);
            }
            e.SetAllOverridesTo(true);
            return e;
        }

        static void Rendering()
        {
            const string path = Root + "Art/Ambiance.asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!p) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path); }
            var bloom = Effect<Bloom>(p);
            bloom.threshold.value = .95f; bloom.intensity.value = .85f; bloom.scatter.value = .68f; bloom.tint.value = new Color(1, .93f, .82f);
            Effect<Tonemapping>(p).mode.value = TonemappingMode.Neutral;
            var v = Effect<Vignette>(p);
            v.intensity.value = .27f; v.smoothness.value = .55f; v.color.value = new Color(.12f, .05f, .02f);
            var c = Effect<ColorAdjustments>(p);
            c.postExposure.value = .22f; c.contrast.value = 9; c.saturation.value = 14;
            EditorUtility.SetDirty(p);

            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (rp)
            {
                rp.shadowDistance = 55;
                rp.msaaSampleCount = 4;
                rp.supportsHDR = true;
                EditorUtility.SetDirty(rp);
            }
        }

        /// <summary>Le téléphone a ses propres réglages d'image, plus légers que ceux du PC.</summary>
        static void Phone()
        {
            for (int k = 0; k < QualitySettings.names.Length; k++)
                if (QualitySettings.names[k] == "PC") QualitySettings.TryExcludePlatformAt("WebGL", k, out _);
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (!rp) return;
            rp.renderScale = 1;                                    // la page limite déjà la finesse de l'image
            rp.shadowDistance = 45;
            rp.maxAdditionalLightsCount = 6;
            EditorUtility.SetDirty(rp);
        }

        static void Player()
        {
            PlayerSettings.companyName = "Pyramidon";
            PlayerSettings.productName = "Pyramidon";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.backgroundColor = new Color(.13f, .08f, .05f);

            // Les lettres sont créées en cours de jeu : leurs shaders doivent être dans l'exécutable.
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            foreach (var n in new[] { "TextMeshPro/Mobile/Distance Field", "TextMeshPro/Distance Field" })
            {
                var s = Shader.Find(n);
                if (!s || Enumerable.Range(0, list.arraySize).Any(k => list.GetArrayElementAtIndex(k).objectReferenceValue == s)) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = s;
            }
            so.ApplyModifiedProperties();
        }
    }
}
