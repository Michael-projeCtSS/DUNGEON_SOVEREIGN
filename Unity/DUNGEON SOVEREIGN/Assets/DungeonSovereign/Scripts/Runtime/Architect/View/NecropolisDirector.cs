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
            // CP037 (AUD-07 ambience): room ambience loops (silent where the local bank has no clips)
            if (!FindAnyObjectByType<Audio.Ambience.AmbienceDirector>()) gameObject.AddComponent<Audio.Ambience.AmbienceDirector>().world = world;
            if (!FindAnyObjectByType<CombatVfx>()) gameObject.AddComponent<CombatVfx>().runner = runner;
            if (!FindAnyObjectByType<CombatLighting>()) { var cl = gameObject.AddComponent<CombatLighting>(); cl.runner = runner; cl.world = world; }
            if (!FindAnyObjectByType<UI.Hud.DsHud>()) { var h = gameObject.AddComponent<UI.Hud.DsHud>(); h.runner = runner; }
            if (!FindAnyObjectByType<Presentation.ClassLoadoutToggle>()) gameObject.AddComponent<Presentation.ClassLoadoutToggle>();   // CP044 VIS: F6 class loadouts
            // VIS-02 (U09): HUD V2 prototypes A/B/C - off by default (legacy HUD stays), F4 cycles the layouts, F5 the faction
            if (!FindAnyObjectByType<UI.Hud.SovHud>()) { var v = gameObject.AddComponent<UI.Hud.SovHud>(); v.runner = runner; v.director = this; }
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
            var enc = runner ? runner.encounter : null;
            if (framingV2 && enc && enc.Sim != null && enc.Sim.outcome == CombatOutcome.Running)
            {
                // CP036: only living heroes count (fallen bodies used to pull the framing away from the fight)
                var alive = enc.actors.Values.Where(a => a.t && a.c.side == Side.Party && a.c.Alive).Select(a => a.t.position).ToList();
                if (alive.Count > 0) heroes = alive;
            }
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
            cam.transform.SetPositionAndRotation(f + safeShift + Vector3.up * 1.2f - rot * Vector3.forward * distance * zoomOut, rot);
            KeepPartyInSafeArea(heroes, rot);
            Focus.position = f + safeShift;
        }

        [Tooltip("CP032: viewport band kept free of the party (bottom HUD bar, top boss frame).")]
        public float safeBottom = 0.27f, safeTop = 0.86f;
        [Tooltip("CP036: side margins of the safe area.")]
        public float safeLeft = 0.06f, safeRight = 0.94f;
        /// <summary>CP036 framing: living heroes only, side margins, temporary zoom-out when the party does not fit. False = CP032.</summary>
        public static bool framingV2 = true;
        Vector3 safeShift;
        float zoomOut = 1f;
        /// <summary>CP036 probe: at 1.35x the party was still taller than the safe band in 66% of the frames.</summary>
        public const float MaxZoomOut = 1.7f;
        public float ZoomOut => zoomOut;

        /// <summary>CP032 (UI-04): shifts the framing so every living hero stays between the HUD bar and the boss frame.
        /// CP036: also between the side margins, and pulls the camera back (up to MaxZoomOut) while the party is wider or taller
        /// than the safe area, relaxing once it fits with room to spare.</summary>
        /// <summary>CP036: the safe area follows the HUD theme (PD-003 open): A and C keep a bottom bar, B puts the hero cards
        /// in a left column (x < 0.19) and has no bottom bar. Only theme A is measured by the CP036 probe.</summary>
        void SafeAreaForTheme()
        {
            var hud = UI.Hud.DsHud.Instance;
            string t = hud ? hud.theme : "A";
            if (t == appliedTheme) return;
            appliedTheme = t;
            if (t == "B") { safeLeft = 0.22f; safeRight = 0.82f; safeBottom = 0.12f; safeTop = 0.86f; }
            else { safeLeft = 0.06f; safeRight = 0.94f; safeBottom = 0.27f; safeTop = 0.86f; }
        }
        string appliedTheme;

        void KeepPartyInSafeArea(List<Vector3> heroes, Quaternion rot)
        {
            if (framingV2) SafeAreaForTheme();
            float want = 0f, side = 0f;
            var c = cam;
            float loX = 1f, hiX = 0f, lo = 1f, hi = 0f;
            if (c && heroes != null && heroes.Count > 0)
            {
                foreach (var h in heroes) { var v = c.WorldToViewportPoint(h + Vector3.up); if (v.z <= 0) continue; lo = Mathf.Min(lo, v.y); hi = Mathf.Max(hi, v.y); loX = Mathf.Min(loX, v.x); hiX = Mathf.Max(hiX, v.x); }
                if (framingV2 && lo < safeBottom && hi > safeTop) want = (lo + hi - safeBottom - safeTop) * 0.5f;   // both edges: centre
                else if (lo < safeBottom) want = -(safeBottom - lo);            // too low: move the view towards the camera (party rises)
                else if (hi > safeTop) want = hi - safeTop;
                if (framingV2)
                {
                    if (loX < safeLeft && hiX <= safeRight) side = -(safeLeft - loX);
                    else if (hiX > safeRight && loX >= safeLeft) side = hiX - safeRight;
                    bool tooWide = hiX - loX > safeRight - safeLeft - 0.04f, tooTall = hi - lo > safeTop - safeBottom - 0.04f;
                    bool roomy = hiX - loX < (safeRight - safeLeft) * 0.7f && hi - lo < (safeTop - safeBottom) * 0.7f;
                    float zTarget = tooWide || tooTall ? Mathf.Min(MaxZoomOut, zoomOut + 0.25f) : roomy ? 1f : zoomOut;
                    zoomOut = Mathf.Lerp(zoomOut, zTarget, 1 - Mathf.Exp(-1.5f * RealDelta));
                }
                else zoomOut = 1f;
            }
            var fwd = rot * Vector3.forward; fwd.y = 0; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
            var right = rot * Vector3.right; right.y = 0; right = right.sqrMagnitude > 1e-4f ? right.normalized : Vector3.right;
            float span = distance * zoomOut;
            var target = safeShift + fwd * want * span * 0.9f + right * side * span * 1.1f;
            if (want == 0f && side == 0f) target = Vector3.Lerp(safeShift, Vector3.zero, 0.02f);   // relax slowly when everybody is visible
            safeShift = Vector3.Lerp(safeShift, Vector3.ClampMagnitude(target, span * 0.5f), 1 - Mathf.Exp(-4f * RealDelta));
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
