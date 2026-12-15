using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonSovereign.Cameras
{
    /// <summary>
    /// Keeps the fight readable under the 2.5D camera in monumental, roofed architecture. Hidden renderers keep
    /// casting shadows (ShadowsOnly), so the light in the room does not change.
    ///
    /// CP029 rewrite — semantic, not height-only:
    ///  • FLOOR, STAIRS, WALKABLE_PLATFORM, BRIDGE are never hidden (CP028 hid whole staircases: their bounds rise
    ///    above the party's head at the foot of a flight).
    ///  • WALL, ROOF, CEILING may be hidden: roofs/ceilings above the focus, walls in the camera → focus corridor or
    ///    building masses the focus stands inside of.
    ///  • PILLAR only when it really stands in a narrower corridor in front of the focus.
    ///  • DECORATION only on real occlusion (its bounds cross the sight line itself) above the head.
    ///  Classes come from an <see cref="OcclusionClass"/> component, else from the module name, else from geometry.
    ///  Stability: spatial hysteresis (a hidden object needs to leave a wider corridor to come back), temporal
    ///  hysteresis (hide after <see cref="hideDelay"/>, show after <see cref="showDelay"/>) and a smoothed floor
    ///  height, so walking a flight of stairs or zooming does not make architecture blink.
    /// </summary>
    public sealed class OcclusionFader : MonoBehaviour
    {
        public Transform focus;
        public Transform[] roots;
        [Tooltip("Radius of the camera → focus corridor kept clear of walls (metres).")]
        public float corridor = 3.5f;
        [Tooltip("Anything whose bottom is this far above the focus is a ceiling (metres).")]
        public float ceiling = 5.5f;
        [Tooltip("Ceilings within this horizontal distance of the focus are hidden (metres).")]
        public float ceilingRadius = 48f;
        [Tooltip("Walls and pillars this tall above the focus' feet are candidates (metres).")]
        public float wallHeight = 2.6f;
        [Tooltip("A hidden object must clear the corridor by this much more before it comes back (metres).")]
        public float showMargin = 1.5f;
        [Tooltip("Seconds an object must be in the way before it is hidden.")]
        public float hideDelay = 0.08f;
        [Tooltip("Seconds an object must be clear before it is shown again.")]
        public float showDelay = 0.45f;
        public bool active = true;
        public int Hidden { get; private set; }
        public int Count => entries.Count;

        struct Entry { public Renderer r; public ShadowCastingMode mode; public OcclusionKind kind; public bool hidden; public float pending; }
        readonly List<Entry> entries = new();
        float floorY; bool floorInit;

        public void Collect()
        {
            Restore();
            entries.Clear();
            if (roots == null) return;
            foreach (var root in roots)
            {
                if (!root) continue;
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var s = r.bounds.size;
                    if (Mathf.Max(s.x, s.y, s.z) < 1.5f) continue;            // small props never hide the fight
                    var kind = Classify(r);
                    if (OcclusionClass.AlwaysVisible(kind)) continue;          // walkable: never a candidate
                    entries.Add(new Entry { r = r, mode = r.shadowCastingMode, kind = kind });
                }
            }
        }

        /// <summary>Explicit component → module name → geometry.</summary>
        public static OcclusionKind Classify(Renderer r)
        {
            var oc = r.GetComponentInParent<OcclusionClass>();
            if (oc && oc.kind != OcclusionKind.Auto) return oc.kind;
            var k = ByName(r.name);                                              // the module's own name (not its group: "Bridge_Props" holds chains)
            if (k != OcclusionKind.Auto) return k;
            var b = r.bounds;                                                    // a flat slab you could stand on
            if (b.size.y < 0.6f && b.size.x * b.size.z > 4f) return OcclusionKind.WalkablePlatform;
            return OcclusionKind.Decoration;
        }

        static readonly (string key, OcclusionKind kind)[] Names =
        {
            ("Stairs", OcclusionKind.Stairs), ("Stair", OcclusionKind.Stairs), ("Flight", OcclusionKind.Stairs), ("Steps", OcclusionKind.Stairs), ("Ramp", OcclusionKind.Stairs),
            ("Bridge", OcclusionKind.Bridge),
            ("Floor", OcclusionKind.Floor), ("Emblem", OcclusionKind.Floor), ("Tile", OcclusionKind.Floor), ("Rug", OcclusionKind.Floor), ("Carpet", OcclusionKind.Floor),
            ("Landing", OcclusionKind.WalkablePlatform), ("Terrace", OcclusionKind.WalkablePlatform), ("Dais", OcclusionKind.WalkablePlatform), ("Podium", OcclusionKind.WalkablePlatform),
            ("Foundation", OcclusionKind.WalkablePlatform), ("Plinth", OcclusionKind.WalkablePlatform), ("Platform", OcclusionKind.WalkablePlatform), ("Plaza", OcclusionKind.WalkablePlatform),
            ("_Base", OcclusionKind.WalkablePlatform), ("Deck", OcclusionKind.WalkablePlatform),
            ("Vault", OcclusionKind.Roof), ("Roof", OcclusionKind.Roof), ("Dome", OcclusionKind.Roof), ("Oculus", OcclusionKind.Roof), ("Canopy", OcclusionKind.Roof),
            ("Ceiling", OcclusionKind.Ceiling),
            ("Pier", OcclusionKind.Pillar), ("Column", OcclusionKind.Pillar), ("Pillar", OcclusionKind.Pillar), ("Obelisk", OcclusionKind.Pillar),
            ("Wall", OcclusionKind.Wall), ("Facade", OcclusionKind.Wall), ("Tower", OcclusionKind.Wall), ("Gallery", OcclusionKind.Wall), ("Arcade", OcclusionKind.Wall),
            ("Buttress", OcclusionKind.Wall), ("Mass", OcclusionKind.Wall), ("Wing", OcclusionKind.Wall), ("Sanctuary", OcclusionKind.Wall), ("Portal", OcclusionKind.Wall),
            ("Niche", OcclusionKind.Wall), ("Window", OcclusionKind.Wall), ("Gate", OcclusionKind.Wall), ("Balustrade", OcclusionKind.Wall),
        };

        static OcclusionKind ByName(string n)
        {
            foreach (var (key, kind) in Names) if (n.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0) return kind;
            return OcclusionKind.Auto;
        }

        public OcclusionKind KindOf(Renderer r)
        {
            foreach (var e in entries) if (e.r == r) return e.kind;
            return Classify(r);
        }

        void OnEnable() { if (entries.Count == 0) Collect(); }
        void OnDisable() => Restore();

        public void Restore()
        {
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e.r && e.hidden) e.r.shadowCastingMode = e.mode;
                e.hidden = false; e.pending = 0; entries[i] = e;
            }
            Hidden = 0;
        }

        void LateUpdate() => Apply(Time.unscaledDeltaTime);

        public void Apply() => Apply(Time.unscaledDeltaTime);

        public void Apply(float dt)
        {
            if (!focus || !active) { if (Hidden > 0) Restore(); return; }
            Vector3 f = focus.position, cam = transform.position;
            // smoothed floor height: walking a flight of stairs must not flip ceilings step by step
            if (!floorInit || Mathf.Abs(f.y - floorY) > 8f) { floorY = f.y; floorInit = true; }
            else floorY = Mathf.Lerp(floorY, f.y, 1f - Mathf.Exp(-dt * 3f));
            var head = new Vector3(f.x, floorY + 1.6f, f.z);
            var dir = cam - head; float len = dir.magnitude; dir /= Mathf.Max(len, 0.001f);
            var ray = new Ray(head + dir * 2.5f, dir);             // start on the camera side: walls behind the party stay
            len -= 2.5f;
            int hidden = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (!e.r) continue;
                bool want = Wants(e.kind, e.r.bounds, e.hidden, head, ray, len);
                if (want != e.hidden)
                {
                    e.pending += dt;
                    if (e.pending >= (want ? hideDelay : showDelay))
                    {
                        e.r.shadowCastingMode = want ? ShadowCastingMode.ShadowsOnly : e.mode;
                        e.hidden = want; e.pending = 0;
                    }
                }
                else e.pending = 0;
                entries[i] = e;
                if (e.hidden) hidden++;
            }
            Hidden = hidden;
        }

        bool Wants(OcclusionKind kind, Bounds b, bool hiddenNow, Vector3 head, Ray ray, float len)
        {
            float m = hiddenNow ? showMargin : 0f;                 // spatial hysteresis
            float feet = head.y - 1.6f;
            if (b.max.y <= feet + wallHeight - m * 0.5f) return false;  // below the head: never in the way
            switch (kind)
            {
                case OcclusionKind.Roof:
                case OcclusionKind.Ceiling:
                {
                    float dx = Mathf.Max(0, Mathf.Max(b.min.x - head.x, head.x - b.max.x)), dz = Mathf.Max(0, Mathf.Max(b.min.z - head.z, head.z - b.max.z));
                    float rad = ceilingRadius + m * 4f;
                    if (b.min.y > feet + ceiling - m) return dx * dx + dz * dz < rad * rad;
                    return InCorridor(b, corridor + m, ray, len);
                }
                case OcclusionKind.Wall:
                    if (b.size.y > 6f && Inside(b, head, m)) return true;                 // building mass the focus is inside of
                    return InCorridor(b, corridor + m, ray, len);
                case OcclusionKind.Pillar:
                    if (b.max.y < head.y + 1f - m) return false;
                    return InCorridor(b, corridor * 0.6f + m, ray, len);
                default:                                                                   // decoration: real occlusion only
                    if (b.max.y < head.y + 0.4f - m) return false;
                    return InCorridor(b, 0.4f + m, ray, len);
            }
        }

        static bool Inside(Bounds b, Vector3 p, float m) { b.Expand(m * 2f); return b.Contains(p); }

        static bool InCorridor(Bounds b, float radius, Ray ray, float len)
        {
            b.Expand(radius);                                       // Expand grows the size: extents grow by radius / 2 (CP027 tuning)
            return b.IntersectRay(ray, out float d) && d < len;
        }
    }
}
