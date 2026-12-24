using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Pyramidon
{
    /// <summary>
    /// Un endroit du village. Les portes s'ouvrent quand on marche dedans ; on parle aux habitants avec la barre d'espace.
    /// Chaque habitant fait la classe : quelques exercices, une étoile. Au bout de trois étoiles, un cadeau.
    /// </summary>
    public class Place : MonoBehaviour
    {
        public enum Kind { World, Shop, Home, Friend, Bow }
        public Kind kind;
        [Tooltip("Pour une porte d'aventure")]
        public World world;
        [Tooltip("Pour un habitant : lui-même, sa matière (vide = un peu de tout) et son cadeau aux trois étoiles")]
        public Guardian who;
        public string genre;
        public Power gift;
        [Tooltip("L'habitant n'est là qu'une fois rencontré au donjon")]
        public string needs;
        public float reach = 1.5f;
        [Tooltip("Où flottent les trois étoiles")]
        public Vector3 starsAt;

        const int Exercises = 4, Pay = 6;
        readonly Transform[] stars = new Transform[3];
        Material dull, bright;
        bool away, busy;

        string Id => who ? who.id : kind.ToString();
        bool Empty => !string.IsNullOrEmpty(needs) && !Game.I.Done(needs);

        void Start()
        {
            if (kind != Kind.Friend) return;
            if (who) who.gameObject.SetActive(!Empty);
            dull = Shape.Mat(Shape.Hex("#7C6A55"), .3f); bright = Shape.Mat(Shape.Hex("#FFC93C"), .7f, .2f, .9f);
            for (int i = 0; i < 3; i++)
            {
                stars[i] = Shape.Group(transform, "Etoile", starsAt + new Vector3((i - 1) * 1.15f, i == 1 ? .28f : 0, 0));
                Star(stars[i], dull);
            }
            Show(-1);
            // on ne montre les étoiles que de quelqu'un qu'on connaît
            if (Empty || Id == "arthur" && !Game.I.Done("arthur")) foreach (var s in stars) s.gameObject.SetActive(false);
        }

        /// <summary>Une étoile à cinq branches bien dodue.</summary>
        public static void Star(Transform p, Material m)
        {
            for (int i = 0; i < 5; i++) Shape.Add(p, MeshKit.Cone, m, Quaternion.Euler(0, 0, i * 72) * new Vector3(0, .1f, 0), new Vector3(.42f, .5f, .24f), new Vector3(0, 0, i * 72));
            Shape.Ball(p, m, Vector3.zero, new Vector3(.46f, .46f, .26f));
        }

        int Stars => Mathf.Min(3, Game.I.Count("etoile_" + Id));

        void Show(int hide)
        {
            int n = Stars;
            for (int i = 0; i < 3; i++)
                foreach (var r in stars[i].GetComponentsInChildren<Renderer>()) r.sharedMaterial = i < n && i != hide ? bright : dull;
        }

        void Update()
        {
            foreach (var s in stars) if (s) s.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 1.5f + s.localPosition.x) * 18, 0);
            var g = Game.I;
            if (busy || !g || !g.Playing || g.Frozen || g.Modal) return;
            var d = g.hero.transform.position - transform.position; d.y = 0;
            if (d.magnitude > reach) { away |= d.magnitude > reach + .6f; return; }
            if (kind != Kind.Friend || Empty)
            {
                if (!away || !g.hero.Grounded) return;
                away = false;
                if (kind == Kind.Bow) { if (!g.Has(Power.Bow)) g.QuickLine("stand_ferme"); return; }     // le stand de tir
                if (Empty) { g.QuickLine("maison_vide"); return; }
                g.StartCoroutine(Enter());
                return;
            }
            g.hero.talkUntil = Time.time + .1f;
            g.hud.Hint(this, who.Mouth + Vector3.up * .5f, "espace", "bulle");
            if (Controls.Hop) g.StartCoroutine(Talk());
        }

        IEnumerator Enter()
        {
            var g = Game.I;
            if (kind == Kind.World) { yield return g.EnterWorld(world); yield break; }
            busy = true;
            g.Freeze(true);
            yield return g.shop.Visit(kind == Kind.Home);
            g.cam.Release();
            g.Freeze(false);
            busy = false;
        }

        IEnumerator Talk()
        {
            busy = true;
            var g = Game.I;
            g.Freeze(true);
            g.hero.LookAt(who.transform.position);
            var middle = (g.hero.transform.position + who.transform.position) / 2;
            g.cam.Focus(middle + Vector3.up * 1.9f, 14);
            // Arthur donne d'abord l'épée
            bool sword = Id == "arthur" && !g.Done("arthur");
            if (sword) yield return g.PlayScene("arthur_epee");
            else if (g.FirstTime("classe_" + Id)) yield return g.PlayScene("classe_" + Id);
            g.sound.Music("musique_enigme");
            yield return g.puzzle.Run(sword ? PuzzleBank.Lesson("", 3) : PuzzleBank.Lesson(genre, Exercises));
            g.sound.Music(g.Room.music);
            if (sword)
            {
                yield return g.reward.Give(Power.Sword);
                g.Mark("arthur");
                foreach (var s in stars) s.gameObject.SetActive(true);
                yield return g.PlayScene("arthur_merci");
            }
            else yield return Reward();
            g.hero.HealAll();
            g.cam.Release();
            g.Freeze(false);
            busy = false;
        }

        IEnumerator Reward()
        {
            var g = Game.I;
            int before = Stars;
            g.Mark("etoile_" + Id + (g.Count("etoile_" + Id) + 1));
            g.hero.visual.Pose("Cheer", 1.8f);
            if (before < 3)
            {
                // l'étoile s'allume au-dessus de la maison
                g.cam.Focus(transform.position + starsAt + Vector3.down * 1.2f, 15);
                yield return new WaitForSeconds(.7f);
                Show(-1);
                g.Sound("fanfare");
                Fx.Burst(stars[before].position, new Color(1, .85f, .35f), 40, 7, .5f, 1.1f, .2f);
                for (float t = 0; t < 1; t += Time.deltaTime / .7f) { stars[before].localScale = Vector3.one * (1 + Mathf.Sin(t * Mathf.PI) * .9f); yield return null; }
                stars[before].localScale = Vector3.one;
                yield return g.PlayScene("etoile" + (before + 1));
                if (g.FirstTime("tenues")) yield return g.PlayScene("tenues");
                if (before == 2)
                {
                    yield return g.reward.Give(gift);
                    if (gift != Power.Heart) yield return g.PlayScene("champion");
                }
            }
            else
            {
                // déjà champion : une étoile de plus à échanger contre une tenue
                g.Sound("fanfare");
                Fx.Burst(g.hero.Chest + Vector3.up * 1.6f, new Color(1, .85f, .35f), 40, 7, .5f, 1.1f, .2f);
                yield return g.PlayScene("etoile_plus");
            }
            for (int i = 0; i < Pay; i++) Coin.Drop(g.hero.transform.position + new Vector3(0, 2.4f, 0));
        }
    }
}
