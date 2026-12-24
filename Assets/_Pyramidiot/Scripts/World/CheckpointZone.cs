using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Endroit d'où l'on repart après avoir perdu tous ses coeurs.</summary>
    public class CheckpointZone : Zone
    {
        protected override void Enter() => Game.I.Room.checkpoint = new Vector3(transform.position.x, Game.I.hero.transform.position.y + .1f, 0);
    }
}
