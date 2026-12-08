using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    /// <summary>Result of an editing operation: success or the reasons it was refused.</summary>
    public sealed class OpResult
    {
        public bool ok;
        public string id;
        public readonly List<string> errors = new();
        public readonly List<string> warnings = new();
        public static OpResult Fail(string e) { var r = new OpResult(); r.errors.Add(e); return r; }
        public override string ToString() => ok ? $"OK {id} {string.Join("; ", warnings)}" : string.Join("; ", errors);
    }

    /// <summary>
    /// Player-level building operations on a layout. Every operation validates against the rules (overlap, tiers,
    /// specialization, slots) and changes the layout only when allowed. Use through ArchitectSession.Execute for undo.
    /// </summary>
    public static class ArchitectOps
    {
        public static OpResult PlaceRoom(DungeonLayout l, ArchitectCatalog cat, string templateId, Vector2Int origin, int rotation, string name = null, List<Vector2Int> corridorCells = null)
        {
            var inst = new RoomInstance
            {
                id = LayoutIds.Next("room", l.rooms.Select(r => r.id)), templateId = templateId, origin = origin, rotation = ((rotation % 4) + 4) % 4,
                displayName = name ?? cat.Room(templateId)?.displayName, customCells = corridorCells ?? new List<Vector2Int>(),
            };
            var chk = new LayoutGeometry(l, cat).CanPlace(inst);
            var res = new OpResult { ok = chk.ok, id = inst.id };
            res.errors.AddRange(chk.errors); res.warnings.AddRange(chk.warnings);
            if (chk.ok) l.rooms.Add(inst);
            return res;
        }

        /// <summary>Move and/or rotate a room; its content follows (positions are room-local).</summary>
        public static OpResult MoveRoom(DungeonLayout l, ArchitectCatalog cat, string roomId, Vector2Int origin, int rotation)
        {
            var r = l.Room(roomId);
            if (r == null) return OpResult.Fail("Brak pomieszczenia.");
            var probe = DungeonSave.Clone(l);
            var pr = probe.Room(roomId); pr.origin = origin; pr.rotation = ((rotation % 4) + 4) % 4;
            var chk = new LayoutGeometry(probe, cat).CanPlace(pr);
            var res = new OpResult { ok = chk.ok, id = roomId };
            res.errors.AddRange(chk.errors); res.warnings.AddRange(chk.warnings);
            if (chk.ok) { r.origin = pr.origin; r.rotation = pr.rotation; }
            return res;
        }

        public static OpResult RotateRoom(DungeonLayout l, ArchitectCatalog cat, string roomId, int quarterTurns = 1)
        {
            var r = l.Room(roomId);
            return r == null ? OpResult.Fail("Brak pomieszczenia.") : MoveRoom(l, cat, roomId, r.origin, r.rotation + quarterTurns);
        }

        /// <summary>Raise the room one tier: new wings, niches and doorways must fit beside the neighbours.</summary>
        public static OpResult UpgradeRoom(DungeonLayout l, ArchitectCatalog cat, string roomId)
        {
            var r = l.Room(roomId); var def = cat.Room(r?.templateId);
            if (r == null || def == null) return OpResult.Fail("Brak pomieszczenia.");
            if (r.level >= def.MaxLevel) return OpResult.Fail($"{def.displayName} ma już najwyższy poziom ({def.MaxLevel}).");
            var probe = DungeonSave.Clone(l); var pr = probe.Room(roomId); pr.level++;
            var chk = new LayoutGeometry(probe, cat).CanPlace(pr);
            var res = new OpResult { ok = chk.ok, id = roomId };
            res.errors.AddRange(chk.errors.Select(e => "Rozbudowa: " + e)); res.warnings.AddRange(chk.warnings);
            if (chk.ok) r.level++;
            return res;
        }

        public static OpResult Specialize(DungeonLayout l, ArchitectCatalog cat, string roomId, string specId)
        {
            var r = l.Room(roomId); var def = cat.Room(r?.templateId);
            if (r == null || def == null) return OpResult.Fail("Brak pomieszczenia.");
            if (string.IsNullOrEmpty(specId)) { r.specializationId = null; return new OpResult { ok = true, id = roomId }; }
            var s = cat.Specialization(specId);
            if (s == null || !def.specializations.Contains(specId)) return OpResult.Fail($"{def.displayName} nie oferuje tej specjalizacji.");
            if (r.level < Mathf.Max(s.minLevel, def.specializationMinLevel)) return OpResult.Fail($"Specjalizacja {s.displayName} wymaga poziomu {Mathf.Max(s.minLevel, def.specializationMinLevel)}.");
            r.specializationId = specId;
            return new OpResult { ok = true, id = roomId };
        }

        /// <summary>Open a new entrance in a wall (template-local cell and side) or wall up an existing one.</summary>
        public static OpResult SetDoorway(DungeonLayout l, ArchitectCatalog cat, string roomId, Vector2Int localCell, Dir localSide, bool open, DoorwayKind kind = DoorwayKind.Open)
        {
            var r = l.Room(roomId); var def = cat.Room(r?.templateId);
            if (r == null || def == null) return OpResult.Fail("Brak pomieszczenia.");
            var res = ResolvedRoom.Resolve(r, def);
            var wc = r.origin + GridMath.Rotate(localCell, r.rotation); var ws = GridMath.Rotate(localSide, r.rotation);
            if (!res.cells.ContainsKey(wc)) return OpResult.Fail("Ta komórka nie należy do pomieszczenia.");
            if (res.cells.ContainsKey(wc + GridMath.Step(ws))) return OpResult.Fail("To nie jest zewnętrzna ściana.");
            r.disabledDoorways.RemoveAll(d => d.cell == localCell && d.side == localSide);
            r.extraDoorways.RemoveAll(d => d.cell == localCell && d.side == localSide);
            if (open && !res.HasDoorway(wc, ws)) r.extraDoorways.Add(new DoorwaySpec(localCell.x, localCell.y, localSide, kind));
            else if (!open && res.HasDoorway(wc, ws)) r.disabledDoorways.Add(new DoorwaySpec(localCell.x, localCell.y, localSide));
            return new OpResult { ok = true, id = roomId };
        }

        public static OpResult Demolish(DungeonLayout l, string roomId)
        {
            if (l.Room(roomId) == null) return OpResult.Fail("Brak pomieszczenia.");
            l.rooms.RemoveAll(r => r.id == roomId);
            var gone = l.groups.Where(g => g.roomId == roomId).Select(g => g.id).ToList();
            l.groups.RemoveAll(g => g.roomId == roomId);
            var bosses = l.bosses.Where(b => b.roomId == roomId).Select(b => b.id).ToList();
            l.bosses.RemoveAll(b => b.roomId == roomId);
            l.channels.RemoveAll(c => c.roomA == roomId || c.roomB == roomId);
            l.progression.locks.RemoveAll(k => k.roomA == roomId || k.roomB == roomId);
            l.progression.nodes.RemoveAll(n => n.roomId == roomId);
            foreach (var n in l.progression.nodes) { n.groupIds.RemoveAll(gone.Contains); n.bossIds.RemoveAll(bosses.Contains); }
            var res = new OpResult { ok = true, id = roomId };
            res.warnings.Add("Usunięto zawartość, starcia i blokady tego pomieszczenia; sprawdź warunki progresji.");
            return res;
        }

        public static OpResult Place(DungeonLayout l, ArchitectCatalog cat, string roomId, string defId, Vector2 local, float yaw = 0, string id = null)
        {
            var r = l.Room(roomId); var def = cat.Room(r?.templateId); var pd = cat.Placeable(defId);
            if (r == null || def == null || pd == null) return OpResult.Fail("Brak pomieszczenia lub obiektu.");
            var res = ResolvedRoom.Resolve(r, def, cat);
            if (!res.cells.TryGetValue(res.CellOfLocal(local), out var k) || k == CellKind.Chasm) return OpResult.Fail($"{pd.displayName}: miejsce poza podłogą.");
            var syn = SynergyEvaluator.Evaluate(l, cat);
            if (!string.IsNullOrEmpty(pd.requiresUnlock) && !syn.effects.Has(pd.requiresUnlock, roomId)) return OpResult.Fail($"{pd.displayName} wymaga {pd.requiresUnlock}.");
            int trapSlots = res.trapSlots + (int)syn.effects.Amount($"{EffectKind.TrapSlots}:{def.roomType}", roomId);
            if (pd.kind == PlaceableKind.Trap && r.placements.Count(p => cat.Placeable(p.defId)?.kind == PlaceableKind.Trap) >= trapSlots)
                return OpResult.Fail($"Brak wolnych miejsc na pułapki ({trapSlots}).");
            var p = new PlacementInstance { id = id ?? LayoutIds.Next(pd.kind.ToString().ToLowerInvariant(), l.rooms.SelectMany(x => x.placements).Select(x => x.id)), defId = defId, local = local, yaw = yaw };
            r.placements.Add(p);
            if (pd.blocksCell)
            {
                var v = ProgressionValidator.Validate(l, cat);
                if (v.Has("PASSAGE_BLOCKED") || v.Has("DOORWAY_BLOCKED")) { r.placements.Remove(p); return OpResult.Fail($"{pd.displayName} zablokowałby przejście."); }
            }
            return new OpResult { ok = true, id = p.id };
        }

        public static OpResult AddGroup(DungeonLayout l, ArchitectCatalog cat, string roomId, Vector2 local, Formation f, string label, params string[] unitIds)
        {
            var r = l.Room(roomId); if (r == null) return OpResult.Fail("Brak pomieszczenia.");
            var syn = SynergyEvaluator.Evaluate(l, cat);
            foreach (var u in unitIds)
            {
                var ud = cat.Unit(u);
                if (ud == null) return OpResult.Fail($"Nieznana jednostka {u}.");
                if (!string.IsNullOrEmpty(ud.requiresUnlock) && !syn.effects.Has(ud.requiresUnlock, roomId))
                    return OpResult.Fail($"{ud.displayName} wymaga {ud.requiresUnlock}.");
            }
            var g = new MobGroup { id = LayoutIds.Next("group", l.groups.Select(x => x.id)), roomId = roomId, local = local, formation = f, label = label };
            for (int i = 0; i < unitIds.Length; i++) g.members.Add(new GroupMember { unitId = unitIds[i], offset = FormationOffset(f, i, unitIds.Length) });
            l.groups.Add(g);
            return new OpResult { ok = true, id = g.id };
        }

        public static Vector2 FormationOffset(Formation f, int i, int n)
        {
            switch (f)
            {
                case Formation.Line: return new Vector2((i - (n - 1) * 0.5f) * 1.2f, 0);
                case Formation.Wedge: { int row = Mathf.FloorToInt((Mathf.Sqrt(8 * i + 1) - 1) / 2); int col = i - row * (row + 1) / 2; return new Vector2((col - row * 0.5f) * 1.3f, -row * 1.2f); }
                case Formation.Ring: { float a = i * Mathf.PI * 2 / Mathf.Max(1, n); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (n > 1 ? 1.4f : 0); }
                case Formation.Guard: return new Vector2((i % 2 == 0 ? -1 : 1) * (1 + i / 2) * 1.2f, 0);
                default: { float a = i * 2.39996f; float rr = 0.8f * Mathf.Sqrt(i); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr; }
            }
        }

        public static OpResult AddBoss(DungeonLayout l, ArchitectCatalog cat, string roomId, string bossId, Vector2 local, params string[] abilities)
        {
            var r = l.Room(roomId); var d = cat.Boss(bossId);
            if (r == null || d == null) return OpResult.Fail("Brak pomieszczenia lub bossa.");
            var b = new BossInstance { id = LayoutIds.Next("boss", l.bosses.Select(x => x.id)), bossId = bossId, roomId = roomId, local = local, lootTableId = d.lootTableId };
            b.abilities.AddRange(abilities.Length > 0 ? abilities : d.abilities.Where(a => string.IsNullOrEmpty(cat.Ability(a)?.requiresUnlock)));
            l.bosses.Add(b);
            return new OpResult { ok = true, id = b.id };
        }

        /// <summary>Abilities a placed boss may take now: its own list plus what synergies, research or gear unlock.</summary>
        public static List<AbilityDefinition> AvailableAbilities(DungeonLayout l, ArchitectCatalog cat, BossInstance b, SynergyReport syn = null)
        {
            syn ??= SynergyEvaluator.Evaluate(l, cat);
            var d = cat.Boss(b.bossId);
            return cat.abilities.Where(a => a != null && (d.abilities.Contains(a.id) || (!string.IsNullOrEmpty(a.requiresUnlock) && syn.effects.Has(a.requiresUnlock, b.roomId))))
                                .Where(a => string.IsNullOrEmpty(a.requiresUnlock) || syn.effects.Has(a.requiresUnlock, b.roomId)).ToList();
        }

        public static ProgressionNode AddNode(DungeonLayout l, NodeKind kind, string roomId, string label, bool required = true, Condition unlock = null)
        {
            var n = new ProgressionNode { id = LayoutIds.Next("node", l.progression.nodes.Select(x => x.id)), kind = kind, roomId = roomId, label = label, required = required, unlock = unlock ?? new Condition(), isFinal = kind == NodeKind.End };
            l.progression.nodes.Add(n);
            return n;
        }

        public static PassageLock Lock(DungeonLayout l, string roomA, string roomB, Condition c, DoorwayKind visual = DoorwayKind.Gate)
        {
            var k = new PassageLock { id = LayoutIds.Next("lock", l.progression.locks.Select(x => x.id)), roomA = roomA, roomB = roomB, condition = c, visual = visual };
            l.progression.locks.Add(k);
            return k;
        }

        /// <summary>Move a node within the progression order (the order the designer intends; the validator still
        /// decides what is possible).</summary>
        public static void MoveNode(DungeonLayout l, string nodeId, int delta)
        {
            var list = l.progression.nodes; int i = list.FindIndex(n => n.id == nodeId);
            if (i < 0) return;
            int j = Mathf.Clamp(i + delta, 0, list.Count - 1);
            var n = list[i]; list.RemoveAt(i); list.Insert(j, n);
        }
    }
}
