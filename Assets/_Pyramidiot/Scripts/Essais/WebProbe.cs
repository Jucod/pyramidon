#if DEVELOPMENT_BUILD
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Pyramidiot
{
    /// <summary>
    /// Des interrupteurs pour comprendre l'image dans un navigateur, appelés depuis la page :
    /// unityInstance.SendMessage("Sonde", "Do", "info"). N'existe que dans une version d'essai.
    /// </summary>
    public class WebProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() => DontDestroyOnLoad(new GameObject("Sonde").AddComponent<WebProbe>().gameObject);

        float slow; int frames; float since;
        void Update() { frames++; since += Time.unscaledDeltaTime; slow = Mathf.Max(slow, Time.unscaledDeltaTime); }

        public void Do(string what)
        {
            var cam = Camera.main; var data = cam.GetUniversalAdditionalCameraData();
            var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            var parts = what.Split(' ');
            float v = parts.Length > 1 ? float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) : 0;
            switch (parts[0])
            {
                case "fog": RenderSettings.fog = v > 0; break;
                case "post": data.renderPostProcessing = v > 0; break;
                case "hdr": urp.supportsHDR = v > 0; break;
                case "scale": urp.renderScale = v; break;
                case "msaa": urp.msaaSampleCount = (int)v; break;
                case "batch": GraphicsSettings.useScriptableRenderPipelineBatching = v > 0; break;
                case "shadow": foreach (var l in FindObjectsByType<Light>()) l.shadows = v > 0 ? LightShadows.Soft : LightShadows.None; break;
                case "lamps": foreach (var l in FindObjectsByType<Light>()) if (l.type != LightType.Directional) l.enabled = v > 0; break;
                case "instancing": foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) m.enableInstancing = v > 0; break;
                case "unlit": { var s = Shader.Find("Universal Render Pipeline/Particles/Unlit"); foreach (var r in FindObjectsByType<MeshRenderer>()) foreach (var m in r.materials) m.shader = s; break; }
                case "solid": cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta; break;
                case "room": Game.I.JumpTo((int)v); break;
                case "speed": Debug.Log($"SONDE {frames / Mathf.Max(.01f, since):0.0} images/s, la plus lente {slow * 1000:0} ms"); frames = 0; since = slow = 0; return;
            }
            var b = new StringBuilder("SONDE ").Append(what).Append('\n');
            b.Append($"{SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceVersion} | rendu {data.scriptableRenderer} | qualite {QualitySettings.names[QualitySettings.GetQualityLevel()]} | {Screen.width}x{Screen.height}\n");
            b.Append($"camera {cam.transform.position} {cam.transform.forward} fov {cam.fieldOfView} {cam.nearClipPlane}-{cam.farClipPlane} hdr {urp.supportsHDR} echelle {urp.renderScale} brume {RenderSettings.fog} {RenderSettings.fogDensity}\n");
            var all = FindObjectsByType<Renderer>();
            b.Append($"{all.Length} rendus, {all.Count(r => r.isVisible)} visibles\n");
            foreach (var g in all.Where(r => r.isVisible).GroupBy(r => r.sharedMaterial ? r.sharedMaterial.shader.name + (r.sharedMaterial.shader.isSupported ? "" : " (REFUSE)") : "rien")) b.Append($"  {g.Count()} x {g.Key}\n");
            foreach (var r in all.OfType<MeshRenderer>().Where(r => r.isVisible).Take(4))
            {
                var f = r.GetComponent<MeshFilter>().sharedMesh;
                b.Append($"  {r.name} {r.bounds} sommets {(f ? f.vertexCount : -1)} couleur {r.sharedMaterial.color} mots {string.Join(",", r.sharedMaterial.shaderKeywords)} file {r.sharedMaterial.renderQueue}\n");
            }
            Debug.Log(b.ToString());
        }
    }
}
#endif
