using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>
    /// Le corps du héros : garçon ou fille, et les tenues complètes par-dessus.
    /// Tous les personnages KayKit ont les mêmes os : on pose donc le corps d'Arthur, de Merlin... sur le squelette du héros.
    /// </summary>
    public class HeroBody
    {
        /// <summary>Un habit complet : le personnage à qui on l'emprunte, et sa couleur (null : la sienne).</summary>
        public class Suit
        {
            public string id, model, paint;
            public Suit(string id, string model, string paint = null) { this.id = id; this.model = model; this.paint = paint; }
        }

        public static readonly Suit[] Suits =
        {
            new Suit("tenue_archer", "RogueHooded"), new Suit("tenue_mage", "Mage"), new Suit("tenue_fee", "Mage", "Fee"), new Suit("tenue_ninja", "RogueHooded", "Ninja"),
            new Suit("tenue_viking", "Barbarian"), new Suit("tenue_chevalier", "Knight"), new Suit("tenue_dragon", "Knight", "ArmureDragon"), new Suit("tenue_or", "Knight", "ArmureOr"),
        };

        class Clothes { public readonly List<Renderer> body = new List<Renderer>(); public Renderer hood; public GameObject hat, cape; }

        readonly Transform root;
        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        readonly Dictionary<string, Clothes> made = new Dictionary<string, Clothes>();
        readonly List<Renderer> own = new List<Renderer>();
        readonly GameObject[] models;
        readonly Material[] paints;
        readonly Renderer face;
        readonly Material boy, girl;
        readonly Transform hair;

        /// <summary>Tout ce qui se voit en ce moment (pour clignoter quand on se fait mal).</summary>
        public readonly List<Renderer> Shown = new List<Renderer>();

        public HeroBody(Transform model, GameObject[] models, Material[] paints)
        {
            this.models = models ?? new GameObject[0]; this.paints = paints ?? new Material[0];
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (!bones.ContainsKey(t.name)) bones[t.name] = t;
            own.AddRange(model.GetComponentsInChildren<SkinnedMeshRenderer>());
            root = own[0].transform.parent;
            face = own.First(r => r.name.Contains("Head"));
            own.Remove(face);
            boy = face.sharedMaterial; girl = Paint("Fille") ?? boy;
            hair = Shape.Group(bones["head"], "Cheveux");
            Braids(hair);
        }

        Material Paint(string name) => name == null ? null : paints.FirstOrDefault(m => m && m.name == name);

        /// <summary>Montre le bon corps. Un chapeau ou une cape choisis à part remplacent ceux de la tenue.</summary>
        public void Show(bool isGirl, string suit, bool hatOn, bool capeOn)
        {
            var c = suit == null ? null : Make(suit);
            foreach (var r in own) { r.gameObject.SetActive(c == null); r.sharedMaterial = isGirl ? girl : boy; }
            bool hood = c != null && c.hood && !hatOn;
            face.gameObject.SetActive(!hood);
            face.sharedMaterial = isGirl ? girl : boy;
            hair.gameObject.SetActive(isGirl);
            foreach (var m in made.Values)
            {
                foreach (var r in m.body) r.gameObject.SetActive(m == c);
                if (m.hood) m.hood.gameObject.SetActive(m == c && hood);
                if (m.hat) m.hat.SetActive(m == c && !hatOn);
                if (m.cape) m.cape.SetActive(m == c && !capeOn);
            }
            Shown.Clear();
            if (c == null) Shown.AddRange(own); else Shown.AddRange(c.body);
            Shown.Add(hood ? c.hood : face);
        }

        Clothes Make(string id)
        {
            if (made.TryGetValue(id, out var c)) return c;
            var suit = Suits.FirstOrDefault(s => s.id == id);
            var from = suit == null ? null : models.FirstOrDefault(m => m && m.name == suit.model);
            if (!from) return null;
            c = made[id] = new Clothes();
            var paint = Paint(suit.paint);
            foreach (var s in from.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool head = s.name.Contains("Head");
                if (head && !s.name.Contains("Hood")) continue;            // on garde son propre visage
                var r = new GameObject(s.name).AddComponent<SkinnedMeshRenderer>();
                r.transform.SetParent(root, false);
                r.transform.localPosition = s.transform.localPosition; r.transform.localRotation = s.transform.localRotation; r.transform.localScale = s.transform.localScale;
                r.sharedMesh = s.sharedMesh;
                r.sharedMaterials = s.sharedMaterials.Select(m => paint ? paint : m).ToArray();
                r.bones = s.bones.Select(b => bones[b.name]).ToArray();
                r.rootBone = bones[s.rootBone.name];
                r.localBounds = s.localBounds;
                r.updateWhenOffscreen = true;
                if (head) c.hood = r; else c.body.Add(r);
            }
            foreach (var part in from.GetComponentsInChildren<MeshFilter>(true))
            {
                bool hat = part.name.EndsWith("_Hat") || part.name.EndsWith("_Helmet"), cape = part.name.EndsWith("_Cape");
                if (!hat && !cape) continue;
                var g = new GameObject(part.name);
                g.transform.SetParent(bones[part.transform.parent.name], false);
                g.transform.localPosition = part.transform.localPosition; g.transform.localRotation = part.transform.localRotation; g.transform.localScale = part.transform.localScale;
                g.AddComponent<MeshFilter>().sharedMesh = part.sharedMesh;
                g.AddComponent<MeshRenderer>().sharedMaterials = part.GetComponent<MeshRenderer>().sharedMaterials.Select(m => paint ? paint : m).ToArray();
                if (hat) c.hat = g; else c.cape = g;
            }
            return c;
        }

        /// <summary>Deux longues nattes qui tombent devant les épaules, avec leurs élastiques : elles dépassent de tous les chapeaux.</summary>
        static void Braids(Transform t)
        {
            Material brown = Shape.Mat(Shape.Hex("#C0662E"), .35f), light = Shape.Mat(Shape.Hex("#D98A4A"), .35f), bow = Shape.Mat(Shape.Hex("#FF6FA0"), .4f, 0, .15f);
            for (int s = -1; s <= 1; s += 2)
            {
                var from = new Vector3(s * .5f, .2f, .02f);
                Shape.Ball(t, brown, from, new Vector3(.34f, .4f, .4f));
                for (int i = 0; i < 6; i++)
                    Shape.Ball(t, i % 2 == 0 ? brown : light, from + new Vector3(s * (.09f + Mathf.Sin(i * .5f) * .05f), -.16f - i * .125f, .04f + i * .022f), new Vector3(.25f - i * .014f, .2f, .25f - i * .014f), new Vector3(0, 0, i % 2 == 0 ? 24 : -24));
                var end = from + new Vector3(s * .12f, -.9f, .17f);
                Shape.Ball(t, bow, end, new Vector3(.2f, .12f, .2f));
                Shape.Ball(t, light, end + new Vector3(0, -.12f, .01f), new Vector3(.17f, .22f, .17f));
            }
            Lighten.Weld(t);
        }
    }
}
