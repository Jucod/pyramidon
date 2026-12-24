using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Base : fait quelque chose quand le héros entre dans un rectangle.</summary>
    public abstract class Zone : MonoBehaviour
    {
        public Vector2 size = new Vector2(3, 5);
        protected bool used;

        protected bool Inside()
        {
            var d = Game.I.hero.Chest - transform.position;
            return Mathf.Abs(d.x) < size.x * .5f && Mathf.Abs(d.y) < size.y * .5f;
        }

        protected virtual bool Ready => Game.I && Game.I.Playing && !Game.I.Frozen && !Game.I.hero.Busy;

        void Update()
        {
            if (!used && Ready && Inside()) { used = true; Enter(); }
        }

        protected abstract void Enter();

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(.2f, .9f, 1f, .5f);
            Gizmos.DrawWireCube(transform.position, new Vector3(size.x, size.y, 2));
        }
    }
}
