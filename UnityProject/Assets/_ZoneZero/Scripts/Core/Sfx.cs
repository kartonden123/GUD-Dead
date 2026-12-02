using System.Collections.Generic;
using UnityEngine;

namespace ZoneZero
{
    /// <summary>Static audio service: pooled 2D/3D AudioSources plus clips loaded
    /// once from Resources/Audio. One call sites: Sfx.Play("sfx_rifle_shot", pos).</summary>
    public static class Sfx
    {
        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        private static readonly List<AudioSource> Pool = new List<AudioSource>();
        private static AudioSource _music;
        private static Transform _root;

        private static Transform Root
        {
            get
            {
                if (_root == null)
                {
                    var go = new GameObject("~SfxPool");
                    Object.DontDestroyOnLoad(go);
                    _root = go.transform;
                }
                return _root;
            }
        }

        public static AudioClip Load(string name)
        {
            if (Clips.TryGetValue(name, out var clip) && clip != null) return clip;
            clip = Resources.Load<AudioClip>("Audio/" + name);
            Clips[name] = clip;
            return clip;
        }

        public static void Play(string clipName, Vector3? pos = null, float volume = 1f, float pitch = 1f, float maxDist = 60f)
        {
            var clip = Load(clipName);
            if (clip == null) return;
            var src = GetSource(pos.HasValue);
            src.transform.position = pos ?? Vector3.zero;
            src.clip = clip;
            src.volume = volume;
            src.pitch = pitch;
            src.minDistance = 2f;
            src.maxDistance = maxDist;
            src.spatialBlend = pos.HasValue ? 1f : 0f;
            src.Play();
        }

        private static AudioSource GetSource(bool positional)
        {
            for (int i = 0; i < Pool.Count; i++)
            {
                var s = Pool[i];
                if (s != null && !s.isPlaying && s.spatialBlend == (positional ? 1f : 0f)) return s;
            }
            var go = new GameObject("sfx");
            go.transform.SetParent(Root, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.rolloffMode = AudioRolloffMode.Linear;
            Pool.Add(src);
            return src;
        }

        /// <summary>Looping music track (menu / combat). Passing null stops music.</summary>
        public static void Music(string clipName, float volume = 0.35f)
        {
            if (_music == null)
            {
                var go = new GameObject("~Music");
                Object.DontDestroyOnLoad(go);
                _music = go.AddComponent<AudioSource>();
                _music.loop = true;
                _music.playOnAwake = false;
            }
            var clip = clipName == null ? null : Load(clipName);
            if (_music.clip == clip) return;
            _music.clip = clip;
            _music.volume = volume;
            _music.Play();
        }
    }
}
