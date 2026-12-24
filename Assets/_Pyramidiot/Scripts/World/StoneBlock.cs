using UnityEngine;

namespace Pyramidiot
{
    /// <summary>
    /// Bloc de pierre. Changer « size » dans l'inspecteur suffit : la forme, la texture et la collision suivent.
    /// La position du bloc est le milieu de sa face du dessus, pour poser les choses facilement.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class StoneBlock : MonoBehaviour
    {
        public Vector3 size = new Vector3(4, 1, 6);
        public float bevel = .14f, tile = 4;
        public bool solid = true;
        Mesh mesh;
        Vector3 built;

        void OnEnable() => Rebuild();

        void OnDestroy()
        {
            if (mesh) { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
        }

#if UNITY_EDITOR
        void Update() { if (!Application.isPlaying && built != size) Rebuild(); }
#endif

        public void Rebuild()
        {
            if (mesh) { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
            mesh = MeshKit.Block(size, bevel, tile);
            mesh.hideFlags = HideFlags.DontSave;
            var v = mesh.vertices;
            for (int i = 0; i < v.Length; i++) v[i].y -= size.y * .5f;
            mesh.vertices = v;
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            built = size;
            var c = GetComponent<BoxCollider>();
            if (solid)
            {
                if (!c) c = gameObject.AddComponent<BoxCollider>();
                c.size = size; c.center = Vector3.down * size.y * .5f;
            }
            else if (c) { if (Application.isPlaying) Destroy(c); else DestroyImmediate(c); }      // un simple décor ne doit rien bloquer
        }
    }
}
