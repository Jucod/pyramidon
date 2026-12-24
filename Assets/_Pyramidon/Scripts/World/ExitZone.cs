using UnityEngine;

namespace Pyramidon
{
    /// <summary>Porte de sortie vers la salle suivante.</summary>
    public class ExitZone : Zone
    {
        public PuzzleSpot needs;
        protected override bool Ready => base.Ready && Game.I.hero.Grounded && (!needs || needs.Solved);
        protected override void Enter() => Game.I.NextRoom();
    }
}
