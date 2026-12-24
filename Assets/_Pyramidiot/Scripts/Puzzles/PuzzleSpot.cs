using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace Pyramidiot
{
    /// <summary>
    /// Endroit où l'on fait des exercices pour gagner quelque chose.
    /// Avec un dieu, un ami ou le dragon : il donne un équipement qui sert à continuer.
    /// Sans personne : c'est un coffre magique. On l'ouvre si on veut, avec la barre d'espace.
    /// </summary>
    public class PuzzleSpot : MonoBehaviour
    {
        [Tooltip("Son nom dans la sauvegarde")]
        public string id;
        [Tooltip("Niveau des exercices : 1 à 5 pour la pyramide, 11 à 14 pour le donjon")]
        public int room = 1;
        public int count = 2;
        [Tooltip("Le dieu, l'ami ou le dragon qui pose les énigmes ; vide pour un coffre magique")]
        public Speaker god;
        public Power reward = Power.None;
        public int coins = 5;
        public float reach = 1.8f;
        public UnityEvent onSolved = new UnityEvent();
        [Tooltip("Dernière énigme d'un monde : lance la fête finale")]
        public bool finale;

        public bool Solved { get; private set; }
        bool running, away;
        Transform lid, mark;

        void Start()
        {
            Solved = Game.I && Game.I.Done(id);
            if (god) return;
            lid = GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.Contains("lid"));
            if (Solved) { if (lid) lid.localRotation *= Quaternion.Euler(-108, 0, 0); return; }
            mark = Shape.Group(transform, "Question", new Vector3(0, 3, -.2f));
            var text = new GameObject("Texte").AddComponent<TextMeshPro>();
            text.transform.SetParent(mark, false);
            text.font = UiKit.Font; text.text = "?"; text.fontSize = 22; text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(.45f, .95f, 1); text.fontStyle = FontStyles.Bold;
            Fx.Motes(transform, Vector3.up * 1.6f, new Vector3(2.2f, 2.4f, 1), new Color(.4f, .9f, 1, .8f), 7);
        }

        void Update()
        {
            if (mark) { mark.localPosition = new Vector3(0, 3 + Mathf.Sin(Time.time * 2.4f) * .18f, -.2f); mark.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 1.6f) * 24, 0); }
            if (running || !Game.I || !Game.I.Playing || Game.I.Frozen) return;
            var h = Game.I.hero;
            var d = h.transform.position - transform.position;
            bool near = h.Grounded && !h.Busy && Mathf.Abs(d.x) < reach && Mathf.Abs(d.y) < 2.5f;
            if (!near) { away |= Mathf.Abs(d.x) > reach + 2; return; }
            if (Solved)
            {
                // l'aventure est déjà finie : revoir le dernier gardien ramène au village
                if (finale && away) { away = false; Game.I.ToVillage(); }
                return;
            }
            if (god) { Game.I.StartCoroutine(Run()); return; }
            h.talkUntil = Time.time + .1f;
            Game.I.hud.Hint(this, transform.position + new Vector3(0, 4.6f, 0), "espace", "coffre");
            if (Controls.Hop) Game.I.StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            running = true;
            var g = Game.I;
            g.Freeze(true);
            g.cam.Focus(god ? transform.position + new Vector3(-.2f, 4.5f, 0) : transform.position + new Vector3(0, 2.4f, 0), god ? 21 : 15);
            if (god)
            {
                god.Wake();
                yield return new WaitForSeconds(1);
                yield return g.PlayScene("dieu" + room);
            }
            else if (g.FirstTime("enigme")) yield return g.PlayScene("enigme");

            g.sound.Music("musique_enigme");
            yield return g.puzzle.Run(PuzzleBank.Pick(room, count));
            Solved = true;
            g.sound.Music(g.Room.music);

            if (mark) Destroy(mark.gameObject);
            if (lid) yield return OpenLid(lid);
            if (god) yield return g.PlayScene("don" + room);
            if (reward != Power.None) yield return g.reward.Give(reward);
            for (int i = 0; i < coins; i++) Coin.Drop(transform.position + new Vector3(0, 2.6f, -.2f));
            g.hero.HealAll();
            g.Mark(id);
            onSolved.Invoke();
            if (finale) { yield return g.Finale(); yield break; }
            g.cam.Release();
            g.Freeze(false);
            running = false;
        }

        public static IEnumerator OpenLid(Transform lid)
        {
            Game.I.Sound("juste");
            var from = lid.localRotation;
            for (float t = 0; t < 1; t += Time.deltaTime / .45f)
            {
                if (!lid) yield break;
                lid.localRotation = from * Quaternion.Euler(-108 * UiKit.Pop(t), 0, 0);
                yield return null;
            }
        }
    }
}
