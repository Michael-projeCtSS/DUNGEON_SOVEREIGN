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
            [Tooltip("Object to switch on at this step (magic VFX).")]
            public GameObject activate;
            [Tooltip("Object to switch off at this step.")]
            public GameObject deactivate;
            [Tooltip("Summon to trigger at this step.")]
            public SummonGroup summon;
            [Tooltip("Move the boss root to this transform over moveTime (e.g. from the throne seat onto the step).")]
            public Transform moveTo;
            public float moveTime;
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
        (Vector3 p0, Quaternion r0, Transform to, float t0, float dur)? move;
        Vector3 homePos; Quaternion homeRot; bool home;

        void Start()
        {
            if (playOnStart) Play();
        }

        public void Play()
        {
            if (boss != null)
            {
                if (!home) { homePos = boss.transform.position; homeRot = boss.transform.rotation; home = true; }
                else boss.transform.SetPositionAndRotation(homePos, homeRot);          // replay from the seat
            }
            Elapsed = 0f; next = 0; Running = true; ramps.Clear(); move = null;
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
            if (move is { } m && boss != null)
            {
                float k = m.dur > 0 ? Mathf.Clamp01((Elapsed - m.t0) / m.dur) : 1f; k = k * k * (3 - 2 * k);
                boss.transform.SetPositionAndRotation(Vector3.Lerp(m.p0, m.to.position, k), Quaternion.Slerp(m.r0, m.to.rotation, k));
                if (k >= 1f) move = null;
            }
            if (next >= steps.Count && ramps.Count == 0 && move == null && (voiceSource == null || !voiceSource.isPlaying)) Running = false;
        }

        void Fire()
        {
            while (next < steps.Count && steps[next].time <= Elapsed)
            {
                var s = steps[next++];
                if (boss != null && !string.IsNullOrEmpty(s.state))
                {
                    boss.SetFloat("Speed", s.speed);
                    if (s.fade > 0f) boss.CrossFadeInFixedTime(s.state, s.fade, 0, 0f);   // fade in seconds
                    else { boss.Play(s.state, 0, 0f); var g = boss.GetComponent<WeaponGrip>(); if (g) g.Snap(); }   // a cut: the weapon starts where the state holds it
                }
                var clip = polish && s.voicePL != null ? s.voicePL : s.voiceEN;
                if (clip != null && voiceSource != null) { voiceSource.Stop(); voiceSource.clip = clip; voiceSource.Play(); }
                if (s.activate != null) s.activate.SetActive(true);
                if (s.deactivate != null) s.deactivate.SetActive(false);
                if (s.summon != null) s.summon.Summon();
                if (s.moveTo != null && boss != null) move = (boss.transform.position, boss.transform.rotation, s.moveTo, Elapsed, s.moveTime);
                if (s.light != null)
                {
                    s.light.enabled = true;
                    ramps.Add((s.light, s.light.intensity, s.lightTarget, Elapsed, s.lightRamp));
                }
            }
        }
    }
}
