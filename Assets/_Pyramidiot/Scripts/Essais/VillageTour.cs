#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>
    /// Fait le tour du village comme un joueur : la boutique, la maison, les amis, le cadeau du sapin et le stand de tir.
    /// Note tout dans Temp/robot.txt. N'existe que dans l'éditeur.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class VillageTour : MonoBehaviour
    {
        Controls.Fake keys;
        bool talking = true;
        float confirmAt, answerAt, fireAt;
        int puzzles, shots;
        Exercise seen;

        static Game G => Game.I;
        static void Say(string s) => RobotPlayer.Say(s);
        static SaveData Data => G.Data;

        public static void Launch(float speed)
        {
            File.WriteAllText("Temp/robot.txt", "");
            Directory.CreateDirectory("Temp/photos");
            Application.logMessageReceived += Log;
            Controls.fake = new Controls.Fake();
            Time.timeScale = speed;
            new GameObject("Visite").AddComponent<VillageTour>();
        }

        static void Log(string msg, string stack, LogType type)
        {
            if (type != LogType.Log && !msg.Contains("NoSubscription")) Say($"{type} : {msg} @ {stack.Split('\n').FirstOrDefault(l => l.Contains("Pyramidiot"))}");
        }

        void OnDestroy() => Application.logMessageReceived -= Log;
        void Photo(string name) => RobotPlayer.Photo($"v{shots++:00}_{name}");

        void Update()
        {
            var f = keys;
            keys.jump = keys.confirm = keys.attack = false;
            float now = Time.time;
            var e = G.puzzle.Current;
            if (e != null)
            {
                if (e != seen) { seen = e; answerAt = now + 2.2f; puzzles++; }
                if (now > answerAt) { answerAt = now + 2.5f; G.puzzle.Answer(e.bonne); }
            }
            else if (ArcheryRange.Active && G.bubble.Speaker == null)
            {
                float c = ArcheryRange.Active.Correction();
                if (Mathf.Abs(c) < 200)
                {
                    if (Mathf.Abs(c) > 1.2f) f.climb = Mathf.Sign(c) * (Mathf.Abs(c) > 8 ? 1 : .5f);
                    else if (now > fireAt) { fireAt = now + .7f; f.confirm = true; }
                }
            }
            else if (talking && !G.shop.Open && now > confirmAt && (G.Frozen || G.bubble.Speaker != null)) { confirmAt = now + 1.2f; f.confirm = true; }
            Controls.fake = f;
        }

        IEnumerator Start()
        {
            G.JumpTo(G.First(World.Castle) + 7);                         // tout l'équipement du donjon
            yield return new WaitForSeconds(3);
            Data.coins = 200;
            foreach (var d in new[] { "dieu11", "dieu12", "dieu13" }) if (!Data.done.Contains(d)) Say("rencontre manquante : " + d);
            G.ToVillage();
            yield return new WaitForSeconds(3);
            yield return Calm();
            Say("au village, équipé, 200 pièces"); Photo("village");

            yield return Go(-5.5f, 1); yield return Go(-5.5f, 9.6f); yield return Go(-8.5f, 11.4f);
            yield return Wait(() => G.shop.Open, 4, "la boutique");
            yield return new WaitForSeconds(1.5f); Photo("boutique");
            yield return Buy("pirate", true); yield return Buy("noeud", false); yield return Buy("laser", false); yield return Buy("coeur", false); yield return Buy("cape_arc", false);
            Photo("boutique_apres");
            G.shop.TestLeave();
            yield return Calm();
            Say($"sorti de la boutique : {Data.coins} pièces, à lui {string.Join(",", Data.owned)}, porte {string.Join(",", Data.worn)}, {G.hero.Hearts} cœurs");
            yield return Go(-8.5f, 8.5f); Photo("tenue");
            yield return Hit(); Photo("epee_laser");

            yield return Go(-5.4f, 9.3f); yield return Go(-3.4f, 0); yield return Go(5.6f, 1); yield return Go(5.6f, 9.6f); yield return Go(8.5f, 11.4f);
            yield return Wait(() => G.shop.Open, 4, "l'armoire");
            yield return new WaitForSeconds(1.5f); Photo("armoire");
            G.shop.TestPick("casque"); yield return new WaitForSeconds(1); Photo("armoire_casque");
            G.shop.TestLeave();
            yield return Calm();
            Say("sorti de la maison, porte " + string.Join(",", Data.worn));

            yield return Go(8.5f, 8.5f); yield return Go(5.6f, 6); yield return Go(3.4f, 3.3f);
            Photo("cadeau");
            int coins = Data.coins; yield return Tap(); yield return new WaitForSeconds(2); yield return Calm();
            Say($"cadeau du sapin : {coins} puis {Data.coins} pièces"); Photo("cadeau_ouvert");

            yield return Go(4.6f, -1); yield return Friend("arthur", 3);
            yield return Go(12, -1); yield return Go(23.3f, -3.6f); yield return Friend("olaf", 1);
            yield return Go(21.4f, 2); yield return Go(22.6f, 9.2f); yield return Friend("merlin", 1);
            yield return Go(21.4f, 2); yield return Go(18, -1); yield return Go(-20, -1.2f); yield return Go(-23.2f, -3.2f); yield return Friend("robin", 1);

            yield return Go(-24.6f, -6); yield return Go(-27, -7.4f, .3f);
            yield return Wait(() => ArcheryRange.Active, 12, "le stand de tir");
            yield return new WaitForSeconds(5); Photo("tir");
            coins = Data.coins;
            yield return Wait(() => !ArcheryRange.Active, 120, "la fin du tir");
            yield return Calm();
            Say($"stand de tir : {coins} puis {Data.coins} pièces"); Photo("tir_fini");

            // la sauvegarde : écrite puis relue, on doit retrouver la même chose
            string a = JsonUtility.ToJson(Data), b = JsonUtility.ToJson(JsonUtility.FromJson<SaveData>(a));
            Say("sauvegarde identique : " + (a == b));
            Say("FIN DE LA VISITE");
            Controls.fake = new Controls.Fake(); enabled = false;
        }

        IEnumerator Friend(string who, int times)
        {
            for (int i = 0; i < times; i++)
            {
                int before = G.Count("etoile_" + who), p = puzzles;
                yield return Tap();
                yield return Wait(() => G.Frozen, 3, who);
                yield return new WaitForSeconds(4); if (i == 0) Photo(who);
                yield return Wait(() => G.Count("etoile_" + who) > before, 90, "l'étoile de " + who);
                yield return new WaitForSeconds(1.2f); if (i == 0) Photo(who + "_etoile");
                yield return Calm();
                Say($"{who} : étoile {G.Count("etoile_" + who)}, {puzzles - p} exercices, {Data.coins} pièces");
            }
        }

        IEnumerator Buy(string id, bool mistake)
        {
            int before = Data.coins;
            StartCoroutine(Pay(id, mistake));
            yield return new WaitForSeconds(mistake ? 3 : 1.5f); if (mistake) Photo("payer_" + id);
            yield return Wait(() => !paying, 30, "l'achat de " + id);
            yield return new WaitForSeconds(.3f);
            Say($"achat {id} : {before} puis {Data.coins} pièces, à lui : {Data.owned.Contains(id)}");
        }
        bool paying;
        IEnumerator Pay(string id, bool mistake) { paying = true; yield return G.shop.TestBuy(id, mistake); paying = false; }

        IEnumerator Tap() { keys.jump = true; yield return null; yield return null; }
        IEnumerator Hit() { keys.attack = true; yield return new WaitForSeconds(.18f); }

        IEnumerator Calm()
        {
            float quiet = 0, end = Time.time + 40;
            while (quiet < .5f && Time.time < end) { quiet = G.Playing && !G.Frozen && !G.Modal ? quiet + Time.deltaTime : 0; yield return null; }
            if (Time.time >= end) { Say("toujours occupé après 40 s"); Photo("occupe"); }
        }

        IEnumerator Wait(System.Func<bool> until, float max, string what)
        {
            float end = Time.time + max;
            while (!until()) { if (Time.time > end) { Say("PAS VU : " + what); Photo("pas_vu"); yield break; } yield return null; }
        }

        IEnumerator Go(float x, float z, float near = .5f)
        {
            float end = Time.time + 12;
            while (true)
            {
                var p = G.hero.transform.position;
                var d = new Vector2(x - p.x, z - p.z);
                if (d.magnitude < near || G.shop.Open || ArcheryRange.Active) break;
                if (Time.time > end) { Say($"BLOQUE vers {x},{z} en {p}"); Photo("bloque"); break; }
                d = Vector2.ClampMagnitude(d * 1.4f, 1);
                keys.move = d.x; keys.climb = d.y;
                yield return null;
            }
            keys.move = keys.climb = 0;
        }
    }
}
#endif
