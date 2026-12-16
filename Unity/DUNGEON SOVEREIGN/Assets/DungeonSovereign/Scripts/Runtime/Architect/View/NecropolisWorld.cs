using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;

namespace DungeonSovereign.Architect.View
{
    /// <summary>
    /// CP027 world mode: a hand-built monumental level (U09 necropolis scene) that plays a <see cref="DungeonLayout"/>.
    /// The layout keeps the rules (rooms, nodes, locks, groups, bosses); this component maps them onto the world:
    /// room display names → anchors and encounter points, passage locks → gates (closed/open geometry and a carving
    /// NavMesh obstacle), unit and boss ids → production prefabs, and every room → its own fog and ambient light,
    /// blended in as the party walks (each location keeps its own atmosphere).
    /// </summary>
    public sealed class NecropolisWorld : MonoBehaviour
    {
        [Serializable]
        public class Room
        {
            [Tooltip("RoomInstance.displayName in the layout.")]
            public string name;
            public Transform anchor;
            [Tooltip("Where the room's encounter stands (groups and bosses); the anchor when empty.")]
            public Transform encounter;
            [Tooltip("Room volume in the anchor's frame (metres): atmosphere zone and RoomAt().")]
            public Vector3 size = new(32, 24, 32);
            [Tooltip("Arena radius for the spatial combat grid.")]
            public float arena = 18f;
            public Color fog = new(0.09f, 0.11f, 0.15f);
            public float fogDensity = 0.006f;
            public Color ambient = new(0.22f, 0.25f, 0.32f);
            [Tooltip("Objects shown only while the party is in or next to this room (room streaming).")]
            public GameObject[] content;
        }

        [Serializable]
        public class Gate
        {
            [Tooltip("Display names of the two rooms the layout lock joins (either order).")]
            public string roomA, roomB;
            public GameObject closed, open;
            public NavMeshObstacle obstacle;
        }

        [Serializable]
        public class Skin
        {
            [Tooltip("Unit or boss definition id (catalog).")]
            public string id;
            [Tooltip("Prefab path under Assets/DungeonSovereign/Prefabs/ without extension.")]
            public string prefab;
            [Tooltip("The prefab itself (used in builds; the path is a note). Local-only Meshy prefabs may be missing: then the catalog's base model is used.")]
            public GameObject asset;
            public float scale = 1f;
        }

        public List<Room> rooms = new();
        public List<Gate> gates = new();
        public List<Skin> skins = new();
        public Transform heroStart;
        [Tooltip("What the atmosphere follows (party leader or camera pivot); main camera when empty.")]
        public Transform focus;
        public float blendSpeed = 0.8f;
        [Tooltip("Rooms farther than this (metres, between anchors) from the focus room hide their streamed content.")]
        public float streamDistance = 120f;
        public Room Current { get; private set; }

        public Room Find(string displayName) => rooms.FirstOrDefault(r => r.name == displayName);

        public Room RoomAt(Vector3 p)
        {
            Room best = null; float bd = float.MaxValue;
            foreach (var r in rooms)
            {
                if (!r.anchor) continue;
                var l = r.anchor.InverseTransformPoint(p);
                if (Mathf.Abs(l.x) > r.size.x / 2 || Mathf.Abs(l.z) > r.size.z / 2 || l.y < -r.size.y / 2 || l.y > r.size.y / 2) continue;
                float d = l.sqrMagnitude;
                if (d < bd) { bd = d; best = r; }
            }
            return best;
        }

        public Skin SkinFor(string id) => string.IsNullOrEmpty(id) ? null : skins.FirstOrDefault(s => s.id == id);

        /// <summary>A walkable point of the room's encounter area (NavMesh-snapped).</summary>
        public Vector3 EncounterPoint(Room r)
        {
            var p = (r.encounter ? r.encounter : r.anchor).position;
            return NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas) ? hit.position : p;
        }

        /// <summary>Where non-combat nodes send the party: the encounter area when the room has one (the anchor of a
        /// round room may be its monument), else the anchor.</summary>
        public Vector3 AnchorPoint(Room r)
        {
            var p = (r.encounter ? r.encounter : r.anchor).position;
            return NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas) ? hit.position : p;
        }

        public static void SetGate(Gate g, bool open)
        {
            if (g.closed) g.closed.SetActive(!open);
            if (g.open) g.open.SetActive(open);
            if (g.obstacle) g.obstacle.enabled = !open;
        }

        /// <summary>Opens or closes every gate from the expedition state (layout locks matched by room display names).</summary>
        public void RefreshLocks(DungeonLayout layout, ExpeditionState s)
        {
            foreach (var l in layout.progression.locks)
            {
                string a = layout.Room(l.roomA)?.displayName, b = layout.Room(l.roomB)?.displayName;
                bool open = ExpeditionRules.Eval(l.condition, s.completedNodes, s.activeMechanisms);
                foreach (var g in gates.Where(g => (g.roomA == a && g.roomB == b) || (g.roomA == b && g.roomB == a))) SetGate(g, open);
            }
        }

        public void CloseAll() { foreach (var g in gates) SetGate(g, false); }

        // ------------------------------------------------------------------ atmosphere and streaming
        void Update()
        {
            var f = focus ? focus.position : Camera.main ? Camera.main.transform.position : transform.position;
            var r = RoomAt(f) ?? Current;
            if (r == null) return;
            if (r != Current) { Current = r; Stream(r); }
            float k = 1 - Mathf.Exp(-blendSpeed * NecropolisDirector.RealDelta);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, r.fog, k);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, r.fogDensity, k);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, r.ambient, k);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, r.ambient * 0.7f, k);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, r.ambient * 0.35f, k);
        }

        /// <summary>Room streaming: content of rooms far from the current one is switched off (draw calls, lights).</summary>
        static readonly ProfilerMarker StreamMarker = new("DS.World.Stream");   // CP042 hitch attribution

        public void Stream(Room current)
        {
            using var _ = StreamMarker.Auto();
            foreach (var r in rooms)
            {
                if (r.content == null || !r.anchor) continue;
                bool on = r == current || Vector3.Distance(r.anchor.position, current.anchor.position) <= streamDistance;
                foreach (var go in r.content) if (go && go.activeSelf != on) go.SetActive(on);
            }
        }

        public void ApplyAtmosphereNow(Room r)
        {
            if (r == null) return;
            Current = r; Stream(r);
            RenderSettings.fogColor = r.fog; RenderSettings.fogDensity = r.fogDensity;
            RenderSettings.ambientSkyColor = r.ambient; RenderSettings.ambientEquatorColor = r.ambient * 0.7f; RenderSettings.ambientGroundColor = r.ambient * 0.35f;
        }
    }
}
