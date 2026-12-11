using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Characters;
using DungeonSovereign.Combat;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace DungeonSovereign.Architect.View
{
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
        public enum Outcome { NotRun, Running, Cleared, Stuck, Timeout }
        public enum Role { Tank, Healer, Melee, Ranged, Caster }

        public ArchitectView view;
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
            partyRoot = new GameObject("Party (test)").transform; partyRoot.SetParent(view.Root, false);
            partyRoot.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var entrance = view.Geometry.rooms.Values.First(r => r.def.isEntrance);
            var start = RoomPoint(entrance);
            for (int i = 0; i < 5; i++)
            {
                var role = (Role)i;
                var prefab = Prefab(heroPrefabs[i % heroPrefabs.Length]) ?? Prefab(DefaultHeroes[i]);
                GameObject go;
                if (prefab != null) go = Instantiate(prefab, partyRoot);
                else { go = GameObject.CreatePrimitive(PrimitiveType.Capsule); go.transform.SetParent(partyRoot); Destroy(go.GetComponent<Collider>()); }
                go.name = simulateCombat ? $"Hero {role} · {PartyExpedition.DefaultParty[i].name}" : $"Hero {role}";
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
            var p = view.prefabs.Get(key);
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
            foreach (var col in go.GetComponentsInChildren<Collider>()) col.enabled = false;
            return go.transform;
        }

        /// <summary>Fights one encounter node with retries. Yields until it is won or the party gives up.</summary>
        IEnumerator Fight(ProgressionNode next, Vector3 safe)
        {
            bool boss = next.kind is NodeKind.Boss or NodeKind.MiniBoss;
            int tier = boss ? 3 : next.kind == NodeKind.Elite ? 2 : 1;
            for (int attempt = 1; attempt <= PartyState.maxAttempts; attempt++)
            {
                var enemies = PartyState.Enemies(layout, next);
                var sim = PartyState.Begin(next.label ?? next.id, enemies, boss);
                var map = new List<(Combatant, Transform)>();
                for (int i = 0; i < heroes.Count && i < PartyState.heroes.Count; i++) map.Add((PartyState.heroes[i], heroes[i].transform));
                var objs = new List<Transform>();
                foreach (var gid in next.groupIds) if (view.groupObjects.TryGetValue(gid, out var gs)) objs.AddRange(gs);
                foreach (var bid in next.bossIds) if (view.bossObjects.TryGetValue(bid, out var b)) objs.Add(b);
                for (int i = 0; i < enemies.Count; i++) map.Add((enemies[i], i < objs.Count ? objs[i] : null));
                int j0 = PartyState.journal.Count, l0 = PartyState.loot.Count;
                yield return encounter.Fight(sim, map, SpawnAdd, attempt);
                PartyState.Finish(sim, tier, boss, next.kind == NodeKind.Elite); encounter.ReviveParty();
                for (int j = j0; j < PartyState.journal.Count; j++) { log.Add($"{Time.time - startTime:0.0}s · {PartyState.journal[j]}"); encounter.Note(PartyState.journal[j]); }
                for (int k = l0; k < PartyState.loot.Count; k++) if (PartyState.loot[k].equipped) ShowGear(PartyState.loot[k]);
                if (sim.outcome == CombatOutcome.Victory) { lastFightWon = true; yield break; }
                // death and retry: back to the last safe room, everyone revives, the encounter resets
                encounter.ResetActors();
                for (int i = 0; i < heroes.Count; i++) heroes[i].Warp(Sample(safe + Offset(i)));
                encounter.Note("Drużyna odradza się i wraca do walki");
                yield return new WaitForSeconds(1.5f);
                var target = Sample(RoomPoint(view.Geometry.rooms[next.roomId]));
                for (int i = 0; i < heroes.Count; i++) heroes[i].SetDestination(Sample(target + Offset(i)));
                float leg = 0;
                while (heroes.Any(a => a.pathPending || a.remainingDistance > 1.6f) && leg < legTimeout) { leg += Time.deltaTime; yield return null; }
            }
            lastFightWon = false;
        }

        bool lastFightWon;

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

        IEnumerator Expedition()
        {
            lastSafe = Vector3.zero;
            outcome = Outcome.Running; log.Clear(); visitedNodes.Clear(); PathLength = 0;
            CapStep(true);
            State = new ExpeditionState();
            float t0 = startTime = Time.time; endTime = -1;
            view.Build(layout, State);
            yield return null;
            Bake();
            BlockBackstage();
            SpawnParty();
            if (simulateCombat)
            {
                PartyState = new PartyExpedition(view.catalog, combatSeed);
                if (!encounter) encounter = GetComponent<EncounterView>() ?? gameObject.AddComponent<EncounterView>();
                encounter.expedition = PartyState;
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
                var avail = ExpeditionRules.Available(layout, view.Geometry, State);
                if (avail.Count == 0) break;
                // required nodes first, then optional; nearest first
                var here = heroes[0].transform.position;
                var next = avail.OrderBy(n => n.required ? 0 : 1)
                                .ThenBy(n => (RoomPoint(view.Geometry.rooms[n.roomId]) - here).sqrMagnitude).First();
                CurrentNode = next.id;
                var target = Sample(RoomPoint(view.Geometry.rooms[next.roomId]));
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
                for (int i = 0; i < heroes.Count; i++) heroes[i].SetDestination(Sample(target + Offset(i)));
                float leg = 0;
                while (heroes.Any(a => a.pathPending || a.remainingDistance > 1.6f))
                {
                    leg += Time.deltaTime;
                    if (leg > legTimeout) { log.Add($"TIMEOUT w drodze do {next.label ?? next.id}"); outcome = Outcome.Timeout; endTime = Time.time; CapStep(false); yield break; }
                    yield return null;
                }
                if (simulateCombat && next.groupIds.Count + next.bossIds.Count > 0)
                {
                    yield return Fight(next, lastSafe);
                    if (!lastFightWon)
                    {
                        log.Add($"Drużyna wycofuje się po {PartyState.maxAttempts} próbach: {next.label ?? next.id}");
                        outcome = Outcome.Stuck; endTime = Time.time; CapStep(false); yield break;
                    }
                }
                else
                {
                // resolve the encounter (no combat simulation yet)
                foreach (var gid in next.groupIds) if (view.groupObjects.TryGetValue(gid, out var gs)) foreach (var g in gs) if (g) g.gameObject.SetActive(false);
                foreach (var bid in next.bossIds) if (view.bossObjects.TryGetValue(bid, out var b) && b) b.gameObject.SetActive(false);
                yield return new WaitForSeconds(next.groupIds.Count + next.bossIds.Count > 0 ? encounterPause : encounterPause * 0.4f);
                }
                lastSafe = target;
                ExpeditionRules.Complete(layout, State, next.id);
                visitedNodes.Add(next.id);
                view.RefreshLocks(layout, State);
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
