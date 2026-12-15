using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Cameras;
using DungeonSovereign.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonSovereign.Architect.View
{
    /// <summary>
    /// CP027: runs the vertical slice in the monumental necropolis. Builds the layout, starts the party's expedition in
    /// world mode, and drives the 2.5D top-down camera (follows the party, frames the fight, mouse-wheel zoom, Q/E rotate),
    /// the wall and ceiling fader and the per-room atmosphere. Keys: Space pause, 1/2/4 time scale, Tab HUD.
    /// </summary>
    public sealed class NecropolisDirector : MonoBehaviour
    {
        public PartyRunner runner;
        public NecropolisWorld world;
        public OcclusionFader fader;
        public Camera cam;
        public bool autoStart = true;
        public float startDelay = 1f;
        [Header("Camera")]
        public float distance = 26f;
        public float minDistance = 12f, maxDistance = 60f;
        public float pitch = 55f, yaw = 18f;
        public float follow = 3f;
        public Transform Focus { get; private set; }
        public DungeonLayout Layout { get; private set; }
        Vector3 f;
        bool started;

        void Awake()
        {
            Focus = new GameObject("Necropolis Focus").transform;
            if (!cam) cam = Camera.main;
            if (fader) fader.focus = Focus;
            if (world) world.focus = Focus;
            // CP028: the living hero world off-screen and the fantasy HUD bound to it (added when the scene lacks them)
            if (!FindAnyObjectByType<WorldSimDriver>()) { var w = gameObject.AddComponent<WorldSimDriver>(); if (runner) { w.catalog = runner.catalog; w.playerPlan = runner.lordPlan; } }
            // CP030 (UI-01/AUD-01): one HUD only (UI Toolkit DsHud replaces the IMGUI FantasyHud) and the voice director
            if (!FindAnyObjectByType<Audio.Voice.VoiceDirector>()) gameObject.AddComponent<Audio.Voice.VoiceDirector>().runner = runner;
            // CP032 (AUD-07): combat sound effects from the real combat events (silent where the local bank has no clips)
            if (!FindAnyObjectByType<Audio.Sfx.SfxDirector>()) gameObject.AddComponent<Audio.Sfx.SfxDirector>().runner = runner;
            if (!FindAnyObjectByType<CombatVfx>()) gameObject.AddComponent<CombatVfx>().runner = runner;
            if (!FindAnyObjectByType<CombatLighting>()) { var cl = gameObject.AddComponent<CombatLighting>(); cl.runner = runner; cl.world = world; }
            if (!FindAnyObjectByType<UI.Hud.DsHud>()) { var h = gameObject.AddComponent<UI.Hud.DsHud>(); h.runner = runner; }
            foreach (var intro in FindObjectsByType<Characters.BossIntroSequence>(FindObjectsInactive.Include)) intro.playOnStart = false;
        }

        void Start()
        {
            if (world && world.heroStart) { f = world.heroStart.position; Focus.position = f; world.ApplyAtmosphereNow(world.RoomAt(f)); }
            if (fader) fader.Collect();
            if (autoStart) Invoke(nameof(Begin), startDelay);
        }

        public void Begin(string lordPlan) { if (runner) runner.lordPlan = lordPlan; Begin(); }

        public void Begin()
        {
            if (started || !runner) return;
            started = true;
            var cat = runner.catalog;
            Layout = ArchitectDemoLayouts.VerticalSlice(cat);
            runner.world = world;
            runner.simulateCombat = true;
            runner.Run(Layout);
        }

        void LateUpdate()
        {
            Input();
            if (!cam) return;
            var desired = f;
            var heroes = runner ? runner.heroes.Where(a => a).Select(a => a.transform.position).ToList() : null;
            if (heroes != null && heroes.Count > 0)
            {
                var pc = heroes.Aggregate(Vector3.zero, (s, v) => s + v) / heroes.Count;
                desired = pc;
                var e = runner.encounter;
                if (e && e.Sim != null && e.Sim.outcome == CombatOutcome.Running)
                {
                    // CP032: lean towards the boss / elites only (waves of summoned adds used to drag the party under the HUD)
                    var key = e.actors.Values.Where(a => a.t && a.c.side == Side.Dungeon && a.c.Alive && (a.c.isBoss || a.c.isElite)).Select(a => a.t.position).ToList();
                    if (key.Count == 0) key = e.actors.Values.Where(a => a.t && a.c.side == Side.Dungeon && a.c.Alive).Select(a => a.t.position).ToList();
                    if (key.Count > 0) desired = Vector3.Lerp(pc, key.Aggregate(Vector3.zero, (s, v) => s + v) / key.Count, 0.3f);
                }
            }
            f = Vector3.Lerp(f, desired, 1 - Mathf.Exp(-follow * RealDelta));
            var rot = Quaternion.Euler(pitch, yaw, 0);
            cam.transform.SetPositionAndRotation(f + safeShift + Vector3.up * 1.2f - rot * Vector3.forward * distance, rot);
            KeepPartyInSafeArea(heroes, rot);
            Focus.position = f + safeShift;
        }

        [Tooltip("CP032: viewport band kept free of the party (bottom HUD bar, top boss frame).")]
        public float safeBottom = 0.27f, safeTop = 0.86f;
        Vector3 safeShift;

        /// <summary>CP032 (UI-04): shifts the framing so every living hero stays between the HUD bar and the boss frame.</summary>
        void KeepPartyInSafeArea(List<Vector3> heroes, Quaternion rot)
        {
            float want = 0f;
            var c = cam;
            if (c && heroes != null && heroes.Count > 0)
            {
                float lo = 1f, hi = 0f;
                foreach (var h in heroes) { var v = c.WorldToViewportPoint(h + Vector3.up); if (v.z <= 0) continue; lo = Mathf.Min(lo, v.y); hi = Mathf.Max(hi, v.y); }
                if (lo < safeBottom) want = -(safeBottom - lo);            // too low: move the view towards the camera (party rises)
                else if (hi > safeTop) want = hi - safeTop;
            }
            var fwd = rot * Vector3.forward; fwd.y = 0; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
            var target = safeShift + fwd * want * distance * 0.9f;
            if (want == 0f) target = Vector3.Lerp(safeShift, Vector3.zero, 0.02f);   // relax slowly when everybody is visible
            safeShift = Vector3.Lerp(safeShift, Vector3.ClampMagnitude(target, distance * 0.5f), 1 - Mathf.Exp(-4f * RealDelta));
        }

        /// <summary>Real-time step that also holds under a fixed capture frame rate (recordings).</summary>
        public static float RealDelta => Time.captureFramerate > 0 ? 1f / Time.captureFramerate : Time.unscaledDeltaTime;

        void Input()
        {
            var m = Mouse.current; var k = Keyboard.current;
            if (m != null)
            {
                float s = m.scroll.ReadValue().y;
                if (Mathf.Abs(s) > 0.01f && !UI.Hud.DsHud.PointerOverUi(m.position.ReadValue())) distance = Mathf.Clamp(distance * (s > 0 ? 0.9f : 1.1f), minDistance, maxDistance);
            }
            if (k == null) return;
            if (k.qKey.isPressed) yaw -= 60 * RealDelta;
            if (k.eKey.isPressed) yaw += 60 * RealDelta;
            if (k.spaceKey.wasPressedThisFrame) Time.timeScale = Time.timeScale > 0 ? 0 : 1;
            if (k.digit1Key.wasPressedThisFrame) Time.timeScale = 1;
            if (k.digit2Key.wasPressedThisFrame) Time.timeScale = 2;
            if (k.digit4Key.wasPressedThisFrame) Time.timeScale = 4;
        }
    }
}
