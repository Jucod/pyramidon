using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Quelqu'un qui garde des énigmes et qui parle : un dieu, un ami du château ou le dragon.</summary>
    public abstract class Speaker : MonoBehaviour
    {
        /// <summary>Son nom dans les dialogues (« anubis », « merlin »...).</summary>
        public abstract string Id { get; }
        /// <summary>L'endroit d'où part sa bulle.</summary>
        public abstract Vector3 Mouth { get; }
        /// <summary>Il se réveille quand le héros arrive.</summary>
        public abstract void Wake();

        protected bool Talking => Game.I && Game.I.bubble.Speaker == Id && Game.I.sound.Speaking;
    }
}
