using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Combat;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;

namespace DungeonSovereign.Architect.View
{
    /// <summary>
    /// CP026 vertical slice: plays a deterministic <see cref="CombatSim"/> fight in the built dungeon. The simulation
    /// decides everything (targets, threat, damage, mechanics); this view only moves the actors to sensible MMORPG
    /// positions (tank and melee at the target, ranged/healer/caster behind, sidesteps during telegraphs), plays the
    /// animator states it finds (Attack, Cast, Hit, Death), draws telegraph circles, health bars, the combat feed and the
    /// dungeon lord's intervention buttons. HUD: TECHNICAL PLACEHOLDER.
    /// </summary>
    public sealed class EncounterView : MonoBehaviour
    {
        public bool showHud = true;
        [Tooltip("Demo policy: the lord spends will at boss health thresholds (the player can also press the buttons).")]
        public bool lordAuto = true;
        [System.NonSerialized] public bool reserveFinalWill, finalEncounter;
        public float heroSpeed = 4.5f, enemySpeed = 3.2f;
        [Header("CP027 detailed level")]
        [Tooltip("Play fights on the detailed (spatial) simulation level: positions, ranges, sight and areas come from the sim.")]
        public bool spatial = true;
        [Tooltip("Arena radius sampled around the fight (metres).")]
        public float arenaRadius = 22f;
        public ArenaGrid Arena { get; private set; }
        /// <summary>Called when a fight starts, after the arena exists (world mode: atmosphere, camera).</summary>
        public Action<CombatSim> onFightStart;

        public CombatSim Sim { get; private set; }
        public int Attempt { get; private set; }
        public readonly List<string> feed = new();
        public readonly Dictionary<int, Actor> actors = new();
        public PartyExpedition expedition;
        Func<Combatant, Transform> spawnAdd;
        int lordUsed;

        public sealed class Actor
        {
            public Combatant c;
            public Transform t;
            public NavMeshAgent agent;
            public Animator anim;
            public Vector3 home; public Quaternion homeRot;
            public bool fallen;
            public float nextRepath, nextHit;
            public Vector3 lastDest;
            public Vector2 prev, cur;            // sim positions of the last two steps (interpolation)
        }

        static readonly int SpeedId = Animator.StringToHash("Speed");

        public void Note(string line) { feed.Add(line); if (feed.Count > 40) feed.RemoveAt(0); }

        public Actor Register(Combatant c, Transform t)
        {
            var a = new Actor { c = c, t = t, agent = t ? t.GetComponent<NavMeshAgent>() : null, anim = t ? t.GetComponentInChildren<Animator>() : null };
            if (t) { a.home = t.position; a.homeRot = t.rotation; }
            actors[c.id] = a;
            return a;
        }

        public IEnumerator Fight(CombatSim sim, IList<(Combatant c, Transform t)> map, Func<Combatant, Transform> addSpawner, int attempt)
        {
            Sim = sim; Attempt = attempt; spawnAdd = addSpawner; lordUsed = 0;
            actors.Clear();
            foreach (var (c, t) in map) Register(c, t);
            if (spatial) BeginSpatial(sim);
            using (FightStartMarker.Auto()) onFightStart?.Invoke(sim);
            sim.OnEvent += OnEvent;
            Note($"— {sim.encounterName}{(attempt > 1 ? $" (próba {attempt})" : "")} —");
            float acc = 0;
            while (sim.outcome == CombatOutcome.Running)
            {
                acc += Time.deltaTime;
                while (acc >= CombatSim.Dt && sim.outcome == CombatOutcome.Running)
                {
                    if (spatial) foreach (var a in actors.Values) a.prev = a.c.pos;
                    sim.Step(); acc -= CombatSim.Dt;
                    if (spatial) foreach (var a in actors.Values) a.cur = a.c.pos;
                }
                if (lordAuto && (!reserveFinalWill || finalEncounter)) LordPolicy();
                foreach (var c in sim.all) if (!actors.ContainsKey(c.id)) { var a = Register(c, spawnAdd?.Invoke(c)); a.prev = a.cur = c.pos; if (spatial && a.t) a.t.position = World(c.pos); }
                if (spatial) { SpatialMove(acc / CombatSim.Dt); DrawAreas(); } else Move();
                yield return null;
            }
            sim.OnEvent -= OnEvent;
            ClearAreas();
            if (spatial) EndSpatial();
            foreach (var a in actors.Values) if (a.agent && a.agent.enabled && a.agent.isOnNavMesh && a.c.Alive) a.agent.ResetPath();
            yield return new WaitForSeconds(1.5f);
        }

        // ------------------------------------------------------------------ detailed level: arena from the scene, sim-driven actors
        /// <summary>Samples the scene around the fight into an ArenaGrid: NavMesh = walkable; colliders at chest
        /// height = blocks sight (pillars, walls); an abyss is neither walkable nor blocking.</summary>
        static readonly ProfilerMarker FightStartMarker = new("DS.Encounter.FightStartListeners");
        static readonly ProfilerMarker SampleMarker = new("DS.Encounter.SampleArena"), BeginMarker = new("DS.Encounter.BeginSpatial");   // CP042

        public static ArenaGrid SampleArena(Vector3 center, float radius, float floorY, float cell = 0.5f)
        {
            using var _ = SampleMarker.Auto();
            int n = Mathf.CeilToInt(radius * 2 / cell);
            var g = new ArenaGrid(new Vector2(center.x - n * cell / 2, center.z - n * cell / 2), cell, n, n);
            var filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
            int mask = Physics.DefaultRaycastLayers;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var c = g.Center(x, y);
                    if ((c - new Vector2(center.x, center.z)).sqrMagnitude > radius * radius) continue;
                    var p = new Vector3(c.x, floorY, c.y);
                    int i = x + y * n;
                    if (NavMesh.SamplePosition(p, out var hit, 2.6f, filter) && new Vector2(hit.position.x - c.x, hit.position.z - c.y).sqrMagnitude < 0.3f * 0.3f && Mathf.Abs(hit.position.y - floorY) < 2.5f)
                    { g.flags[i] |= ArenaGrid.Walk; g.height[i] = hit.position.y; }
                    else g.height[i] = floorY;
                    if (Physics.CheckBox(new Vector3(c.x, floorY + 1.3f, c.y), new Vector3(cell * 0.45f, 0.5f, cell * 0.45f), Quaternion.identity, mask, QueryTriggerInteraction.Ignore))
                    { g.flags[i] |= ArenaGrid.Block; g.flags[i] &= unchecked((byte)~ArenaGrid.Walk); }
                }
            return g;
        }

        void BeginSpatial(CombatSim sim)
        {
            using var _ = BeginMarker.Auto();
            var party = actors.Values.Where(a => a.c.side == Side.Party && a.t).ToList();
            var foes = actors.Values.Where(a => a.c.side == Side.Dungeon && a.t).ToList();
            var pc = party.Count > 0 ? party.Aggregate(Vector3.zero, (s, a) => s + a.t.position) / party.Count : Vector3.zero;
            var ec = foes.Count > 0 ? foes.Aggregate(Vector3.zero, (s, a) => s + a.t.position) / foes.Count : pc + Vector3.forward * 10;
            var center = Vector3.Lerp(pc, ec, 0.6f);
            Arena = SampleArena(center, arenaRadius, ec.y);
            foreach (var a in actors.Values)
            {
                if (!a.t) continue;
                if (a.agent) { if (a.agent.isOnNavMesh) a.agent.ResetPath(); a.agent.enabled = false; }
                a.c.pos = new Vector2(a.t.position.x, a.t.position.z);
                var f = a.t.forward; a.c.facing = new Vector2(f.x, f.z).normalized;
                a.c.placed = true;
                a.prev = a.cur = a.c.pos;
            }
            sim.UseArena(Arena, new Vector2(pc.x, pc.z), new Vector2(ec.x, ec.z));
            foreach (var a in actors.Values) { a.prev = a.cur = a.c.pos; if (a.t) a.t.position = World(a.c.pos); }
        }

        void EndSpatial()
        {
            foreach (var a in actors.Values)
            {
                if (!a.agent || !a.t) continue;
                a.agent.enabled = true;
                if (NavMesh.SamplePosition(a.t.position, out var hit, 3f, NavMesh.AllAreas)) a.agent.Warp(hit.position);
            }
        }

        Vector3 World(Vector2 p)
        {
            float y = Arena != null ? Arena.Height(p) : 0f;
            return new Vector3(p.x, y, p.y);
        }

        void SpatialMove(float k)
        {
            foreach (var a in actors.Values)
            {
                if (!a.t || a.fallen) continue;
                var p = Vector2.Lerp(a.prev, a.cur, Mathf.Clamp01(k));
                a.t.position = World(p);
                var f = a.c.facing;
                if (f.sqrMagnitude > 0.01f) a.t.rotation = Quaternion.RotateTowards(a.t.rotation, Quaternion.LookRotation(new Vector3(f.x, 0, f.y)), 540f * Time.deltaTime);
                if (a.anim && a.anim.isActiveAndEnabled && HasParam(a.anim, SpeedId))
                    a.anim.SetFloat(SpeedId, a.c.Alive ? a.c.velocity.magnitude : 0f, 0.1f, Time.deltaTime);
            }
        }

        // ------------------------------------------------------------------ telegraphed areas (real shapes from the sim)
        readonly Dictionary<int, (Transform root, Transform fill, Renderer outline)> areaViews = new();
        static Material areaEdge, areaFill, areaOutline;
        /// <summary>CP035: crisp outline on the edge of every telegraphed area, pulsing in the last quarter of the cast
        /// (CP034 frames: the soft 0.22 disc edge was hard to read on the dark floor). Off = CP032 look (evidence A/B).</summary>
        public static bool telegraphOutline = true;
        static MaterialPropertyBlock outlineBlock;      // created on first use: Unity objects cannot be built in a type initializer

        void DrawAreas()
        {
            if (Sim == null) return;
            EnsureAreaMats();
            var live = new HashSet<int>();
            foreach (var a in Sim.areas)
            {
                live.Add(a.id);
                if (!areaViews.TryGetValue(a.id, out var v))
                {
                    var root = new GameObject($"Area {a.ability}").transform;
                    var mesh = a.cone ? Fan(a.halfAngle, 1f) : Fan(180f, 1f);
                    var edge = Shape("Edge", mesh, areaEdge, root); var fill = Shape("Fill", mesh, areaFill, root);
                    edge.localScale = new Vector3(a.radius, 1, a.radius);
                    root.position = World(a.center) + Vector3.up * 0.06f;
                    root.rotation = Quaternion.LookRotation(new Vector3(a.dir.x, 0, a.dir.y));
                    fill.localPosition = Vector3.up * 0.01f;
                    Renderer outline = null;
                    if (telegraphOutline)
                    {
                        var o = Shape("Outline", OutlineMesh(a.cone ? a.halfAngle : 180f, a.radius), areaOutline, root);
                        o.localPosition = Vector3.up * 0.02f; outline = o.GetComponent<Renderer>();
                    }
                    v = areaViews[a.id] = (root, fill, outline);
                }
                float k = Mathf.Clamp01((Sim.time - a.start) / Mathf.Max(0.1f, a.resolveAt - a.start));
                v.fill.localScale = new Vector3(a.radius * k, 1, a.radius * k);
                if (v.outline)
                {
                    float alpha = k < 0.75f ? 0.75f : 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(Sim.time * 12f));
                    outlineBlock ??= new MaterialPropertyBlock();
                    outlineBlock.SetColor("_BaseColor", new Color(1f, 0.42f, 0.16f, alpha));
                    v.outline.SetPropertyBlock(outlineBlock);
                }
            }
            foreach (var id in areaViews.Keys.Where(id => !live.Contains(id)).ToList()) { if (areaViews[id].root) Destroy(areaViews[id].root.gameObject); areaViews.Remove(id); }
        }

        void ClearAreas() { foreach (var v in areaViews.Values) if (v.root) Destroy(v.root.gameObject); areaViews.Clear(); }

        static Transform Shape(string n, Mesh m, Material mat, Transform parent)
        {
            var go = new GameObject(n); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go.transform;
        }

        static readonly Dictionary<(int, int), Mesh> outlines = new();
        /// <summary>Edge band of an area in world metres (0.16 m wide, independent of the radius); cones add both sides.</summary>
        static Mesh OutlineMesh(float halfAngle, float radius)
        {
            var key = (Mathf.RoundToInt(halfAngle), Mathf.RoundToInt(radius * 10f));
            if (outlines.TryGetValue(key, out var m) && m) return m;
            const float w = 0.16f;
            var parts = new List<CombineInstance> { new() { mesh = CombatVfx.Annulus(radius - w, radius, Mathf.Max(24, Mathf.CeilToInt(halfAngle / 3f)), -halfAngle, halfAngle), transform = Matrix4x4.identity } };
            if (halfAngle < 179f)
                foreach (float side in new[] { -halfAngle, halfAngle })
                {
                    var q = new Mesh(); q.SetVertices(new List<Vector3> { new(-w / 2, 0, 0), new(w / 2, 0, 0), new(w / 2, 0, radius), new(-w / 2, 0, radius) }); q.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
                    parts.Add(new CombineInstance { mesh = q, transform = Matrix4x4.Rotate(Quaternion.Euler(0, side, 0)) });
                }
            m = new Mesh { name = $"Outline{key.Item1}_{key.Item2}" }; m.CombineMeshes(parts.ToArray(), true, true); m.RecalculateNormals(); m.RecalculateBounds();
            return outlines[key] = m;
        }

        static readonly Dictionary<int, Mesh> fans = new();
        /// <summary>Unit fan in XZ (+Z forward): a full disc for 180°, a cone wedge otherwise.</summary>
        static Mesh Fan(float halfAngle, float r)
        {
            int key = Mathf.RoundToInt(halfAngle);
            if (fans.TryGetValue(key, out var m) && m) return m;
            int seg = Mathf.Max(8, Mathf.CeilToInt(halfAngle / 4f));
            var v = new List<Vector3> { Vector3.zero }; var t = new List<int>();
            for (int i = 0; i <= seg * 2; i++)
            {
                float a = Mathf.Deg2Rad * (-halfAngle + halfAngle * i / seg);
                v.Add(new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r));
                if (i > 0) { t.Add(0); t.Add(i); t.Add(i + 1); }
            }
            m = new Mesh { name = $"Fan{key}" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return fans[key] = m;
        }

        static void EnsureAreaMats()
        {
            if (areaEdge != null) return;
            areaEdge = Transparent(new Color(0.95f, 0.18f, 0.08f, 0.22f));
            areaFill = Transparent(new Color(1f, 0.32f, 0.1f, 0.38f));
            areaOutline = Transparent(new Color(1f, 0.42f, 0.16f, 0.75f));
        }

        static Material Transparent(Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_Cull", 0);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return m;
        }

        void LordPolicy() => ExpeditionRunner.AutoLord(Sim, ref lordUsed);

        // ------------------------------------------------------------------ events → animation, feed, telegraphs
        void OnEvent(CombatEvent e)
        {
            actors.TryGetValue(e.source, out var s);
            actors.TryGetValue(e.target, out var t);
            switch (e.kind)
            {
                case CombatEventKind.Attack:
                    if (s != null) Play(s, s.c.side == Side.Party && s.c.role is HeroRole.Caster or HeroRole.Healer ? "Cast" : "Attack");
                    if (t != null && Time.time >= t.nextHit) { t.nextHit = Time.time + 1.2f; Play(t, "Hit"); }
                    break;
                case CombatEventKind.MechanicHit:
                    if (t != null) Play(t, "Hit");
                    break;
                case CombatEventKind.Heal: case CombatEventKind.Cast: case CombatEventKind.Dispel:
                    if (s != null) Play(s, "Cast");
                    break;
                case CombatEventKind.Telegraph:
                    if (s != null) { Play(s, "Cast"); if (!spatial && s.t && e.text.Contains("do przerwania") == false) Telegraph(s.t.position, e.amount); }
                    Note(e.text); break;
                case CombatEventKind.Death:
                    if (t != null) Fall(t);
                    Note(e.text); break;
                case CombatEventKind.Interrupt: case CombatEventKind.Phase: case CombatEventKind.Taunt: case CombatEventKind.Summon:
                case CombatEventKind.Lord: case CombatEventKind.Victory: case CombatEventKind.Wipe: case CombatEventKind.Enrage:
                case CombatEventKind.Defensive: case CombatEventKind.Ability:
                case CombatEventKind.Mistake: case CombatEventKind.Blocked: case CombatEventKind.Retarget: case CombatEventKind.Resource:
                    if (s != null && e.kind is CombatEventKind.Ability or CombatEventKind.Taunt or CombatEventKind.Defensive) Play(s, e.kind == CombatEventKind.Ability ? "Attack" : "Cast");
                    if (!spatial && e.kind == CombatEventKind.Lord && e.text.Contains("pułapka")) foreach (var h in actors.Values.Where(a => a.c.side == Side.Party && a.t)) Telegraph(h.t.position, 0.6f, 1.6f);
                    Note(e.text); break;
            }
        }

        static void Play(Actor a, string state)
        {
            if (a.anim == null || a.fallen || !a.anim.isActiveAndEnabled) return;
            int h = Animator.StringToHash(state);
            if (a.anim.HasState(0, h)) a.anim.CrossFadeInFixedTime(h, 0.12f, 0);
        }

        void Fall(Actor a)
        {
            a.fallen = true;
            if (a.agent && a.agent.isOnNavMesh) { a.agent.ResetPath(); a.agent.isStopped = true; }
            if (a.anim && a.anim.isActiveAndEnabled && a.anim.HasState(0, Animator.StringToHash("Death"))) a.anim.CrossFadeInFixedTime("Death", 0.1f, 0);
            else if (a.t) StartCoroutine(Topple(a.t));
        }

        static IEnumerator Topple(Transform t)
        {
            var from = t.rotation; var to = from * Quaternion.Euler(-85, 0, 0);
            for (float k = 0; k < 1 && t; k += Time.deltaTime * 2.5f) { t.rotation = Quaternion.Slerp(from, to, k); yield return null; }
        }

        /// <summary>After any fight the party rests: fallen heroes stand up and can walk again.</summary>
        public void ReviveParty()
        {
            foreach (var a in actors.Values.Where(a => a.c.side == Side.Party && a.t))
            {
                if (!a.fallen) continue;
                a.fallen = false;
                if (a.agent && a.agent.isOnNavMesh) a.agent.isStopped = false;
                if (a.anim) { a.anim.Rebind(); a.anim.Update(0); }
            }
        }

        /// <summary>Back to the encounter's start after a wipe: enemies stand again at home, adds vanish, heroes revive.</summary>
        public void ResetActors()
        {
            foreach (var a in actors.Values)
            {
                if (!a.t) continue;
                if (a.c.side == Side.Dungeon)
                {
                    if (a.c.isAdd) { Destroy(a.t.gameObject); continue; }
                    a.t.SetPositionAndRotation(a.home, a.homeRot);
                }
                a.fallen = false;
                if (a.agent && a.agent.isOnNavMesh) a.agent.isStopped = false;
                if (a.anim) { a.anim.Rebind(); a.anim.Update(0); }
            }
        }

        // ------------------------------------------------------------------ positions
        void Move()
        {
            var party = actors.Values.Where(a => a.c.side == Side.Party && a.t).ToList();
            var center = party.Count > 0 ? party.Aggregate(Vector3.zero, (s, a) => s + a.t.position) / party.Count : Vector3.zero;
            int slot = 0;
            foreach (var a in actors.Values)
            {
                if (!a.t || a.fallen || !a.c.Alive) continue;
                actors.TryGetValue(a.c.target, out var tgt);
                if (a.c.side == Side.Party) HeroMove(a, tgt, center, slot++);
                else EnemyMove(a, tgt);
                if (a.anim && a.anim.isActiveAndEnabled && HasParam(a.anim, SpeedId))
                    a.anim.SetFloat(SpeedId, a.agent ? a.agent.velocity.magnitude : 0, 0.1f, Time.deltaTime);
            }
        }

        static bool HasParam(Animator an, int id) { foreach (var p in an.parameters) if (p.nameHash == id) return true; return false; }

        void HeroMove(Actor a, Actor tgt, Vector3 center, int slot)
        {
            if (!a.agent || !a.agent.isOnNavMesh) return;
            a.agent.speed = heroSpeed;
            if (tgt == null || !tgt.t) return;
            var tp = tgt.t.position;
            var away = center - tp; away.y = 0; if (away.sqrMagnitude < 0.01f) away = -tgt.t.forward; away.Normalize();
            var side = Vector3.Cross(Vector3.up, away);
            float reach = tgt.c.isBoss ? 2.2f : 1.3f;
            Vector3 dest = a.c.role switch
            {
                HeroRole.Tank => tp + away * reach,
                HeroRole.Melee => tp - away * reach * 0.6f + side * reach,            // flank / behind the target
                HeroRole.Healer => tp + away * 8.5f - side * 1.5f,
                HeroRole.Ranged => tp + away * 7f + side * 3f,
                _ => tp + away * 7.5f - side * 3.5f,
            };
            if (Sim.time < a.c.dodgingUntil) dest += side * (slot % 2 == 0 ? 3.5f : -3.5f) + away * 2f;
            if (Time.time >= a.nextRepath && (dest - a.lastDest).sqrMagnitude > 0.36f)
            {
                a.nextRepath = Time.time + 0.3f; a.lastDest = dest;
                if (NavMesh.SamplePosition(dest, out var hit, 3f, NavMesh.AllAreas)) a.agent.SetDestination(hit.position);
            }
            if (a.agent.remainingDistance < 0.6f) Face(a.t, tp, 540f);
        }

        void EnemyMove(Actor a, Actor tgt)
        {
            if (tgt == null || !tgt.t || Sim.Get(a.c.id)?.casting != null) { if (tgt?.t) Face(a.t, tgt.t.position, 360f); return; }
            var to = tgt.t.position - a.t.position; to.y = 0;
            float reach = a.c.range > 4 ? 12f : (a.c.isBoss ? 2.4f : 1.4f);
            if (to.magnitude > reach)
            {
                var next = a.t.position + to.normalized * Mathf.Min(enemySpeed * Time.deltaTime, to.magnitude - reach);
                if (NavMesh.SamplePosition(next, out var hit, 1f, NavMesh.AllAreas)) next = hit.position;
                a.t.position = next;
            }
            Face(a.t, tgt.t.position, 360f);
        }

        static void Face(Transform t, Vector3 at, float degPerSec)
        {
            var d = at - t.position; d.y = 0;
            if (d.sqrMagnitude < 0.01f) return;
            t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(d), degPerSec * Time.deltaTime);
        }

        // ------------------------------------------------------------------ telegraph circles
        static Material ringMat;
        void Telegraph(Vector3 at, float seconds, float radius = 6f)
        {
            if (ringMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh == null) return;
                ringMat = new Material(sh); ringMat.SetColor("_BaseColor", new Color(0.85f, 0.1f, 0.05f, 0.32f));
                // URP Unlit as transparent: the party and the boss stay visible inside the telegraphed area
                ringMat.SetFloat("_Surface", 1); ringMat.SetFloat("_Blend", 0);
                ringMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                ringMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                ringMat.SetFloat("_ZWrite", 0);
                ringMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                ringMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(go.GetComponent<Collider>());
            go.name = "Telegraph";
            go.GetComponent<Renderer>().sharedMaterial = ringMat;
            go.transform.position = at + Vector3.up * 0.03f;
            StartCoroutine(Grow(go.transform, radius, Mathf.Max(0.4f, seconds)));
        }

        static IEnumerator Grow(Transform t, float radius, float seconds)
        {
            for (float k = 0; k < 1 && t; k += Time.deltaTime / seconds) { t.localScale = new Vector3(radius * 2 * k, 0.01f, radius * 2 * k); yield return null; }
            if (t) Destroy(t.gameObject, 0.15f);
        }

        // ------------------------------------------------------------------ HUD
        GUIStyle small, head, bar;
        void OnGUI()
        {
            if (!showHud || Sim == null) return;
            small ??= new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true };
            head ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true };
            var cam = Camera.main;
            // floating bars
            if (cam)
                foreach (var a in actors.Values)
                {
                    if (!a.t || !a.c.Alive) continue;
                    var p = cam.WorldToScreenPoint(a.t.position + Vector3.up * (a.c.isBoss ? 3.4f : 2.1f));
                    if (p.z < 0) continue;
                    float w = a.c.isBoss ? 90 : 56;
                    Bar(new Rect(p.x - w / 2, Screen.height - p.y, w, 6), a.c.Pct, a.c.side == Side.Party ? new Color(0.25f, 0.85f, 0.3f) : new Color(0.9f, 0.2f, 0.15f));
                }
            // boss frame
            var boss = Sim.Enemies.FirstOrDefault(e => e.isBoss);
            GUI.Label(new Rect(0, 8, Screen.width, 26), $"{Sim.encounterName}{(Attempt > 1 ? $" · próba {Attempt}" : "")} · {Sim.time:0} s", head);
            if (boss != null)
            {
                var r = new Rect(Screen.width / 2f - 260, 38, 520, 18);
                Bar(r, boss.Pct, new Color(0.75f, 0.12f, 0.1f));
                GUI.Label(new Rect(r.x + 6, r.y - 1, r.width, 20), $"<b>{boss.name}</b>  {boss.hp:0}/{boss.maxHp:0}{(boss.enraged ? "  <color=#ff6040>SZAŁ</color>" : "")}", small);
                if (boss.casting != null)
                {
                    var c = new Rect(r.x + 110, r.y + 24, 300, 12);
                    Bar(c, 1 - Mathf.Clamp01(boss.castLeft / 4.5f), new Color(1f, 0.75f, 0.2f));
                    GUI.Label(new Rect(c.x, c.y + 12, 300, 20), $"<color=#ffd070>{(Sim.events.LastOrDefault(e => e.kind == CombatEventKind.Telegraph).text ?? boss.casting)}</color>", small);
                }
            }
            // party frames
            float y = 90;
            GUI.Box(new Rect(10, y - 6, 250, 30 + 34 * 5), GUIContent.none);
            GUI.Label(new Rect(18, y - 4, 240, 20), "<b>Drużyna</b>" + (expedition != null ? $"  · ekwipunek {expedition.GearScore:0.0}" : ""), small);
            y += 18;
            foreach (var h in Sim.Party)
            {
                GUI.Label(new Rect(18, y, 240, 18), $"{h.name}{(h.Alive ? "" : " <color=#ff7060>(martwy)</color>")}", small);
                Bar(new Rect(18, y + 17, 230, 7), h.Pct, new Color(0.25f, 0.85f, 0.3f));
                if (h.role == HeroRole.Healer) Bar(new Rect(18, y + 25, 230, 4), h.mana / h.maxMana, new Color(0.3f, 0.5f, 1f));
                y += 34;
            }
            // lord panel
            var lr = new Rect(Screen.width - 250, 90, 240, 150);
            GUI.Box(lr, GUIContent.none);
            bool bossFight = Sim.lordWillStart > 0;
            int will = bossFight ? Sim.lordWill : expedition?.lordWill ?? 0;
            GUI.Label(new Rect(lr.x + 8, lr.y + 4, 230, 20), $"<b>Władca lochu</b> · wola {will}{(bossFight ? "" : " <color=#a0a0a0>(tylko bossowie)</color>")}", small);
            GUI.enabled = Sim.lordWill > 0 && Sim.outcome == CombatOutcome.Running;
            if (GUI.Button(new Rect(lr.x + 8, lr.y + 28, 224, 24), "Posiłki (2 szkielety)")) Sim.Intervene(LordAction.Reinforce);
            if (GUI.Button(new Rect(lr.x + 8, lr.y + 56, 224, 24), "Wzmocnienie obrońców")) Sim.Intervene(LordAction.Empower);
            if (GUI.Button(new Rect(lr.x + 8, lr.y + 84, 224, 24), "Pułapka runiczna")) Sim.Intervene(LordAction.Trap);
            GUI.enabled = true;
            lordAuto = GUI.Toggle(new Rect(lr.x + 8, lr.y + 114, 224, 20), lordAuto, " decyzje automatyczne (demo)");
            // feed
            int n = Mathf.Min(10, feed.Count);
            var fr = new Rect(10, Screen.height - 24 - 19 * n, 560, 19 * n + 14);
            if (n > 0) GUI.Box(fr, GUIContent.none);
            for (int i = 0; i < n; i++) GUI.Label(new Rect(18, fr.y + 6 + 19 * i, 550, 20), feed[feed.Count - n + i], small);
        }

        static void Bar(Rect r, float v, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.7f); GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = c; GUI.DrawTexture(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(v), r.height - 2), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
