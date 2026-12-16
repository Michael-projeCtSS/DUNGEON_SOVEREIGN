using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Audio.Voice;
using DungeonSovereign.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DungeonSovereign.UI.Hud
{
    /// <summary>
    /// Roadmap UI-01 (CP030): the single active game HUD, built with UI Toolkit runtime. One element tree, one data
    /// adapter (<see cref="HudModel"/>), interchangeable themes: a theme is a USS file plus its frame textures
    /// (Resources/UI/Themes/&lt;id&gt;), so frames, ornaments, colours and even the layout change without touching logic.
    /// On enable it switches every other HUD off (IMGUI FantasyHud, EncounterView's debug HUD, DungeonDemoHud), so old and
    /// new UI never overlap. Pointer over an interactive panel is reported by <see cref="PointerOverUi"/> for world input.
    /// Keys: Tab HUD, F2 world panel, C chronicle tab, F3 theme, L subtitles PL/EN.
    /// </summary>
    public sealed class DsHud : MonoBehaviour
    {
        public static readonly string[] Themes = { "A", "B", "C" };
        public static readonly string[] ThemeNames = { "A · Konsola", "B · Złocone karty", "C · Żelazna szyna" };
        public static DsHud Instance { get; private set; }

        public PartyRunner runner;
        public EncounterView encounter;
        public WorldSimDriver world;
        public string theme = "A";
        public bool visible = true, showWorld = false;
        public int chronicleTab;

        public UIDocument Document { get; private set; }
        public VisualElement Root { get; private set; }
        public readonly HudModel model = new();
        public int Selected { get; private set; } = -1;

        static readonly string[] Tabs = { "Walka", "Świat", "Wyprawy" };
        VisualElement hud, partyRow, foesRow, nameLayer, lord, chron, chronLines, worldPanel, tooltip, console, rail;
        DsBossFrame bossFrame;
        DsTalkingHead talk;
        readonly List<DsHeroCard> cards = new();
        readonly List<Label> chronLabels = new(), worldLabels = new();
        readonly List<(VisualElement root, DsBar bar)> plates = new();
        Label lordPlan, lordDiff, lordSouls, lordVisits, willLabel, lordHint, help, themeTag;
        DsBar rep;
        VisualElement willPips;
        Button[] actions;
        Toggle auto;
        Button[] tabButtons;
        StyleSheet common, themeSheet;
        float slowTimer;
        int hovered = -1;

        // ------------------------------------------------------------------ lifecycle
        void Awake()
        {
            Instance = this;
            if (!runner) runner = FindAnyObjectByType<PartyRunner>();
            if (!world) world = FindAnyObjectByType<WorldSimDriver>();
            var holder = new GameObject("DS HUD Document");
            holder.SetActive(false);
            holder.transform.SetParent(transform, false);
            Document = holder.AddComponent<UIDocument>();
            Document.panelSettings = CreatePanelSettings();
            holder.SetActive(true);
            Build();
            SetTheme(theme);
            ExclusiveHud(gameObject);
        }

        void OnDestroy()
        {
            foreach (var c in cards) c.portrait.Release();
            talk?.portrait.Release();
            if (Instance == this) Instance = null;
        }

        public static PanelSettings CreatePanelSettings()
        {
            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.name = "DS HUD Panel";
            ps.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/DsRuntimeTheme");
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 1f;
            ps.sortingOrder = 10;
            return ps;
        }

        /// <summary>Only one HUD may draw: disables the IMGUI HUDs and the encounter debug HUD in the scene.</summary>
        public static int ExclusiveHud(GameObject keep)
        {
            int n = 0;
            foreach (var f in FindObjectsByType<FantasyHud>(FindObjectsInactive.Include)) if (f.enabled) { f.enabled = false; n++; }
            foreach (var e in FindObjectsByType<EncounterView>(FindObjectsInactive.Include)) if (e.showHud) { e.showHud = false; n++; }
            foreach (var d in FindObjectsByType<Dungeon.DungeonDemoHud>(FindObjectsInactive.Include)) if (d.enabled) { d.enabled = false; n++; }
            return n;
        }

        /// <summary>True when the pointer is over an interactive HUD element (world input must ignore the click/scroll).</summary>
        public static bool PointerOverUi(Vector2 screen)
        {
            if (SovHud.PointerOver(screen)) return true;   // VIS-02: the V2 prototype HUD blocks world input the same way
            var h = Instance;
            if (!h || !h.visible || h.Document == null || h.Document.rootVisualElement?.panel == null) return false;
            var panel = h.Document.rootVisualElement.panel;
            var p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            var picked = panel.Pick(p);
            return picked != null && picked != h.Document.rootVisualElement && picked != h.Root;
        }

        public void SetTheme(string id)
        {
            if (!Themes.Contains(id)) id = "A";
            theme = id;
            common ??= Resources.Load<StyleSheet>("UI/DsHud_Common");
            var next = Resources.Load<StyleSheet>($"UI/Themes/DsHud_Theme{id}");
            var root = Document.rootVisualElement;
            if (common && !root.styleSheets.Contains(common)) root.styleSheets.Add(common);
            if (themeSheet) root.styleSheets.Remove(themeSheet);
            themeSheet = next;
            if (themeSheet) root.styleSheets.Add(themeSheet);
            foreach (var t in Themes) Ds.Toggle(Root, "theme-" + t.ToLowerInvariant(), t == id);
            Ds.Set(themeTag, ThemeNames[System.Array.IndexOf(Themes, id)]);
        }

        // ------------------------------------------------------------------ tree
        void Build()
        {
            var root = Document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            Root = Ds.El("ds-root", root);
            Root.style.flexGrow = 1;
            nameLayer = Ds.El("ds-nameplates", Root);
            console = Ds.El("ds-console", Root);
            rail = Ds.El("ds-rail", Root);
            hud = Ds.El("ds-hud", Root);

            var top = Ds.El("ds-top", hud);
            bossFrame = new DsBossFrame(); top.Add(bossFrame);
            foesRow = Ds.El("ds-foes", top);

            partyRow = Ds.El("ds-party", hud);
            for (int i = 0; i < 5; i++)
            {
                var c = new DsHeroCard(); cards.Add(c); partyRow.Add(c);
                int k = i;
                c.RegisterCallback<ClickEvent>(e => { Selected = cards[k].heroId == Selected ? -1 : cards[k].heroId; e.StopPropagation(); });
                c.RegisterCallback<PointerEnterEvent>(_ => hovered = k);
                c.RegisterCallback<PointerLeaveEvent>(_ => { if (hovered == k) hovered = -1; });
            }

            lord = Ds.El("ds-lord ds-panel", hud, PickingMode.Position);
            Ds.Text("ds-title", lord, "Władca Krypty");
            lordPlan = Ds.Text("ds-line", lord); lordDiff = Ds.Text("ds-line ds-muted", lord);
            var sv = Ds.El("ds-row", lord); lordSouls = Ds.Text("ds-line ds-souls", sv); lordVisits = Ds.Text("ds-line", sv);
            rep = new DsBar("rep"); lord.Add(rep);
            var wr = Ds.El("ds-row ds-will", lord); willLabel = Ds.Text("ds-line", wr, "Wola"); willPips = Ds.El("ds-pips", wr);
            var acts = Ds.El("ds-actions", lord);
            actions = new[]
            {
                Action(acts, "Posiłki", "2 szkielety", LordAction.Reinforce),
                Action(acts, "Wzmocnienie", "obrońcy +30%", LordAction.Empower),
                Action(acts, "Pułapka", "runiczna", LordAction.Trap),
            };
            auto = new Toggle("decyzje automatyczne") { value = false }; auto.AddToClassList("ds-toggle"); lord.Add(auto);
            auto.RegisterValueChangedCallback(e => { if (encounter) encounter.lordAuto = e.newValue; });
            lordHint = Ds.Text("ds-hint", lord);

            chron = Ds.El("ds-chronicle ds-panel", hud, PickingMode.Position);
            var tabs = Ds.El("ds-tabs", chron);
            tabButtons = new Button[Tabs.Length];
            for (int i = 0; i < Tabs.Length; i++)
            {
                int k = i;
                var b = new Button(() => chronicleTab = k) { text = Tabs[i] };
                b.AddToClassList("ds-tab"); tabs.Add(b); tabButtons[i] = b;
            }
            chronLines = Ds.El("ds-chronicle__lines", chron);
            for (int i = 0; i < 7; i++) chronLabels.Add(Ds.Text("ds-chronicle__line", chronLines));

            worldPanel = Ds.El("ds-world ds-panel", hud, PickingMode.Position);
            for (int i = 0; i < 12; i++) worldLabels.Add(Ds.Text(i == 0 ? "ds-title" : "ds-line", worldPanel));

            talk = new DsTalkingHead(); hud.Add(talk);
            tooltip = Ds.El("ds-tooltip ds-panel", Root);
            for (int i = 0; i < 6; i++) Ds.Text(i == 0 ? "ds-title" : "ds-line", tooltip);
            help = Ds.Text("ds-help", Root, "Tab HUD · F2 świat · C kronika · F3 motyw · L napisy · spacja pauza");
            themeTag = Ds.Text("ds-theme-tag", Root);
        }

        Button Action(VisualElement parent, string title, string sub, LordAction act)
        {
            var b = new Button(() =>
            {
                var sim = encounter ? encounter.Sim : null;
                if (sim != null && sim.lordWill > 0 && sim.outcome == CombatOutcome.Running) sim.Intervene(act);
            });
            b.AddToClassList("ds-action");
            Ds.Text("ds-action__title", b, title); Ds.Text("ds-action__sub", b, sub);
            parent.Add(b);
            return b;
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            if (!encounter && runner) encounter = runner.encounter;
            ExclusiveHud(gameObject);
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.tabKey.wasPressedThisFrame) visible = !visible;
                if (k.f2Key.wasPressedThisFrame) showWorld = !showWorld;
                if (k.cKey.wasPressedThisFrame) chronicleTab = (chronicleTab + 1) % Tabs.Length;
                if (k.f3Key.wasPressedThisFrame) SetTheme(Themes[(System.Array.IndexOf(Themes, theme) + 1) % Themes.Length]);
                if (k.lKey.wasPressedThisFrame && VoiceDirector.Instance) VoiceDirector.Instance.polish = !VoiceDirector.Instance.polish;
            }
            if (SovHud.Instance && SovHud.Instance.Active) visible = false;   // VIS-02: never two HUDs at once
            Ds.Show(Root, visible);
            if (!visible) return;
            var sim = encounter ? encounter.Sim : null;
            model.Read(sim, null, encounter ? encounter.Attempt : 1);
            bool fight = sim != null;
            Ds.Toggle(Root, "is-fighting", fight);
            Ds.Show(bossFrame, fight);
            if (fight) bossFrame.Set(model);
            BindParty(sim);
            BindFoes();
            BindTalk();
            Nameplates(sim);
            slowTimer -= Time.unscaledDeltaTime;
            if (slowTimer <= 0)
            {
                slowTimer = 0.1f;          // text-heavy panels at 10 Hz
                BindLord(sim); BindChronicle(); BindWorld(); BindTooltip();
            }
        }

        void BindParty(CombatSim sim)
        {
            var speaking = VoiceDirector.Instance ? VoiceDirector.Instance.SpeakerCombatant : -1;
            if (model.party.Count == 0 && runner)
            {
                // outside fights: the expedition's heroes (names from the profiles), full bars, live portraits
                var ex = runner.PartyState;
                for (int i = 0; i < cards.Count; i++)
                {
                    bool on = ex != null && i < ex.heroes.Count && i < runner.heroes.Count;
                    Ds.Show(cards[i], on);
                    if (!on) continue;
                    var c = ex.heroes[i];
                    var vm = new HeroVm { id = c.id, name = c.profile?.name ?? c.name, className = c.profile?.spec?.className ?? "", spec = c.profile?.spec?.name ?? "", role = c.role.ToString(), level = c.level, hp = c.hp > 0 ? c.hp : c.maxHp, maxHp = c.maxHp, res = c.maxMana, maxRes = Mathf.Max(1, c.maxMana), resKind = c.profile?.spec?.resource ?? ResourceKind.Mana, alive = true };
                    cards[i].Set(vm, runner.heroes[i] ? runner.heroes[i].transform : null, vm.id == Selected, false);
                }
                return;
            }
            for (int i = 0; i < cards.Count; i++)
            {
                bool on = i < model.party.Count;
                Ds.Show(cards[i], on);
                if (!on) continue;
                var h = model.party[i];
                Transform actor = encounter && encounter.actors.TryGetValue(h.id, out var a) ? a.t : null;
                cards[i].Set(h, actor, h.id == Selected, h.id == speaking);
            }
        }

        void BindFoes()
        {
            int n = model.foes.Count;
            while (foesRow.childCount < n) { var e = Ds.El("ds-foe", foesRow); Ds.Text("ds-foe__name", e); e.Add(new DsBar("hp-foe")); }
            for (int i = 0; i < foesRow.childCount; i++)
            {
                var e = foesRow[i];
                bool on = i < n;
                Ds.Show(e, on);
                if (!on) continue;
                var f = model.foes[i];
                Ds.Set((Label)e[0], f.name.Length > 18 ? f.name.Substring(0, 17) + "…" : f.name);
                ((DsBar)e[1]).SetValue(f.pct);
                Ds.Toggle(e, "is-dead", !f.alive); Ds.Toggle(e, "is-elite", f.elite);
            }
        }

        void BindTalk()
        {
            var v = VoiceDirector.Instance;
            if (!v || v.Subtitle == null) { talk.Set(null, null, 0, 0, null); return; }
            Transform actor = null;
            if (encounter && v.SpeakerCombatant >= 0 && encounter.actors.TryGetValue(v.SpeakerCombatant, out var a)) actor = a.t;
            talk.Set(v.SpeakerName, v.Subtitle, v.Progress, v.Loudness, actor);
        }

        void BindLord(CombatSim sim)
        {
            var snap = world ? world.Latest : null;
            var plan = encounter && encounter.expedition != null ? encounter.expedition.plan : null;
            var rules = plan != null ? plan.Profile : DifficultyRules.Of(Difficulty.Normal);
            string diff = plan == null ? "—" : plan.keyLevel > 0 ? $"Mythic+ {plan.keyLevel} · {DifficultyRules.AffixName(plan.affix)}" : plan.difficulty.ToString();
            Ds.Set(lordPlan, $"Plan: {plan?.name ?? snap?.planName ?? "—"}");
            Ds.Set(lordDiff, $"Trudność: {diff} · zalecany ilvl {rules.recommendedIlvl}");
            var p = snap?.player;
            Ds.Set(lordSouls, $"Dusze {(p != null ? p.souls.ToString() : "…")}");
            Ds.Set(lordVisits, $"Wizyty {(p != null ? p.visits.ToString() : "…")}");
            rep.SetValue(p != null ? p.rep / 100f : 0);
            Ds.Set(rep.label, p != null ? $"reputacja {p.rep:0} / 100" : "reputacja …");
            int will = sim != null && sim.lordWillStart > 0 ? sim.lordWill : encounter && encounter.expedition != null ? encounter.expedition.lordWill : 0;
            int willMax = Mathf.Max(will, plan?.will ?? 3);
            while (willPips.childCount < willMax) Ds.El("ds-pip", willPips);
            for (int i = 0; i < willPips.childCount; i++) { Ds.Show(willPips[i], i < willMax); Ds.Toggle(willPips[i], "is-on", i < will); }
            bool can = sim != null && sim.lordWill > 0 && sim.outcome == CombatOutcome.Running;
            foreach (var b in actions) b.SetEnabled(can);
            if (encounter && auto.value != encounter.lordAuto) auto.SetValueWithoutNotify(encounter.lordAuto);
            Ds.Set(lordHint, can ? "" : sim == null ? "poza walką" : "wola tylko w walkach z bossem");
        }

        void BindChronicle()
        {
            for (int i = 0; i < tabButtons.Length; i++) Ds.Toggle(tabButtons[i], "is-on", i == chronicleTab);
            var snap = world ? world.Latest : null;
            IList<string> lines = chronicleTab switch
            {
                0 => encounter ? encounter.feed : null,
                1 => snap?.feed,
                _ => snap?.recent.Select(e => $"d{e.day} {e.domain} · {e.diff} · {e.result} · {e.guild ?? "grupa z kolejki"}").ToList(),
            };
            int n = lines == null ? 0 : Mathf.Min(chronLabels.Count, lines.Count);
            for (int i = 0; i < chronLabels.Count; i++)
            {
                string s = i < n ? Strip(lines[lines.Count - n + i]) : (i == 0 && n == 0 ? (chronicleTab == 0 ? "Brak walki." : "Świat bohaterów startuje…") : "");
                if (s.Length > 96) s = s.Substring(0, 94) + "…";
                Ds.Set(chronLabels[i], s);
            }
        }

        void BindWorld()
        {
            Ds.Show(worldPanel, showWorld);
            if (!showWorld) return;
            var snap = world ? world.Latest : null;
            var L = new List<string>();
            if (snap == null) L.Add("Świat bohaterów: wczytywanie…");
            else
            {
                L.Add($"Świat · dzień {snap.day}");
                L.Add($"Bohaterowie {snap.heroes} · gotowi {snap.online} · śr. ilvl {snap.avgGear:0.0} · M+: {snap.affix}");
                foreach (var d in snap.domains) L.Add($"{d.dungeon}: reputacja {d.rep:0}, wizyt {d.visits}");
                foreach (var g in snap.guilds.Take(4)) L.Add($"{g.name} ({g.members}) · {g.clears}/{g.expeditions}");
            }
            for (int i = 0; i < worldLabels.Count; i++) { Ds.Show(worldLabels[i], i < L.Count); if (i < L.Count) Ds.Set(worldLabels[i], L[i]); }
        }

        void BindTooltip()
        {
            int show = hovered >= 0 && hovered < model.party.Count ? hovered : -1;
            Ds.Show(tooltip, show >= 0);
            if (show < 0) return;
            var h = model.party[show];
            var c = encounter && encounter.Sim != null ? encounter.Sim.all.FirstOrDefault(x => x.id == h.id) : null;
            var prof = c?.profile;
            string[] L =
            {
                $"{h.name} · {h.className}",
                $"{h.spec} · poziom {h.level} · {(h.role == "Tank" ? "obrońca" : h.role == "Healer" ? "uzdrowiciel" : "obrażenia")}",
                prof != null ? $"{prof.race} · {prof.guild}" : "",
                prof != null ? $"Cel: {prof.motivation}" : "",
                $"Zdrowie {h.hp:0}/{h.maxHp:0} · zasób {h.res:0}/{h.maxRes:0}",
                h.cdKey != null ? $"Odnowienie: {h.cdKey} {h.cdLeft:0} s" : "Brak aktywnych odnowień",
            };
            for (int i = 0; i < tooltip.childCount; i++) Ds.Set((Label)tooltip[i], L[i]);
            var card = cards[show].worldBound;
            var rp = Root.WorldToLocal(new Vector2(card.center.x, card.yMin));
            tooltip.style.left = Mathf.Clamp(rp.x - 170, 8, Root.layout.width - 348);
            tooltip.style.top = Mathf.Max(8, rp.y - 190);
        }

        void Nameplates(CombatSim sim)
        {
            var cam = Camera.main;
            int used = 0;
            if (sim != null && cam && encounter && Root.panel != null)
                foreach (var a in encounter.actors.Values)
                {
                    if (!a.t || !a.c.Alive) continue;
                    var wp = a.t.position + Vector3.up * (a.c.isBoss ? 3.6f : 2.2f);
                    if (cam.WorldToViewportPoint(wp).z < 0) continue;
                    var pp = RuntimePanelUtils.CameraTransformWorldToPanel(Root.panel, wp, cam);
                    if (used >= plates.Count) { var r = Ds.El("ds-plate", nameLayer); var b = new DsBar("hp"); r.Add(b); plates.Add((r, b)); }
                    var (root, bar) = plates[used++];
                    Ds.Show(root, true);
                    root.style.left = pp.x; root.style.top = pp.y;
                    bar.SetValue(a.c.Pct);
                    string kind = a.c.side == Side.Party ? "hp" : a.c.isBoss ? "hp-boss" : "hp-foe";
                    foreach (var k in new[] { "hp", "hp-boss", "hp-foe" }) Ds.Toggle(bar, k, k == kind);
                    Ds.Toggle(root, "is-boss", a.c.isBoss); Ds.Toggle(root, "is-selected", a.c.id == Selected);
                }
            for (int i = used; i < plates.Count; i++) Ds.Show(plates[i].root, false);
        }

        static string Strip(string s)
        {
            if (s == null || s.IndexOf('<') < 0) return s ?? "";
            var sb = new System.Text.StringBuilder(s.Length); bool tag = false;
            foreach (var ch in s) { if (ch == '<') { tag = true; continue; } if (tag) { if (ch == '>') tag = false; continue; } sb.Append(ch); }
            return sb.ToString();
        }
    }
}
