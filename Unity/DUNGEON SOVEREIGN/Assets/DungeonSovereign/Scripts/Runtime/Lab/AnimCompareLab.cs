using System;
using DungeonSovereign.Cameras;
using UnityEngine;

namespace DungeonSovereign.Lab
{
    /// <summary>One character in the animation comparison (BEFORE = U03 technical placeholder clips, AFTER = method test).</summary>
    [Serializable]
    public sealed class AnimCompareEntry
    {
        public string label;
        public Animator animator;
        [Tooltip("Clip state per requested state name; empty = no such clip (the closest one is listed in fallback).")]
        public string[] states = new string[0];
        public string[] fallback = new string[0];
        [Tooltip("Weapon renderers shown only in the listed states (same order as weaponStates).")]
        public Renderer[] weapons = new Renderer[0];
        public string[] weaponStates = new string[0];
    }

    /// <summary>
    /// U03F animation lab: plays the same requested state on every entry; an entry without that clip plays its
    /// closest placeholder (Attack1H/Attack2H -> Attack, CastOffense/CastHeal -> Cast). Review tool, not gameplay.
    /// </summary>
    public sealed class AnimCompareLab : MonoBehaviour
    {
        public AnimCompareEntry[] entries = new AnimCompareEntry[0];
        public StrategyCameraController cameraController;
        public string[] requested = { "Idle", "Walk", "Run", "Attack1H", "Attack2H", "CastOffense", "CastHeal", "Hit", "Death" };
        public bool showPanel = true;
        public string Current { get; private set; } = "Idle";

        public void Play(string state)
        {
            Current = state;
            foreach (var e in entries)
            {
                if (e.animator == null) continue;
                string s = Resolve(e, state);
                if (s == "Idle" || s == "Walk" || s == "Run")
                {
                    e.animator.SetFloat("Speed", s == "Run" ? 4.5f : s == "Walk" ? 1.5f : 0f);
                    e.animator.CrossFadeInFixedTime("Locomotion", 0.2f);
                }
                else e.animator.CrossFadeInFixedTime(s, 0.1f);
                for (int i = 0; i < e.weapons.Length; i++)
                    if (e.weapons[i] != null) e.weapons[i].enabled = i < e.weaponStates.Length && e.weaponStates[i] == state;
            }
        }

        public static string Resolve(AnimCompareEntry e, string state)
        {
            int i = Array.IndexOf(e.states, state);
            if (i >= 0) return state;
            i = Array.IndexOf(e.fallback, state);
            if (i >= 0 && i + 1 < e.fallback.Length) return e.fallback[i + 1];
            return "Idle";
        }

        void Start() => Play("Idle");

        void OnGUI()
        {
            if (GUI.Button(new Rect(8, 8, 120, 24), showPanel ? "Ukryj panel" : "Panel")) showPanel = !showPanel;
            if (!showPanel) return;
            GUILayout.BeginArea(new Rect(8, 36, 260, 420), GUI.skin.box);
            GUILayout.Label("ANIMACJE · PRZED (U03 placeholder) / PO (test metody)");
            foreach (var s in requested)
                if (GUILayout.Toggle(Current == s, s, "Button") && Current != s) Play(s);
            GUILayout.EndArea();
        }
    }
}
