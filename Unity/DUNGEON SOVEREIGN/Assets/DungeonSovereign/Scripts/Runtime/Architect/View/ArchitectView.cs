using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Dungeon;
using UnityEngine;

namespace DungeonSovereign.Architect.View
{
    /// <summary>
    /// Builds the scene from a <see cref="DungeonLayout"/> with the U04 crypt kit: floors per cell, walls on closed
    /// boundary edges, passages where two rooms connect, gates/doors/secret walls for progression locks, the entrance
    /// portal, piers on wall ends and corners, wall dressing, the player's content, monster groups, bosses and the
    /// synergy link layer. The layout is the source of truth: Build() clears and rebuilds everything.
    /// </summary>
    public sealed class ArchitectView : MonoBehaviour
    {
        public ArchitectCatalog catalog;
        public ArchitectPrefabs prefabs;
        public bool showLinks = true;
        public bool showUnits = true;
        public bool showEffects = true;
        public readonly Dictionary<string, List<Transform>> roomEffects = new();   // room id -> VFX instances

        public Transform Root { get; private set; }
        public LayoutGeometry Geometry { get; private set; }
        public SynergyReport Synergies { get; private set; }
        public readonly Dictionary<string, Transform> rooms = new();
        public readonly Dictionary<string, List<Transform>> lockVisuals = new();   // lock id -> gate/door/secret wall
        public readonly Dictionary<string, List<Transform>> groupObjects = new();
        public readonly Dictionary<string, Transform> bossObjects = new();
        public readonly List<Transform> walls = new();
        public int ModuleCount { get; private set; }

        const int FloorLayer = 8, WallLayer = 9;      // U04CryptBuilder.EnsureLayers

        static readonly Color[] FamilyColors =
        {
            new(0.95f, 0.45f, 0.25f),   // Combat
            new(0.45f, 0.95f, 0.75f),   // Ritual
            new(0.95f, 0.8f, 0.35f),    // Economy
            new(0.7f, 0.5f, 1f),        // Special
            new(0.6f, 0.7f, 0.8f),      // Connector
        };

        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        public void Clear()
        {
            if (Root != null) { if (Application.isPlaying) Destroy(Root.gameObject); else DestroyImmediate(Root.gameObject); }
            Root = null; rooms.Clear(); roomEffects.Clear(); lockVisuals.Clear(); groupObjects.Clear(); bossObjects.Clear(); walls.Clear(); ModuleCount = 0;
        }

        public void Build(DungeonLayout layout, ExpeditionState expedition = null)
        {
            Clear();
            Root = new GameObject("Dungeon_" + layout.id).transform;
            Root.SetParent(transform, false);
            Geometry = new LayoutGeometry(layout, catalog);
            Synergies = SynergyEvaluator.Evaluate(layout, catalog, Geometry);
            var arch = Group("Architecture");
            foreach (var r in Geometry.rooms.Values)
            {
                var g = new GameObject($"{r.Id} · {layout.Room(r.Id).displayName ?? r.def.displayName}").transform;
                g.SetParent(arch, false); rooms[r.Id] = g;
            }
            BuildFloors(layout);
            BuildEdges(layout, expedition);
            BuildContent(layout);
            if (showUnits) BuildUnits(layout);
            if (showLinks) BuildLinks(layout);
            if (showEffects) BuildEffects(layout);
        }

        // ------------------------------------------------------------------ VFX: ambience and visible synergy effects
        void Fx(string id, Vector3 pos, string roomId, Transform parent, float scale = 1f)
        {
            var t = Spawn(prefabs.Effect(id), pos, 0, parent, $"VFX {id}");
            if (t == null) return;
            t.localScale = Vector3.one * scale;
            if (!roomEffects.TryGetValue(roomId, out var l)) roomEffects[roomId] = l = new();
            l.Add(t);
        }

        void BuildEffects(DungeonLayout layout)
        {
            var fx = Group("Effects");
            fx.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
            var fed = new HashSet<string>(Synergies.results.Where(x => x.IsActive && x.def.effects.Any(e => e.kind is EffectKind.Reinforcements or EffectKind.UnlockUnit
                                   or EffectKind.UnlockElite or EffectKind.BossAbility)).SelectMany(x => x.matches.SelectMany(m => m)));
            foreach (var r in Geometry.rooms.Values)
            {
                var c = Centre(r);
                if (!r.IsCorridor && r.cells.Count >= 4) Fx("DUST", c, r.Id, fx, Mathf.Clamp(Mathf.Sqrt(r.cells.Count) / 3.5f, 0.6f, 1.6f));
                foreach (var kv in r.cells.Where(k => k.Value == CellKind.Chasm)) Fx("MIST", GridMath.CellCenter(kv.Key) + Vector3.down * 2.5f, r.Id, fx, 0.4f);
                if (r.RoomType is "crypt" or "sanctuary" or "ritual_chamber") Fx("MIST", c, r.Id, fx, 0.7f);
                if (r.RoomType == "forge") { Fx("FIRE", c + new Vector3(0.6f, 0, 0.6f), r.Id, fx); Fx("SMOKE", c + new Vector3(0.6f, 1.2f, 0.6f), r.Id, fx); Fx("SPARKS", c + new Vector3(-0.6f, 0.9f, 0), r.Id, fx); }
                bool necro = r.inst.specializationId is "necromancy" or "soul_magic" || (fed.Contains(r.Id) && r.RoomType is "crypt" or "boss_arena" or "sanctuary" or "ritual_chamber");
                if (necro) Fx("NECROMANCY", c + Vector3.up * 0.05f, r.Id, fx);
            }
            foreach (var inst in layout.rooms)
            {
                if (!Geometry.rooms.TryGetValue(inst.id, out var r)) continue;
                foreach (var p in inst.placements.Where(p => p.defId is "ritual_circle" or "rune_trap"))
                    Fx("RUNES", r.LocalToWorld(p.local) + Vector3.up * 0.06f, r.Id, fx, p.defId == "rune_trap" ? 0.6f : 1f);
            }
        }

        Transform Group(string name) { var t = new GameObject(name).transform; t.SetParent(Root, false); return t; }

        Transform Spawn(GameObject prefab, Vector3 pos, float yaw, Transform parent, string name = null)
        {
            if (prefab == null) return null;
            var go = Instantiate(prefab, pos, Quaternion.Euler(0, yaw, 0), parent);
            if (name != null) go.name = name;
            ModuleCount++;
            return go.transform;
        }

        Transform Module(string id, Vector3 pos, float yaw, Transform parent) => Spawn(prefabs.Module(id), pos, yaw, parent);

        static int Hash(Vector2Int c, int salt = 0) { unchecked { int h = c.x * 73856093 ^ c.y * 19349663 ^ salt * 83492791; return h & 0x7fffffff; } }

        // ------------------------------------------------------------------ floors
        void BuildFloors(DungeonLayout layout)
        {
            foreach (var r in Geometry.rooms.Values)
            {
                var parent = rooms[r.Id];
                foreach (var kv in r.cells)
                {
                    var p = GridMath.CellCenter(kv.Key);
                    int h = Hash(kv.Key) % 100;
                    switch (kv.Value)
                    {
                        case CellKind.Floor:
                            Module(r.IsCorridor && h < 20 ? "FLOOR_GRATE" : h < 50 ? "FLOOR_A" : h < 85 ? "FLOOR_B" : "FLOOR_C", p, 90 * (h % 4), parent); break;
                        case CellKind.Raised: Module("FLOOR_RAISED", p, 0, parent); break;
                        case CellKind.Bridge: Module("FLOOR_GRATE", p, 0, parent); break;
                        case CellKind.Chasm: Chasm(p, parent); break;
                    }
                }
            }
        }

        static Material chasmMat;
        void Chasm(Vector3 p, Transform parent)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Kill(q.GetComponent<Collider>());
            q.name = "Chasm"; q.transform.SetParent(parent, false);
            q.transform.SetPositionAndRotation(p + Vector3.down * 7f, Quaternion.Euler(90, 0, 0)); q.transform.localScale = Vector3.one * 2f;
            if (chasmMat == null)
            {
                chasmMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "M_Chasm" };
                chasmMat.SetColor("_BaseColor", new Color(0.01f, 0.012f, 0.02f));
            }
            q.GetComponent<Renderer>().sharedMaterial = chasmMat;
        }

        // ------------------------------------------------------------------ walls, passages, locks, piers
        struct Opening { public ResolvedRoom r; public Vector2Int c; public Dir d; public Connection k; }

        void BuildEdges(DungeonLayout layout, ExpeditionState s)
        {
            var vertex = new Dictionary<Vector2Int, List<Vector3>>();
            void Mark(Vector2Int v, Vector3 n) { if (!vertex.TryGetValue(v, out var l)) vertex[v] = l = new(); l.Add(n); }
            var seen = new HashSet<(Vector2Int, Dir)>();
            var openings = new List<Opening>();
            var portalCover = new HashSet<(Vector2Int, Dir)>();

            foreach (var (room, door) in Geometry.unusedDoorways.Where(u => u.door.kind == DoorwayKind.Portal))
            {
                var t = GridMath.Tangent(door.side);
                foreach (var o in new[] { -1, 0, 1 }) portalCover.Add(GridMath.CanonicalEdge(door.cell + t * o, door.side));
                var pos = GridMath.EdgeCenter(door.cell, door.side);
                var pt = Module("PORTAL", pos, GridMath.EdgeYawFacingInto(door.side), rooms[room.Id]);
                var n = Normal(door.side); var along = Along(door.side);
                var mid = Mid(door.cell, door.side);
                Mark(mid + along * 3, n); Mark(mid - along * 3, n);
            }

            foreach (var r in Geometry.rooms.Values)
                foreach (var c in r.cells.Keys)
                    for (int i = 0; i < 4; i++)
                    {
                        var d = (Dir)i; var nb = c + GridMath.Step(d);
                        if (r.cells.ContainsKey(nb)) continue;
                        var key = GridMath.CanonicalEdge(c, d);
                        if (!seen.Add(key) || portalCover.Contains(key)) continue;
                        var k = Geometry.connections.FirstOrDefault(x => (x.cellA == c && x.dirFromA == d) || (x.cellA == nb && x.dirFromA == GridMath.Opposite(d)));
                        if (k != null) { openings.Add(new Opening { r = r, c = c, d = d, k = k }); continue; }
                        if (r.cells[c] == CellKind.Chasm && Geometry.RoomAt(nb) == null) { }   // the abyss still has a wall
                        var w = Module(WallId(r, c, d), GridMath.EdgeCenter(c, d), GridMath.EdgeYawFacingInto(d), rooms[r.Id]);
                        if (w != null) { walls.Add(w); Tag(w, WallLayer); }
                        var mid = Mid(c, d); var al = Along(d);
                        Mark(mid + al, Normal(d)); Mark(mid - al, Normal(d));
                    }

            // pair neighbouring openings between the same two rooms into one PASSAGE (3 m opening)
            var used = new bool[openings.Count];
            for (int i = 0; i < openings.Count; i++)
            {
                if (used[i]) continue;
                var o = openings[i]; var t = GridMath.Tangent(o.d);
                int j = -1;
                for (int q = i + 1; q < openings.Count && j < 0; q++)
                {
                    var x = openings[q];
                    if (!used[q] && x.r == o.r && x.d == o.d && x.k.Joins(o.k.a.Id, o.k.b.Id) && (x.c == o.c + t || x.c == o.c - t)) j = q;
                }
                var parent = rooms[o.r.Id];
                var n = Normal(o.d); var mid = Mid(o.c, o.d); var al = Along(o.d);
                used[i] = true;
                Vector3 pos; bool wide = false;
                if (j > i)
                {
                    used[j] = true;
                    var other = openings[j];
                    pos = (GridMath.EdgeCenter(o.c, o.d) + GridMath.EdgeCenter(other.c, other.d)) * 0.5f;
                    var m2 = Mid(other.c, other.d);
                    var lo = (mid - m2).sqrMagnitude > 0 ? (mid.x + mid.y < m2.x + m2.y ? mid : m2) : mid;
                    var hi = lo == mid ? m2 : mid;
                    var dirv = hi - lo; var unit = new Vector2Int(System.Math.Sign(dirv.x), System.Math.Sign(dirv.y));
                    Mark(lo - unit, n); Mark(hi + unit, n);
                    Module("PASSAGE", pos, GridMath.EdgeYawFacingInto(o.d), parent);
                    wide = true;
                }
                else
                {
                    pos = GridMath.EdgeCenter(o.c, o.d);
                    Mark(mid + al, n); Mark(mid - al, n);
                }
                foreach (var l in ExpeditionRules.LocksOn(layout, o.k))
                    LockVisual(layout, l, o, pos, wide, s, parent);
            }

            // piers: corners where walls meet at right angles, pilasters on wall ends and every other joint
            var piers = Group("Piers");
            foreach (var kv in vertex)
            {
                var v = kv.Key; var ns = kv.Value;
                bool perpendicular = ns.Any(a => ns.Any(b => Mathf.Abs(Vector3.Dot(a, b)) < 0.1f));
                bool end = ns.Count == 1;
                bool rhythm = ((v.x + v.y) / 2 & 1) == 0;
                if (!perpendicular && !end && !rhythm && ns.Count < 3) continue;
                var avg = ns.Aggregate(Vector3.zero, (acc, x) => acc + x); if (avg.sqrMagnitude < 1e-3f) avg = ns[0];
                float yaw = Mathf.Round(Mathf.Atan2(avg.x, avg.z) * Mathf.Rad2Deg / 90f) * 90f;
                var p = Module(perpendicular ? "CORNER" : "PILASTER", new Vector3(v.x, 0, v.y), yaw, piers);
                if (p != null) Tag(p, WallLayer);
            }

            // wall dressing: torches every third wall, banners in combat halls
            int idx = 0;
            foreach (var w in walls)
            {
                var mod = w.GetComponent<DungeonModule>();
                if (mod == null || mod.assetId.EndsWith("RUIN")) continue;
                idx++;
                bool niche = mod.assetId.EndsWith("NICHE");
                if (idx % 3 == 0 && !niche) Mount("TORCH", w, new Vector3(0, 2.55f, 0.36f));
                else if (idx % 7 == 2 && !niche && w.parent.name.Contains("arena")) Mount("BANNER", w, new Vector3(0, 4.25f, 0.36f));
            }
        }

        static Vector2Int Mid(Vector2Int c, Dir d) { var s = GridMath.Step(d); return new Vector2Int(c.x * 2 + s.x, c.y * 2 + s.y); }
        static Vector2Int Along(Dir d) { var s = GridMath.Step(d); return new Vector2Int(Mathf.Abs(s.y), Mathf.Abs(s.x)); }
        static Vector3 Normal(Dir d) { var s = GridMath.Step(d); return new Vector3(-s.x, 0, -s.y); }

        string WallId(ResolvedRoom r, Vector2Int c, Dir d)
        {
            int h = Hash(c, (int)d + 7) % 100;
            if (r.IsCorridor) return (d is Dir.E or Dir.W ? c.y : c.x) % 2 == 0 ? "WALL_NICHE" : "WALL_A";
            if (r.RoomType is "crypt" or "sanctuary") return h < 45 ? "WALL_NICHE" : h < 75 ? "WALL_A" : "WALL_B";
            // WALL_RUIN spills rubble up to 1.5 m into the room: only in rooms at least 4 cells across both ways
            bool roomy = r.cells.Keys.Max(k => k.x) - r.cells.Keys.Min(k => k.x) >= 3 && r.cells.Keys.Max(k => k.y) - r.cells.Keys.Min(k => k.y) >= 3;
            if (r.RoomType is "vault" or "mimic_chamber") return roomy && h < 30 ? "WALL_RUIN" : "WALL_B";
            return h < 55 ? "WALL_A" : h < 88 ? "WALL_B" : "WALL_NICHE";
        }

        void Mount(string id, Transform wall, Vector3 local)
        {
            var p = prefabs.Module(id); if (p == null) return;
            var go = Instantiate(p, wall); go.transform.localPosition = local; go.transform.localRotation = Quaternion.identity; ModuleCount++;
        }

        void LockVisual(DungeonLayout layout, PassageLock l, Opening o, Vector3 pos, bool wide, ExpeditionState s, Transform parent)
        {
            bool open = ExpeditionRules.Eval(l.condition, s?.completedNodes ?? new List<string>(), s?.activeMechanisms ?? new List<string>());
            float yaw = GridMath.EdgeYawFacingInto(o.d);
            Transform t = null;
            switch (l.visual)
            {
                case DoorwayKind.Secret:
                    t = Module(wide ? "WALL_B" : "WALL_NICHE", pos, yaw, parent);       // a wall until the mechanism opens it
                    if (t && wide) t.localScale = new Vector3(2f, 1f, 1f);
                    break;
                case DoorwayKind.Door:
                    t = Module("DOOR", pos, yaw, parent);
                    if (t && open) SetDoor(t, 80f);
                    break;
                default:
                    t = Module("GATE", pos, yaw, parent);
                    if (t && open) SetGate(t, true);
                    break;
            }
            if (t == null) return;
            if (!wide && l.visual != DoorwayKind.Secret) t.localScale = new Vector3(0.62f, 1f, 1f);       // TECHNICAL PLACEHOLDER: no 1-cell passage module yet
            t.name = $"Lock {l.id} ({l.visual})";
            // the navmesh is baked without lock visuals; a carving obstacle closes the passage while the lock holds
            var mod = t.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>(); mod.ignoreFromBuild = true;
            var ob = t.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            ob.shape = UnityEngine.AI.NavMeshObstacleShape.Box; ob.carving = true; ob.carveOnlyStationary = false;
            ob.center = new Vector3(0, 2f, 0); ob.size = new Vector3(wide ? 4.2f / t.localScale.x : 2.4f / t.localScale.x, 4f, 1.2f);
            ob.enabled = !open;
            if (open && l.visual == DoorwayKind.Secret) t.gameObject.SetActive(false);
            if (!lockVisuals.TryGetValue(l.id, out var list)) lockVisuals[l.id] = list = new();
            list.Add(t);
        }

        public static void SetDoor(Transform door, float angle)
        {
            foreach (var t in door.GetComponentsInChildren<Transform>())
            {
                if (t.name.EndsWith("_DoorL")) t.localRotation = Quaternion.Euler(0, angle, 0);
                if (t.name.EndsWith("_DoorR")) t.localRotation = Quaternion.Euler(0, -angle, 0);
            }
        }

        public static void SetGate(Transform gate, bool open)
        {
            foreach (var t in gate.GetComponentsInChildren<Transform>())
                if (t.name.EndsWith("_Gate")) t.localPosition = new Vector3(t.localPosition.x, open ? 3.6f : 0f, t.localPosition.z);
        }

        /// <summary>Open the visuals of every lock whose condition now holds (expedition progress).</summary>
        public void RefreshLocks(DungeonLayout layout, ExpeditionState s)
        {
            foreach (var l in layout.progression.locks)
            {
                if (!lockVisuals.TryGetValue(l.id, out var list)) continue;
                bool open = ExpeditionRules.Eval(l.condition, s.completedNodes, s.activeMechanisms);
                foreach (var t in list)
                {
                    if (t == null) continue;
                    if (l.visual == DoorwayKind.Secret) t.gameObject.SetActive(!open);
                    else if (l.visual == DoorwayKind.Door) SetDoor(t, open ? 80f : 0f);
                    else SetGate(t, open);
                    foreach (var c in t.GetComponentsInChildren<Collider>()) if (c.name.EndsWith("_Gate") || c.name.EndsWith("_DoorL") || c.name.EndsWith("_DoorR")) c.enabled = !open;
                    var obstacle = t.GetComponent<UnityEngine.AI.NavMeshObstacle>();
                    if (obstacle) obstacle.enabled = !open;
                }
            }
        }

        static void Tag(Transform t, int layer) { foreach (var x in t.GetComponentsInChildren<Transform>(true)) if (x.gameObject.layer == 0) x.gameObject.layer = layer; }

        // ------------------------------------------------------------------ content
        void BuildContent(DungeonLayout layout)
        {
            foreach (var inst in layout.rooms)
            {
                if (!Geometry.rooms.TryGetValue(inst.id, out var r)) continue;
                foreach (var p in inst.placements)
                {
                    var def = catalog.Placeable(p.defId);
                    if (def == null) continue;
                    var t = Spawn(prefabs.Get(def.prefabPath), r.LocalToWorld(p.local), r.LocalYawToWorld(p.yaw), rooms[inst.id], $"{def.displayName} [{p.id}]");
                    if (t == null) continue;
                    if (def.kind == PlaceableKind.Trap) t.gameObject.layer = FloorLayer;
                }
            }
        }

        // ------------------------------------------------------------------ monsters and bosses
        void BuildUnits(DungeonLayout layout)
        {
            var units = Group("Encounters");
            units.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
            foreach (var g in layout.groups)
            {
                if (!Geometry.rooms.TryGetValue(g.roomId ?? "", out var r)) continue;
                var list = groupObjects[g.id] = new List<Transform>();
                var gr = new GameObject($"Group {g.id} · {g.label}").transform; gr.SetParent(units, false);
                foreach (var m in g.members)
                {
                    var def = catalog.Unit(m.unitId);
                    var pos = r.LocalToWorld(g.local + m.offset);
                    var t = Spawn(def != null ? prefabs.Get(def.prefabPath) : null, pos, r.LocalYawToWorld(180f), gr, def?.displayName ?? m.unitId)
                         ?? Placeholder(pos, 1.8f, 0.4f, gr, m.unitId, new Color(0.6f, 0.6f, 0.65f));
                    list.Add(t);
                }
            }
            foreach (var b in layout.bosses)
            {
                if (!Geometry.rooms.TryGetValue(b.roomId ?? "", out var r)) continue;
                var def = catalog.Boss(b.bossId);
                var pos = r.LocalToWorld(b.local);
                var t = Spawn(def != null ? prefabs.Get(def.prefabPath) : null, pos, r.LocalYawToWorld(b.yaw + 180f), units, $"Boss {b.id} · {def?.displayName}")
                     ?? Placeholder(pos, 3f, 0.9f, units, b.bossId, new Color(0.8f, 0.3f, 0.3f));
                if (def != null && def.height > 2.4f) t.localScale *= def.height / 2.4f;      // stand-in characters are ~2.4 m tall
                bossObjects[b.id] = t;
                int bonus = b.abilities.Count(a => catalog.Ability(a) is { } ad && !string.IsNullOrEmpty(ad.requiresUnlock));
                if (bonus > 0) Ring(pos + Vector3.up * 0.05f, 1.6f, new Color(0.45f, 1f, 0.8f), t, "Synergy abilities");
            }
        }

        Transform Placeholder(Vector3 pos, float h, float rad, Transform parent, string name, Color c)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name + " (TECHNICAL PLACEHOLDER)";
            go.transform.SetParent(parent, false); go.transform.position = pos + Vector3.up * h * 0.5f;
            go.transform.localScale = new Vector3(rad * 2, h * 0.5f, rad * 2);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        // ------------------------------------------------------------------ synergy link layer
        void BuildLinks(DungeonLayout layout)
        {
            var links = Group("SynergyLinks");
            links.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
            int n = 0;
            foreach (var res in Synergies.results.Where(x => x.IsActive))
            {
                var col = res.def.isComplex ? new Color(0.42f, 0.26f, 0.7f) : new Color(0.16f, 0.62f, 0.48f);
                col *= Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(res.strength));
                foreach (var match in res.matches)
                {
                    var pts = match.Select(id => Geometry.rooms.TryGetValue(id, out var r) ? Centre(r) : (Vector3?)null).Where(p => p.HasValue).Select(p => p.Value).ToList();
                    for (int i = 1; i < pts.Count; i++) Arc(pts[0], pts[i], col, links, $"{res.def.id} {match[0]}→{match[i]}");
                    foreach (var p in pts) Ring(p + Vector3.up * 0.04f, 1.2f, col, links, res.def.id);
                    n++;
                }
            }
            foreach (var ch in layout.channels)
                if (Geometry.rooms.TryGetValue(ch.roomA, out var a) && Geometry.rooms.TryGetValue(ch.roomB, out var b))
                    Arc(Centre(a), Centre(b), new Color(0.2f, 0.32f, 0.7f), links, "Channel " + ch.kind, 6f, 0.1f);
        }

        static readonly Dictionary<Color, Material> glow = new();
        /// <summary>Additive unlit glow (URP particles shader) for the link layer.</summary>
        public static Material Glow(Color c)
        {
            if (glow.TryGetValue(c, out var m) && m) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "M_Glow" };
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 2);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0); m.renderQueue = 3100;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_BLENDMODE_ADD");
            m.SetColor("_BaseColor", c);
            return glow[c] = m;
        }

        static Vector3 Centre(ResolvedRoom r)
        {
            var c = r.Centroid; var cell = new Vector2Int(Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.y));
            float y = r.cells.TryGetValue(cell, out var k) && k == CellKind.Raised ? GridMath.LevelHeight : 0f;
            return new Vector3(c.x * GridMath.Cell, y, c.y * GridMath.Cell);
        }

        void Arc(Vector3 a, Vector3 b, Color c, Transform parent, string name, float lift = 4.5f, float width = 0.12f)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            const int N = 24; lr.positionCount = N;
            for (int i = 0; i < N; i++)
            {
                float t = i / (N - 1f);
                lr.SetPosition(i, Vector3.Lerp(a, b, t) + Vector3.up * (0.6f + lift * 4f * t * (1 - t)));
            }
            lr.widthMultiplier = width; lr.sharedMaterial = Glow(c);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.numCapVertices = 2;
        }

        void Ring(Vector3 centre, float radius, Color c, Transform parent, string name)
        {
            var go = new GameObject("Ring " + name); go.transform.SetParent(parent, true); go.transform.position = centre;
            var lr = go.AddComponent<LineRenderer>();
            const int N = 40; lr.positionCount = N; lr.loop = true; lr.useWorldSpace = false;
            for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N; lr.SetPosition(i, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius); }
            lr.widthMultiplier = 0.08f; lr.sharedMaterial = Glow(c);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
