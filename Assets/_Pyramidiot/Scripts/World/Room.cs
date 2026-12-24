using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Une salle de la pyramide ou du donjon : point de départ, ambiance et limites de la caméra.</summary>
    public class Room : MonoBehaviour
    {
        public World world;
        [Tooltip("Numéro de la salle dans son monde ; 0 pour l'arrivée et pour les aventures")]
        public int number;
        [Tooltip("Niveau sans énigme, juste pour s'amuser")]
        public bool adventure;
        public string title;
        public Vector3 spawn;
        public float voidY = -12;
        public Vector2 cameraX = new Vector2(0, 80);
        [Header("Ambiance")]
        public bool outside;
        public Color ambient = new Color(.36f, .27f, .24f), fog = new Color(.16f, .10f, .09f), keyLight = new Color(1, .86f, .66f);
        public float keyIntensity = 1.1f, fogDensity = .012f;
        public Material sky;
        public string music = "musique_pyramide";
        [Tooltip("Scène jouée la première fois ; dans une aventure, petite phrase du chat à chaque visite")]
        public string scene;
        [Header("Le village seulement")]
        [Tooltip("On y marche dans toutes les directions, vu d'un peu haut")]
        public bool village;
        public Vector2 cameraZ;
        public Vector3 titleView, fromPyramid, fromCastle;
        public float titleDistance = 40;
        [Header("Le labyrinthe")]
        [Tooltip("On y marche dans toutes les directions, vu de haut")]
        public bool free;
        public float walkPitch = 34, walkDistance = 25;
        [HideInInspector] public Vector3 checkpoint;

        public void Enter(Light sun, Camera cam)
        {
            checkpoint = spawn;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = fogDensity;
            sun.color = keyLight;
            sun.intensity = keyIntensity;
            sun.transform.rotation = village || free ? Quaternion.Euler(50, -35, 0) : outside ? Quaternion.Euler(38, -32, 0) : Quaternion.Euler(52, 24, 0);
            RenderSettings.skybox = sky;
            cam.clearFlags = sky ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cam.backgroundColor = fog;
        }
    }
}
