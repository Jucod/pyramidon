using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Bruitages, musiques et voix. La musique baisse toute seule quand quelqu'un parle.</summary>
    public class AudioHub : MonoBehaviour
    {
        const float MusicVolume = .34f;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        AudioSource sfx, voice, musicA, musicB;
        string currentMusic;
        Coroutine fade;

        public bool Speaking => voice && voice.isPlaying;

        void Awake()
        {
            sfx = Source(1, false);
            voice = Source(1, false);
            musicA = Source(0, true);
            musicB = Source(0, true);
        }

        AudioSource Source(float vol, bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.volume = vol; s.spatialBlend = 0;
            return s;
        }

        AudioClip Load(string path)
        {
            if (!clips.TryGetValue(path, out var c))
            {
                c = Resources.Load<AudioClip>(path);
                if (!c) Debug.LogWarning("Son introuvable : " + path);
                clips[path] = c;
            }
            return c;
        }

        public void Play(string name, float volume = 1, float pitchSpread = .06f)
        {
            // Deux fois le même bruit dans la même fraction de seconde fait mal aux oreilles.
            if (lastPlayed.TryGetValue(name, out var t) && Time.unscaledTime - t < .05f) return;
            lastPlayed[name] = Time.unscaledTime;
            var c = Load("Sons/" + name);
            if (!c) return;
            sfx.pitch = 1 + Random.Range(-pitchSpread, pitchSpread);
            sfx.PlayOneShot(c, volume);
        }

        public float Say(string key)
        {
            voice.Stop();
            if (string.IsNullOrEmpty(key)) return 0;
            var c = Load("Voix/" + key);
            if (!c) return 0;
            voice.clip = c;
            voice.Play();
            return c.length;
        }

        public void Hush() => voice.Stop();

        public void Music(string name)
        {
            if (currentMusic == name) return;
            currentMusic = name;
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(CrossFade(Load("Sons/" + name)));
        }

        IEnumerator CrossFade(AudioClip next)
        {
            (musicA, musicB) = (musicB, musicA);
            musicA.clip = next;
            musicA.volume = 0;
            if (next) musicA.Play();
            float from = musicB.volume;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 1.2f)
            {
                musicB.volume = Mathf.Lerp(from, 0, t);
                yield return null;
            }
            musicB.Stop();
        }

        void Update()
        {
            float target = Speaking ? MusicVolume * .35f : MusicVolume;
            musicA.volume = Mathf.MoveTowards(musicA.volume, target, Time.unscaledDeltaTime * .5f);
        }
    }
}
