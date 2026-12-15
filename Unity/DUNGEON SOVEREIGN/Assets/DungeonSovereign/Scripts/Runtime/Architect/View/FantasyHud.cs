using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonSovereign.Architect.View
{
    /// <summary>
    /// CP028: first functional fantasy HUD, bound to the real systems (no mock values):
    /// party frames (class emblem, spec, level, HP, the class resource, states: stun, dodge, curse, wall, empower, cast,
    /// boss's target), a boss frame (HP with phase marks, enrage timer, castbar with the real cast time and whether it can
    /// be interrupted, phase name), defenders' frames, nameplates, the lord panel (plan, difficulty and affix, souls,
    /// reputation, will pips and the three interventions of CombatSim), the chronicle (fight log, world feed, expeditions)
    /// and the world panel (day, online heroes, guild ranking, rival dungeons, daily visits) from <see cref="WorldSimDriver"/>.
    /// Own visual language: obsidian panels with an aged-bronze frame, drawn from procedural textures; reference layout
    /// 1920×1080, scaled to the screen height. Tab hides the HUD, F2 the world panel, C cycles the chronicle.
    /// </summary>
    public sealed class FantasyHud : MonoBehaviour
    {
        public EncounterView encounter;
        public PartyRunner runner;
        public WorldSimDriver world;
        public bool visible = true, showWorld = true;
        public int chronicleTab;
        static readonly string[] Tabs = { "Walka", "Świat", "Wyprawy" };

        // ------------------------------------------------------------------ palette (original)
        static readonly Color Bronze = new(0.72f, 0.56f, 0.32f), BronzeDark = new(0.33f, 0.24f, 0.13f), Ink = new(0.055f, 0.06f, 0.075f);
        static readonly Color Parchment = new(0.93f, 0.89f, 0.8f), Muted = new(0.66f, 0.64f, 0.6f);
        static readonly Color HpParty = new(0.32f, 0.72f, 0.36f), HpFoe = new(0.78f, 0.2f, 0.16f), HpBoss = new(0.7f, 0.1f, 0.12f);
        static readonly Dictionary<string, (Color c, string ab)> ClassLook = new()
        {
            ["Wojownik"] = (new Color(0.69f, 0.4f, 0.2f), "Wo"), ["Paladyn"] = (new Color(0.86f, 0.7f, 0.3f), "Pa"),
            ["Łowca"] = (new Color(0.42f, 0.6f, 0.24f), "Łw"), ["Łotrzyk"] = (new Color(0.55f, 0.44f, 0.7f), "Łt"),
            ["Kapłan"] = (new Color(0.9f, 0.88f, 0.8f), "Ka"), ["Szaman"] = (new Color(0.25f, 0.5f, 0.78f), "Sz"),
            ["Mag"] = (new Color(0.38f, 0.78f, 0.86f), "Ma"), ["Czarnoksiężnik"] = (new Color(0.5f, 0.3f, 0.62f), "Cz"),
            ["Druid"] = (new Color(0.78f, 0.5f, 0.24f), "Dr"),
        };
        static Color ResourceColor(ResourceKind k) => k switch
        {
            ResourceKind.Rage => new Color(0.72f, 0.16f, 0.12f), ResourceKind.Energy => new Color(0.9f, 0.76f, 0.22f),
            ResourceKind.Focus => new Color(0.82f, 0.5f, 0.2f), _ => new Color(0.24f, 0.44f, 0.9f),
        };

        Texture2D panel, inset, fill, disc, ring, pip, button, buttonHover, tick;
        GUIStyle txt, txtC, txtR, title, big, btn, tab, tabOn;
        const float RefH = 1080f;
        float W => Screen.width * RefH / Screen.height;

        void Awake()
        {
            if (!runner) runner = FindAnyObjectByType<PartyRunner>();
            if (!encounter && runner) encounter = runner.encounter;
            if (!world) world = FindAnyObjectByType<WorldSimDriver>();
            useGUILayout = false;
        }

        void Update()
        {
            if (!encounter && runner) encounter = runner.encounter;
            if (encounter) encounter.showHud = false;
            var k = Keyboard.current;
            if (k == null) return;
            if (k.tabKey.wasPressedThisFrame) visible = !visible;
            if (k.f2Key.wasPressedThisFrame) showWorld = !showWorld;
            if (k.cKey.wasPressedThisFrame) chronicleTab = (chronicleTab + 1) % Tabs.Length;
        }

        // ------------------------------------------------------------------ procedural art
        void EnsureArt()
        {
            if (panel) return;
            panel = Frame(48, 8, new Color(0.075f, 0.08f, 0.1f, 0.9f), new Color(0.04f, 0.045f, 0.055f, 0.94f), true);
            inset = Frame(16, 3, new Color(0.02f, 0.02f, 0.025f, 0.9f), new Color(0.05f, 0.05f, 0.06f, 0.9f), false);
            button = Frame(32, 6, new Color(0.2f, 0.15f, 0.09f, 0.95f), new Color(0.1f, 0.075f, 0.05f, 0.95f), false);
            buttonHover = Frame(32, 6, new Color(0.34f, 0.25f, 0.13f, 0.97f), new Color(0.17f, 0.12f, 0.07f, 0.97f), false);
            fill = new Texture2D(4, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < 32; y++)
            {
                float t = y / 31f;                      // bottom → top: darker base, bright band near the top, a gloss line
                float v = Mathf.Lerp(0.62f, 1f, Mathf.SmoothStep(0, 1, t)) + (y == 26 ? 0.25f : 0);
                for (int x = 0; x < 4; x++) fill.SetPixel(x, y, new Color(v, v, v, 1));
            }
            fill.Apply();
            disc = Circle(64, false); ring = Circle(64, true); pip = Diamond(16);
            tick = Texture2D.whiteTexture;
            txt = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true, clipping = TextClipping.Clip, wordWrap = false };
            txt.normal.textColor = Parchment;
            txtC = new GUIStyle(txt) { alignment = TextAnchor.MiddleCenter };
            txtR = new GUIStyle(txt) { alignment = TextAnchor.MiddleRight };
            title = new GUIStyle(txt) { fontSize = 17, fontStyle = FontStyle.Bold }; title.normal.textColor = new Color(0.95f, 0.82f, 0.55f);
            big = new GUIStyle(txtC) { fontSize = 22, fontStyle = FontStyle.Bold }; big.normal.textColor = new Color(0.97f, 0.86f, 0.6f);
            btn = new GUIStyle(txtC) { fontSize = 14, border = new RectOffset(6, 6, 6, 6) };
            btn.normal.background = button; btn.hover.background = buttonHover; btn.active.background = buttonHover;
            btn.normal.textColor = btn.hover.textColor = Parchment;
            tab = new GUIStyle(btn) { fontSize = 13 }; tab.normal.textColor = Muted;
            tabOn = new GUIStyle(tab); tabOn.normal.background = buttonHover; tabOn.normal.textColor = new Color(0.97f, 0.86f, 0.6f);
        }

        /// <summary>9-slice frame: dark outline, a bronze bevel (light top-left, dark bottom-right), an inner body with a
        /// vertical gradient; optional corner studs.</summary>
        static Texture2D Frame(int n, int b, Color top, Color bottom, bool studs)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(n - 1 - x, n - 1 - y));
                    Color c;
                    if (d == 0) c = new Color(0, 0, 0, 0.95f);
                    else if (d < b * 0.5f)
                    {
                        bool lit = y > n - 1 - x;           // upper-left triangle catches the light
                        c = Color.Lerp(BronzeDark, Bronze, lit ? 0.85f : 0.35f) * (d == 1 ? 1.1f : 0.9f); c.a = 1;
                    }
                    else if (d == (int)(b * 0.5f)) c = new Color(0, 0, 0, 0.9f);
                    else c = Color.Lerp(bottom, top, y / (float)(n - 1));
                    if (studs && n >= 32)
                    {
                        foreach (var (sx, sy) in new[] { (b, b), (n - 1 - b, b), (b, n - 1 - b), (n - 1 - b, n - 1 - b) })
                        {
                            float r = Vector2.Distance(new Vector2(x, y), new Vector2(sx, sy));
                            if (r < 1.8f) { c = Color.Lerp(Bronze * 1.3f, BronzeDark, r / 1.8f); c.a = 1; }
                        }
                    }
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return t;
        }

        static Texture2D Circle(int n, bool ringOnly)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                    float a = Mathf.Clamp01((1 - r) * c);                     // antialiased edge
                    Color col;
                    if (ringOnly)
                    {
                        float band = r > 0.8f ? 1 : 0;
                        col = Color.Lerp(BronzeDark, Bronze * 1.15f, Mathf.Clamp01((y / (float)n) * 1.2f)); col.a = a * band;
                        if (r > 0.78f && r < 0.82f) col = new Color(0, 0, 0, a);
                    }
                    else
                    {
                        float v = Mathf.Lerp(0.55f, 1f, y / (float)n) * (1 - 0.25f * r * r);
                        col = new Color(v, v, v, a);
                    }
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }

        static Texture2D Diamond(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = (Mathf.Abs(x - c) + Mathf.Abs(y - c)) / c;
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1 - d) * c)));
                }
            t.Apply();
            return t;
        }

        // ------------------------------------------------------------------ primitives
        void Panel(Rect r) => Sliced(r, panel, 14);
        readonly Dictionary<Texture2D, GUIStyle> slices = new();
        void Sliced(Rect r, Texture2D t, int b)
        {
            // manual 9-slice: GUI.DrawTexture has no border parameter, a GUIStyle does
            if (!slices.TryGetValue(t, out var s)) { s = new GUIStyle { border = new RectOffset(b, b, b, b) }; s.normal.background = t; slices[t] = s; }
            if (Event.current.type == EventType.Repaint) s.Draw(r, false, false, false, false);
        }

        void Bar(Rect r, float v, Color c, string label = null, Color? back = null)
        {
            Sliced(r, inset, 3);
            var inner = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4);
            if (back.HasValue) { var o0 = GUI.color; GUI.color = back.Value; GUI.DrawTexture(inner, Texture2D.whiteTexture); GUI.color = o0; }
            var o = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(inner.x, inner.y, inner.width * Mathf.Clamp01(v), inner.height), fill);
            GUI.color = o;
            if (label != null) Shadow(r, label, txtC);
        }

        void Shadow(Rect r, string s, GUIStyle st)
        {
            var c = st.normal.textColor;
            st.normal.textColor = new Color(0, 0, 0, 0.85f);
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), StripColor(s), st);
            st.normal.textColor = c;
            GUI.Label(r, s, st);
        }

        static string StripColor(string s)
        {
            if (s.IndexOf('<') < 0) return s;
            var sb = new System.Text.StringBuilder(s.Length); bool tag = false;
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch == '<' && i + 1 < s.Length && (s[i + 1] == 'c' || s[i + 1] == '/')) { tag = true; continue; }
                if (tag) { if (ch == '>') tag = false; continue; }
                sb.Append(ch);
            }
            return sb.ToString();
        }

        void Emblem(Rect r, Color c, string ab, bool dead)
        {
            var o = GUI.color;
            GUI.color = dead ? new Color(0.3f, 0.3f, 0.3f) : c * 0.85f + new Color(0, 0, 0, 1);
            GUI.DrawTexture(r, disc);
            GUI.color = Color.white; GUI.DrawTexture(r, ring);
            GUI.color = o;
            var st = new GUIStyle(txtC) { fontSize = Mathf.RoundToInt(r.height * 0.36f), fontStyle = FontStyle.Bold };
            st.normal.textColor = dead ? Muted : new Color(0.06f, 0.05f, 0.04f);
            GUI.Label(r, ab, st);
        }

        void Chip(ref float x, float y, string s, Color c)
        {
            var w = txt.CalcSize(new GUIContent(s)).x * 0.82f + 12;
            var r = new Rect(x, y, w, 15);
            var o = GUI.color; GUI.color = new Color(c.r, c.g, c.b, 0.85f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o;
            var st = new GUIStyle(txtC) { fontSize = 11, fontStyle = FontStyle.Bold }; st.normal.textColor = new Color(0.05f, 0.04f, 0.03f);
            GUI.Label(r, s, st);
            x += w + 4;
        }

        // ------------------------------------------------------------------ HUD
        void OnGUI()
        {
            if (!visible) return;
            EnsureArt();
            float s = Screen.height / RefH;
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            var sim = encounter ? encounter.Sim : null;
            bool fighting = sim != null && sim.outcome == CombatOutcome.Running;
            if (sim != null) { Nameplates(sim, s); GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1)); }
            if (sim != null) { PartyFrames(sim); if (fighting || sim.outcome != CombatOutcome.Running) EnemyFrames(sim); }
            else Status();
            LordPanel(sim);
            Chronicle();
            if (showWorld) WorldPanel();
            Help();
            GUI.matrix = old;
        }

        void Status()
        {
            var r = new Rect(W / 2 - 260, 14, 520, 44);
            Panel(r);
            string where = runner ? (runner.CurrentNode ?? "wejście") : "—";
            Shadow(new Rect(r.x, r.y + 2, r.width, r.height - 4), runner && runner.outcome == PartyRunner.Outcome.Running ? $"Drużyna w drodze · {where}" : "Nekropolia Wiecznej Śmierci", big);
        }

        void Nameplates(CombatSim sim, float s)
        {
            var cam = Camera.main;
            if (!cam || encounter == null) return;
            GUI.matrix = Matrix4x4.identity;
            foreach (var a in encounter.actors.Values)
            {
                if (!a.t || !a.c.Alive) continue;
                var p = cam.WorldToScreenPoint(a.t.position + Vector3.up * (a.c.isBoss ? 3.6f : 2.2f));
                if (p.z < 0) continue;
                float w = (a.c.isBoss ? 120 : a.c.isElite ? 84 : 64) * s, h = (a.c.isBoss ? 10 : 7) * s;
                var r = new Rect(p.x - w / 2, Screen.height - p.y, w, h);
                Bar(r, a.c.Pct, a.c.side == Side.Party ? HpParty : a.c.isBoss ? HpBoss : HpFoe);
                if (a.c.side == Side.Dungeon && a.c.casting != null && a.c.castTotal > 0)
                {
                    var cr = new Rect(r.x, r.yMax + 2, w, 5 * s);
                    Bar(cr, 1 - a.c.castLeft / a.c.castTotal, a.c.castInterruptible ? new Color(1f, 0.78f, 0.25f) : new Color(0.62f, 0.62f, 0.66f));
                }
            }
        }

        void PartyFrames(CombatSim sim)
        {
            var heroes = sim.Party.ToList();
            float x = 16, y = 150, w = 330, h = 72;
            var boss = sim.Enemies.FirstOrDefault(e => e.isBoss && e.Alive);
            Panel(new Rect(x - 6, y - 40, w + 12, 46 + heroes.Count * (h + 6)));
            var ex = encounter.expedition;
            Shadow(new Rect(x + 6, y - 34, w, 24), $"<b>Drużyna</b>  <color=#a8a296>ekwipunek {(ex != null ? ex.GearScore.ToString("0.0") : "—")}</color>", title);
            foreach (var c in heroes)
            {
                var r = new Rect(x, y, w, h);
                Sliced(r, inset, 3);
                var spec = c.profile?.spec;
                var look = spec != null && ClassLook.TryGetValue(spec.className, out var l) ? l : (Color.gray, "?");
                Emblem(new Rect(x + 6, y + 7, 52, 52), look.Item1, look.Item2, !c.Alive);
                string nm = c.profile?.name ?? c.name;
                Shadow(new Rect(x + 66, y + 3, 190, 20), $"<b>{nm}</b>  <color=#a8a296>{spec?.name ?? c.role.ToString()} · {c.level}</color>", txt);
                string role = c.role switch { HeroRole.Tank => "OBROŃCA", HeroRole.Healer => "UZDROWICIEL", _ => "OBRAŻENIA" };
                var rs = new GUIStyle(txtR) { fontSize = 11 }; rs.normal.textColor = Muted;
                GUI.Label(new Rect(x + w - 104, y + 4, 96, 18), role, rs);
                Bar(new Rect(x + 64, y + 24, w - 72, 18), c.Pct, c.Alive ? HpParty : new Color(0.25f, 0.25f, 0.25f), c.Alive ? $"{c.hp:0} / {c.maxHp:0}" : "POLEGŁ");
                if (spec != null) Bar(new Rect(x + 64, y + 43, w - 72, 7), c.mana / Mathf.Max(1, c.maxMana), ResourceColor(spec.resource));
                float cx = x + 64; float t = sim.time;
                if (c.Alive)
                {
                    if (c.stunnedUntil > t) Chip(ref cx, y + 52, "OGŁUSZ.", new Color(0.95f, 0.8f, 0.3f));
                    if (c.dodgingUntil > t) Chip(ref cx, y + 52, "UNIK", new Color(0.5f, 0.85f, 0.95f));
                    if (c.cursedUntil > t) Chip(ref cx, y + 52, "KLĄTWA", new Color(0.7f, 0.45f, 0.9f));
                    if (c.wallUntil > t) Chip(ref cx, y + 52, "MUR", new Color(0.8f, 0.8f, 0.85f));
                    if (c.empoweredUntil > t) Chip(ref cx, y + 52, "MOC", new Color(1f, 0.6f, 0.3f));
                    if (boss != null && boss.target == c.id) Chip(ref cx, y + 52, "CEL BOSSA", new Color(0.95f, 0.35f, 0.3f));
                }
                y += h + 6;
            }
        }

        void EnemyFrames(CombatSim sim)
        {
            var boss = sim.Enemies.FirstOrDefault(e => e.isBoss);
            float cx = W / 2;
            var banner = new Rect(cx - 330, 12, 660, boss != null ? 118 : 86);
            Panel(banner);
            string head = $"{sim.encounterName}{(encounter.Attempt > 1 ? $"  ·  próba {encounter.Attempt}" : "")}";
            Shadow(new Rect(banner.x, banner.y + 8, banner.width, 26), head, big);
            var timeSt = new GUIStyle(txtR) { fontSize = 13 }; timeSt.normal.textColor = Muted;
            GUI.Label(new Rect(banner.xMax - 120, banner.y + 10, 104, 20), $"{sim.time:0} s", timeSt);
            if (boss != null)
            {
                var hr = new Rect(cx - 300, banner.y + 42, 600, 26);
                Bar(hr, boss.Pct, HpBoss, $"<b>{boss.name}</b>   {boss.hp:0} / {boss.maxHp:0}  ({boss.Pct * 100:0}%)");
                // phase marks from the boss definition (health thresholds)
                if (boss.boss != null)
                    foreach (var ph in boss.boss.phases)
                        if (ph.trigger == PhaseTrigger.HealthBelow && ph.value > 0 && ph.value < 1)
                        {
                            var o = GUI.color; GUI.color = new Color(1f, 0.9f, 0.6f, 0.9f);
                            GUI.DrawTexture(new Rect(hr.x + 2 + (hr.width - 4) * ph.value - 1, hr.y + 2, 2, hr.height - 4), tick);
                            GUI.color = o;
                        }
                float left = encounter.Sim.enrageAfter - (sim.time - boss.fightStart);
                string phase = boss.boss != null && boss.phase >= 0 && boss.phase < boss.boss.phases.Count ? boss.boss.phases[boss.phase].name : null;
                string sub = $"{(phase != null ? $"faza: {phase}   " : "")}{(boss.enraged ? "<color=#ff7050><b>SZAŁ</b></color>" : $"szał za {Mathf.Max(0, left):0} s")}";
                GUI.Label(new Rect(hr.x, hr.yMax + 2, 400, 20), sub, txt);
                var will = new GUIStyle(txtR); will.normal.textColor = Muted;
                if (boss.casting != null && boss.castTotal > 0)
                {
                    var cr = new Rect(cx - 220, banner.yMax + 8, 440, 22);
                    Panel(new Rect(cr.x - 8, cr.y - 6, cr.width + 16, cr.height + 12));
                    string ab = sim.events.LastOrDefault(e => e.kind == CombatEventKind.Telegraph && e.source == boss.id).text ?? boss.casting;
                    if (ab.Length > 64) ab = ab.Substring(0, 62) + "…";
                    Bar(cr, 1 - boss.castLeft / boss.castTotal, boss.castInterruptible ? new Color(1f, 0.74f, 0.22f) : new Color(0.6f, 0.6f, 0.66f),
                        $"{ab}  {boss.castLeft:0.0} s{(boss.castInterruptible ? "" : "  · nie do przerwania")}");
                }
            }
            // defenders: compact frames
            var mobs = sim.Enemies.Where(e => !e.isBoss).Take(8).ToList();
            float mx = cx - mobs.Count * 104 / 2f, my = boss != null ? banner.y + 92 : banner.y + 46;
            foreach (var m in mobs)
            {
                var r = new Rect(mx, my, 98, 30);
                var o = GUI.color; if (!m.Alive) GUI.color = new Color(1, 1, 1, 0.35f);
                Bar(new Rect(r.x, r.y + 14, r.width, 12), m.Pct, m.isElite ? new Color(0.85f, 0.45f, 0.12f) : HpFoe);
                var ns = new GUIStyle(txtC) { fontSize = 11 }; ns.normal.textColor = m.isElite ? new Color(1f, 0.8f, 0.5f) : Parchment;
                GUI.Label(new Rect(r.x - 8, r.y - 3, r.width + 16, 17), m.name.Length > 18 ? m.name.Substring(0, 17) + "…" : m.name, ns);
                GUI.color = o;
                mx += 104;
            }
        }

        void LordPanel(CombatSim sim)
        {
            float w = 340, x = W - w - 16, y = 150, h = 310;
            var r = new Rect(x, y, w, h);
            Panel(r);
            var snap = world ? world.Latest : null;
            var plan = encounter && encounter.expedition != null ? encounter.expedition.plan : null;
            Shadow(new Rect(x + 16, y + 10, w - 32, 24), "<b>Władca Krypty</b>", title);
            var rules = plan != null ? plan.Profile : DifficultyRules.Of(Difficulty.Normal);
            string diff = plan == null ? "—" : plan.keyLevel > 0 ? $"Mythic+ {plan.keyLevel} · {DifficultyRules.AffixName(plan.affix)}" : plan.difficulty.ToString();
            GUI.Label(new Rect(x + 16, y + 36, w - 32, 20), $"Plan: <b>{plan?.name ?? snap?.planName ?? "—"}</b>", txt);
            GUI.Label(new Rect(x + 16, y + 56, w - 32, 20), $"Trudność: <b>{diff}</b>  <color=#a8a296>zalecany ilvl {rules.recommendedIlvl}</color>", txt);
            var p = snap?.player;
            GUI.Label(new Rect(x + 16, y + 80, 150, 20), $"Dusze  <b><color=#d8c8ff>{(p != null ? p.souls.ToString() : "…")}</color></b>", txt);
            GUI.Label(new Rect(x + 170, y + 80, 160, 20), $"Wizyty  <b>{(p != null ? p.visits.ToString() : "…")}</b>", txt);
            Bar(new Rect(x + 16, y + 104, w - 32, 16), p != null ? p.rep / 100f : 0, new Color(0.62f, 0.46f, 0.86f), p != null ? $"reputacja {p.rep:0} / 100 · odblokowano: {p.unlocked}" : "reputacja …");
            // will pips and interventions (CombatSim.Intervene)
            int will = sim != null && sim.lordWillStart > 0 ? sim.lordWill : encounter && encounter.expedition != null ? encounter.expedition.lordWill : 0;
            int willMax = Mathf.Max(will, plan?.will ?? 3);
            GUI.Label(new Rect(x + 16, y + 128, 120, 20), "Wola", txt);
            for (int i = 0; i < willMax; i++)
            {
                var o = GUI.color; GUI.color = i < will ? new Color(0.75f, 0.55f, 1f) : new Color(0.25f, 0.22f, 0.3f);
                GUI.DrawTexture(new Rect(x + 64 + i * 20, y + 130, 16, 16), pip); GUI.color = o;
            }
            bool can = sim != null && sim.lordWill > 0 && sim.outcome == CombatOutcome.Running;
            GUI.enabled = can;
            if (GUI.Button(new Rect(x + 16, y + 156, w - 32, 30), "Posiłki · 2 szkielety", btn)) sim.Intervene(LordAction.Reinforce);
            if (GUI.Button(new Rect(x + 16, y + 190, w - 32, 30), "Wzmocnienie obrońców", btn)) sim.Intervene(LordAction.Empower);
            if (GUI.Button(new Rect(x + 16, y + 224, w - 32, 30), "Pułapka runiczna", btn)) sim.Intervene(LordAction.Trap);
            GUI.enabled = true;
            if (encounter) encounter.lordAuto = GUI.Toggle(new Rect(x + 16, y + 262, w - 32, 22), encounter.lordAuto, "  decyzje automatyczne", txt);
            if (!can) { var ms = new GUIStyle(txtR) { fontSize = 11 }; ms.normal.textColor = Muted; GUI.Label(new Rect(x + 16, y + 280, w - 32, 18), sim == null ? "poza walką" : "wola tylko w walkach z bossem", ms); }
            // economy ledger
            if (snap != null && snap.ledger.Length > 0)
            {
                var lr = new Rect(x, y + h + 8, w, 40 + 19 * Mathf.Min(6, snap.ledger.Length));
                Panel(lr);
                GUI.Label(new Rect(lr.x + 16, lr.y + 6, w, 20), $"<b>Księga dusz</b>  <color=#a8a296>dzień {snap.day}</color>", txt);
                for (int i = 0; i < Mathf.Min(6, snap.ledger.Length); i++)
                {
                    var (d, delta, why) = snap.ledger[i];
                    string col = delta >= 0 ? "#9fe0a0" : "#f09080";
                    GUI.Label(new Rect(lr.x + 16, lr.y + 26 + 19 * i, w - 32, 20), $"<color={col}>{(delta >= 0 ? "+" : "")}{delta}</color>  {why}", txt);
                }
            }
        }

        void Chronicle()
        {
            float w = 620, h = 236, x = 16, y = RefH - h - 16;
            var r = new Rect(x, y, w, h);
            Panel(r);
            for (int i = 0; i < Tabs.Length; i++)
                if (GUI.Button(new Rect(x + 14 + i * 96, y + 10, 90, 24), Tabs[i], chronicleTab == i ? tabOn : tab)) chronicleTab = i;
            var snap = world ? world.Latest : null;
            IList<string> lines = chronicleTab switch
            {
                0 => encounter ? encounter.feed : null,
                1 => snap?.feed,
                _ => snap?.recent.Select(e => $"<color=#a8a296>d{e.day}</color> {e.domain} · {e.diff} · {(e.cleared ? "<color=#9fe0a0>" : "<color=#f09080>")}{e.result}</color> · {e.guild ?? "grupa z kolejki"}{(e.upgrades > 0 ? $" · ulepszeń {e.upgrades}" : "")}").ToList(),
            };
            int n = lines == null ? 0 : Mathf.Min(9, lines.Count);
            var ts = new GUIStyle(txt) { fontSize = 13 };
            for (int i = 0; i < n; i++)
            {
                string line = lines[lines.Count - n + i];
                if (line.Length > 110) line = line.Substring(0, 108) + "…";
                GUI.Label(new Rect(x + 16, y + 42 + 20 * i, w - 32, 20), line, ts);
            }
            if (n == 0) { var ms = new GUIStyle(ts); ms.normal.textColor = Muted; GUI.Label(new Rect(x + 16, y + 44, w, 20), chronicleTab == 0 ? "Brak walki." : "Świat bohaterów startuje…", ms); }
        }

        void WorldPanel()
        {
            var snap = world ? world.Latest : null;
            float w = 400, h = 300, x = W - w - 16, y = RefH - h - 16;
            var r = new Rect(x, y, w, h);
            Panel(r);
            if (snap == null) { GUI.Label(new Rect(x + 16, y + 12, w, 20), "Świat bohaterów: wczytywanie…", txt); return; }
            Shadow(new Rect(x + 16, y + 10, w - 32, 24), $"<b>Świat · dzień {snap.day}</b>", title);
            var ms = new GUIStyle(txtR) { fontSize = 12 }; ms.normal.textColor = Muted;
            GUI.Label(new Rect(x + 16, y + 12, w - 32, 20), $"M+: {snap.affix}{(world.Busy ? " · liczę dzień…" : "")}", ms);
            GUI.Label(new Rect(x + 16, y + 36, w - 32, 20), $"Bohaterowie {snap.heroes} · gotowi {snap.online} · śr. ilvl {snap.avgGear:0.0} · śr. poziom {snap.avgLevel:0.0}", new GUIStyle(txt) { fontSize = 13 });
            // dungeons: reputation bars
            float yy = y + 62;
            foreach (var d in snap.domains)
            {
                GUI.Label(new Rect(x + 16, yy, 190, 20), d.player ? $"<b>{d.dungeon}</b>" : d.dungeon, new GUIStyle(txt) { fontSize = 13 });
                Bar(new Rect(x + 206, yy + 3, w - 222, 14), d.rep / 100f, d.player ? new Color(0.62f, 0.46f, 0.86f) : new Color(0.45f, 0.45f, 0.52f), $"rep {d.rep:0} · wizyt {d.visits}");
                yy += 22;
            }
            // daily visits of the player's dungeon
            if (snap.visitsByDay.Length > 0)
            {
                int mx = Mathf.Max(1, snap.visitsByDay.Max());
                GUI.Label(new Rect(x + 16, yy + 4, 120, 20), "Wizyty / dzień", new GUIStyle(txt) { fontSize = 12 });
                for (int i = 0; i < snap.visitsByDay.Length; i++)
                {
                    float bh = 28f * snap.visitsByDay[i] / mx;
                    var o = GUI.color; GUI.color = new Color(0.62f, 0.46f, 0.86f, 0.9f);
                    GUI.DrawTexture(new Rect(x + 130 + i * 18, yy + 32 - bh, 13, Mathf.Max(1, bh)), fill); GUI.color = o;
                }
                yy += 40;
            }
            GUI.Label(new Rect(x + 16, yy, w, 20), "<b>Gildie</b>  <color=#a8a296>zwycięstwa / wyprawy</color>", new GUIStyle(txt) { fontSize = 13 });
            yy += 20;
            foreach (var g in snap.guilds.Take(5))
            {
                GUI.Label(new Rect(x + 24, yy, 240, 19), $"{g.name} <color=#a8a296>({(g.faction.StartsWith("Związek") ? "ZWK" : "ZP")}, {g.members})</color>", new GUIStyle(txt) { fontSize = 13 });
                GUI.Label(new Rect(x + 16, yy, w - 32, 19), $"{g.clears} / {g.expeditions}", new GUIStyle(txtR) { fontSize = 13 });
                yy += 19;
            }
        }

        void Help()
        {
            var st = new GUIStyle(txtC) { fontSize = 12 }; st.normal.textColor = new Color(0.75f, 0.72f, 0.66f, 0.8f);
            GUI.Label(new Rect(W / 2 - 400, RefH - 24, 800, 20), "Tab: HUD · F2: świat · C: kronika · kółko: zoom · Q/E: obrót · 1/2/4: tempo · spacja: pauza", st);
        }
    }
}
