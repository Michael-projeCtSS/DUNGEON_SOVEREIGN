// CP041 ISS-006 paired world vs simulation audit (versioned copy: tools/unity/u09/U09WorldParity.cs).
// Play Mode in U09_Necropolis_World. For each combat seed the real world expedition (PartyRunner + EncounterView, scene
// arena sampled from NavMesh and colliders, NavMesh-walked start positions) runs at a given timeScale until the Death
// King's first attempt ends. Every fight's inputs are captured at onFightStart (arena, each combatant's position and
// facing after placement, party level, Lord will) and its result at the end (outcome, sim time, deaths, Lord action
// times). Then, for the same seed, headless replays (no frame loop, no NavMesh) of the same fight sequence:
//   R1 exact   - captured arena + positions, Lord actions at the recorded sim times      -> determinism check
//   R2 policy  - captured arena + positions, Lord policy evaluated every sim step         -> frame-timing effect
//   R3 open    - world rules on ExpeditionRunner's open arena (no captured geometry)       -> arena/position effect
// One JSON line per seed in <dir>/parity.jsonl. Play() -> Arm(dir, "s1,s2,...", timeScale) -> Status() -> StopPlay.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09WorldParity
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution(1280, 720, "DS720");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string dir, string seeds, float timeScale)
    {
        Directory.CreateDirectory(dir);
        var go = new GameObject("WorldParity"); Object.DontDestroyOnLoad(go);
        go.AddComponent<WorldParityHost>().Init(dir, seeds.Split(',').Select(s => ulong.Parse(s.Trim())).ToList(), timeScale);
        return "armed";
    }

    public static string Status()
    {
        var go = GameObject.Find("WorldParity");
        var st = go ? go.GetComponents<MonoBehaviour>().Select(m => m.GetType().GetField("state")?.GetValue(m) as string).FirstOrDefault(x => x != null) : null;
        return st ?? "no host";
    }
}

public sealed class WorldParityHost : MonoBehaviour
{
    public string state = "waiting";
    string dir; List<ulong> seeds; float scale; int idx = -1; float wait;
    PartyRunner runner; NecropolisDirector director; EncounterView hooked;

    sealed class Fight
    {
        public string label; public int attempt; public ArenaGrid arena; public Vector2[] pos, face; public Vector2 pc, ec;
        public float lvl; public int will; public CombatSim sim;
        public string outcome; public float time; public int dead; public List<float> lordT = new(); public List<int> lordA = new();
    }
    readonly List<Fight> fights = new();
    readonly Dictionary<string, int> attempts = new();

    public void Init(string d, List<ulong> s, float ts) { dir = d; seeds = s; scale = ts; }

    void Update()
    {
        if (idx >= seeds.Count) { state = "done"; Time.timeScale = 1f; return; }
        if (!runner) { runner = FindAnyObjectByType<PartyRunner>(); director = FindAnyObjectByType<NecropolisDirector>(); }
        if (!runner || !director || director.Layout == null || runner.PartyState == null) { state = "waiting for world"; return; }
        if (runner.encounter && hooked != runner.encounter) { hooked = runner.encounter; hooked.onFightStart += OnStart; }
        Time.timeScale = scale;
        if (idx < 0) { Next(); return; }
        // close fights that ended
        foreach (var f in fights.Where(f => f.outcome == null && f.sim.outcome != CombatOutcome.Running)) Close(f);
        var king = fights.LastOrDefault(f => f.label == "Król Śmierci" && f.attempt == 1);
        bool stuck = runner.outcome is PartyRunner.Outcome.Stuck or PartyRunner.Outcome.Timeout or PartyRunner.Outcome.Cleared;
        wait += Time.unscaledDeltaTime;
        if ((king != null && king.outcome != null) || stuck || wait > 900f) { Finish(king, stuck ? runner.outcome.ToString() : wait > 900f ? "probe timeout" : "king"); Next(); return; }
        state = $"seed {idx + 1}/{seeds.Count} ({seeds[idx]}) · fights {fights.Count} · {runner.CurrentNode} · {wait:0}s";
    }

    void Next()
    {
        idx++; fights.Clear(); attempts.Clear(); wait = 0;
        if (idx >= seeds.Count) return;
        runner.Stop(); runner.combatSeed = seeds[idx]; runner.Run(director.Layout);
    }

    void OnStart(CombatSim sim)
    {
        var ex = runner.PartyState;
        attempts[sim.encounterName] = (attempts.TryGetValue(sim.encounterName, out var a) ? a : 0) + 1;
        var party = sim.all.Where(c => c.side == Side.Party).ToList(); var foes = sim.all.Where(c => c.side == Side.Dungeon).ToList();
        fights.Add(new Fight
        {
            label = sim.encounterName, attempt = attempts[sim.encounterName], arena = hooked.Arena, sim = sim,
            pos = sim.all.Select(c => c.pos).ToArray(), face = sim.all.Select(c => c.facing).ToArray(),
            pc = party.Count > 0 ? party.Aggregate(Vector2.zero, (s, c) => s + c.pos) / party.Count : Vector2.zero,
            ec = foes.Count > 0 ? foes.Aggregate(Vector2.zero, (s, c) => s + c.pos) / foes.Count : Vector2.zero,
            lvl = (float)ex.heroes.Average(h => h.level), will = ex.lordWill,
        });
    }

    void Close(Fight f)
    {
        var s = f.sim; f.outcome = s.outcome.ToString(); f.time = s.time; f.dead = s.Party.Count(h => !h.Alive);
        // Lord actions: the "wola Władcy: zostało N" event follows each landed intervention
        foreach (var e in s.events.Where(e => e.kind == CombatEventKind.Lord && e.text != null && e.text.StartsWith("wola"))) f.lordT.Add(e.t);
    }

    static readonly float[] Th = { 0.8f, 0.5f, 0.25f };

    /// <summary>Key moments of one Death King fight: tank damage and healer mana in the first 30 s, distance walked by the
    /// party, interrupts, Lord actions, enrage, every hero death with its time and the last blow before it.</summary>
    sealed class Moments
    {
        public float tank30 = -1, mana30 = -1, walked, firstDeath = -1; public bool enraged; public int lord;
        public readonly List<string> deaths = new(); public string ints;
        readonly Dictionary<int, string> lastHit = new(); readonly Dictionary<int, Vector2> last = new();
        Combatant tank, healer; float tankLost, tankPrev; CombatSim sim;
        public Moments(CombatSim s)
        {
            sim = s; tank = s.Party.FirstOrDefault(h => h.role == HeroRole.Tank); healer = s.Party.FirstOrDefault(h => h.role == HeroRole.Healer);
            tankPrev = tank?.hp ?? 0; foreach (var h in s.Party) last[h.id] = h.pos;
            s.OnEvent += e =>
            {
                if (e.kind == CombatEventKind.Enrage) enraged = true;
                if (e.kind == CombatEventKind.Lord && e.text != null && e.text.StartsWith("wola")) lord++;
                var tgt = s.all.FirstOrDefault(c => c.id == e.target);
                if (tgt != null && tgt.side == Side.Party && e.amount > 0 && e.kind is CombatEventKind.Attack or CombatEventKind.MechanicHit or CombatEventKind.Ability)
                    lastHit[tgt.id] = $"{e.kind}:{s.all.FirstOrDefault(c => c.id == e.source)?.name ?? (e.text ?? "?").Split(':')[0]}";
                if (e.kind == CombatEventKind.Death && tgt != null && tgt.side == Side.Party)
                {
                    if (firstDeath < 0) firstDeath = e.t;
                    deaths.Add($"{tgt.role}@{e.t.ToString("0", CultureInfo.InvariantCulture)}s<{(lastHit.TryGetValue(tgt.id, out var lh) ? lh : "?")}{(enraged ? ",szał" : "")}>");
                }
            };
        }
        public void Step()
        {
            if (tank != null) { if (tank.hp < tankPrev) tankLost += tankPrev - tank.hp; tankPrev = tank.hp; }
            if (tank30 < 0 && sim.time >= 30f) { tank30 = tank != null ? tankLost / tank.maxHp : 0; mana30 = healer != null ? healer.maxMana - healer.mana : 0; }
            foreach (var h in sim.Party) { if (h.Alive) walked += (h.pos - last[h.id]).magnitude; last[h.id] = h.pos; }
        }
        public string Json()
        {
            var ci = CultureInfo.InvariantCulture;
            ints = $"{sim.interruptsLanded}/{sim.interruptsLate + sim.interruptsFumbled + sim.interruptsNoneReady}";
            return $"{{\"tank_dmg_30s_xmaxhp\": {tank30.ToString("0.00", ci)}, \"healer_mana_30s\": {mana30.ToString("0", ci)}, \"party_walked_m\": {walked.ToString("0", ci)}, " +
                   $"\"interrupts_landed_missed\": \"{ints}\", \"lord_actions\": {lord}, \"enraged\": {(enraged ? "true" : "false")}, \"first_death_s\": {firstDeath.ToString("0.0", ci)}, " +
                   $"\"deaths\": [{string.Join(", ", deaths.Select(d => "\"" + d.Replace("\"", "'") + "\""))}]}}";
        }
    }
    readonly Dictionary<int, string> moments = new();
    static LordAction Act(int used) => used == 0 ? LordAction.Reinforce : used == 1 ? LordAction.Trap : LordAction.Empower;

    /// <summary>Replays the captured sequence for the seed. mode 1 exact, 2 per-step policy, 3 open arena.</summary>
    string Replay(int mode, out string kingOut, out float kingT)
    {
        kingOut = "-"; kingT = 0;
        var layout = director.Layout; var ex = new PartyExpedition(runner.catalog, seeds[idx], LordPlan.Preset(runner.lordPlan));
        var outs = new List<string>(); int diverged = -1;
        for (int i = 0; i < fights.Count; i++)
        {
            var w = fights[i]; if (w.outcome == null) break;
            var n = layout.progression.nodes.First(x => (x.label ?? x.id) == w.label);
            bool boss = ExpeditionRunner.IsBoss(n); int tier = ExpeditionRunner.Tier(n);
            var sim = ex.Begin(w.label, ex.Enemies(layout, n), boss);
            if (mode == 3)
                sim.UseArena(ArenaGrid.Open(Vector2.zero, boss ? 20f : 15f, 0.5f,
                    new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) }), new Vector2(0, -12), new Vector2(0, 5));
            else
            {
                if (sim.all.Count != w.pos.Length) { outs.Add($"{w.label}#{w.attempt}:count {sim.all.Count}/{w.pos.Length}"); diverged = i; break; }
                for (int k = 0; k < sim.all.Count; k++) { sim.all[k].pos = w.pos[k]; sim.all[k].facing = w.face[k]; sim.all[k].placed = true; }
                sim.UseArena(w.arena, w.pc, w.ec);
            }
            var bossC = sim.Enemies.FirstOrDefault(e => e.isBoss); int used = 0, li = 0;
            var mo = w.label == "Król Śmierci" && w.attempt == 1 ? new Moments(sim) : null;
            while (sim.outcome == CombatOutcome.Running)
            {
                sim.Step(); mo?.Step();
                if (mode == 1) { while (li < w.lordT.Count && sim.time >= w.lordT[li] - 1e-3f && sim.outcome == CombatOutcome.Running) { sim.Intervene(Act(used)); used++; li++; } }
                else
                {
                    var b = sim.LiveEnemies.FirstOrDefault(e => e.isBoss);
                    if (b != null && ex.plan.autoWill && sim.lordWill > 0 && used < 3 && b.Pct < Th[used] && sim.Intervene(Act(used))) used++;
                }
            }
            ex.Finish(sim, tier, boss, n.kind == NodeKind.Elite);
            bool same = sim.outcome.ToString() == w.outcome && (mode == 3 || Mathf.Abs(sim.time - w.time) < 0.05f);
            outs.Add($"{w.label}#{w.attempt}:{sim.outcome}/{sim.time.ToString("0.0", CultureInfo.InvariantCulture)}{(same ? "" : "*")}");
            if (mo != null) { kingOut = sim.outcome.ToString(); kingT = sim.time; moments[mode] = mo.Json(); }
            if (sim.outcome.ToString() != w.outcome && mode != 3) { diverged = i; break; }
        }
        return string.Join(" ", outs) + (diverged >= 0 ? $" DIVERGED@{diverged}" : "");
    }

    void Finish(Fight king, string why)
    {
        var ci = CultureInfo.InvariantCulture;
        moments.Clear();
        string r1 = Replay(1, out var k1, out var t1), r2 = Replay(2, out var k2, out var t2), r3 = Replay(3, out var k3, out var t3);
        string world = string.Join(" ", fights.Where(f => f.outcome != null).Select(f => $"{f.label}#{f.attempt}:{f.outcome}/{f.time.ToString("0.0", ci)}"));
        var kingFight = king;
        string line = "{" +
            $"\"seed\": {seeds[idx]}, \"scale\": {scale.ToString(ci)}, \"end\": \"{why}\", " +
            $"\"world_king\": \"{kingFight?.outcome ?? "-"}\", \"world_king_s\": {(kingFight?.time ?? 0).ToString("0.0", ci)}, \"king_lvl\": {(kingFight?.lvl ?? 0).ToString("0.0", ci)}, " +
            $"\"king_lord_t\": [{(kingFight == null ? "" : string.Join(", ", kingFight.lordT.Select(x => x.ToString("0.0", ci))))}], " +
            $"\"king_arena_walk\": {(kingFight?.arena == null ? 0 : kingFight.arena.flags.Count(b => (b & ArenaGrid.Walk) != 0))}, " +
            $"\"r1_king\": \"{k1}\", \"r1_king_s\": {t1.ToString("0.0", ci)}, \"r2_king\": \"{k2}\", \"r2_king_s\": {t2.ToString("0.0", ci)}, \"r3_king\": \"{k3}\", \"r3_king_s\": {t3.ToString("0.0", ci)}, " +
            $"\"m_world\": {(moments.TryGetValue(1, out var m1) ? m1 : "null")}, \"m_open\": {(moments.TryGetValue(3, out var m3) ? m3 : "null")}, " +
            $"\"world\": \"{world}\", \"r1\": \"{r1}\", \"r2\": \"{r2}\", \"r3\": \"{r3}\"" + "}";
        File.AppendAllText(Path.Combine(dir, "parity.jsonl"), line + "\n");
    }
}
