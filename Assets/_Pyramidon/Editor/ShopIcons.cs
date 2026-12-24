using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Pyramidon.EditorTools
{
    /// <summary>Fabrique les images des chapeaux et des capes en photographiant leur modèle, sur fond transparent.</summary>
    public static class ShopIcons
    {
        const int Size = 512;
        const string Folder = "Assets/_Pyramidon/Resources/UI/";

        [MenuItem("Pyramidon/4. Photographier la boutique")]
        public static void Shoot()
        {
            var stage = new GameObject("Studio").transform;
            stage.position = new Vector3(0, -500, 0);
            var lamp = new GameObject("Lampe").AddComponent<Light>();
            lamp.transform.SetParent(stage, false);
            lamp.type = LightType.Directional; lamp.intensity = 1.5f; lamp.transform.rotation = Quaternion.Euler(42, 150, 0);
            var cam = new GameObject("Appareil photo").AddComponent<Camera>();
            cam.transform.SetParent(stage, false);
            cam.fieldOfView = 20; cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = .1f; cam.farClipPlane = 60;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            bool fog = RenderSettings.fog;
            var ambient = RenderSettings.ambientLight; var mode = RenderSettings.ambientMode;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.62f, .62f, .68f);
            int n = 0;
            foreach (var item in Wardrobe.Items.Where(i => i.icon.StartsWith("objet_") && i.place != Wardrobe.Place.Trail && i.place != Wardrobe.Place.Suit && i.place != Wardrobe.Place.Self))
            {
                var model = Wardrobe.Model(item.id, stage);
                var parts = model.GetComponentsInChildren<Renderer>();
                if (parts.Length == 0) { Debug.LogWarning("Rien à photographier : " + item.id); Object.DestroyImmediate(model.gameObject); continue; }
                var box = parts[0].bounds;
                foreach (var p in parts) box.Encapsulate(p.bounds);
                // les chapeaux se regardent de face, les capes de dos
                var side = item.place == Wardrobe.Place.Cape ? Quaternion.Euler(6, 18, 0) : Quaternion.Euler(12, 206, 0);
                cam.transform.rotation = side;
                cam.transform.position = box.center - side * Vector3.forward * (box.extents.magnitude * 5.9f + .2f);
                Save(cam, item.icon);
                Object.DestroyImmediate(model.gameObject);
                n++;
            }
            n += Portraits(stage, cam);
            Object.DestroyImmediate(stage.gameObject);
            RenderSettings.fog = fog; RenderSettings.ambientLight = ambient; RenderSettings.ambientMode = mode;
            AssetDatabase.Refresh();
            ProjectSetup.Textures();
            Debug.Log($"Pyramidon : {n} objets photographiés.");
        }

        /// <summary>Le héros en garçon, en fille, et dans chaque tenue.</summary>
        static int Portraits(Transform stage, Camera cam)
        {
            const string kay = "Assets/_Pyramidon/Art/KayKit/", mats = "Assets/_Pyramidon/Art/Materials/";
            var hero = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(kay + "Heros/Rogue.fbx"), stage);
            foreach (var t in hero.GetComponentsInChildren<MeshRenderer>(true)) t.gameObject.SetActive(false);
            AssetDatabase.LoadAllAssetsAtPath(kay + "Heros/Rogue.fbx").OfType<AnimationClip>().First(c => c.name == "Idle").SampleAnimation(hero, .2f);
            var body = new HeroBody(hero.transform, new[] { "Knight", "Mage", "Barbarian", "RogueHooded" }.Select(f => AssetDatabase.LoadAssetAtPath<GameObject>(kay + "Gardiens/" + f + ".fbx")).ToArray(),
                LevelBuilder.HeroPaints.Select(f => AssetDatabase.LoadAssetAtPath<Material>(mats + f + ".mat")).ToArray());
            var side = Quaternion.Euler(8, 204, 0);
            int n = 0;
            foreach (var item in Wardrobe.Items.Where(i => i.place == Wardrobe.Place.Suit || i.place == Wardrobe.Place.Self))
            {
                bool self = item.place == Wardrobe.Place.Self;
                body.Show(item.id == "fille", self ? null : item.id, false, false);
                cam.transform.rotation = side;
                cam.transform.position = hero.transform.position + Vector3.up * 1.35f - side * Vector3.forward * 9.4f;
                Save(cam, item.icon);
                n++;
            }
            return n;
        }

        /// <summary>Deux photos, fond noir et fond blanc : la différence donne la transparence.</summary>
        static void Save(Camera cam, string file)
        {
            Color[] dark = Take(cam, Color.black), light = Take(cam, Color.white);
            var o = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var px = new Color[dark.Length];
            for (int i = 0; i < px.Length; i++)
            {
                float a = 1 - Mathf.Clamp01(((light[i].r - dark[i].r) + (light[i].g - dark[i].g) + (light[i].b - dark[i].b)) / 3);
                px[i] = a < .01f ? Color.clear : new Color(dark[i].r / a, dark[i].g / a, dark[i].b / a, a);
            }
            o.SetPixels(px);
            // on recadre au plus près
            int x0 = Size, x1 = 0, y0 = Size, y1 = 0;
            for (int i = 0; i < px.Length; i++) if (px[i].a > .05f) { int x = i % Size, y = i / Size; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            int s = Mathf.Max(x1 - x0, y1 - y0) + 25, cx = (x0 + x1) / 2, cy = (y0 + y1) / 2;
            var crop = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float u = (cx + (x / 255f - .5f) * s) / Size, v = (cy + (y / 255f - .5f) * s) / Size;
                    crop.SetPixel(x, y, u < 0 || v < 0 || u > 1 || v > 1 ? Color.clear : o.GetPixelBilinear(u, v));
                }
            File.WriteAllBytes(Folder + file + ".png", crop.EncodeToPNG());
            Object.DestroyImmediate(o); Object.DestroyImmediate(crop);
        }

        static Color[] Take(Camera cam, Color back)
        {
            cam.backgroundColor = back;
            var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            cam.targetTexture = null; RenderTexture.active = null;
            var c = t.GetPixels();
            Object.DestroyImmediate(t); Object.DestroyImmediate(rt);
            return c;
        }
    }
}
