using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Scripted boss entrance (U09 throne demo): a timeline of Animator states, voice lines (EN / PL), music with
    /// ducking under the voice and light ramps (power activation). Data only on the component: the same sequence can be
    /// triggered by gameplay (heroes enter the throne room) or played on Start for the showcase scene.
    /// </summary>
    public sealed class BossIntroSequence : MonoBehaviour
    {
        [Serializable]
        public struct Step
        {
            public float time;
            [Tooltip("Animator state to cross-fade to (empty: keep the current state).")]
            public string state;
            public float fade;
            [Tooltip("Value for the Animator float 'Speed' when the state is a locomotion blend.")]
            public float speed;
            public AudioClip voiceEN;
            public AudioClip voicePL;
            [Tooltip("Light to ramp from this step (power activation).")]
            public Light light;
            public float lightTarget;
            public float lightRamp;
        }

        public Animator boss;
        public AudioSource voiceSource;
        public AudioSource musicSource;
        public AudioClip music;
        [Range(0f, 1f)] public float musicVolume = 0.55f;
        [Range(0f, 1f)] public float duckedVolume = 0.22f;
        public float musicFadeIn = 2.5f;
        public bool polish;
        public bool playOnStart = true;
        public List<Step> steps = new();

        public float Elapsed { get; private set; }
        public bool Running { get; private set; }

        int next;
        readonly List<(Light l, float from, float to, float t0, float dur)> ramps = new();

        void Start()
        {
            if (playOnStart) Play();
        }

        public void Play()
        {
            Elapsed = 0f; next = 0; Running = true; ramps.Clear();
            steps.Sort((a, b) => a.time.CompareTo(b.time));
            if (musicSource != null && music != null)
            {
                musicSource.clip = music; musicSource.loop = true; musicSource.volume = 0f; musicSource.Play();
            }
            Fire();
        }

        void Update()
        {
            if (!Running) return;
            Elapsed += Time.deltaTime;
            Fire();
            if (musicSource != null && musicSource.isPlaying)
            {
                float target = voiceSource != null && voiceSource.isPlaying ? duckedVolume : musicVolume;
                float fadeIn = musicFadeIn > 0 ? Mathf.Clamp01(Elapsed / musicFadeIn) : 1f;
                musicSource.volume = Mathf.MoveTowards(musicSource.volume, target * fadeIn, Time.deltaTime * 0.8f);
            }
            for (int i = ramps.Count - 1; i >= 0; i--)
            {
                var r = ramps[i];
                float k = r.dur > 0 ? Mathf.Clamp01((Elapsed - r.t0) / r.dur) : 1f;
                r.l.intensity = Mathf.Lerp(r.from, r.to, k * k * (3 - 2 * k));
                if (k >= 1f) ramps.RemoveAt(i);
            }
            if (next >= steps.Count && ramps.Count == 0 && (voiceSource == null || !voiceSource.isPlaying)) Running = false;
        }

        void Fire()
        {
            while (next < steps.Count && steps[next].time <= Elapsed)
            {
                var s = steps[next++];
                if (boss != null && !string.IsNullOrEmpty(s.state))
                {
                    boss.SetFloat("Speed", s.speed);
                    if (s.fade > 0f) boss.CrossFade(s.state, s.fade, 0, 0f); else boss.Play(s.state, 0, 0f);
                }
                var clip = polish && s.voicePL != null ? s.voicePL : s.voiceEN;
                if (clip != null && voiceSource != null) { voiceSource.Stop(); voiceSource.clip = clip; voiceSource.Play(); }
                if (s.light != null)
                {
                    s.light.enabled = true;
                    ramps.Add((s.light, s.light.intensity, s.lightTarget, Elapsed, s.lightRamp));
                }
            }
        }
    }
}
