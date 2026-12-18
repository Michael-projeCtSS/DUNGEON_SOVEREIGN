using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Cameras;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonSovereign.Architect.View
{
    /// <summary>
    /// Play Mode dungeon editor (preparation) and expedition test. Every change goes through <see cref="ArchitectOps"/>
    /// inside an <see cref="ArchitectSession"/> (undo/redo), then the view is rebuilt from the layout. The IMGUI panels
    /// are a TECHNICAL PLACEHOLDER for the dark-fantasy HUD (concepts in reports/U05G).
    /// </summary>
    public sealed class ArchitectController : MonoBehaviour
    {
        public enum Mode { Preparation, Expedition }
        public enum Tool { Select, Room, Corridor, Doorway, Content, Group, Boss }

        public ArchitectCatalog catalog;
        public ArchitectView view;
        public PartyRunner party;
        public StrategyCameraController cameraController;
        public string startLayout = "necropolis";
        public bool showUi = true;

        public ArchitectSession Session { get; private set; }
        public DungeonLayout Layout => Session.Layout;
        public ValidationReport Report { get; private set; }
        public Mode CurrentMode { get; private set; } = Mode.Preparation;
        public Tool CurrentTool { get; set; } = Tool.Select;
        public string SelectedRoom { get; set; }
        public string TemplateId { get; set; } = "crypt";
        public string ContentId { get; set; } = "spike_trap";
        public string UnitId { get; set; } = "skeleton_warrior";
        public string BossId { get; set; } = "bone_lord";
        public int Rotation { get; set; }
        public string LastMessage { get; private set; } = "";
        public SynergyPreview HoverPreview { get; private set; }

        Vector2Int hover; bool hoverValid; Vector3 hoverPoint;
        Vector2Int? corridorStart;
        GameObject ghost; Mesh ghostMesh; Material ghostOk, ghostBad;
        Vector2 leftScroll, rightScroll;
        int tab;
        Rect leftRect, rightRect, bottomRect;

        void Start()
        {
            if (Session == null) LoadDemo(startLayout);
        }

        // ------------------------------------------------------------------ session
        public void LoadDemo(string name)
        {
            var l = name switch
            {
                "linear" => ArchitectDemoLayouts.Linear(catalog),
                "necropolis" => ArchitectDemoLayouts.Necropolis(catalog),
                "slice" => ArchitectDemoLayouts.VerticalSlice(catalog),
                _ => Empty(),
            };
            if (party)      // CP026: the vertical slice is fought for real with the production heroes; other demos stay fast
            {
                party.simulateCombat = name == "slice";
                party.heroPrefabs = (string[])(name == "slice" ? PartyRunner.SliceHeroes : PartyRunner.DefaultHeroes).Clone();
            }
            SetLayout(l);
        }

        DungeonLayout Empty()
        {
            var l = new DungeonLayout { id = "custom", displayName = "Nowy loch" };
            ArchitectOps.PlaceRoom(l, catalog, "entrance", Vector2Int.zero, 0);
            ArchitectOps.AddNode(l, NodeKind.Entrance, l.rooms[0].id, "Wejście");
            return l;
        }

        public void SetLayout(DungeonLayout l)
        {
            if (party) party.Stop();
            Session = new ArchitectSession(l, catalog);
            SelectedRoom = null; CurrentMode = Mode.Preparation;
            Rebuild(true);
        }

        public bool Do(string label, Func<DungeonLayout, OpResult> op)
        {
            OpResult res = null;
            bool ok = Session.Execute(label, l => (res = op(l)).ok);
            LastMessage = ok ? label + (res.warnings.Count > 0 ? " · " + string.Join("; ", res.warnings) : "") : "Odrzucono: " + string.Join("; ", res?.errors ?? new List<string>());
            if (ok) { if (res.id != null && Layout.Room(res.id) != null) SelectedRoom = res.id; Rebuild(); }
            return ok;
        }

        public bool Do(string label, Action<DungeonLayout> op) => Do(label, l => { op(l); return new OpResult { ok = true }; });

        public void Undo() { if (Session.Undo()) { LastMessage = "Cofnięto"; Rebuild(); } }
        public void Redo() { if (Session.Redo()) { LastMessage = "Ponowiono"; Rebuild(); } }

        public void Rebuild(bool frame = false)
        {
            if (party) party.Stop();
            CurrentMode = Mode.Preparation;
            view.Build(Layout);
            Report = ProgressionValidator.Validate(Layout, catalog, view.Geometry, view.Synergies);
            if (SelectedRoom != null && Layout.Room(SelectedRoom) == null) SelectedRoom = null;
            if (frame && cameraController) Frame();
        }

        void Frame()
        {
            var cells = view.Geometry.occupancy.Keys.ToList();
            if (cells.Count == 0) return;
            var min = new Vector2(cells.Min(c => c.x), cells.Min(c => c.y)) * GridMath.Cell;
            var max = new Vector2(cells.Max(c => c.x), cells.Max(c => c.y)) * GridMath.Cell;
            var centre = (min + max) * 0.5f;
            cameraController.pivot = new Vector3(centre.x, 0, centre.y);
            cameraController.distance = Mathf.Clamp(Mathf.Max(max.x - min.x, max.y - min.y) * 1.05f, 14f, cameraController.maxDistance);
            cameraController.panBounds = new Bounds(cameraController.pivot, new Vector3(max.x - min.x + 30, 0, max.y - min.y + 30));
        }

        public string SavePath(string slot = "slot1") => Path.Combine(DungeonSave.DefaultFolder, slot + ".json");
        public string Save(string slot = "slot1") { var p = DungeonSave.Save(Layout, SavePath(slot)); LastMessage = "Zapisano " + p; return p; }
        public bool Load(string slot = "slot1")
        {
            var p = SavePath(slot);
            if (!File.Exists(p)) { LastMessage = "Brak zapisu " + p; return false; }
            try { SetLayout(DungeonSave.Load(p)); LastMessage = "Wczytano " + p; return true; }
            catch (Exception e) { LastMessage = "Błąd wczytywania: " + e.Message; return false; }
        }

        public void StartExpedition()
        {
            if (Report != null && !Report.CanOpen) { LastMessage = "Loch nie może zostać otwarty: popraw błędy walidacji."; return; }
            CurrentMode = Mode.Expedition; SelectedRoom = null;
            if (ghost) ghost.SetActive(false);
            party.Run(DungeonSave.Clone(Layout));
        }

        public void EndExpedition() { party.Stop(); Rebuild(); }

        // ------------------------------------------------------------------ input
        void Update()
        {
            if (Session == null || CurrentMode == Mode.Expedition) { if (ghost) ghost.SetActive(false); return; }
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb != null)
            {
                bool ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
                if (ctrl && kb.zKey.wasPressedThisFrame) Undo();
                if (ctrl && kb.yKey.wasPressedThisFrame) Redo();
                if (kb.rKey.wasPressedThisFrame && !ctrl)
                {
                    if (CurrentTool == Tool.Room) Rotation = (Rotation + 1) & 3;
                    else if (SelectedRoom != null) Do("Obrót pomieszczenia", l => ArchitectOps.RotateRoom(l, catalog, SelectedRoom));
                }
                if (kb.deleteKey.wasPressedThisFrame && SelectedRoom != null) Do("Wyburzenie", l => ArchitectOps.Demolish(l, SelectedRoom));
                if (kb.escapeKey.wasPressedThisFrame) { CurrentTool = Tool.Select; corridorStart = null; }
                if (SelectedRoom != null && CurrentTool == Tool.Select)
                {
                    var d = kb.upArrowKey.wasPressedThisFrame ? Vector2Int.up : kb.downArrowKey.wasPressedThisFrame ? Vector2Int.down
                          : kb.leftArrowKey.wasPressedThisFrame ? Vector2Int.left : kb.rightArrowKey.wasPressedThisFrame ? Vector2Int.right : Vector2Int.zero;
                    var r = Layout.Room(SelectedRoom);
                    if (d != Vector2Int.zero && r != null) Do("Przesunięcie", l => ArchitectOps.MoveRoom(l, catalog, SelectedRoom, r.origin + d, r.rotation));
                }
            }
            if (mouse == null) return;
            var mp = mouse.position.ReadValue();
            var gui = new Vector2(mp.x, Screen.height - mp.y);
            bool overUi = showUi && (leftRect.Contains(gui) || rightRect.Contains(gui) || bottomRect.Contains(gui));
            var cam = Camera.main;
            hoverValid = false;
            if (cam != null && !overUi)
            {
                var ray = cam.ScreenPointToRay(mp);
                if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var dist)) { hoverPoint = ray.GetPoint(dist); hover = GridMath.WorldToCell(hoverPoint); hoverValid = true; }
            }
            UpdateGhost();
            if (!hoverValid) return;
            if (mouse.leftButton.wasPressedThisFrame) Click();
            if (mouse.rightButton.wasPressedThisFrame && CurrentTool != Tool.Select) { CurrentTool = Tool.Select; corridorStart = null; }
        }

        public void Click() => ClickAt(hoverPoint);

        /// <summary>Apply the current tool at a world point (also used by Play Mode tests).</summary>
        public bool ClickAt(Vector3 world)
        {
            var cell = GridMath.WorldToCell(world);
            var room = view.Geometry.RoomAt(cell);
            switch (CurrentTool)
            {
                case Tool.Select:
                    SelectedRoom = room?.Id; return room != null;
                case Tool.Room:
                    return Do($"Budowa: {catalog.Room(TemplateId)?.displayName}", l => ArchitectOps.PlaceRoom(l, catalog, TemplateId, cell, Rotation));
                case Tool.Corridor:
                    if (corridorStart == null) { corridorStart = cell; LastMessage = "Korytarz: wskaż koniec"; return true; }
                    var cells = CorridorPath(corridorStart.Value, cell);
                    corridorStart = null;
                    var origin = cells[0];
                    return Do("Korytarz", l => ArchitectOps.PlaceRoom(l, catalog, "corridor", origin, 0, null, cells.Select(c => c - origin).ToList()));
                case Tool.Doorway:
                {
                    if (room == null || room.IsCorridor) { LastMessage = "Wskaż krawędź pomieszczenia."; return false; }
                    var off = new Vector2(world.x - cell.x * GridMath.Cell, world.z - cell.y * GridMath.Cell);
                    var side = Mathf.Abs(off.x) > Mathf.Abs(off.y) ? (off.x > 0 ? Dir.E : Dir.W) : (off.y > 0 ? Dir.N : Dir.S);
                    var inst = room.inst;
                    var local = GridMath.Rotate(cell - inst.origin, -inst.rotation);
                    var lside = GridMath.Rotate(side, -inst.rotation);
                    bool open = !room.HasDoorway(cell, side);
                    return Do(open ? "Nowe przejście" : "Zamurowanie przejścia", l => ArchitectOps.SetDoorway(l, catalog, inst.id, local, lside, open));
                }
                case Tool.Content:
                    if (room == null) return false;
                    return Do($"Treść: {catalog.Placeable(ContentId)?.displayName}", l => ArchitectOps.Place(l, catalog, room.Id, ContentId, room.WorldToLocal(world), -90f * room.inst.rotation));
                case Tool.Group:
                    if (room == null) return false;
                    return Do("Grupa potworów", l => ArchitectOps.AddGroup(l, catalog, room.Id, room.WorldToLocal(world), Formation.Wedge, catalog.Unit(UnitId)?.displayName, UnitId, UnitId, UnitId));
                case Tool.Boss:
                    if (room == null) return false;
                    var bdef = catalog.Boss(BossId);
                    return Do($"Boss: {bdef?.displayName}", l => ArchitectOps.AddBoss(l, catalog, room.Id, BossId, room.WorldToLocal(world), bdef.abilities.Take(2).ToArray()));
            }
            return false;
        }

        static List<Vector2Int> CorridorPath(Vector2Int a, Vector2Int b)
        {
            var list = new List<Vector2Int>();
            var c = a; list.Add(c);
            while (c.x != b.x) { c.x += Math.Sign(b.x - c.x); list.Add(c); }
            while (c.y != b.y) { c.y += Math.Sign(b.y - c.y); list.Add(c); }
            return list;
        }

        // ------------------------------------------------------------------ ghost + preview
        Vector2Int lastGhostCell = new(int.MinValue, 0); int lastGhostRot = -1; string lastGhostTemplate; int lastRevision = -1; Tool lastTool;
        void UpdateGhost()
        {
            bool show = hoverValid && (CurrentTool is Tool.Room or Tool.Corridor);
            if (ghost == null)
            {
                ghost = new GameObject("BuildGhost"); ghostMesh = new Mesh();
                ghost.AddComponent<MeshFilter>().sharedMesh = ghostMesh;
                ghost.AddComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ghostOk = ArchitectView.Glow(new Color(0.15f, 0.5f, 0.3f)); ghostBad = ArchitectView.Glow(new Color(0.6f, 0.12f, 0.1f));
            }
            ghost.SetActive(show);
            if (!show) { HoverPreview = null; return; }
            if (hover == lastGhostCell && Rotation == lastGhostRot && TemplateId == lastGhostTemplate && Session.Revision == lastRevision && CurrentTool == lastTool) return;
            lastGhostCell = hover; lastGhostRot = Rotation; lastGhostTemplate = TemplateId; lastRevision = Session.Revision; lastTool = CurrentTool;
            List<Vector2Int> cells; bool ok;
            if (CurrentTool == Tool.Corridor)
            {
                cells = corridorStart != null ? CorridorPath(corridorStart.Value, hover) : new List<Vector2Int> { hover };
                ok = cells.All(c => view.Geometry.RoomAt(c) == null);
                HoverPreview = null;
            }
            else
            {
                var def = catalog.Room(TemplateId);
                var inst = new RoomInstance { id = "__ghost", templateId = TemplateId, origin = hover, rotation = Rotation };
                var rr = ResolvedRoom.Resolve(inst, def, catalog);
                cells = rr.cells.Keys.ToList();
                var check = view.Geometry.CanPlace(inst);
                ok = check.ok && check.overlapping.Count == 0;
                HoverPreview = ok ? SynergyEvaluator.Preview(Layout, catalog, l => ArchitectOps.PlaceRoom(l, catalog, TemplateId, hover, Rotation)) : null;
            }
            var v = new List<Vector3>(); var t = new List<int>();
            foreach (var c in cells)
            {
                var p = GridMath.CellCenter(c) + Vector3.up * 0.06f; int i = v.Count;
                v.Add(p + new Vector3(-0.92f, 0, -0.92f)); v.Add(p + new Vector3(-0.92f, 0, 0.92f)); v.Add(p + new Vector3(0.92f, 0, 0.92f)); v.Add(p + new Vector3(0.92f, 0, -0.92f));
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            ghostMesh.Clear(); ghostMesh.SetVertices(v); ghostMesh.SetTriangles(t, 0); ghostMesh.RecalculateBounds();
            ghost.GetComponent<MeshRenderer>().sharedMaterial = ok ? ghostOk : ghostBad;
        }

        // ------------------------------------------------------------------ UI (TECHNICAL PLACEHOLDER)
        GUIStyle small, head, err, warn, good;
        void Styles()
        {
            if (small != null) return;
            small = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true };
            head = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, wordWrap = true };
            err = new GUIStyle(small) { normal = { textColor = new Color(1f, 0.45f, 0.4f) } };
            warn = new GUIStyle(small) { normal = { textColor = new Color(1f, 0.82f, 0.4f) } };
            good = new GUIStyle(small) { normal = { textColor = new Color(0.5f, 1f, 0.75f) } };
        }

        void OnGUI()
        {
            if (!showUi || Session == null) return;
            Styles();
            leftRect = new Rect(8, 8, 290, Screen.height - 70);
            rightRect = new Rect(Screen.width - 348, 8, 340, Screen.height - 70);
            bottomRect = new Rect(8, Screen.height - 56, Screen.width - 16, 48);
            GUILayout.BeginArea(leftRect, GUI.skin.box); Left(); GUILayout.EndArea();
            GUILayout.BeginArea(rightRect, GUI.skin.box); Right(); GUILayout.EndArea();
            GUILayout.BeginArea(bottomRect, GUI.skin.box);
            GUILayout.Label($"{Layout.displayName} · {CurrentMode} · narzędzie: {CurrentTool}{(CurrentTool == Tool.Room ? $" ({TemplateId}, obrót {Rotation * 90}°)" : "")} · pole {hover} · {LastMessage}", small);
            GUILayout.Label("LPM: akcja · PPM/Esc: wybór · R: obrót · strzałki: przesuń · Del: wyburz · Ctrl+Z/Y · UI: TECHNICAL PLACEHOLDER", small);
            GUILayout.EndArea();
        }

        void Left()
        {
            GUILayout.Label("DUNGEON ARCHITECT · U05", head);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Mały liniowy")) LoadDemo("linear");
            if (GUILayout.Button("Nekropolia")) LoadDemo("necropolis");
            if (GUILayout.Button("Vertical slice")) LoadDemo("slice");
            if (GUILayout.Button("Pusty")) LoadDemo("empty");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Zapisz")) Save();
            if (GUILayout.Button("Wczytaj")) Load();
            GUI.enabled = Session.CanUndo; if (GUILayout.Button("Cofnij")) Undo();
            GUI.enabled = Session.CanRedo; if (GUILayout.Button("Ponów")) Redo();
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (CurrentMode == Mode.Preparation) { if (GUILayout.Button("▶ Test wyprawy (5 bohaterów)")) StartExpedition(); }
            else if (GUILayout.Button("■ Wróć do przygotowania")) EndExpedition();
            GUILayout.EndHorizontal();
            view.showLinks = GUILayout.Toggle(view.showLinks, "Warstwa połączeń synergii");
            if (CurrentMode == Mode.Expedition) { Expedition(); return; }
            tab = GUILayout.Toolbar(tab, new[] { "Sale", "Treść", "Potwory", "Bossy", "Postęp" });
            leftScroll = GUILayout.BeginScrollView(leftScroll);
            switch (tab)
            {
                case 0:
                    if (GUILayout.Toggle(CurrentTool == Tool.Corridor, "Korytarz (2 kliknięcia)", GUI.skin.button)) CurrentTool = Tool.Corridor;
                    if (GUILayout.Toggle(CurrentTool == Tool.Doorway, "Przejście: otwórz / zamuruj krawędź", GUI.skin.button)) CurrentTool = Tool.Doorway;
                    foreach (var r in catalog.rooms.Where(r => !r.freeform))
                        if (GUILayout.Toggle(CurrentTool == Tool.Room && TemplateId == r.id, $"{r.displayName}  ({string.Join(", ", r.cost)})", GUI.skin.button)) { CurrentTool = Tool.Room; TemplateId = r.id; }
                    break;
                case 1:
                    foreach (var p in catalog.placeables)
                        if (GUILayout.Toggle(CurrentTool == Tool.Content && ContentId == p.id, $"{p.displayName} [{p.kind}]", GUI.skin.button)) { CurrentTool = Tool.Content; ContentId = p.id; }
                    break;
                case 2:
                    foreach (var u in catalog.units)
                    {
                        bool locked = !string.IsNullOrEmpty(u.requiresUnlock) && !view.Synergies.effects.HasAnywhere(u.requiresUnlock);
                        if (GUILayout.Toggle(CurrentTool == Tool.Group && UnitId == u.id, $"{u.displayName}{(locked ? "  🔒 " + u.requiresUnlock : "")}", GUI.skin.button)) { CurrentTool = Tool.Group; UnitId = u.id; }
                    }
                    break;
                case 3:
                    foreach (var b in catalog.bosses)
                        if (GUILayout.Toggle(CurrentTool == Tool.Boss && BossId == b.id, $"{b.displayName} (budżet {b.mechanicBudget})", GUI.skin.button)) { CurrentTool = Tool.Boss; BossId = b.id; }
                    GUILayout.Label($"Bossów w lochu: {Layout.bosses.Count} (dowolna liczba)", small);
                    break;
                case 4: Progression(); break;
            }
            GUILayout.EndScrollView();
        }

        void Progression()
        {
            var g = Layout.progression;
            GUILayout.Label("Kolejność starć (logika niezależna od połączeń)", small);
            for (int i = 0; i < g.nodes.Count; i++)
            {
                var n = g.nodes[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{i + 1}. {(n.required ? "" : "(opc.) ")}{n.label ?? n.id} · {n.kind}" + (n.unlock.kind != ConditionKind.Always ? $" ⟵ {n.unlock.kind}({string.Join(",", n.unlock.ids)})" : ""), small, GUILayout.Width(205));
                if (GUILayout.Button("▲", GUILayout.Width(22))) { var id = n.id; Do("Kolejność starć", l => ArchitectOps.MoveNode(l, id, -1)); }
                if (GUILayout.Button("▼", GUILayout.Width(22))) { var id = n.id; Do("Kolejność starć", l => ArchitectOps.MoveNode(l, id, 1)); }
                if (GUILayout.Button(n.required ? "W" : "O", GUILayout.Width(22))) { var id = n.id; Do("Obowiązkowe/opcjonalne", l => { var x = l.Node(id); x.required = !x.required; }); }
                GUILayout.EndHorizontal();
            }
            if (SelectedRoom != null)
            {
                GUILayout.Label($"Dodaj węzeł w: {Layout.Room(SelectedRoom).displayName}", small);
                GUILayout.BeginHorizontal();
                foreach (var k in new[] { NodeKind.MobGroups, NodeKind.Elite, NodeKind.Boss, NodeKind.Puzzle, NodeKind.Treasure, NodeKind.End })
                    if (GUILayout.Button(k.ToString().Substring(0, Math.Min(5, k.ToString().Length)))) AddNodeHere(k);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("Blokady przejść", head);
            foreach (var l in g.locks)
                GUILayout.Label($"{Layout.Room(l.roomA)?.displayName} ↔ {Layout.Room(l.roomB)?.displayName}: {l.visual}, do {l.condition.kind}({string.Join(",", l.condition.ids)})", small);
        }

        public ProgressionNode AddNodeHere(NodeKind k)
        {
            ProgressionNode made = null;
            var room = SelectedRoom;
            Do($"Węzeł {k}", l =>
            {
                made = ArchitectOps.AddNode(l, k, room, $"{k} · {l.Room(room).displayName}");
                if (k is NodeKind.MobGroups or NodeKind.Elite) made.groupIds.AddRange(l.groups.Where(x => x.roomId == room).Select(x => x.id));
                if (k is NodeKind.Boss or NodeKind.MiniBoss) made.bossIds.AddRange(l.bosses.Where(x => x.roomId == room).Select(x => x.id));
                if (k == NodeKind.End) made.isFinal = true;
            });
            return made;
        }

        void Expedition()
        {
            GUILayout.Label($"Wynik: {party.OutcomeLabel} · czas {party.Elapsed:0.0}s · węzeł: {party.CurrentNode}", small);
            leftScroll = GUILayout.BeginScrollView(leftScroll);
            foreach (var line in party.log) GUILayout.Label(line, small);
            GUILayout.EndScrollView();
        }

        void Right()
        {
            rightScroll = GUILayout.BeginScrollView(rightScroll, false, true, GUIStyle.none, GUI.skin.verticalScrollbar);
            GUILayout.BeginVertical(GUILayout.Width(rightRect.width - 30));
            var rep = Report;
            if (SelectedRoom != null && view.Geometry.rooms.TryGetValue(SelectedRoom, out var r))
            {
                var inst = r.inst;
                GUILayout.Label($"{inst.displayName ?? r.def.displayName}", head);
                GUILayout.Label($"{r.def.displayName} · poziom {inst.level}/{r.def.MaxLevel} · {inst.specializationId ?? "bez specjalizacji"} · pola {r.cells.Count} · sloty: jednostki {r.unitSlots}, pułapki {r.trapSlots}", small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Ulepsz", GUILayout.Width(100))) Do("Ulepszenie", l => ArchitectOps.UpgradeRoom(l, catalog, SelectedRoom));
                if (GUILayout.Button("Obróć", GUILayout.Width(100))) Do("Obrót pomieszczenia", l => ArchitectOps.RotateRoom(l, catalog, SelectedRoom));
                if (GUILayout.Button("Wyburz", GUILayout.Width(100))) Do("Wyburzenie", l => ArchitectOps.Demolish(l, SelectedRoom));
                GUILayout.EndHorizontal();
                if (r.def.specializations.Count > 0)
                {
                    for (int i = 0; i < r.def.specializations.Count; i += 3)
                    {
                        GUILayout.BeginHorizontal();
                        foreach (var s in r.def.specializations.Skip(i).Take(3))
                            if (GUILayout.Button(catalog.Specialization(s)?.displayName ?? s, GUILayout.Width(100))) { var sid = s; Do("Specjalizacja", l => ArchitectOps.Specialize(l, catalog, SelectedRoom, sid)); }
                        GUILayout.EndHorizontal();
                    }
                }
                foreach (var p in inst.placements) GUILayout.Label($"· {catalog.Placeable(p.defId)?.displayName} [{p.id}]", small);
                foreach (var g in Layout.groups.Where(g => g.roomId == SelectedRoom)) GUILayout.Label($"· grupa {g.label} ×{g.members.Count}", small);
                foreach (var b in Layout.bosses.Where(b => b.roomId == SelectedRoom)) GUILayout.Label($"· boss {catalog.Boss(b.bossId)?.displayName}: {string.Join(", ", b.abilities)}", small);
                GUILayout.Space(4);
            }
            if (HoverPreview != null && (HoverPreview.gained.Count + HoverPreview.lost.Count + HoverPreview.strengthened.Count) > 0)
            {
                GUILayout.Label("Podgląd budowy", head);
                foreach (var s in HoverPreview.gained) GUILayout.Label($"+ {s.def.displayName}", good);
                foreach (var s in HoverPreview.strengthened) GUILayout.Label($"↑ {s.def.displayName}", good);
                foreach (var s in HoverPreview.lost) GUILayout.Label($"− {s.def.displayName}", err);
            }
            GUILayout.Label($"Synergie (limit {Layout.synergyLimit})", head);
            foreach (var s in view.Synergies.results.Where(x => x.status != SynergyStatus.Inactive).OrderBy(x => x.status))
                GUILayout.Label($"{Icon(s.status)} {s.def.displayName}{(s.stacks > 1 ? $" ×{s.stacks}" : "")}{(s.IsActive ? $" · siła {s.strength:0.00}" : "")}{(string.IsNullOrEmpty(s.note) ? "" : " · " + s.note)}",
                    s.IsActive ? good : s.status == SynergyStatus.Potential ? small : warn);
            if (rep != null)
            {
                GUILayout.Label($"Walidacja: {(rep.CanOpen ? "loch można otworzyć" : "BŁĘDY")} · zagrożenie {rep.threatUsed}/{Layout.threatBudget} · bossowie {rep.bossCount}", head);
                foreach (var i in rep.issues.Where(i => i.severity != IssueSeverity.Info).Take(30))
                    GUILayout.Label($"{i.code}: {i.message}", i.severity == IssueSeverity.Error ? err : warn);
            }
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
        }

        static string Icon(SynergyStatus s) => s switch
        {
            SynergyStatus.Active => "●", SynergyStatus.Potential => "○", SynergyStatus.Suppressed => "◌",
            SynergyStatus.Conflict => "✖", SynergyStatus.MissingContext => "?", _ => "·",
        };
    }
}
