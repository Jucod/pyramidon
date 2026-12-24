using System.IO;
using UnityEditor;
using UnityEngine;

namespace Pyramidiot.EditorTools
{
    /// <summary>Prend des photos des salles sans lancer le jeu, pour vérifier le décor.</summary>
    public static class Photo
    {
        /// <summary>Une vue de côté, comme dans le jeu. La salle demandée est affichée seule.</summary>
        public static string Room(int index, float x, float y, float distance, string file, int width = 1280, int height = 720)
        {
            var game = Object.FindAnyObjectByType<Game>();
            for (int i = 0; i < game.rooms.Length; i++) game.rooms[i].gameObject.SetActive(i == index);
            var cam = game.cam.GetComponent<Camera>();
            game.rooms[index].Enter(game.sun, cam);
            var r = Quaternion.Euler(7, 0, 0);
            cam.transform.SetPositionAndRotation(new Vector3(x, y, 0) - r * Vector3.forward * distance, r);
            return Shoot(cam, file, width, height);
        }

        /// <summary>Une vue du village, d'un peu haut. (x, z) est l'endroit regardé.</summary>
        public static string Village(float x, float y, float z, float distance, float pitch, string file, int width = 1280, int height = 720)
        {
            var game = Object.FindAnyObjectByType<Game>();
            for (int i = 0; i < game.rooms.Length; i++) game.rooms[i].gameObject.SetActive(i == 0);
            var cam = game.cam.GetComponent<Camera>();
            game.rooms[0].Enter(game.sun, cam);
            var r = Quaternion.Euler(pitch, 0, 0);
            cam.transform.SetPositionAndRotation(new Vector3(x, y, z) - r * Vector3.forward * distance, r);
            return Shoot(cam, file, width, height);
        }

        public static string Shoot(Camera cam, string file, int width, int height)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var old = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(width, height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            cam.targetTexture = old;
            RenderTexture.active = null;
            var path = Path.Combine("Temp", file + ".png");
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            Object.DestroyImmediate(rt);
            return path;
        }
    }
}
