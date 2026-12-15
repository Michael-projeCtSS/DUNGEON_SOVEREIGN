using System.Collections.Generic;
using DungeonSovereign.Combat;
using UnityEngine;

namespace DungeonSovereign.Architect.View
{
    /// <summary>
    /// U09 CP032 (ENV/OPS-04): combat lighting state of a room. The throne room was built (CP019, tools/unity/u09/U09Throne.cs)
    /// with three light groups - A ceremonial, B combat, C power - but the game only ever showed A, which lights the
    /// walls and the dome while the arena in the middle stays dark. While a fight runs in the room, the combat group
    /// fades in on top of A (arena key light and the eight soul fires); it fades out after the fight.
    /// </summary>
    public sealed class CombatLighting : MonoBehaviour
    {
        [System.Serializable] public class State { public string room = "Sala Tronowa"; public string group = "W_Throne/Lights_B_Combat"; public float fadeSeconds = 1.5f; }
        public PartyRunner runner;
        public NecropolisWorld world;
        public List<State> states = new() { new State() };

        sealed class Live { public GameObject go; public Light[] lights; public float[] full; public float k; }
        readonly Dictionary<State, Live> live = new();

        /// <summary>0..1 blend of each state's group (tests, evidence).</summary>
        public float Blend(int i) => i < states.Count && live.TryGetValue(states[i], out var l) ? l.k : 0f;

        void Awake()
        {
            if (!runner) runner = FindAnyObjectByType<PartyRunner>();
            if (!world) world = FindAnyObjectByType<NecropolisWorld>();
        }

        Live Resolve(State s)
        {
            if (live.TryGetValue(s, out var l)) return l;
            var go = GameObject.Find(s.group);
            if (!go)
            {   // inactive groups are not found by name: search from the scene roots
                var path = s.group.Split('/');
                foreach (var root in gameObject.scene.GetRootGameObjects())
                    if (root.name == path[0]) { var t = root.transform; for (int i = 1; i < path.Length && t; i++) t = t.Find(path[i]); if (t) go = t.gameObject; }
            }
            l = new Live { go = go };
            if (go)
            {
                l.lights = go.GetComponentsInChildren<Light>(true);
                l.full = new float[l.lights.Length];
                for (int i = 0; i < l.lights.Length; i++) l.full[i] = l.lights[i].intensity;
                l.k = go.activeSelf ? 1f : 0f;
            }
            return live[s] = l;
        }

        void Update()
        {
            var sim = runner && runner.encounter ? runner.encounter.Sim : null;
            bool fighting = sim != null && sim.outcome == CombatOutcome.Running;
            var room = world ? world.Current : null;
            foreach (var s in states)
            {
                var l = Resolve(s); if (!l.go) continue;
                bool on = fighting && room != null && room.name == s.room;
                float target = on ? 1f : 0f;
                if (Mathf.Approximately(l.k, target) && l.go.activeSelf == on) continue;
                l.k = Mathf.MoveTowards(l.k, target, NecropolisDirector.RealDelta / Mathf.Max(0.05f, s.fadeSeconds));
                if (l.k > 0 && !l.go.activeSelf) l.go.SetActive(true);
                for (int i = 0; i < l.lights.Length; i++) if (l.lights[i]) l.lights[i].intensity = l.full[i] * l.k;
                if (l.k <= 0 && l.go.activeSelf) l.go.SetActive(false);
            }
        }
    }
}
