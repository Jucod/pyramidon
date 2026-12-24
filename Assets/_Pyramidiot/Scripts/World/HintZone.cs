using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Le chat donne un conseil, une seule fois.</summary>
    public class HintZone : Zone
    {
        public string scene;
        [Tooltip("N'apparaît qu'une fois ce pouvoir gagné")]
        public Power needs = Power.None;
        protected override bool Ready => base.Ready && (needs == Power.None || Game.I.Has(needs));
        protected override void Enter() => Game.I.StartCoroutine(Game.I.PlayScene(scene));
    }
}
