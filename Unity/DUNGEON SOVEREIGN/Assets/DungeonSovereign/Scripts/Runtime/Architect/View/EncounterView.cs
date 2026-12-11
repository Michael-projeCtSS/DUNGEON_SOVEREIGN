using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Combat;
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
        public float heroSpeed = 4.5f, enemySpeed = 3.2f;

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
            sim.OnEvent += OnEvent;
            Note($"— {sim.encounterName}{(attempt > 1 ? $" (próba {attempt})" : "")} —");
            float acc = 0;
            while (sim.outcome == CombatOutcome.Running)
            {
                acc += Time.deltaTime;
                while (acc >= CombatSim.Dt && sim.outcome == CombatOutcome.Running) { sim.Step(); acc -= CombatSim.Dt; }
                if (lordAuto) LordPolicy();
                foreach (var c in sim.all) if (!actors.ContainsKey(c.id)) Register(c, spawnAdd?.Invoke(c));
                Move();
                yield return null;
            }
            sim.OnEvent -= OnEvent;
            foreach (var a in actors.Values) if (a.agent && a.agent.isOnNavMesh && a.c.Alive) a.agent.ResetPath();
            yield return new WaitForSeconds(1.5f);
        }

        void LordPolicy()
        {
            var boss = Sim.LiveEnemies.FirstOrDefault(e => e.isBoss);
            if (boss == null || Sim.lordWill <= 0) return;
            if ((lordUsed == 0 && boss.Pct < 0.8f) || (lordUsed == 1 && boss.Pct < 0.5f) || (lordUsed == 2 && boss.Pct < 0.25f))
                if (Sim.Intervene(lordUsed == 0 ? LordAction.Reinforce : lordUsed == 1 ? LordAction.Trap : LordAction.Empower)) lordUsed++;
        }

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
                    if (s != null) { Play(s, "Cast"); if (s.t && e.text.Contains("do przerwania") == false) Telegraph(s.t.position, e.amount); }
                    Note(e.text); break;
                case CombatEventKind.Death:
                    if (t != null) Fall(t);
                    Note(e.text); break;
                case CombatEventKind.Interrupt: case CombatEventKind.Phase: case CombatEventKind.Taunt: case CombatEventKind.Summon:
                case CombatEventKind.Lord: case CombatEventKind.Victory: case CombatEventKind.Wipe: case CombatEventKind.Enrage:
                case CombatEventKind.Defensive: case CombatEventKind.Ability:
                    if (s != null && e.kind is CombatEventKind.Ability or CombatEventKind.Taunt or CombatEventKind.Defensive) Play(s, e.kind == CombatEventKind.Ability ? "Attack" : "Cast");
                    if (e.kind == CombatEventKind.Lord && e.text.Contains("pułapka")) foreach (var h in actors.Values.Where(a => a.c.side == Side.Party && a.t)) Telegraph(h.t.position, 0.6f, 1.6f);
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
