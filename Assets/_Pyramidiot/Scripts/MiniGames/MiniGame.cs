using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Pyramidiot
{
    /// <summary>
    /// Base des mini-jeux. On s'approche, on appuie sur espace, on joue, on gagne des pièces.
    /// Toujours les mêmes règles : pas de chrono, on ne perd jamais, et l'aide augmente quand on rate.
    /// Échap (ou le bouton pause) arrête la partie sans rien perdre.
    /// </summary>
    public abstract class MiniGame : MonoBehaviour
    {
        public static MiniGame Active { get; private set; }

        [Tooltip("Son nom dans la sauvegarde")]
        public string id = "jeu";
        [Tooltip("La scène qui explique la règle, la première fois")]
        public string rule = "";
        public int coins = 6;
        public float reach = 1.9f;
        [Tooltip("Image montrée à côté de la touche espace, et sa place")]
        public string icon = "bulle";
        public Vector3 sign = new Vector3(0, 3.6f, 0);
        [Tooltip("On peut rejouer autant qu'on veut (au village) ; sinon, une seule victoire par visite")]
        public bool replay;
        [Tooltip("Une fois gagné, c'est gagné pour toujours")]
        public bool once;
        [Tooltip("La partie commence toute seule quand on arrive devant")]
        public bool auto;
        public Gate gate;
        public UnityEvent onWon = new UnityEvent();

        /// <summary>Déjà gagné, et on ne le rejoue pas.</summary>
        public bool Closed { get; protected set; }
        protected bool running, left, won;
        bool away = true;
        protected static Game G => Game.I;

        /// <summary>Faut-il garder la manette tactile à l'écran pendant ce jeu ?</summary>
        public virtual bool Fingers => true;
        protected static bool Press => Controls.Confirm || Controls.Hop || Controls.Attack;
        string Mark => "jeu_" + id;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => Active = null;
        Coroutine round;
        /// <summary>La salle disparaît en pleine partie : on range tout.</summary>
        protected virtual void OnDisable()
        {
            if (Active != this) return;
            Active = null;
            if (!G) return;
            if (round != null) G.StopCoroutine(round);
            G.board.Hide();
            G.cam.Release();
        }

        protected virtual void Start()
        {
            Closed = once && G && G.Done(Mark);
            if (Closed) AlreadyWon();
        }

        /// <summary>Remet le décor comme après la victoire, quand on revient plus tard.</summary>
        protected virtual void AlreadyWon() { if (gate) gate.OpenUp(); }

        protected virtual void Update()
        {
            if (running) { left |= Controls.Pause; return; }
            if (Closed || !G || !G.Playing || G.Leaving || G.Frozen || G.Modal) return;
            var h = G.hero;
            var d = h.transform.position - transform.position;
            float far = G.FreeWalk ? new Vector2(d.x, d.z).magnitude : Mathf.Abs(d.x);
            if (far > reach + 1) away = true;
            if (!h.Grounded || h.Busy || far > reach || Mathf.Abs(d.y) > 2.5f) return;
            if (auto) { if (away) { away = false; Begin(); } return; }
            h.talkUntil = Time.time + .1f;                      // ici, espace sert à jouer, pas à sauter
            G.hud.Hint(this, transform.position + sign, "espace", icon);
            if (Controls.Hop) Begin();
        }

        void Begin() => round = G.StartCoroutine(Run());

        IEnumerator Run()
        {
            running = true; left = won = false; Active = this;
            G.Freeze(true);
            yield return Play();
            if (won)
            {
                G.Mark(Mark);
                Closed = !replay;
                G.Sound("fanfare");
                G.hero.visual.Pose("Cheer", 1.8f);
                for (int i = 0; i < coins; i++) { Coin.Drop(G.hero.transform.position + Vector3.up * 2.8f); yield return new WaitForSeconds(.04f); }
                if (gate) gate.OpenUp();
                onWon.Invoke();
            }
            Active = null;
            G.cam.Release();
            G.Freeze(false);
            running = false;
            G.SaveProgress();
        }

        /// <summary>La partie. Mettre « won » à vrai si elle est gagnée ; s'arrêter vite quand « left » devient vrai.</summary>
        protected abstract IEnumerator Play();

        /// <summary>La règle, dite par le chat la première fois.</summary>
        protected IEnumerator Explain() { if (rule != "" && G.FirstTime("regle_" + rule)) yield return G.PlayScene(rule); yield return null; }

        /// <summary>Ce que ferait un bon joueur (testeur automatique).</summary>
        public virtual void Robot(ref Controls.Fake f) { }
    }
}
