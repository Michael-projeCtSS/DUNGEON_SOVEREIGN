using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    public readonly struct WorldDoorway
    {
        public readonly Vector2Int cell; public readonly Dir side; public readonly DoorwayKind kind;
        public WorldDoorway(Vector2Int c, Dir s, DoorwayKind k) { cell = c; side = s; kind = k; }
    }

    /// <summary>Architecture of one room instance resolved from its template, tier, rotation and player edits.
    /// Never saved: always recomputed from the layout.</summary>
    public sealed class ResolvedRoom
    {
        public RoomInstance inst;
        public RoomTemplateDefinition def;
        public readonly Dictionary<Vector2Int, CellKind> cells = new();
        public readonly List<WorldDoorway> doorways = new();
        public readonly HashSet<Vector2Int> blockedCells = new();
        public int unitSlots, trapSlots, decorSlots;
        public bool IsCorridor => def.freeform;
        /// <summary>Passage space (corridor, bridge, entrance hall): synergies may link rooms through it.</summary>
        public bool IsConnector => def.freeform || def.family == RoomFamily.Connector;
        public string Id => inst.id;
        public string RoomType => def.roomType;

        public Vector2 Centroid
        {
            get { var s = Vector2.zero; foreach (var c in cells.Keys) s += c; return cells.Count > 0 ? s / cells.Count : s; }
        }

        public bool HasDoorway(Vector2Int c, Dir d) => doorways.Any(w => w.cell == c && w.side == d);
        public DoorwayKind DoorwayKindAt(Vector2Int c, Dir d) => doorways.FirstOrDefault(w => w.cell == c && w.side == d).kind;

        public Vector2Int LocalToCell(Vector2Int local) => inst.origin + GridMath.Rotate(local, inst.rotation);

        /// <summary>Room-local metres (template frame) to world.</summary>
        public Vector3 LocalToWorld(Vector2 local)
        {
            var r = GridMath.Rotate(local, inst.rotation);
            var o = GridMath.CellCenter(inst.origin);
            var w = new Vector3(o.x + r.x, 0, o.z + r.y);
            var cell = GridMath.WorldToCell(w);
            return cells.TryGetValue(cell, out var k) && k == CellKind.Raised ? w + Vector3.up * GridMath.LevelHeight : w;
        }

        public Vector2 WorldToLocal(Vector3 world)
        {
            var o = GridMath.CellCenter(inst.origin);
            return GridMath.Rotate(new Vector2(world.x - o.x, world.z - o.z), -inst.rotation);
        }

        public float LocalYawToWorld(float yaw) => yaw + 90f * inst.rotation;

        public Vector2Int CellOfLocal(Vector2 local) => GridMath.WorldToCell(LocalToWorld(local));

        public static ResolvedRoom Resolve(RoomInstance inst, RoomTemplateDefinition def, ArchitectCatalog cat = null)
        {
            var r = new ResolvedRoom { inst = inst, def = def };
            int rot = inst.rotation;
            void AddCell(Vector2Int local, CellKind k) => r.cells[inst.origin + GridMath.Rotate(local, rot)] = k;
            void AddDoor(DoorwaySpec d) => r.doorways.Add(new WorldDoorway(inst.origin + GridMath.Rotate(d.cell, rot), GridMath.Rotate(d.side, rot), d.kind));

            if (def.freeform) foreach (var c in inst.customCells) AddCell(c, CellKind.Floor);
            else foreach (var c in def.cells) AddCell(c.cell, c.kind);
            foreach (var d in def.doorways) AddDoor(d);
            r.unitSlots = def.unitSlots; r.trapSlots = def.trapSlots; r.decorSlots = def.decorSlots;
            foreach (var t in def.tiers.Where(t => t.level <= inst.level))
            {
                foreach (var c in t.extraCells) AddCell(c.cell, c.kind);
                foreach (var d in t.extraDoorways) AddDoor(d);
                r.unitSlots += t.unitSlots; r.trapSlots += t.trapSlots; r.decorSlots += t.decorSlots;
            }
            foreach (var d in inst.extraDoorways) AddDoor(d);
            foreach (var d in inst.disabledDoorways)
            {
                var c = inst.origin + GridMath.Rotate(d.cell, rot); var s = GridMath.Rotate(d.side, rot);
                r.doorways.RemoveAll(w => w.cell == c && w.side == s);
            }
            // a doorway must stand on the room boundary of a walkable cell
            r.doorways.RemoveAll(w => !r.cells.TryGetValue(w.cell, out var k) || k == CellKind.Chasm || r.cells.ContainsKey(w.cell + GridMath.Step(w.side)));
            if (cat != null)
                foreach (var p in inst.placements)
                {
                    var pd = cat.Placeable(p.defId);
                    if (pd != null && pd.blocksCell) r.blockedCells.Add(r.CellOfLocal(p.local));
                }
            return r;
        }
    }

    public sealed class Connection
    {
        public ResolvedRoom a, b;
        public Vector2Int cellA; public Dir dirFromA;
        public DoorwayKind kind;
        public Vector2Int CellB => cellA + GridMath.Step(dirFromA);
        public bool Joins(string x, string y) => (a.Id == x && b.Id == y) || (a.Id == y && b.Id == x);
        public ResolvedRoom Other(ResolvedRoom r) => r == a ? b : a;
    }

    public sealed class PlacementCheck
    {
        public bool ok = true;
        public readonly List<string> errors = new();
        public readonly List<string> warnings = new();
        public readonly List<string> overlapping = new();
        public int connections;
    }

    /// <summary>Resolved architecture of a whole layout: occupancy, connections and placement rules.</summary>
    public sealed class LayoutGeometry
    {
        public const int MaxExtent = 64;
        public readonly DungeonLayout layout;
        public readonly ArchitectCatalog catalog;
        public readonly Dictionary<string, ResolvedRoom> rooms = new();
        public readonly Dictionary<Vector2Int, ResolvedRoom> occupancy = new();
        public readonly List<Connection> connections = new();
        public readonly List<(ResolvedRoom room, WorldDoorway door)> unusedDoorways = new();
        public readonly List<(string a, string b)> overlaps = new();

        public LayoutGeometry(DungeonLayout layout, ArchitectCatalog catalog)
        {
            this.layout = layout; this.catalog = catalog;
            foreach (var inst in layout.rooms)
            {
                var def = catalog.Room(inst.templateId);
                if (def == null) continue;
                var r = ResolvedRoom.Resolve(inst, def, catalog);
                rooms[inst.id] = r;
                foreach (var c in r.cells.Keys)
                {
                    if (occupancy.TryGetValue(c, out var other)) overlaps.Add((other.Id, r.Id));
                    else occupancy[c] = r;
                }
            }
            FindConnections();
        }

        public ResolvedRoom RoomAt(Vector2Int cell) => occupancy.TryGetValue(cell, out var r) ? r : null;

        void FindConnections()
        {
            var seen = new HashSet<(Vector2Int, Dir)>();
            foreach (var r in rooms.Values)
                foreach (var kv in r.cells)
                    for (int d = 0; d < 4; d++)
                    {
                        var dir = (Dir)d; var c = kv.Key; var n = c + GridMath.Step(dir);
                        if (r.cells.ContainsKey(n)) continue;
                        var o = RoomAt(n);
                        bool aOpen = r.IsCorridor || r.HasDoorway(c, dir);
                        if (o == null || o == r)
                        {
                            if (!r.IsCorridor && r.HasDoorway(c, dir)) unusedDoorways.Add((r, new WorldDoorway(c, dir, r.DoorwayKindAt(c, dir))));
                            continue;
                        }
                        var back = GridMath.Opposite(dir);
                        bool bOpen = o.IsCorridor || o.HasDoorway(n, back);
                        bool walkable = kv.Value != CellKind.Chasm && o.cells.TryGetValue(n, out var nk) && nk != CellKind.Chasm;
                        if (aOpen && bOpen && walkable)
                        {
                            if (!seen.Add(GridMath.CanonicalEdge(c, dir))) continue;
                            var kind = !r.IsCorridor && r.HasDoorway(c, dir) ? r.DoorwayKindAt(c, dir) : o.IsCorridor ? DoorwayKind.Open : o.DoorwayKindAt(n, back);
                            connections.Add(new Connection { a = r, b = o, cellA = c, dirFromA = dir, kind = kind });
                        }
                        else if (!r.IsCorridor && r.HasDoorway(c, dir)) unusedDoorways.Add((r, new WorldDoorway(c, dir, r.DoorwayKindAt(c, dir))));
                    }
        }

        public bool IsConnectedEdge(Vector2Int c, Dir d)
        {
            var n = c + GridMath.Step(d);
            return connections.Any(k => (k.cellA == c && k.dirFromA == d) || (k.cellA == n && k.dirFromA == GridMath.Opposite(d)));
        }

        public IEnumerable<ResolvedRoom> Neighbours(ResolvedRoom r) =>
            connections.Where(k => k.a == r || k.b == r).Select(k => k.Other(r)).Distinct();

        /// <summary>Rooms sharing at least one cell edge, whether or not a passage joins them.</summary>
        public bool Adjacent(ResolvedRoom x, ResolvedRoom y)
        {
            foreach (var c in x.cells.Keys)
                for (int d = 0; d < 4; d++) if (y.cells.ContainsKey(c + GridMath.Step((Dir)d))) return true;
            return false;
        }

        /// <summary>Can this instance be placed (or moved, when it is already in the layout)?</summary>
        public PlacementCheck CanPlace(RoomInstance candidate)
        {
            var res = new PlacementCheck();
            var def = catalog.Room(candidate.templateId);
            if (def == null) { res.ok = false; res.errors.Add($"Nieznany szablon „{candidate.templateId}”."); return res; }
            if (candidate.level < 1 || candidate.level > def.MaxLevel) { res.ok = false; res.errors.Add($"Poziom {candidate.level} poza zakresem 1–{def.MaxLevel}."); }
            var r = ResolvedRoom.Resolve(candidate, def, catalog);
            if (r.cells.Count == 0) { res.ok = false; res.errors.Add("Pomieszczenie nie ma żadnej komórki."); }
            foreach (var c in r.cells.Keys)
                if (Mathf.Abs(c.x) > MaxExtent || Mathf.Abs(c.y) > MaxExtent) { res.ok = false; res.errors.Add("Poza obszarem budowy."); break; }
            foreach (var o in rooms.Values)                         // every other room, not the occupancy map (it may hold this room)
                if (o.Id != candidate.id && r.cells.Keys.Any(o.cells.ContainsKey)) res.overlapping.Add(o.Id);
            if (res.overlapping.Count > 0) { res.ok = false; res.errors.Add("Nachodzi na: " + string.Join(", ", res.overlapping.Select(id => rooms[id].inst.displayName ?? id))); }
            if (def.isEntrance && layout.rooms.Any(x => x.id != candidate.id && catalog.Room(x.templateId)?.isEntrance == true))
                res.warnings.Add("Loch ma już wejście; drugie wejście tworzy alternatywną drogę.");
            // count connections the placed room would make
            foreach (var kv in r.cells)
                for (int d = 0; d < 4; d++)
                {
                    var dir = (Dir)d; var n = kv.Key + GridMath.Step(dir);
                    if (r.cells.ContainsKey(n)) continue;
                    var o = RoomAt(n);
                    if (o == null || o.Id == candidate.id) continue;
                    if ((r.IsCorridor || r.HasDoorway(kv.Key, dir)) && (o.IsCorridor || o.HasDoorway(n, GridMath.Opposite(dir)))) res.connections++;
                }
            if (res.ok && res.connections == 0 && layout.rooms.Any(x => x.id != candidate.id))
                res.warnings.Add("Brak połączenia z resztą lochu (dobuduj korytarz lub obróć pomieszczenie).");
            return res;
        }

        /// <summary>Walkable cells of a room without the cells blocked by placed obstacles.</summary>
        public static bool InternalPath(ResolvedRoom r, Vector2Int from, Vector2Int to)
        {
            if (!r.cells.ContainsKey(from) || !r.cells.ContainsKey(to)) return false;
            var open = new Queue<Vector2Int>(); var seen = new HashSet<Vector2Int> { from }; open.Enqueue(from);
            while (open.Count > 0)
            {
                var c = open.Dequeue();
                if (c == to) return true;
                for (int d = 0; d < 4; d++)
                {
                    var n = c + GridMath.Step((Dir)d);
                    if (seen.Contains(n) || !r.cells.TryGetValue(n, out var k) || k == CellKind.Chasm || (r.blockedCells.Contains(n) && n != to)) continue;
                    seen.Add(n); open.Enqueue(n);
                }
            }
            return false;
        }
    }
}
