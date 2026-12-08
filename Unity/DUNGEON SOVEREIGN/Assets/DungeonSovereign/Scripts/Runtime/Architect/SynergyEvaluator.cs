using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    public enum SynergyStatus { Active, Suppressed, Conflict, MissingContext, Potential, Inactive }

    public sealed class SynergyResult
    {
        public SynergyDefinition def;
        public SynergyStatus status;
        public int stacks;
        public float strength;
        public readonly List<List<string>> matches = new();
        public readonly List<string> missing = new();
        public string note;
        public bool IsActive => status == SynergyStatus.Active;
    }

    /// <summary>What the current layout unlocks: per room and dungeon-wide, with summed strengths.</summary>
    public sealed class EffectSet
    {
        public readonly HashSet<string> dungeon = new();
        public readonly Dictionary<string, HashSet<string>> rooms = new();
        public readonly Dictionary<string, float> amounts = new();
        public readonly List<(string source, GameEffect effect, string roomId)> log = new();

        public void Add(string source, GameEffect e, string roomId, float strength = 1f)
        {
            var key = e.Key;
            if (e.scope == EffectScope.Dungeon || roomId == null) dungeon.Add(key);
            else { if (!rooms.TryGetValue(roomId, out var s)) rooms[roomId] = s = new HashSet<string>(); s.Add(key); }
            var ak = e.scope == EffectScope.Dungeon || roomId == null ? key : roomId + "|" + key;
            amounts[ak] = amounts.TryGetValue(ak, out var a) ? a + e.amount * strength : e.amount * strength;
            log.Add((source, e, roomId));
        }

        public bool Has(string key, string roomId = null) =>
            dungeon.Contains(key) || (roomId != null && rooms.TryGetValue(roomId, out var s) && s.Contains(key));

        public bool HasAnywhere(string key) => dungeon.Contains(key) || rooms.Values.Any(s => s.Contains(key));
        /// <summary>Summed amount for a room (its own effects plus dungeon-wide ones), or dungeon-wide only.</summary>
        public float Amount(string key, string roomId = null) =>
            (amounts.TryGetValue(key, out var a) ? a : 0f) + (roomId != null && amounts.TryGetValue(roomId + "|" + key, out var r) ? r : 0f);
    }

    public sealed class SynergyReport
    {
        public readonly List<SynergyResult> results = new();
        public readonly EffectSet effects = new();
        public readonly List<string> specializationConflicts = new();
        public readonly List<ResourceAmount> upkeep = new();
        public int threatFromSynergies;
        public IEnumerable<SynergyResult> Active => results.Where(r => r.IsActive);
        public SynergyResult Get(string id) => results.FirstOrDefault(r => r.def.id == id);
    }

    public sealed class SynergyPreview
    {
        public readonly List<SynergyResult> gained = new();
        public readonly List<SynergyResult> lost = new();
        public readonly List<SynergyResult> strengthened = new();
    }

    /// <summary>
    /// Evaluates room synergies and complexes. A synergy needs a set of distinct rooms matching its requirements whose
    /// members are linked by the synergy's relation (adjacent, connected through ≤ n corridors, energy channel, distance).
    /// Anti-spam: disjoint matches only, stacks capped with diminishing strength, a global active limit, exclusive groups,
    /// threat cost and upkeep. Deterministic: rooms and synergies are processed in id order.
    /// </summary>
    public static class SynergyEvaluator
    {
        public static SynergyReport Evaluate(DungeonLayout layout, ArchitectCatalog cat, LayoutGeometry geo = null)
        {
            geo ??= new LayoutGeometry(layout, cat);
            var rep = new SynergyReport();
            var rooms = geo.rooms.Values.OrderBy(r => r.Id).ToList();
            var rel = new Relations(geo, layout);

            // room-level unlocks: template, tiers, specialization (with conflicts between connected rooms)
            var specOf = new Dictionary<string, SpecializationDefinition>();
            foreach (var r in rooms)
            {
                var s = cat.Specialization(r.inst.specializationId);
                if (s != null && s.roomType == r.RoomType && r.inst.level >= s.minLevel) specOf[r.Id] = s;
            }
            var cancelled = new HashSet<string>();
            foreach (var k in geo.connections)
                if (specOf.TryGetValue(k.a.Id, out var sa) && specOf.TryGetValue(k.b.Id, out var sb) &&
                    (sa.conflictsWith.Contains(sb.id) || sb.conflictsWith.Contains(sa.id)))
                {
                    cancelled.Add(k.a.Id); cancelled.Add(k.b.Id);
                    rep.specializationConflicts.Add($"{sa.displayName} ({k.a.inst.displayName ?? k.a.Id}) ↔ {sb.displayName} ({k.b.inst.displayName ?? k.b.Id})");
                }
            foreach (var r in rooms)
            {
                foreach (var e in r.def.unlocks) rep.effects.Add(r.def.id, e, r.Id);
                foreach (var t in r.def.tiers.Where(t => t.level <= r.inst.level)) foreach (var e in t.unlocks) rep.effects.Add($"{r.def.id}@{t.level}", e, r.Id);
                AddAll(rep.upkeep, r.def.upkeep);
                if (specOf.TryGetValue(r.Id, out var s) && !cancelled.Contains(r.Id))
                {
                    foreach (var e in s.unlocks) rep.effects.Add(s.id, e, r.Id);
                    AddAll(rep.upkeep, s.upkeep);
                }
            }

            // synergies
            var candidates = new List<SynergyResult>();
            foreach (var def in cat.synergies.Where(d => d != null).OrderBy(d => d.id))
            {
                var res = new SynergyResult { def = def };
                rep.results.Add(res);
                var slots = def.rooms.SelectMany(q => Enumerable.Repeat(q, Mathf.Max(1, q.count))).ToList();
                var used = new HashSet<ResolvedRoom>();
                for (int i = 0; i < Mathf.Max(1, def.maxStacks); i++)
                {
                    var m = FindMatch(def, slots, rooms, used, rel, specOf, cancelled);
                    if (m == null) break;
                    foreach (var r in m) used.Add(r);
                    res.matches.Add(m.Select(r => r.Id).ToList());
                }
                var ctx = MissingContext(def, layout);
                if (res.matches.Count == 0)
                {
                    Diagnose(def, rooms, rel, specOf, res);
                    res.status = AnyRoomMatches(def, rooms) ? SynergyStatus.Potential : SynergyStatus.Inactive;
                    res.missing.AddRange(ctx);
                    continue;
                }
                res.stacks = res.matches.Count;
                for (int k = 0; k < res.stacks; k++) res.strength += Mathf.Pow(def.diminishing, k);
                if (ctx.Count > 0) { res.status = SynergyStatus.MissingContext; res.missing.AddRange(ctx); continue; }
                candidates.Add(res);
            }

            // exclusivity and the global limit
            int active = 0;
            var groups = new HashSet<string>();
            foreach (var res in candidates.OrderByDescending(c => c.def.priority).ThenBy(c => c.def.id))
            {
                if (!string.IsNullOrEmpty(res.def.exclusiveGroup) && !groups.Add(res.def.exclusiveGroup))
                { res.status = SynergyStatus.Conflict; res.note = $"Wyklucza się z inną aktywną synergią grupy „{res.def.exclusiveGroup}”."; continue; }
                if (active >= layout.synergyLimit)
                { res.status = SynergyStatus.Suppressed; res.note = $"Limit aktywnych synergii ({layout.synergyLimit}) osiągnięty."; continue; }
                res.status = SynergyStatus.Active; active++;
                rep.threatFromSynergies += res.def.threatCost;
                AddAll(rep.upkeep, res.def.upkeep);
                foreach (var e in res.def.effects)
                {
                    if (e.scope == EffectScope.Dungeon) { rep.effects.Add(res.def.id, e, null, res.strength); continue; }
                    for (int k = 0; k < res.matches.Count; k++)                       // the k-th stack is weaker
                        foreach (var id in res.matches[k]) rep.effects.Add(res.def.id, e, id, Mathf.Pow(res.def.diminishing, k));
                }
            }
            return rep;
        }

        /// <summary>What adding or changing a room would gain or lose, for the build preview.</summary>
        public static SynergyPreview Preview(DungeonLayout layout, ArchitectCatalog cat, System.Action<DungeonLayout> change)
        {
            var before = Evaluate(layout, cat);
            var copy = DungeonSave.Clone(layout);
            change(copy);
            var after = Evaluate(copy, cat);
            var p = new SynergyPreview();
            foreach (var a in after.results)
            {
                var b = before.Get(a.def.id);
                if (a.IsActive && (b == null || !b.IsActive)) p.gained.Add(a);
                else if (a.IsActive && b.IsActive && a.stacks > b.stacks) p.strengthened.Add(a);
            }
            foreach (var b in before.Active) if (after.Get(b.def.id)?.IsActive != true) p.lost.Add(b);
            return p;
        }

        sealed class Relations
        {
            readonly LayoutGeometry geo; readonly DungeonLayout layout;
            readonly Dictionary<(string, string), int> corridorHops = new();
            public Relations(LayoutGeometry g, DungeonLayout l)
            {
                geo = g; layout = l;
                // BFS from every room, expanding only through connectors (corridors, bridges, halls of passage): value = connectors crossed
                foreach (var start in g.rooms.Values)
                {
                    var crossed = new Dictionary<ResolvedRoom, int> { [start] = 0 };
                    var q = new Queue<ResolvedRoom>(); q.Enqueue(start);
                    while (q.Count > 0)
                    {
                        var r = q.Dequeue();
                        int via = crossed[r] + (r != start && r.IsConnector ? 1 : 0);
                        foreach (var n in g.Neighbours(r))
                        {
                            if (crossed.ContainsKey(n)) continue;
                            crossed[n] = via;
                            if (!n.IsConnector) corridorHops[(start.Id, n.Id)] = via;
                            else { corridorHops[(start.Id, n.Id)] = via; q.Enqueue(n); }
                        }
                    }
                }
            }

            public bool Linked(SynergyDefinition def, ResolvedRoom x, ResolvedRoom y)
            {
                switch (def.relation)
                {
                    case SynergyRelation.Adjacent: return geo.Adjacent(x, y);
                    case SynergyRelation.Connected:
                        return corridorHops.TryGetValue((x.Id, y.Id), out var h) && h <= def.maxCorridorHops;
                    case SynergyRelation.Channel:
                        return layout.channels.Any(c => (c.roomA == x.Id && c.roomB == y.Id) || (c.roomA == y.Id && c.roomB == x.Id));
                    case SynergyRelation.WithinDistance: return Vector2.Distance(x.Centroid, y.Centroid) <= def.maxDistance;
                    default: return true;
                }
            }
        }

        static bool Matches(RoomRequirement q, ResolvedRoom r, Dictionary<string, SpecializationDefinition> specOf, HashSet<string> cancelled)
        {
            if (r.RoomType != q.roomType || r.inst.level < q.minLevel) return false;
            if (string.IsNullOrEmpty(q.specializationId)) return true;
            return specOf.TryGetValue(r.Id, out var s) && s.id == q.specializationId && !cancelled.Contains(r.Id);
        }

        static List<ResolvedRoom> FindMatch(SynergyDefinition def, List<RoomRequirement> slots, List<ResolvedRoom> rooms, HashSet<ResolvedRoom> used,
                                            Relations rel, Dictionary<string, SpecializationDefinition> specOf, HashSet<string> cancelled)
        {
            var chosen = new List<ResolvedRoom>();
            var idx = new List<int>();
            bool Rec(int i)
            {
                if (i == slots.Count) return Connected(def, chosen, rel);
                int start = i > 0 && ReferenceEquals(slots[i], slots[i - 1]) ? idx[i - 1] + 1 : 0;   // no permutations of identical slots
                for (int k = start; k < rooms.Count; k++)
                {
                    var r = rooms[k];
                    if (used.Contains(r) || chosen.Contains(r) || !Matches(slots[i], r, specOf, cancelled)) continue;
                    if (def.requireSameCulture && chosen.Count > 0 && r.def.cultureId != chosen[0].def.cultureId) continue;
                    chosen.Add(r); idx.Add(k);
                    if (Rec(i + 1)) return true;
                    chosen.RemoveAt(chosen.Count - 1); idx.RemoveAt(idx.Count - 1);
                }
                return false;
            }
            return slots.Count > 0 && Rec(0) ? new List<ResolvedRoom>(chosen) : null;
        }

        static bool Connected(SynergyDefinition def, List<ResolvedRoom> set, Relations rel)
        {
            if (set.Count <= 1 || def.relation == SynergyRelation.Anywhere) return true;
            var seen = new HashSet<ResolvedRoom> { set[0] }; var q = new Queue<ResolvedRoom>(); q.Enqueue(set[0]);
            while (q.Count > 0)
            {
                var r = q.Dequeue();
                foreach (var o in set) if (!seen.Contains(o) && rel.Linked(def, r, o)) { seen.Add(o); q.Enqueue(o); }
            }
            return seen.Count == set.Count;
        }

        static bool AnyRoomMatches(SynergyDefinition def, List<ResolvedRoom> rooms) =>
            def.rooms.Any(q => rooms.Any(r => r.RoomType == q.roomType));

        static void Diagnose(SynergyDefinition def, List<ResolvedRoom> rooms, Relations rel, Dictionary<string, SpecializationDefinition> specOf, SynergyResult res)
        {
            bool allPresent = true;
            foreach (var q in def.rooms)
            {
                int ok = rooms.Count(r => Matches(q, r, specOf, new HashSet<string>()));
                int ofType = rooms.Count(r => r.RoomType == q.roomType);
                if (ok >= q.count) continue;
                allPresent = false;
                var what = $"{q.count}× {q.roomType}";
                if (q.minLevel > 1) what += $" (poziom ≥ {q.minLevel})";
                if (!string.IsNullOrEmpty(q.specializationId)) what += $" (specjalizacja {q.specializationId})";
                res.missing.Add(ofType > ok ? $"{what}: masz {ok}, {ofType - ok} nie spełnia warunku" : $"{what}: masz {ok}");
            }
            if (allPresent)
                res.missing.Add(def.relation switch
                {
                    SynergyRelation.Adjacent => "pomieszczenia muszą ze sobą sąsiadować",
                    SynergyRelation.Connected => $"pomieszczenia muszą być połączone przejściem (≤ {def.maxCorridorHops} odcinki korytarza)",
                    SynergyRelation.Channel => "pomieszczenia muszą być połączone kanałem energii",
                    SynergyRelation.WithinDistance => $"pomieszczenia muszą leżeć w zasięgu {def.maxDistance} pól",
                    _ => "brak pasującego zestawu",
                });
        }

        static List<string> MissingContext(SynergyDefinition def, DungeonLayout layout)
        {
            var m = new List<string>();
            if (!string.IsNullOrEmpty(def.requiredLordId) && layout.ownerLordId != def.requiredLordId) m.Add($"wymaga władcy {def.requiredLordId}");
            if (!string.IsNullOrEmpty(def.requiredTechId) && !layout.technologies.Contains(def.requiredTechId)) m.Add($"wymaga technologii {def.requiredTechId}");
            foreach (var r in def.requiredResources)
            {
                int have = layout.resources.Where(x => x.resource == r.resource).Sum(x => x.amount);
                if (have < r.amount) m.Add($"wymaga zasobu {r.resource} ≥ {r.amount} (jest {have})");
            }
            return m;
        }

        static void AddAll(List<ResourceAmount> into, List<ResourceAmount> add)
        {
            foreach (var a in add)
            {
                int i = into.FindIndex(x => x.resource == a.resource);
                if (i < 0) into.Add(a); else into[i] = new ResourceAmount(a.resource, into[i].amount + a.amount);
            }
        }
    }
}
