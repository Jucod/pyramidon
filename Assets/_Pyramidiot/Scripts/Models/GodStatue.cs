using System.Collections;
using UnityEngine;

namespace Pyramidiot
{
    public enum God { Khepri, Anubis, Thot, Horus, Ra }

    /// <summary>
    /// Statue géante d'un dieu égyptien. Elle dort, puis s'éveille quand le héros approche :
    /// ses yeux s'allument et elle parle.
    /// </summary>
    [ExecuteAlways]
    public class GodStatue : Speaker
    {
        public God god;
        Transform root, head, jaw, armL, armR, disc;
        Material eyes;
        float awake;
        bool wantAwake;

        public override Vector3 Mouth => transform.position + Vector3.up * 5.2f;
        public override string Id => god.ToString().ToLowerInvariant();

        void OnEnable() { Build(); }
        void OnDisable() { if (root) { if (Application.isPlaying) Destroy(root.gameObject); else DestroyImmediate(root.gameObject); } }

        public override void Wake()
        {
            if (wantAwake) return;
            wantAwake = true;
            Game.I.Sound("magie");
            Game.I.cam.Shake(.15f, .8f);
            Fx.Burst(Mouth, new Color(1, .8f, .35f), 40, 9, .6f, 1.2f, 0);
        }

        void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                if (transform.GetChild(i).name == "Statue") { var g = transform.GetChild(i).gameObject; if (Application.isPlaying) Destroy(g); else DestroyImmediate(g); }
            root = Shape.Group(transform, "Statue");
            Material stone = Shape.Mat(Shape.Hex("#E8C48A"), .2f), gold = Shape.Mat(Shape.Hex("#FFC93C"), .72f, .7f), blue = Shape.Mat(Shape.Hex("#1F5FA8"), .55f),
                teal = Shape.Mat(Shape.Hex("#1F8F8B"), .5f), red = Shape.Mat(Shape.Hex("#C23B2A"), .4f), white = Shape.Mat(Shape.Hex("#FFF6E2"), .35f);
            string skinHex = god == God.Anubis ? "#2C2A38" : god == God.Thot ? "#5BA7C9" : god == God.Khepri ? "#2F8F6B" : god == God.Horus ? "#B87543" : "#C9702E";
            Material skin = Shape.Mat(Shape.Hex(skinHex), .45f);
            eyes = new Material(Shape.Mat(Shape.Hex("#FFE27A"), .8f, 0, 1.01f)) { hideFlags = HideFlags.DontSave };

            // socle et pagne
            Shape.Add(root, MeshKit.Block(new Vector3(4.4f, .7f, 2.8f), .15f, 3), stone, new Vector3(0, .35f, 0), Vector3.one);
            Shape.Add(root, MeshKit.Block(new Vector3(3.8f, .25f, 2.4f), .1f, 3), gold, new Vector3(0, .8f, 0), Vector3.one);
            var robe = MeshKit.Lathe(new[] { new Vector2(1.25f, 0), new Vector2(1.3f, .1f), new Vector2(1.0f, 1.2f), new Vector2(.82f, 1.9f), new Vector2(0, 1.95f) }, 32, true);
            Shape.Add(root, robe, white, new Vector3(0, .9f, 0), new Vector3(1, 1, .82f));
            Shape.Add(root, MeshKit.Block(new Vector3(.55f, 1.7f, .12f), .05f, 1), blue, new Vector3(0, 1.85f, .86f), Vector3.one, new Vector3(-11, 0, 0));
            for (int i = 0; i < 4; i++) Shape.Add(root, MeshKit.Block(new Vector3(.57f, .09f, .14f), .03f, 1), gold, new Vector3(0, 1.25f + i * .38f, 1.0f - i * .075f), Vector3.one, new Vector3(-11, 0, 0));
            Shape.Add(root, MeshKit.Cylinder, gold, new Vector3(0, 2.68f, 0), new Vector3(1.75f, .3f, 1.45f));

            // torse, large collier à perles
            Shape.Ball(root, skin, new Vector3(0, 3.35f, 0), new Vector3(2.1f, 1.75f, 1.35f));
            Material[] rows = { gold, blue, red, teal, gold };
            for (int i = 0; i < 5; i++)
                Shape.Add(root, MeshKit.Cylinder, rows[i], new Vector3(0, 3.66f + i * .095f, .04f), new Vector3(2.25f - i * .27f, .13f, 1.6f - i * .17f), new Vector3(7, 0, 0));

            armL = Arm(-1, skin, gold); armR = Arm(1, skin, gold);
            head = Shape.Group(root, "Tete", new Vector3(0, 4.35f, .1f));
            switch (god)
            {
                case God.Khepri: Scarab(skin, gold, teal); break;
                case God.Anubis: Jackal(skin, gold, blue); break;
                case God.Thot: Ibis(white, gold, blue); break;
                case God.Horus: Falcon(skin, white, gold, blue, red, false); break;
                default: Falcon(skin, white, gold, blue, red, true); break;
            }
        }

        Transform Arm(int s, Material skin, Material gold)
        {
            var a = Shape.Group(root, "Bras", new Vector3(s * 1.02f, 3.72f, .1f));
            Shape.Rod(a, skin, Vector3.zero, new Vector3(s * .38f, -1.0f, .12f), .48f);
            var fore = Shape.Group(a, "AvantBras", new Vector3(s * .38f, -1.0f, .12f));
            Shape.Rod(fore, skin, Vector3.zero, new Vector3(-s * .62f, .28f, .72f), .4f);
            Shape.Ball(fore, skin, new Vector3(-s * .68f, .32f, .8f), .46f);
            Shape.Add(a, MeshKit.Cylinder, gold, new Vector3(s * .14f, -.52f, .05f), new Vector3(.56f, .2f, .56f), new Vector3(0, 0, s * 20));
            return a;
        }

        void Nemes(Material a, Material b)
        {
            for (int i = 0; i < 6; i++)
            {
                float y = .38f + i * .15f, r = Mathf.Sqrt(Mathf.Max(.03f, 1 - Mathf.Pow(i / 6.2f, 2)));
                Shape.Add(head, MeshKit.Cylinder, i % 2 == 0 ? a : b, new Vector3(0, y, -.14f), new Vector3(1.75f * r, .17f, 1.6f * r));
            }
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 8; i++)
                    Shape.Ball(head, i % 2 == 0 ? b : a, new Vector3(s * (.80f + Mathf.Sin(i * .42f) * .1f), .35f - i * .17f, .02f + i * .035f), new Vector3(.38f, .24f, .5f));
        }

        void Eyes(float y, float z, float gap, float size)
        {
            var black = Shape.Mat(new Color(.04f, .03f, .06f), .7f);
            for (int s = -1; s <= 1; s += 2)
            {
                Shape.Ball(head, black, new Vector3(s * gap, y, z - .03f), new Vector3(size * 1.45f, size * 1.15f, size * .5f));
                Shape.Rod(head, black, new Vector3(s * (gap + size * .4f), y, z - .06f), new Vector3(s * (gap + size * 1.25f), y - size * .1f, z - .22f), size * .28f);
                Shape.Ball(head, eyes, new Vector3(s * gap, y, z + .03f), new Vector3(size, size * .85f, size * .5f));
                Shape.Ball(head, black, new Vector3(s * gap * .94f, y, z + .03f + size * .2f), size * .38f);
            }
        }

        void Jackal(Material skin, Material gold, Material blue)
        {
            Nemes(blue, gold);
            Shape.Ball(head, skin, new Vector3(0, .42f, .1f), new Vector3(1.25f, 1.1f, 1.15f));
            Shape.Ball(head, skin, new Vector3(0, .24f, .72f), new Vector3(.6f, .5f, 1.1f));
            Shape.Ball(head, Shape.Mat(new Color(.03f, .03f, .04f), .85f), new Vector3(0, .36f, 1.22f), new Vector3(.24f, .18f, .18f));
            jaw = Shape.Ball(head, skin, new Vector3(0, .05f, .66f), new Vector3(.44f, .2f, .85f));
            for (int s = -1; s <= 1; s += 2)
            {
                Shape.Add(head, MeshKit.Cone, skin, new Vector3(s * .42f, .82f, .05f), new Vector3(.5f, 1.35f, .32f), new Vector3(0, 0, -s * 9));
                Shape.Add(head, MeshKit.Cone, gold, new Vector3(s * .42f, .88f, .13f), new Vector3(.28f, .95f, .22f), new Vector3(0, 0, -s * 9));
            }
            Eyes(.55f, .62f, .33f, .27f);
        }

        void Ibis(Material white, Material gold, Material blue)
        {
            Nemes(blue, gold);
            Shape.Ball(head, white, new Vector3(0, .42f, .12f), new Vector3(1.15f, 1.1f, 1.1f));
            var beak = Shape.Mat(Shape.Hex("#2B2B3A"), .6f);
            Vector3 last = new Vector3(0, .36f, .6f);
            for (int i = 1; i <= 9; i++)
            {
                float a = i / 9f;
                var p = new Vector3(0, .36f - a * a * 1.05f, .6f + Mathf.Sin(a * 1.45f) * 1.0f);
                Shape.Rod(head, beak, last, p, .3f - a * .2f);
                last = p;
            }
            jaw = null;
            Eyes(.55f, .6f, .3f, .27f);
            // disque de lune dans son croissant
            disc = Shape.Group(head, "Lune", new Vector3(0, 1.72f, -.1f));
            Shape.Ball(disc, Shape.Mat(Shape.Hex("#EAF4FF"), .7f, 0, 1.5f), new Vector3(0, .12f, 0), new Vector3(.95f, .95f, .22f));
            Vector3 q = Vector3.zero;
            for (int i = 0; i <= 12; i++)
            {
                float a = Mathf.Lerp(-200, 20, i / 12f) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(a) * .72f, Mathf.Sin(a) * .62f + .05f, 0);
                if (i > 0) Shape.Rod(disc, gold, q, p, .09f + .13f * Mathf.Sin(i / 12f * Mathf.PI));
                q = p;
            }
        }

        void Falcon(Material skin, Material white, Material gold, Material blue, Material red, bool sun)
        {
            Nemes(sun ? red : blue, gold);
            Shape.Ball(head, skin, new Vector3(0, .45f, .08f), new Vector3(1.25f, 1.15f, 1.15f));
            Shape.Ball(head, white, new Vector3(0, .2f, .3f), new Vector3(1.0f, .72f, .8f));
            Shape.Ball(head, gold, new Vector3(0, .38f, .72f), new Vector3(.42f, .4f, .42f));
            Shape.Add(head, MeshKit.Cone, Shape.Mat(Shape.Hex("#3A3A44"), .7f), new Vector3(0, .4f, .86f), new Vector3(.32f, .55f, .3f), new Vector3(150, 0, 0));
            jaw = Shape.Ball(head, gold, new Vector3(0, .13f, .74f), new Vector3(.24f, .14f, .28f));
            Eyes(.58f, .62f, .34f, .29f);
            if (sun)
            {
                disc = Shape.Group(head, "Soleil", new Vector3(0, 2.0f, -.1f));
                Shape.Ball(disc, Shape.Mat(Shape.Hex("#FF9A2E"), .5f, 0, 2.6f), Vector3.zero, new Vector3(1.75f, 1.75f, .4f));
                Shape.Add(disc, MeshKit.Torus, gold, Vector3.zero, new Vector3(1.95f, 1.95f, 1.6f));
            }
            else
            {
                Shape.Add(head, MeshKit.Lathe(new[] { new Vector2(.62f, 0), new Vector2(.7f, .5f), new Vector2(.5f, .55f), new Vector2(0, .5f) }, 28, false), red, new Vector3(0, 1.1f, -.12f), Vector3.one);
                Shape.Add(head, MeshKit.Lathe(new[] { new Vector2(.42f, 0), new Vector2(.4f, .5f), new Vector2(.26f, 1.05f), new Vector2(.28f, 1.25f), new Vector2(.15f, 1.42f), new Vector2(0, 1.45f) }, 28, true), white, new Vector3(0, 1.4f, -.12f), Vector3.one);
            }
        }

        void Scarab(Material skin, Material gold, Material teal)
        {
            Nemes(teal, gold);
            Shape.Ball(head, skin, new Vector3(0, .42f, .12f), new Vector3(1.3f, 1.1f, 1.1f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 last = new Vector3(s * .25f, .85f, .4f);
                for (int i = 1; i <= 5; i++)
                {
                    float a = i / 5f;
                    var p = new Vector3(s * (.25f + Mathf.Sin(a * 2.4f) * .55f), .85f + a * .85f, .4f + a * .2f);
                    Shape.Rod(head, gold, last, p, .15f - a * .06f);
                    last = p;
                }
                Shape.Ball(head, gold, last, .2f);
            }
            jaw = Shape.Ball(head, gold, new Vector3(0, .12f, .62f), new Vector3(.5f, .12f, .2f));
            Eyes(.5f, .6f, .34f, .33f);
            disc = Shape.Group(head, "Soleil", new Vector3(0, 1.95f, .25f));
            Shape.Ball(disc, Shape.Mat(Shape.Hex("#FFB347"), .5f, 0, 1.8f), Vector3.zero, new Vector3(1.0f, 1.0f, .5f));
        }

        void Update()
        {
            if (!root || !head) return;
            if (!Application.isPlaying) { eyes.SetColor("_EmissionColor", Shape.Hex("#FFE27A") * .6f); return; }
            awake = Mathf.MoveTowards(awake, wantAwake ? 1 : 0, Time.deltaTime * .8f);
            bool talking = Game.I && Game.I.bubble.Speaker == Id && Game.I.sound.Speaking;
            float t = Time.time;
            eyes.SetColor("_EmissionColor", Shape.Hex("#FFE27A") * (.05f + awake * (2.2f + Mathf.Sin(t * 3) * .4f)));
            eyes.SetColor("_BaseColor", Color.Lerp(new Color(.35f, .28f, .2f), Shape.Hex("#FFE27A"), awake));
            head.localRotation = Quaternion.Euler((1 - awake) * 16 + (talking ? Mathf.Sin(t * 7) * 3.5f : Mathf.Sin(t * 1.1f) * 1.5f * awake), Mathf.Sin(t * .7f) * 4 * awake, 0);
            head.localPosition = new Vector3(0, 4.35f - (1 - awake) * .1f + Mathf.Sin(t * 1.4f) * .04f * awake, .1f);
            if (jaw) jaw.localRotation = Quaternion.Euler(talking ? 8 + Mathf.Abs(Mathf.Sin(t * 13)) * 20 : 0, 0, 0);
            float gesture = talking ? 1 : .25f;
            armL.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.7f) * 9 * gesture * awake, 0, 0);
            armR.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.7f + 2) * 9 * gesture * awake, 0, 0);
            if (disc) disc.localScale = Vector3.one * (1 + Mathf.Sin(t * 2.3f) * .04f * awake);
        }
    }
}
