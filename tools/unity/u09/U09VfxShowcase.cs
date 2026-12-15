// CP032 VFX evidence (STAGED, labelled as such in reports): in a real Death King fight, injects the three CP031 kit
// events into the running CombatSim event stream - Kościana włócznia (boss -> farthest hero), Pancerz wiary (healer ->
// tank), Modlitwa skupienia (cast 2.5 s + mana) - and records 9 s of the game camera at 30 fps. The fight itself keeps
// running; only the event stream read by CombatVfx/SfxDirector gets the extra events (no damage, no state change).
// Play() -> Arm(dir) -> wait for dir/showcase.txt. Versioned copy of AgentScripts/U09VfxShowcase.cs.
using System.IO;
using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09VfxShowcase
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string dir)
    {
        var r = Object.FindAnyObjectByType<PartyRunner>(); if (!r) return "no runner";
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        new GameObject("VfxShowcase").AddComponent<VfxShowcaseHost>().Init(r, dir);
        return "armed";
    }
}

public sealed class VfxShowcaseHost : MonoBehaviour
{
    public string state = "waiting";
    PartyRunner r; string dir; float t0 = -1; int step; DungeonSovereign.Dev.FrameRecorder rec;
    public void Init(PartyRunner runner, string d) { r = runner; dir = d; }

    void Update()
    {
        if (state == "done") return;
        var e = r.encounter; var s = e ? e.Sim : null;
        if (t0 >= 0 && rec && rec.Done) { var v = Object.FindAnyObjectByType<CombatVfx>(); File.WriteAllText(Path.Combine(dir, "showcase.txt"), $"frames {rec.Written}\nsteps {step}\nvfx spears {v?.spears} wards {v?.wards} prayers {v?.prayers}\n"); state = "done"; return; }
        if (t0 >= 0 && (s == null || s.outcome != CombatOutcome.Running)) return;
        bool f = s != null && s.outcome == CombatOutcome.Running && s.Enemies.Any(x => x.isBoss && x.unitId == "death_king");
        if (t0 < 0)
        {
            if (!f || s.time < 12f) { Time.timeScale = f ? 1f : 8f; return; }
            Time.timeScale = 1f; t0 = Time.time;
            rec = DungeonSovereign.Dev.FrameRecorder.BeginScreen(Path.Combine(dir, "frames"), 270, 30);
            state = "recording"; return;
        }
        float k = Time.time - t0;
        var boss = s.Enemies.FirstOrDefault(x => x.isBoss);
        var heroes = s.Party.Where(x => x.Alive).ToList();
        var tank = heroes.FirstOrDefault(x => x.role == HeroRole.Tank) ?? heroes.First();
        var healer = heroes.FirstOrDefault(x => x.role == HeroRole.Healer) ?? heroes.Last();
        var far = boss == null ? heroes.Last() : heroes.OrderByDescending(x => Vector2.Distance(x.pos, boss.pos)).First();
        void Add(CombatEventKind kind, Combatant a, Combatant b, float amt, string text) =>
            s.events.Add(new CombatEvent { t = s.time, kind = kind, source = a.id, target = b.id, amount = amt, text = text });
        if (step == 0 && k > 0.5f && boss != null) { Add(CombatEventKind.Attack, boss, far, 0, $"{boss.name} → {far.name}: Kościana włócznia [inscenizacja VFX]"); step++; }
        if (step == 1 && k > 2.0f) { Add(CombatEventKind.Defensive, healer, tank, 0, $"{healer.name}: Pancerz wiary na {tank.name} [inscenizacja VFX]"); step++; }
        if (step == 2 && k > 3.0f && boss != null) { Add(CombatEventKind.Attack, boss, healer, 0, $"{boss.name} → {healer.name}: Kościana włócznia [inscenizacja VFX]"); step++; }
        if (step == 3 && k > 4.0f) { Add(CombatEventKind.Cast, healer, healer, 2.5f, $"{healer.name}: Modlitwa skupienia [inscenizacja VFX]"); step++; }
        if (step == 4 && k > 6.5f) { Add(CombatEventKind.Resource, healer, healer, 40, $"{healer.name}: Modlitwa skupienia (+40 many) [inscenizacja VFX]"); step++; }
    }
}
