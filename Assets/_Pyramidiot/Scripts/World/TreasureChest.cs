using System.Collections;
using System.Linq;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Un coffre plein de pièces : au bout d'une aventure, ou bien caché. Il s'ouvre tout seul quand on arrive.</summary>
    public class TreasureChest : MonoBehaviour
    {
        [Tooltip("Son nom dans la sauvegarde. Déjà trouvé, il ne donne plus que quelques pièces.")]
        public string id;
        public int coins = 25;
        [Tooltip("Petite phrase du chat")]
        public string scene = "tresor";
        Transform lid;
        bool open;

        void Start() => lid = GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.Contains("lid"));

        void Update()
        {
            if (open || !Game.I || !Game.I.Playing || Game.I.Frozen) return;
            var d = Game.I.hero.transform.position - transform.position;
            if (Mathf.Abs(d.x) < 1.9f && Mathf.Abs(d.y) < 2.5f && (!Game.I.FreeWalk || Mathf.Abs(d.z) < 2.2f)) StartCoroutine(Open());
        }

        IEnumerator Open()
        {
            open = true;
            var g = Game.I;
            bool known = g.Done(id);
            g.Mark(id);
            g.hero.visual.Pose("Cheer", 1.6f);
            if (!known) g.QuickLine(scene);
            if (lid) yield return PuzzleSpot.OpenLid(lid);
            int n = known ? Mathf.Min(coins, 4) : coins;
            for (int i = 0; i < n; i++)
            {
                Coin.Drop(transform.position + Vector3.up * 1.3f);
                if (i % 3 == 0) Fx.Burst(transform.position + Vector3.up * 1.4f, new Color(1, .85f, .35f), 8, 6, .4f, .7f);
                yield return new WaitForSeconds(.05f);
            }
        }
    }
}
