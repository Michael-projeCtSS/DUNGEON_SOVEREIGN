using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace DungeonSovereign.Architect.View
{
    /// <summary>
    /// Expedition test: bakes a NavMesh over the built dungeon and walks a party of five (tank, healer, melee, ranged,
    /// caster) through any valid layout. The party picks the next node it can resolve (reachable room, condition met),
    /// walks there on the NavMesh, resolves it and opens the locks that depended on it, until the final node is done.
    /// Combat is not simulated yet: an encounter is resolved after a short pause (TECHNICAL PLACEHOLDER).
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
                var prefab = view.prefabs.Get(heroPrefabs[i % heroPrefabs.Length]);
                GameObject go;
                if (prefab != null) go = Instantiate(prefab, partyRoot);
                else { go = GameObject.CreatePrimitive(PrimitiveType.Capsule); go.transform.SetParent(partyRoot); Destroy(go.GetComponent<Collider>()); }
                go.name = $"Hero {role}";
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

        IEnumerator Expedition()
        {
            outcome = Outcome.Running; log.Clear(); visitedNodes.Clear(); PathLength = 0;
            CapStep(true);
            State = new ExpeditionState();
            float t0 = startTime = Time.time; endTime = -1;
            view.Build(layout, State);
            yield return null;
            Bake();
            BlockBackstage();
            SpawnParty();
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
                // resolve the encounter (no combat simulation yet)
                foreach (var gid in next.groupIds) if (view.groupObjects.TryGetValue(gid, out var gs)) foreach (var g in gs) if (g) g.gameObject.SetActive(false);
                foreach (var bid in next.bossIds) if (view.bossObjects.TryGetValue(bid, out var b) && b) b.gameObject.SetActive(false);
                yield return new WaitForSeconds(next.groupIds.Count + next.bossIds.Count > 0 ? encounterPause : encounterPause * 0.4f);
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
