using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Dungeon
{
    /// <summary>U07D: anchors a multi-phase boss encounter needs in a room: where each phase is fought, where adds spawn,
    /// the throne seat, and camera points for the intro. Encounter logic reads these; it never hard-codes positions.</summary>
    public class BossArena : MonoBehaviour
    {
        [Serializable]
        public class Phase
        {
            public string id;
            public string namePl;
            [Tooltip("Where the boss fights in this phase.")]
            public Transform bossAnchor;
            public List<Transform> addSpawns = new();
            [Tooltip("Optional radius of the fighting area around the anchor (metres).")]
            public float radius = 8f;
        }

        public string bossId = "LEG-DS";
        public Transform throneSeat;
        public Transform entrance;
        public Transform introCamera;
        public List<Phase> phases = new();

        public Phase Get(string id) => phases.Find(p => p.id == id);

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.45f, 0.72f, 1f, 0.8f);
            foreach (var p in phases)
            {
                if (p.bossAnchor) Gizmos.DrawWireSphere(p.bossAnchor.position, p.radius);
                foreach (var s in p.addSpawns) if (s) Gizmos.DrawWireCube(s.position + Vector3.up, new Vector3(1, 2, 1));
            }
        }
    }
}
