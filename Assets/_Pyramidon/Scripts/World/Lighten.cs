using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pyramidon
{
    /// <summary>
    /// Allège le jeu pour les téléphones. Une salle contient des centaines de petits objets, et chacun coûte cher à dessiner :
    /// en entrant, on fusionne le décor immobile en quelques gros morceaux. Rien ne change à l'image ni aux collisions.
    /// </summary>
    public static class Lighten
    {
#if UNITY_WEBGL || UNITY_ANDROID || UNITY_IOS
        public const bool On = true;
#else
        public const bool On = false;
#endif
        /// <summary>Taille d'un morceau : assez grand pour réduire les dessins, assez petit pour que chaque torche éclaire le sien.</summary>
        const float Piece = 12;

        /// <summary>Nombre de facettes d'une forme ronde.</summary>
        public static int Sides(int n) => On ? Mathf.Max(6, Mathf.RoundToInt(n * .58f)) : n;

        struct Key : System.IEquatable<Key>
        {
            public Material mat; public Vector2Int cell; public ShadowCastingMode shadow; public bool receive;
            public bool Equals(Key o) => mat == o.mat && cell == o.cell && shadow == o.shadow && receive == o.receive;
            public override int GetHashCode() => (mat.GetHashCode() * 397 ^ cell.GetHashCode()) * 31 + (int)shadow + (receive ? 7 : 0);
        }

        /// <summary>Une couleur et tous les bouts qui la portent.</summary>
        class Paint { public Vector2? spot; public List<CombineInstance> parts = new List<CombineInstance>(); }

        /// <summary>Fusionne tout le décor immobile d'une salle.</summary>
        public static void Merge(Room room)
        {
            var still = new List<MeshRenderer>();
            foreach (var r in room.GetComponentsInChildren<MeshRenderer>()) if (Still(r.transform, room.transform)) still.Add(r);
            Join(room.transform, still, room.outside || room.village ? Piece * 2.5f : Piece);
        }

        /// <summary>Soude les petits bouts d'un objet qui ne bougent pas les uns par rapport aux autres.</summary>
        public static void Weld(Transform thing)
        {
            if (On) Join(thing, new List<MeshRenderer>(thing.GetComponentsInChildren<MeshRenderer>()), 1000);
        }

        static void Join(Transform root, List<MeshRenderer> all, float piece)
        {
            var groups = new Dictionary<Key, Dictionary<Vector2, Paint>>();
            var inRoot = root.worldToLocalMatrix;
            foreach (var r in all)
            {
                var f = r.GetComponent<MeshFilter>();
                var mesh = f ? f.sharedMesh : null;
                if (!r.enabled || !mesh || !mesh.isReadable) continue;
                var mats = r.sharedMaterials;
                if (mats.Length != mesh.subMeshCount || System.Array.IndexOf(mats, null) >= 0) continue;
                var at = r.bounds.center;
                var cell = piece > 100 ? default : new Vector2Int(Mathf.FloorToInt(at.x / piece), Mathf.FloorToInt(at.z / piece));
                for (int s = 0; s < mats.Length; s++)
                {
                    // les matières unies partagent une seule matière, avec leur couleur dans une petite palette
                    var mat = Palette.Share(mats[s], out var spot);
                    var key = new Key { mat = mat, cell = cell, shadow = r.shadowCastingMode, receive = r.receiveShadows };
                    if (!groups.TryGetValue(key, out var paints)) groups[key] = paints = new Dictionary<Vector2, Paint>();
                    var id = spot ?? -Vector2.one;
                    if (!paints.TryGetValue(id, out var paint)) paints[id] = paint = new Paint { spot = spot };
                    paint.parts.Add(new CombineInstance { mesh = mesh, subMeshIndex = s, transform = inRoot * r.localToWorldMatrix });
                }
                r.enabled = false;
            }
            Palette.Finish();

            var home = new GameObject("Fusion").AddComponent<Merged>();
            home.transform.SetParent(root, false);
            foreach (var g in groups)
            {
                var layers = new List<CombineInstance>();
                foreach (var p in g.Value.Values)
                {
                    var m = Join(p.parts, true);
                    if (p.spot is Vector2 spot) { var uv = new Vector2[m.vertexCount]; for (int i = 0; i < uv.Length; i++) uv[i] = spot; m.uv = uv; }
                    layers.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
                }
                var whole = layers.Count == 1 ? layers[0].mesh : Join(layers, false);
                if (layers.Count > 1) foreach (var l in layers) Object.Destroy(l.mesh);
                whole.UploadMeshData(true);                       // la copie en mémoire ne sert plus
                home.meshes.Add(whole);
                var o = new GameObject(g.Key.mat.name);
                o.transform.SetParent(home.transform, false);
                o.AddComponent<MeshFilter>().sharedMesh = whole;
                var r = o.AddComponent<MeshRenderer>();
                r.sharedMaterial = g.Key.mat;
                r.shadowCastingMode = g.Key.shadow;
                r.receiveShadows = g.Key.receive;
                r.lightProbeUsage = LightProbeUsage.Off;
            }
        }

        static Mesh Join(List<CombineInstance> parts, bool move)
        {
            var m = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            m.CombineMeshes(parts.ToArray(), true, move, false);
            return m;
        }

        /// <summary>Seuls les blocs et le décor restent en place ; tout autre comportement veut dire que l'objet bouge, change ou disparaît.</summary>
        static bool Still(Transform t, Transform room)
        {
            for (; t && t != room; t = t.parent)
            {
                if (t.GetComponent<Animator>() || t.GetComponent<Rigidbody>()) return false;
                foreach (var b in t.GetComponents<MonoBehaviour>()) if (!(b is StoneBlock) && !(b is Decor)) return false;
            }
            return true;
        }

        /// <summary>Range toutes les couleurs du jeu dans une seule image de quelques points.</summary>
        static class Palette
        {
            const int Size = 32;
            static Texture2D image;
            static bool fresh;
            static readonly Dictionary<Color, Vector2> spots = new Dictionary<Color, Vector2>();
            static readonly Dictionary<Vector3, Material> shared = new Dictionary<Vector3, Material>();

            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
            static void ForgetAll() { image = null; spots.Clear(); shared.Clear(); }

            public static Material Share(Material m, out Vector2? spot)
            {
                spot = null;
                if (!Shape.Plain(m, out var color, out var smooth, out var metal, out var glow)) return m;
                if (!image) image = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                if (!spots.TryGetValue(color, out var at))
                {
                    int n = spots.Count;
                    if (n == Size * Size) return m;
                    image.SetPixel(n % Size, n / Size, color);
                    spots[color] = at = new Vector2((n % Size + .5f) / Size, (n / Size + .5f) / Size);
                    fresh = true;
                }
                var look = new Vector3(Mathf.Round(smooth * 5) / 5, metal > .3f ? .65f : 0, glow);
                if (!shared.TryGetValue(look, out var one))
                {
                    shared[look] = one = new Material(m) { name = glow > 0 ? "Lueurs" : "Couleurs", hideFlags = HideFlags.DontSave };
                    one.SetColor("_BaseColor", Color.white);
                    one.SetTexture("_BaseMap", image);
                    one.SetFloat("_Smoothness", look.x);
                    one.SetFloat("_Metallic", look.y);
                    if (glow > 0) { one.SetTexture("_EmissionMap", image); one.SetColor("_EmissionColor", Color.white * glow); }
                }
                spot = at;
                return one;
            }

            public static void Finish() { if (fresh) image.Apply(false, false); fresh = false; }
        }

        /// <summary>Rend la mémoire quand la salle se ferme.</summary>
        class Merged : MonoBehaviour
        {
            public readonly List<Mesh> meshes = new List<Mesh>();
            void OnDestroy() { foreach (var m in meshes) Destroy(m); }
        }
    }
}
