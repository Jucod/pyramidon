using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pyramidon
{
    /// <summary>Le grand moment : rayons dorés, fanfare, et l'objet gagné qui file dans la barre du bas.</summary>
    public class RewardUI : MonoBehaviour
    {
        RectTransform root, rays, rays2, item, card;
        CanvasGroup group;
        Image icon, veil;
        TextMeshProUGUI title, how;

        public struct Info { public string name, how, sprite, voice; public Color color; }

        static Info Say(string sprite, string name, string how, string voice = null) => new Info { name = name, how = how, sprite = sprite, voice = "gain_" + (voice ?? sprite), color = Color.white };

        /// <summary>Un objet dont on se sert : on dit quelle touche, ou quel bouton de l'écran.</summary>
        static Info Tool(string sprite, string name, string key, string finger) =>
            Controls.Fingers ? Say(sprite, name, finger, sprite + "_doigts") : Say(sprite, name, "Touche " + key);

        /// <summary>Le nom, le mode d'emploi et l'image d'une récompense. « level » compte pour l'épée, l'arc et les ailes.</summary>
        public static Info Describe(Power p, int level)
        {
            switch (p)
            {
                case Power.Sword: return level > 2 ? Say("epee3", "L'épée d'or !", "La plus forte !") : level > 1 ? Say("epee2", "L'épée de feu !", "Elle tape plus fort !") : Tool("epee", "L'épée !", Controls.AttackKey, "Le bouton rouge");
                case Power.Bow: return level > 1 ? Say("arc2", "Les flèches de feu !", "Elles tapent plus fort !") : Tool("arc", "L'arc !", Controls.BowKey, "Appuie dessus !");
                case Power.Wings:
                    string how = "Saute " + (level + 1) + " fois", more = level > 1 ? "2" : "";
                    return Game.I.World == World.Castle ? Say("bottes", "Les bottes magiques !", how, "bottes" + more) : Say("ailes", "Les ailes d'Horus !", how, "ailes" + more);
                case Power.Lasso: return Tool("lasso", "Le lasso !", Controls.LassoKey, "Appuie dessus !");
                case Power.Shield: return Say("bouclier", "Le bouclier !", "Il te protège !");
                case Power.Hat: return Say("chapeau", "Le chapeau !", "Un vrai explorateur !");
                case Power.Cape: return Say("cape", "La cape dorée !", "La classe !");
                case Power.Crown: return Say("nemes", "La couronne !", "Tu es pharaon !", "couronne");
                case Power.Helmet: return Say("casque", "Le casque !", "Un vrai chevalier !");
                case Power.RedCape: return Say("cape_rouge", "La cape rouge !", "La classe !");
                case Power.KingCrown: return Say("couronne_roi", "La couronne du roi !", "Tu es le roi !");
                case Power.Viking: return Say("objet_viking", "Le casque viking !", "Champion des maths !", "viking");
                case Power.Wizard: return Say("objet_magicien", "Le chapeau magique !", "Champion de lecture !", "magicien");
                case Power.Feather: return Say("objet_plume", "Le chapeau à plume !", "Champion de logique !", "plume");
                default:
                    var i = Say("coeur", "Un cœur en plus !", "Tu es plus fort !");
                    i.color = UiKit.Hex("#F2385A");
                    return i;
            }
        }

        public void Build(Transform canvas)
        {
            root = UiKit.Fill(canvas, "Recompense");
            group = root.gameObject.AddComponent<CanvasGroup>();
            veil = UiKit.Paint(UiKit.Fill(root, "Voile"), new Color(.1f, .05f, .02f, .7f));
            rays = UiKit.Centered(root, "Rayons", new Vector2(0, 90), Vector2.one * 1700);
            UiKit.Paint(rays, new Color(1, .74f, .2f, .75f), "rayons");
            rays2 = UiKit.Centered(root, "Rayons2", new Vector2(0, 90), Vector2.one * 1250);
            UiKit.Paint(rays2, new Color(1, .93f, .6f, .7f), "rayons");
            item = UiKit.Centered(root, "Objet", new Vector2(0, 90), Vector2.one * 440);
            UiKit.Paint(UiKit.Centered(item, "Halo", Vector2.zero, Vector2.one * 760), new Color(1, .85f, .4f, .9f), "halo");
            icon = UiKit.Paint(UiKit.Centered(item, "Icone", Vector2.zero, Vector2.one * 400), Color.white, "lasso");
            card = UiKit.Panel(root, "Titre", new Vector2(0, -330), new Vector2(1120, 280), UiKit.Paper, UiKit.Gold, 12, .6f);
            title = UiKit.Text(card, "Nom", "", 112, UiKit.Ink, new Vector2(0, 46), new Vector2(1040, 140));
            how = UiKit.Text(card, "Mode", "", 66, UiKit.Red, new Vector2(0, -68), new Vector2(1000, 90));
            root.gameObject.SetActive(false);
        }

        public IEnumerator Give(Power p)
        {
            var g = Game.I;
            var info = Describe(p, Mathf.Min(Game.MaxLevel(p), g.Level(p) + 1));
            icon.sprite = UiKit.Icon(info.sprite);
            icon.color = info.color;
            title.text = info.name; how.text = info.how;
            root.gameObject.SetActive(true);
            group.alpha = 1;
            item.anchoredPosition = new Vector2(0, 90);
            g.Sound("fanfare");
            g.cam.Shake(.12f, .5f);
            g.hero.visual.FaceCamera();
            g.hero.visual.Pose("Cheer", 3.5f);
            var rain = Fx.GoldRain(g.hero.transform.position + Vector3.up * 11, 16, 60);
            g.Gain(p);
            bool spoken = false;
            for (float t = 0; ; t += Time.deltaTime)
            {
                float pop = UiKit.Pop(t / .5f);
                item.localScale = Vector3.one * Mathf.Max(0, pop) * (1 + Mathf.Sin(t * 4) * .03f);
                item.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2.4f) * 5);
                card.localScale = Vector3.one * Mathf.Max(.001f, UiKit.Pop((t - .45f) / .4f) * (t > .45f ? 1 : 0));
                rays.localRotation = Quaternion.Euler(0, 0, t * 22);
                rays2.localRotation = Quaternion.Euler(0, 0, -t * 34);
                rays.localScale = rays2.localScale = Vector3.one * Mathf.Clamp01(t * 2.2f);
                veil.color = new Color(.1f, .05f, .02f, .7f * Mathf.Clamp01(t * 4));
                if (!spoken && t > 1.5f) { spoken = true; g.sound.Say(info.voice); }
                if (t > 2.2f && (Controls.Confirm || t > 7)) break;
                yield return null;
            }
            // l'objet s'envole vers sa case
            Vector3 from = item.position, to = g.hud.SlotPosition(p);
            card.localScale = Vector3.zero;
            for (float t = 0; t < 1; t += Time.deltaTime / .45f)
            {
                float k = t * t;
                item.position = Vector3.Lerp(from, to, k);
                item.localScale = Vector3.one * Mathf.Lerp(1, .2f, k);
                veil.color = new Color(.1f, .05f, .02f, .7f * (1 - t));
                rays.localScale = rays2.localScale = Vector3.one * (1 - t);
                yield return null;
            }
            g.Sound("juste");
            root.gameObject.SetActive(false);
            if (rain) { rain.Stop(); Destroy(rain.gameObject, 4); }
            g.hud.Refresh();
        }
    }
}
