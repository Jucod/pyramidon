using System.Collections.Generic;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>
    /// Petites formes 3D fabriquées par le code : blocs aux bords arrondis, boules, cônes, colonnes.
    /// Elles servent au décor, aux bestioles, au chat et aux statues des dieux.
    /// </summary>
    public static class MeshKit
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => cache.Clear();

        static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (cache.TryGetValue(key, out var m) && m) return m;
            m = make();
            m.name = key;
            m.hideFlags = HideFlags.DontSave;
            cache[key] = m;
            return m;
        }

        public static Mesh Sphere => Cached("Sphere", () =>
        {
            int rings = Lighten.Sides(16);
            var p = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float a = -Mathf.PI / 2 + Mathf.PI * i / rings;
                p[i] = new Vector2(Mathf.Cos(a) * .5f, Mathf.Sin(a) * .5f);
            }
            p[0].x = p[rings].x = 0;
            return Lathe(p, 24, true);
        });

        public static Mesh Cone => Cached("Cone", () => Lathe(new[]
        {
            new Vector2(0, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.47f, .08f), new Vector2(.05f, .96f), new Vector2(0, 1)
        }, 20, false));

        public static Mesh Cylinder => Cached("Cylinder", () => Lathe(new[]
        {
            new Vector2(0, 0), new Vector2(.45f, 0), new Vector2(.5f, .05f), new Vector2(.5f, .95f), new Vector2(.45f, 1), new Vector2(0, 1)
        }, 24, false));

        /// <summary>Bâton arrondi, de y=0 à y=1.</summary>
        public static Mesh Stick => Cached("Stick", () =>
        {
            var p = new List<Vector2>();
            for (int i = 0; i <= 5; i++)
            {
                float a = -Mathf.PI / 2 + Mathf.PI / 2 * i / 5;
                p.Add(new Vector2(Mathf.Cos(a) * .5f, .08f + Mathf.Sin(a) * .08f));
            }
            for (int i = 0; i <= 5; i++)
            {
                float a = Mathf.PI / 2 * i / 5;
                p.Add(new Vector2(Mathf.Cos(a) * .5f, .92f + Mathf.Sin(a) * .08f));
            }
            return Lathe(p.ToArray(), 12, true);
        });

        /// <summary>Pierre précieuse à facettes.</summary>
        public static Mesh Gem => Cached("Gem", () => Facets(Lathe(new[]
        {
            new Vector2(0, -.5f), new Vector2(.42f, .12f), new Vector2(.28f, .38f), new Vector2(0, .38f)
        }, 6, true)));

        /// <summary>Pièce de monnaie de diamètre 1, à plat, avec un bord épais.</summary>
        public static Mesh Coin => Cached("Coin", () => Lathe(new[]
        {
            new Vector2(0, -.035f), new Vector2(.37f, -.035f), new Vector2(.40f, -.075f), new Vector2(.47f, -.07f), new Vector2(.5f, -.035f),
            new Vector2(.5f, .035f), new Vector2(.47f, .07f), new Vector2(.40f, .075f), new Vector2(.37f, .035f), new Vector2(0, .035f)
        }, 26, false));

        public static Mesh Torus => Cached("Torus", () =>
        {
            int a = Lighten.Sides(28), b = Lighten.Sides(10);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            for (int i = 0; i <= a; i++)
                for (int j = 0; j <= b; j++)
                {
                    float u = i * Mathf.PI * 2 / a, w = j * Mathf.PI * 2 / b;
                    var dir = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0);
                    var nor = dir * Mathf.Cos(w) + Vector3.forward * Mathf.Sin(w);
                    v.Add(dir * .5f + nor * .08f); n.Add(nor); uv.Add(new Vector2((float)i / a, (float)j / b));
                }
            for (int i = 0; i < a; i++)
                for (int j = 0; j < b; j++)
                {
                    int q = i * (b + 1) + j, r = q + b + 1;
                    t.AddRange(new[] { q, r, q + 1, q + 1, r, r + 1 });
                }
            return Build(v, n, uv, t);
        });

        /// <summary>Forme tournée autour de Y à partir d'un profil (rayon, hauteur) décrit de bas en haut.</summary>
        public static Mesh Lathe(Vector2[] profile, int seg, bool smooth)
        {
            if (seg >= 10) seg = Lighten.Sides(seg);              // les formes à quatre ou six côtés gardent leurs angles
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            float len = 0;
            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector2 a = profile[i], b = profile[i + 1];
                float d = Vector2.Distance(a, b);
                if (d < 1e-5f) continue;
                Vector2 e = (b - a) / d, flat = new Vector2(e.y, -e.x), na = flat, nb = flat;
                if (smooth)
                {
                    na = ProfileNormal(profile, i); nb = ProfileNormal(profile, i + 1);
                }
                int s = v.Count;
                for (int k = 0; k <= seg; k++)
                {
                    float ang = k * Mathf.PI * 2 / seg, c = Mathf.Cos(ang), z = Mathf.Sin(ang);
                    v.Add(new Vector3(a.x * c, a.y, a.x * z)); v.Add(new Vector3(b.x * c, b.y, b.x * z));
                    n.Add(new Vector3(na.x * c, na.y, na.x * z).normalized); n.Add(new Vector3(nb.x * c, nb.y, nb.x * z).normalized);
                    uv.Add(new Vector2((float)k / seg, len)); uv.Add(new Vector2((float)k / seg, len + d));
                }
                for (int k = 0; k < seg; k++)
                {
                    int q = s + k * 2;
                    t.AddRange(new[] { q, q + 1, q + 2, q + 2, q + 1, q + 3 });
                }
                len += d;
            }
            return Build(v, n, uv, t);
        }

        static Vector2 ProfileNormal(Vector2[] p, int i)
        {
            Vector2 a = p[Mathf.Max(0, i - 1)], b = p[Mathf.Min(p.Length - 1, i + 1)], e = (b - a).normalized;
            if (i == 0 && p[0].x < 1e-4f) return Vector2.down;
            if (i == p.Length - 1 && p[i].x < 1e-4f) return Vector2.up;
            return new Vector2(e.y, -e.x);
        }

        /// <summary>Bloc aux arêtes arrondies. La texture garde la même taille quelle que soit la dimension.</summary>
        public static Mesh Block(Vector3 size, float bevel, float tile)
        {
            var h = size * .5f;
            bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .95f);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int axis = 0; axis < 3; axis++)
                for (int side = -1; side <= 1; side += 2)
                {
                    int ua = (axis + 1) % 3, va = (axis + 2) % 3, s = v.Count;
                    float[] us = Steps(h[ua], bevel), vs = Steps(h[va], bevel);
                    for (int i = 0; i < us.Length; i++)
                        for (int j = 0; j < vs.Length; j++)
                        {
                            var p = Vector3.zero;
                            p[axis] = side * h[axis]; p[ua] = us[i]; p[va] = vs[j];
                            var inner = new Vector3(Mathf.Clamp(p.x, -h.x + bevel, h.x - bevel),
                                Mathf.Clamp(p.y, -h.y + bevel, h.y - bevel), Mathf.Clamp(p.z, -h.z + bevel, h.z - bevel));
                            var nor = (p - inner).normalized;
                            var pos = inner + nor * bevel;
                            v.Add(pos); n.Add(nor);
                            uv.Add((axis == 0 ? new Vector2(pos.z, pos.y) : axis == 1 ? new Vector2(pos.x, pos.z) : new Vector2(pos.x, pos.y)) / tile);
                        }
                    int w = vs.Length;
                    for (int i = 0; i < us.Length - 1; i++)
                        for (int j = 0; j < w - 1; j++)
                        {
                            int a = s + i * w + j, b = a + w;
                            if (side > 0) t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                            else t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                        }
                }
            return Build(v, n, uv, t);
        }

        static float[] Steps(float h, float b) => new[] { -h, -h + b * .42f, -h + b, h - b, h - b * .42f, h };

        static Mesh Facets(Mesh m)
        {
            var src = m.vertices; var tri = m.triangles;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i < tri.Length; i += 3)
            {
                Vector3 a = src[tri[i]], b = src[tri[i + 1]], c = src[tri[i + 2]], nor = Vector3.Cross(b - a, c - a);
                if (nor.sqrMagnitude < 1e-10f) continue;
                nor.Normalize();
                foreach (var p in new[] { a, b, c }) { t.Add(v.Count); v.Add(p); n.Add(nor); uv.Add(Vector2.zero); }
            }
            return Build(v, n, uv, t);
        }

        static Mesh Build(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
        {
            var m = new Mesh();
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }
}
