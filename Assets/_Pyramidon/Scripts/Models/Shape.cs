using System.Collections.Generic;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>Raccourcis pour assembler des modèles à partir des formes de MeshKit.</summary>
    public static class Shape
    {
        static readonly Dictionary<(Color, float, float, float), Material> cache = new Dictionary<(Color, float, float, float), Material>();
        static readonly Dictionary<Material, (Color, float, float, float)> plain = new Dictionary<Material, (Color, float, float, float)>();
        static Material litBase, glowBase;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll()
        {
            cache.Clear(); plain.Clear();
            litBase = glowBase = null;
        }

        public static Material Mat(Color c, float smooth = .3f, float metal = 0, float glow = 0)
        {
            var key = (c, smooth, metal, glow);
            if (cache.TryGetValue(key, out var m) && m) return m;
            if (!litBase) litBase = Resources.Load<Material>("Materiaux/Base");
            if (!glowBase) glowBase = Resources.Load<Material>("Materiaux/BaseLueur");
            m = new Material(glow > 0 ? glowBase : litBase) { hideFlags = HideFlags.DontSave };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (glow > 0) m.SetColor("_EmissionColor", c * glow);
            if (c.a >= 1) plain[m] = key;
            cache[key] = m;
            return m;
        }

        /// <summary>Vrai pour une matière d'une seule couleur, sans transparence.</summary>
        public static bool Plain(Material m, out Color color, out float smooth, out float metal, out float glow)
        {
            color = default; smooth = metal = glow = 0;
            if (!plain.TryGetValue(m, out var k)) return false;
            (color, smooth, metal, glow) = k;
            return true;
        }

        /// <summary>Dans l'éditeur, les formes ne sont pas enregistrées dans la scène : elles sont refaites à l'ouverture.</summary>
        static HideFlags Flags => Application.isPlaying ? HideFlags.None : HideFlags.DontSave;

        public static Transform Group(Transform parent, string name, Vector3 pos = default)
        {
            var g = new GameObject(name) { hideFlags = Flags };
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            return g.transform;
        }

        public static Transform Add(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Vector3 euler = default, string name = null)
        {
            var g = new GameObject(name ?? mesh.name) { hideFlags = Flags };
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(euler);
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g.transform;
        }

        public static Transform Ball(Transform p, Material m, Vector3 pos, Vector3 size, Vector3 euler = default) => Add(p, MeshKit.Sphere, m, pos, size, euler);
        public static Transform Ball(Transform p, Material m, Vector3 pos, float size) => Add(p, MeshKit.Sphere, m, pos, Vector3.one * size);

        /// <summary>Bâton arrondi entre deux points.</summary>
        public static Transform Rod(Transform p, Material m, Vector3 a, Vector3 b, float thick)
        {
            var t = Add(p, MeshKit.Stick, m, a, new Vector3(thick, Vector3.Distance(a, b), thick));
            t.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            return t;
        }

        /// <summary>De gros yeux ronds et gentils, tournés vers +Z.</summary>
        public static void Eyes(Transform p, Vector3 pos, float gap, float size, float lookIn = .1f)
        {
            Material white = Mat(Color.white, .8f, 0, .25f), black = Mat(new Color(.05f, .04f, .06f), .9f);
            for (int s = -1; s <= 1; s += 2)
            {
                var c = pos + Vector3.right * s * gap * .5f;
                Ball(p, white, c, new Vector3(size, size * 1.12f, size * .6f));
                var pupil = c + new Vector3(-s * size * lookIn, -size * .02f, size * .19f);
                Ball(p, black, pupil, new Vector3(size * .55f, size * .66f, size * .3f));
                Ball(p, white, pupil + new Vector3(size * .1f, size * .16f, size * .1f), size * .2f);
            }
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var g = t.GetChild(i).gameObject;
                if (Application.isPlaying) Object.Destroy(g); else Object.DestroyImmediate(g);
            }
        }

        public static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;
    }
}
