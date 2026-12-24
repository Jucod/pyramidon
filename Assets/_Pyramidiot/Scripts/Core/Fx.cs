using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Étincelles, poussière, flammes : toutes les particules sont réglées ici.</summary>
    public static class Fx
    {
        static Material glow, soft;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() { glow = soft = null; }

        static Material Glow => glow ? glow : glow = Resources.Load<Material>("Materiaux/ParticuleLueur");
        static Material Soft => soft ? soft : soft = Resources.Load<Material>("Materiaux/ParticulePoussiere");

        static ParticleSystem Make(string name, Vector3 pos, Transform parent, bool additive)
        {
            var g = new GameObject(name);
            g.SetActive(false);
            if (parent) g.transform.SetParent(parent, false);
            if (parent) g.transform.localPosition = pos; else g.transform.position = pos;
            var p = g.AddComponent<ParticleSystem>();
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = additive ? Glow : Soft;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return p;
        }

        /// <summary>Une gerbe d'étincelles qui éclate puis disparaît.</summary>
        public static void Burst(Vector3 pos, Color color, int count = 18, float speed = 5, float size = .35f, float life = .7f, float gravity = .6f, bool additive = true)
        {
            var p = Make("Gerbe", pos, null, additive);
            var m = p.main;
            m.duration = 1; m.loop = false; m.stopAction = ParticleSystemStopAction.Destroy;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life * .5f, life);
            m.startSpeed = new ParticleSystem.MinMaxCurve(speed * .3f, speed);
            m.startSize = new ParticleSystem.MinMaxCurve(size * .4f, size);
            m.startColor = color; m.gravityModifier = gravity;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.useUnscaledTime = true;
            var e = p.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
            var s = p.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = .25f;
            Shrink(p); FadeOut(p);
            p.gameObject.SetActive(true);
            p.Play();
        }

        public static void Dust(Vector3 pos, int count = 7) => Burst(pos, new Color(.93f, .8f, .58f, .5f), count, 2.2f, .7f, .55f, -.05f, false);

        public static void Poof(Vector3 pos, Color tint)
        {
            Burst(pos, new Color(1, .96f, .88f, .75f), 14, 3.2f, 1.1f, .6f, -.1f, false);
            Burst(pos, tint, 16, 6, .32f, .8f);
        }

        /// <summary>Pluie d'or continue, pour les grandes récompenses.</summary>
        public static ParticleSystem GoldRain(Vector3 pos, float width, float rate)
        {
            var p = Make("PluieDor", pos, null, true);
            var m = p.main;
            m.startLifetime = 3.2f; m.startSpeed = 0; m.gravityModifier = .22f; m.maxParticles = 600;
            m.startSize = new ParticleSystem.MinMaxCurve(.12f, .4f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1, .82f, .3f), new Color(1, .95f, .7f));
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = p.emission; e.rateOverTime = rate;
            var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(width, .1f, 5);
            var n = p.noise; n.enabled = true; n.strength = .5f; n.frequency = .5f;
            FadeOut(p);
            p.gameObject.SetActive(true);
            return p;
        }

        /// <summary>Des étoiles de toutes les couleurs derrière le héros quand il court.</summary>
        /// <summary>De gros flocons qui tombent doucement devant la caméra.</summary>
        public static ParticleSystem Snow(Transform parent)
        {
            var ps = Motes(parent, Vector3.zero, new Vector3(46, .5f, 34), new Color(1, 1, 1, .9f), 46);
            var main = ps.main;
            main.startLifetime = 9; main.startSize = new ParticleSystem.MinMaxCurve(.12f, .3f); main.startSpeed = 0; main.maxParticles = 700;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var v = ps.velocityOverLifetime;
            v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(-.7f, .7f); v.y = new ParticleSystem.MinMaxCurve(-2.6f, -1.7f); v.z = new ParticleSystem.MinMaxCurve(-.3f, .3f);
            return ps;
        }

        public static ParticleSystem StarTrail(Transform parent)
        {
            var p = Make("PasDetoiles", new Vector3(0, .35f, 0), parent, true);
            var m = p.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1.1f); m.startSpeed = new ParticleSystem.MinMaxCurve(.3f, 1.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(.18f, .5f); m.gravityModifier = -.05f; m.maxParticles = 200;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1, .3f, .4f), 0), new GradientColorKey(new Color(1, .85f, .3f), .25f), new GradientColorKey(new Color(.35f, 1, .5f), .5f), new GradientColorKey(new Color(.35f, .7f, 1), .75f), new GradientColorKey(new Color(.8f, .45f, 1), 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            m.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = p.emission; e.rateOverTime = 5; e.rateOverDistance = 4;
            var s = p.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = .35f;
            Shrink(p); FadeOut(p);
            p.gameObject.SetActive(true);
            p.Play();
            return p;
        }

        /// <summary>Flamme de torche.</summary>
        public static ParticleSystem Flame(Transform parent, Vector3 pos, float size)
        {
            var p = Make("Flamme", pos, parent, true);
            var m = p.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .65f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(.8f * size, 1.8f * size);
            m.startSize = new ParticleSystem.MinMaxCurve(.45f * size, .95f * size);
            m.startColor = new Color(1, .5f, .13f, .75f);
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = 60; m.prewarm = true;
            var e = p.emission; e.rateOverTime = 26;
            var s = p.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 8; s.radius = .07f * size;
            s.rotation = new Vector3(-90, 0, 0);
            var v = p.velocityOverLifetime;                       // toujours vers le haut, même torche penchée
            v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = 0; v.z = 0; v.y = 1.4f * size;
            Shrink(p); FadeOut(p);
            p.gameObject.SetActive(true);
            p.Play();
            return p;
        }

        /// <summary>Poussière qui flotte dans la lumière.</summary>
        public static ParticleSystem Motes(Transform parent, Vector3 center, Vector3 box, Color color, float rate)
        {
            var p = Make("PoussiereDansLair", center, parent, true);
            var m = p.main;
            m.startLifetime = 9; m.startSpeed = .12f; m.maxParticles = 400; m.prewarm = true;
            m.startSize = new ParticleSystem.MinMaxCurve(.03f, .11f);
            m.startColor = color; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = p.emission; e.rateOverTime = rate;
            var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = box;
            var n = p.noise; n.enabled = true; n.strength = .25f; n.frequency = .2f;
            FadeOut(p);
            p.gameObject.SetActive(true);
            p.Play();
            return p;
        }

        static void Shrink(ParticleSystem p)
        {
            var s = p.sizeOverLifetime; s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .5f), new Keyframe(.2f, 1), new Keyframe(1, .1f)));
        }

        static void FadeOut(ParticleSystem p)
        {
            var c = p.colorOverLifetime; c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(.8f, .6f), new GradientAlphaKey(0, 1) });
            c.color = g;
        }
    }
}
