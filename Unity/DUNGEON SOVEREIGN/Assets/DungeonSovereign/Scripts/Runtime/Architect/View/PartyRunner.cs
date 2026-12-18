using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Characters;
using DungeonSovereign.Combat;
using Unity.AI.Navigation;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;

namespace DungeonSovereign.Architect.View
{
    public static class ExpeditionExit
    {
        public static bool Finished(PartyRunner.Outcome value) =>
            value is PartyRunner.Outcome.Cleared or PartyRunner.Outcome.Stuck or PartyRunner.Outcome.Timeout or PartyRunner.Outcome.Retreated;

        public static bool RetryAllowed(CombatOutcome fight, int attempt, int limit) =>
            (fight == CombatOutcome.Wipe || fight == CombatOutcome.Timeout) && attempt > 0 && attempt < limit;
    }

    /// <summary>
    /// Expedition test: bakes a NavMesh over the built dungeon and walks a party of five (tank, healer, melee, ranged,
    /// caster) through any valid layout. The party picks the next node it can resolve (reachable room, condition met),
    /// walks there on the NavMesh, resolves it and opens the locks that depended on it, until the final node is done.
    /// With <see cref="simulateCombat"/> (CP026 vertical slice) every encounter is fought by a deterministic CombatSim
    /// (threat, healing, abilities, telegraphs, boss phases, the dungeon lord, death and retry, loot and gear changes),
    /// shown by <see cref="EncounterView"/>; without it an encounter is resolved after a short pause (fast layout tests).
    /// </summary>
    public sealed class PartyRunner : MonoBehaviour
    {
        public enum Outcome { NotRun, Running, Cleared, Stuck, Timeout, Retreated }

        public string OutcomeLabel => outcome switch
        {
            Outcome.Cleared => "wyprawa ukończona",
            Outcome.Retreated => "drużyna wycofała się po porażce",
            Outcome.Stuck => "droga zablokowana",
            Outcome.Timeout => "przekroczono czas marszu",
            Outcome.Running => "wyprawa w toku",
            _ => "przygotowanie"
        };
        public enum Role { Tank, Healer, Melee, Ranged, Caster }

        public ArchitectView view;
        [Header("CP027 world mode (monumental necropolis instead of the grid view)")]
        [Tooltip("When set, the expedition runs in this hand-built world: rooms by layout display names, real gates, a pre-baked NavMesh.")]
        public NecropolisWorld world;
        public ArchitectCatalog catalog;
        public ArchitectPrefabs prefabs;
        [Tooltip("Dungeon lord plan preset (LordPlan.Presets).")]
        public string lordPlan = "balanced";
        ArchitectCatalog Catalog => view ? view.catalog : catalog;
        ArchitectPrefabs Prefabs => view ? view.prefabs : prefabs;
        LayoutGeometry geo;
        readonly Dictionary<string, List<Transform>> worldEnemies = new();
        public float speed = 4.5f;
        public float encounterPause = 0.8f;
        public float legTimeout = 45f;
        public float timeScale = 1f;
        [Tooltip("Largest game-time step per frame during an expedition (s). NavMesh agents integrate once per frame: with time " +
                 "acceleration on a slow frame rate (x5 at 12 fps = 0.42 s a step) they overshoot corners and jam in doorways, and a leg " +
                 "times out (U05 necropolis test, CP024/CP025 diagnosis). The cap keeps the simulation the same at any frame rate; " +
                 "a slow machine plays the acceleration slower instead of differently. Unity caps the UNSCALED frame time, so the cap is " +
                 "maxStep / Time.timeScale, refreshed every frame (measured CP025: cap 0.1 at x5 still gave 0.5 s steps).")]
        public float maxStep = 0.1f;
        float savedMaxDelta = -1;
        public string[] heroPrefabs = (string[])DefaultHeroes.Clone();
        public static readonly string[] DefaultHeroes =
        {
            "Characters/U03F/PF_U03F_HumanMale", "Characters/U03F/PF_U03F_DwarfFemale", "Characters/U03/PF_U03_OrcMale",
            "Characters/U03/PF_U03_HighElfFemale", "Characters/U03F/PF_U03F_GnomeMale",
        };

        [Header("Combat (CP026 vertical slice)")]
        public bool simulateCombat;
        public ulong combatSeed = 26;
        public EncounterView encounter;
        public PartyExpedition PartyState { get; private set; }
        /// <summary>Production heroes for the slice (local Meshy prefabs); missing ones fall back to the default bases.</summary>
        public static readonly string[] SliceHeroes =
        {
            "Characters/Heroes/PF_U09_HERO_TANK_C_MOD", "Characters/Heroes/PF_U09_HERO_HEALER", "Characters/Heroes/PF_U09_HERO_ROGUE",
            "Characters/Heroes/PF_U09_HERO_HUNTER", "Characters/Heroes/PF_U09_HERO_MAGE",
        };

        public Outcome outcome = Outcome.NotRun;
        public readonly List<string> log = new();
        public readonly List<string> visitedNodes = new();
        public readonly List<NavMeshAgent> heroes = new();
        public ExpeditionState State { get; private set; }
        float startTime, endTime = -1;
        /// <summary>Expedition time in game seconds: live while running, frozen once it ends.</summary>
        public float Elapsed => outcome == Outcome.NotRun ? 0 : (endTime >= 0 ? endTime : Time.time) - startTime;
        public string CurrentNode { get; private set; }
        public float PathLength { get; private set; }

        NavMeshSurface surface;
        DungeonLayout layout;
        Transform partyRoot, blockers;

        void CapStep(bool on)
        {
            if (on) { if (savedMaxDelta < 0) savedMaxDelta = Time.maximumDeltaTime; Recap(); }
            else if (savedMaxDelta >= 0) { Time.maximumDeltaTime = savedMaxDelta; savedMaxDelta = -1; }
        }

        // maximumDeltaTime limits the unscaled frame time; the game-time step is that times timeScale.
        void Recap() { if (savedMaxDelta >= 0) Time.maximumDeltaTime = Mathf.Min(savedMaxDelta, maxStep / Mathf.Max(Time.timeScale, 0.01f)); }

        void Update() { if (outcome == Outcome.Running) Recap(); }

        void OnDisable() => CapStep(false);

        public void Stop()
        {
            StopAllCoroutines();
            CapStep(false);
            if (partyRoot) Destroy(partyRoot.gameObject);
            if (blockers) Destroy(blockers.gameObject);
            foreach (var l in worldEnemies.Values) foreach (var t in l) if (t) Destroy(t.gameObject);
            worldEnemies.Clear();
            heroes.Clear();
            if (outcome == Outcome.Running) outcome = Outcome.NotRun;
        }

        public void Run(DungeonLayout l)
        {
            Stop();
            layout = l;
            StartCoroutine(Expedition());
        }

        /// <summary>Hero agent = the project's Humanoid type, set in U05 to radius 0.25 m / climb 0.35 m: 1-cell corridors
        /// leave ~1.2 m between wall faces (ProjectSettings/NavMeshAreas.asset).</summary>
        public const int AgentType = 0;

        void Bake()
        {
            surface = view.Root.GetComponent<NavMeshSurface>();
            if (!surface) surface = view.Root.gameObject.AddComponent<NavMeshSurface>();
            surface.agentTypeID = AgentType;
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << 8) | (1 << 9) | 1;
            surface.BuildNavMesh();
        }

        /// <summary>Backstage rooms (barracks, forge, prison) are closed to heroes: carve their doorways.</summary>
        void BlockBackstage()
        {
            blockers = new GameObject("BackstageBlockers").transform; blockers.SetParent(view.Root, false);
            foreach (var k in view.Geometry.connections.Where(k => !k.a.def.heroAccessible || !k.b.def.heroAccessible))
            {
                var go = new GameObject($"Backstage {k.a.Id}-{k.b.Id}"); go.transform.SetParent(blockers, false);
                go.transform.SetPositionAndRotation(GridMath.EdgeCenter(k.cellA, k.dirFromA), Quaternion.Euler(0, GridMath.EdgeYawFacingInto(k.dirFromA), 0));
                var ob = go.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Box; ob.carving = true;
                ob.center = new Vector3(0, 2, 0); ob.size = new Vector3(2.4f, 4f, 1.2f);
            }
        }

        void SpawnParty()
        {
            partyRoot = new GameObject("Party").transform;
            if (view) partyRoot.SetParent(view.Root, false);
            partyRoot.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var start = world ? Sample(world.heroStart.position) : RoomPoint(geo.rooms.Values.First(r => r.def.isEntrance));
            for (int i = 0; i < 5; i++)
            {
                var role = (Role)i;
                var prefab = Prefab(heroPrefabs[i % heroPrefabs.Length]) ?? Prefab(DefaultHeroes[i]);
                GameObject go;
                if (prefab != null) go = Instantiate(prefab, partyRoot);
                else { go = GameObject.CreatePrimitive(PrimitiveType.Capsule); go.transform.SetParent(partyRoot); Destroy(go.GetComponent<Collider>()); }
                if (prefab != null) Presentation.ClassLoadouts.Register(go, heroPrefabs[i % heroPrefabs.Length]);   // CP044 VIS: class weapons/clips (F6, off by default)
                go.name = simulateCombat ? $"Hero {role} · {PartyExpedition.DefaultParty[i].name}" : $"Hero {role}";
                UI.Portraits.PortraitIdentity.Tag(go, prefab, PartyExpedition.DefaultProfiles[i % PartyExpedition.DefaultProfiles.Length].name, UI.Portraits.PortraitFamily.Hero);
                if (world) foreach (var an in go.GetComponentsInChildren<Animator>()) an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
                var p = Sample(start + Offset(i));
                go.transform.position = p;
                var a = go.AddComponent<NavMeshAgent>();
                a.agentTypeID = AgentType; a.radius = 0.25f; a.height = 1.8f; a.speed = speed * (role == Role.Tank ? 1.05f : 1f); a.acceleration = 20f; a.angularSpeed = 540f;
                a.stoppingDistance = 0.4f; a.autoBraking = true;
                a.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
                a.Warp(p);
                heroes.Add(a);
            }
        }

        GameObject Prefab(string key)
        {
            var p = Prefabs ? Prefabs.Get(key) : null;
#if UNITY_EDITOR
            if (!p && !string.IsNullOrEmpty(key)) p = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/DungeonSovereign/Prefabs/{key}.prefab");
#endif
            return p;
        }

        // loot slot → modular pieces (heroes that wear a ModularOutfit show the upgrade)
        static readonly Dictionary<string, string[]> SlotPieces = new()
        {
            ["Głowa"] = new[] { "HELM" }, ["Barki"] = new[] { "PAULDRON_L", "PAULDRON_R" }, ["Pierś"] = new[] { "CUIRASS" },
            ["Dłonie"] = new[] { "GAUNTLET_L", "GAUNTLET_R" }, ["Nogi"] = new[] { "GREAVE_L", "GREAVE_R" },
        };

        void ShowGear(LootDrop d)
        {
            int i = PartyState.heroes.FindIndex(h => h.name == d.hero);
            if (i < 0 || i >= heroes.Count || !SlotPieces.TryGetValue(d.slot, out var ids)) return;
            var outfit = heroes[i].GetComponentInChildren<ModularOutfit>();
            if (outfit == null) return;
            foreach (var id in ids) if (outfit.Equip(id)) log.Add($"{d.hero} zakłada: {id}");
        }

        Transform SpawnAdd(Combatant c)
        {
            var near = encounter.actors.Values.Where(a => a.t && a.c.side == Side.Dungeon && a.c.Alive && !a.c.isAdd).Select(a => a.t).FirstOrDefault();
            var at = near ? near.position + Quaternion.Euler(0, 47 * c.id, 0) * Vector3.forward * 2.2f : heroes[0].transform.position + Vector3.forward * 4;
            at = Sample(at);
            var p = Prefab(c.prefabPath);
            GameObject go;
            if (p) go = Instantiate(p, at, Quaternion.identity, partyRoot);
            else { go = GameObject.CreatePrimitive(PrimitiveType.Capsule); go.transform.SetParent(partyRoot); go.transform.position = at + Vector3.up; }
            go.name = $"Add · {c.name}";
            UI.Portraits.PortraitIdentity.Tag(go, p, c.unitId ?? c.name, UI.Portraits.PortraitFamily.Creature);
            foreach (var col in go.GetComponentsInChildren<Collider>()) col.enabled = false;
            return go.transform;
        }

        /// <summary>Fights one encounter node with retries. Yields until it is won or the party gives up.</summary>
        IEnumerator Fight(ProgressionNode next, Vector3 safe)
        {
            bool boss = ExpeditionRunner.IsBoss(next);
            int tier = ExpeditionRunner.Tier(next);
            encounter.finalEncounter = ExpeditionRunner.UnlocksFinale(layout, next);
            lastFightWon = false;
            for (int attempt = 1; attempt <= PartyState.maxAttempts; attempt++)
            {
                var enemies = PartyState.Enemies(layout, next);
                var sim = PartyState.Begin(next.label ?? next.id, enemies, boss);
                var map = new List<(Combatant, Transform)>();
                for (int i = 0; i < heroes.Count && i < PartyState.heroes.Count; i++) map.Add((PartyState.heroes[i], heroes[i].transform));
                var objs = new List<Transform>();
                if (world) objs.AddRange(WorldEnemies(next, enemies));
                else
                {
                    foreach (var gid in next.groupIds) if (view.groupObjects.TryGetValue(gid, out var gs)) objs.AddRange(gs);
                    foreach (var bid in next.bossIds) if (view.bossObjects.TryGetValue(bid, out var b)) objs.Add(b);
                }
                if (world && world.Find(layout.Room(next.roomId)?.displayName) is { } wr) encounter.arenaRadius = wr.arena;
                for (int i = 0; i < enemies.Count; i++) map.Add((enemies[i], i < objs.Count ? objs[i] : null));
                int j0 = PartyState.journal.Count, l0 = PartyState.loot.Count;
                yield return encounter.Fight(sim, map, SpawnAdd, attempt);
                PartyState.Finish(sim, tier, boss, next.kind == NodeKind.Elite);
                for (int j = j0; j < PartyState.journal.Count; j++) { log.Add($"{Time.time - startTime:0.0}s · {PartyState.journal[j]}"); encounter.Note(PartyState.journal[j]); }
                for (int k = l0; k < PartyState.loot.Count; k++) if (PartyState.loot[k].equipped) ShowGear(PartyState.loot[k]);
                if (sim.outcome == CombatOutcome.Victory) { encounter.ReviveParty(); lastFightWon = true; yield break; }
                if (!ExpeditionExit.RetryAllowed(sim.outcome, attempt, PartyState.maxAttempts)) yield break;
                encounter.ReviveParty();
                // death and retry: back to the last safe room, everyone revives, the encounter resets
                encounter.ResetActors();
                for (int i = 0; i < heroes.Count; i++)
                    if (!heroes[i].Warp(Sample(safe + Offset(i))))
                    {
                        StopLeg(Outcome.Stuck, $"Brak punktu odrodzenia dla {(Role)i}");
                        yield break;
                    }
                encounter.Note("Drużyna odradza się i wraca do walki");
                yield return new WaitForSeconds(1.5f);
                var target = NodePoint(next, safe);
                yield return WalkTo(target, next.label ?? next.id);
                if (outcome != Outcome.Running) yield break;
            }
        }

        bool lastFightWon;

        void StopLeg(Outcome reason, string message)
        {
            log.Add(message);
            outcome = reason;
            endTime = Time.time;
            CapStep(false);
            foreach (var hero in heroes)
                if (hero && hero.isActiveAndEnabled && hero.isOnNavMesh) hero.ResetPath();
        }

        // Initial approach and every retry have the same arrival gate.
        IEnumerator WalkTo(Vector3 target, string label)
        {
            var goals = new Vector3[heroes.Count];
            for (int i = 0; i < heroes.Count; i++)
            {
                var a = heroes[i];
                goals[i] = Sample(target + Offset(i));
                if (!a || !a.isActiveAndEnabled || !a.isOnNavMesh || !a.SetDestination(goals[i]))
                {
                    StopLeg(Outcome.Stuck, $"Brak trasy dla {(Role)i} do {label}");
                    yield break;
                }
            }
            float elapsed = 0;
            while (true)
            {
                bool arrived = true;
                for (int i = 0; i < heroes.Count; i++)
                {
                    var a = heroes[i];
                    if (!a || !a.isActiveAndEnabled || !a.isOnNavMesh)
                    {
                        StopLeg(Outcome.Stuck, $"Utrata nawigacji w drodze do {label}");
                        yield break;
                    }
                    if (a.pathPending || a.remainingDistance > 1.6f ||
                        Vector3.Distance(a.transform.position, goals[i]) > 1.6f + Mathf.Abs(a.baseOffset)) arrived = false;
                }
                if (arrived) yield break;
                elapsed += Time.deltaTime;
                if (elapsed > legTimeout)
                {
                    StopLeg(Outcome.Timeout, $"Przekroczono czas marszu do {label}");
                    yield break;
                }
                yield return null;
            }
        }

        static Vector3 Offset(int i) => i == 0 ? Vector3.zero : Quaternion.Euler(0, 72 * i, 0) * Vector3.forward * 1.4f;

        static Vector3 Sample(Vector3 p) => NavMesh.SamplePosition(p, out var hit, 3f, new NavMeshQueryFilter { agentTypeID = AgentType, areaMask = NavMesh.AllAreas }) ? hit.position : p;

        /// <summary>A walkable point in the room: the cell nearest its centroid that is plain floor and free.</summary>
        public static Vector3 RoomPoint(ResolvedRoom r)
        {
            var c = r.Centroid;
            var best = r.cells.Where(kv => kv.Value is CellKind.Floor or CellKind.Bridge && !r.blockedCells.Contains(kv.Key))
                              .OrderBy(kv => (kv.Key - c).sqrMagnitude).Select(kv => kv.Key).DefaultIfEmpty(r.cells.Keys.First()).First();
            return GridMath.CellCenter(best);
        }

        Vector3 lastSafe;

        /// <summary>Where the party goes for a node: in the world, an approach point short of the encounter (the enemies
        /// stand at the encounter point) or the room's anchor; on the grid, the room's free cell.</summary>
        Vector3 NodePoint(ProgressionNode n, Vector3 from)
        {
            if (!world) return Sample(RoomPoint(geo.rooms[n.roomId]));
            var r = world.Find(layout.Room(n.roomId)?.displayName);
            if (r == null) { Debug.LogWarning($"PartyRunner: world has no room '{layout.Room(n.roomId)?.displayName}'"); return Sample(from); }
            if (n.groupIds.Count + n.bossIds.Count == 0) return world.AnchorPoint(r);
            var ep = world.EncounterPoint(r);
            var d = from - ep; d.y = 0;
            var approach = ep + (d.sqrMagnitude > 1 ? d.normalized : Vector3.back) * Mathf.Min(10f, r.arena * 0.55f);
            var path = new NavMeshPath();
            // prefer the approach along the walked route; fall back to the encounter point itself
            return NavMesh.CalculatePath(Sample(from), Sample(approach), NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete ? Sample(approach) : ep;
        }

        /// <summary>World mode: the node's defenders as production models (Meshy skins, local prefabs) at the encounter
        /// point in a formation facing the way the party comes from; spawned once, reused on retries.</summary>
        static readonly ProfilerMarker EnemiesMarker = new("DS.Runner.WorldEnemies"), LocksMarker = new("DS.Runner.RefreshLocks");   // CP042

        List<Transform> WorldEnemies(ProgressionNode n, List<Combatant> enemies)
        {
            using var _ = EnemiesMarker.Auto();
            if (worldEnemies.TryGetValue(n.id, out var list) && list.Count == enemies.Count) return list;
            if (list != null) foreach (var t in list) if (t) Destroy(t.gameObject);
            list = new List<Transform>();
            var r = world.Find(layout.Room(n.roomId)?.displayName);
            var ep = r != null ? world.EncounterPoint(r) : heroes[0].transform.position;
            var toParty = heroes.Count > 0 ? heroes[0].transform.position - ep : Vector3.back; toParty.y = 0;
            var face = Quaternion.LookRotation(toParty.sqrMagnitude > 1 ? toParty.normalized : Vector3.back);
            int minions = enemies.Count(e => !e.isBoss), k = 0;
            foreach (var c in enemies)
            {
                Vector3 local = c.isBoss ? new Vector3(0, 0, -2.5f) : new Vector3((k - (minions - 1) / 2f) * 2.4f, 0, 1.8f + (k % 2) * 1.6f);
                if (!c.isBoss) k++;
                var at = Sample(ep + face * local);
                var skin = world.SkinFor(c.unitId);
                var prefab = skin != null && skin.asset ? skin.asset : Prefab(c.prefabPath);
                GameObject go = prefab ? Instantiate(prefab, at, face, partyRoot) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
                if (!prefab) { go.transform.SetParent(partyRoot); go.transform.SetPositionAndRotation(at + Vector3.up, face); }
                if (skin != null && skin.asset) go.transform.localScale *= skin.scale;
                go.name = $"Enemy · {c.name}";
                UI.Portraits.PortraitIdentity.Tag(go, prefab, c.unitId ?? c.name, c.isBoss ? UI.Portraits.PortraitFamily.Boss : UI.Portraits.PortraitFamily.Creature, skin != null && skin.asset ? skin.scale : 1f);
                foreach (var col in go.GetComponentsInChildren<Collider>()) col.enabled = false;
                foreach (var an in go.GetComponentsInChildren<Animator>()) an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                list.Add(go.transform);
            }
            worldEnemies[n.id] = list;
            return list;
        }

        /// <summary>World mode: defenders of the next encounters stand in their rooms before the party arrives.</summary>
        void SpawnWorldDefenders()
        {
            foreach (var n in layout.progression.nodes.Where(n => n.groupIds.Count + n.bossIds.Count > 0))
                WorldEnemies(n, PartyState != null ? PartyState.Enemies(layout, n) : new List<Combatant>());
        }

        void RefreshLocks()
        {
            using var _ = LocksMarker.Auto();
            if (world) world.RefreshLocks(layout, State); else view.RefreshLocks(layout, State);
        }

        IEnumerator Expedition()
        {
            lastSafe = Vector3.zero;
            outcome = Outcome.Running; log.Clear(); visitedNodes.Clear(); PathLength = 0;
            CapStep(true);
            State = new ExpeditionState();
            float t0 = startTime = Time.time; endTime = -1;
            if (world)
            {
                geo = new LayoutGeometry(layout, Catalog);
                world.CloseAll();
                RefreshLocks();
                yield return null;
            }
            else
            {
                view.Build(layout, State);
                yield return null;
                geo = view.Geometry;
                Bake();
                BlockBackstage();
            }
            SpawnParty();
            if (simulateCombat)
            {
                var plan = LordPlan.Preset(lordPlan);
                PartyState = new PartyExpedition(Catalog, combatSeed, plan);
                if (world) SpawnWorldDefenders();
                if (!encounter) encounter = GetComponent<EncounterView>() ?? gameObject.AddComponent<EncounterView>();
                encounter.expedition = PartyState;
                encounter.lordAuto = plan.autoWill;
                encounter.reserveFinalWill = plan.reserveFinalWill;
                encounter.feed.Clear();
                // the tank starts without helmet and pauldrons: loot shows the gear change on the modular hero
                var outfit = heroes.Count > 0 ? heroes[0].GetComponentInChildren<ModularOutfit>() : null;
                if (outfit) foreach (var id in new[] { "HELM", "PAULDRON_L", "PAULDRON_R" }) outfit.Unequip(id);
            }
            yield return null;
            foreach (var e in layout.progression.nodes.Where(n => n.kind == NodeKind.Entrance).ToList())
            { ExpeditionRules.Complete(layout, State, e.id); visitedNodes.Add(e.id); log.Add($"0,0s · wejście „{e.label ?? e.id}”"); }
            while (true)
            {
                var avail = ExpeditionRules.Available(layout, geo, State);
                if (avail.Count == 0) break;
                // required nodes first, then optional; nearest first
                var here = heroes[0].transform.position;
                var next = avail.OrderBy(n => n.required ? 0 : 1)
                                .ThenBy(n => (NodePoint(n, here) - here).sqrMagnitude).First();
                CurrentNode = next.id;
                var target = NodePoint(next, here);
                if (lastSafe == Vector3.zero) lastSafe = Sample(here);
                var path = new NavMeshPath();
                var filter = new NavMeshQueryFilter { agentTypeID = AgentType, areaMask = NavMesh.AllAreas };
                float wait = 0;                                      // carving updates land a few frames after a lock opens
                while (!NavMesh.CalculatePath(Sample(here), target, filter, path) || path.status != NavMeshPathStatus.PathComplete)
                {
                    wait += Time.unscaledDeltaTime;
                    if (wait > 3f) { log.Add($"STUCK: brak ścieżki NavMesh do {next.label ?? next.id} ({next.roomId})"); outcome = Outcome.Stuck; endTime = Time.time; CapStep(false); yield break; }
                    yield return null;
                }
                for (int i = 1; i < path.corners.Length; i++) PathLength += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                yield return WalkTo(target, next.label ?? next.id);
                if (outcome != Outcome.Running) yield break;
                if (simulateCombat && next.groupIds.Count + next.bossIds.Count > 0)
                {
                    yield return Fight(next, lastSafe);
                    if (outcome != Outcome.Running) yield break;
                    if (!lastFightWon)
                    {
                        log.Add($"Drużyna wycofuje się po {PartyState.maxAttempts} próbach: {next.label ?? next.id}");
                        outcome = Outcome.Retreated; endTime = Time.time; CapStep(false); yield break;
                    }
                }
                else
                {
                // resolve the encounter (no combat simulation yet)
                if (view)
                {
                    foreach (var gid in next.groupIds) if (view.groupObjects.TryGetValue(gid, out var gs)) foreach (var g in gs) if (g) g.gameObject.SetActive(false);
                    foreach (var bid in next.bossIds) if (view.bossObjects.TryGetValue(bid, out var b) && b) b.gameObject.SetActive(false);
                }
                yield return new WaitForSeconds(next.groupIds.Count + next.bossIds.Count > 0 ? encounterPause : encounterPause * 0.4f);
                }
                lastSafe = target;
                ExpeditionRules.Complete(layout, State, next.id);
                visitedNodes.Add(next.id);
                RefreshLocks();
                log.Add($"{Time.time - t0:0.0}s · {next.kind} „{next.label ?? next.id}” w {next.roomId}" + (next.activates.Count > 0 ? $" → mechanizm {string.Join(", ", next.activates)}" : ""));
                yield return null;
            }
            endTime = Time.time;
            CapStep(false);
            CurrentNode = null;
            outcome = ExpeditionRules.Cleared(layout, State) ? Outcome.Cleared : Outcome.Stuck;
            log.Add(outcome == Outcome.Cleared ? $"UKOŃCZONO w {Elapsed:0.0}s, droga {PathLength:0} m" : "Drużyna utknęła: brak dostępnych węzłów, loch nieukończony");
        }
    }
}
