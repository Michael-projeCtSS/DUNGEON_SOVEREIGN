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
    /// VIS-02/VIS-03 (U09, OPERATION VISUAL OVERHAUL): three structurally different HUD prototypes for the owner's choice
    /// (PD-003), on one data adapter (<see cref="HudModel"/>) and one component library (<see cref="Sov"/>):
    /// A CLASSIC STRATEGY - bottom command console (minimap · large live portrait of the selected unit with stats and its
    ///   abilities · Lord command grid), party column on the left, boss bar on top;
    /// B DUNGEON OVERLORD - asymmetric: the Lord's pillar on the left (Lord portrait, Will, souls, reputation, plan,
    ///   chronicle), intruder cards on the top right, the Lord's powers as large seals bottom right, contextual alerts;
    /// C SOVEREIGN TACTICAL - minimal frames: compact role-grouped party modules, boss bar with encounter timer, enrage
    ///   clock and phase tracker, a "current mechanics" panel, a thin Lord command strip.
    /// Faction themes (crypt / kingdoms / tribes) swap only textures and colours (SovHud_Kit.uss).
    /// The legacy HUD (DsHud, themes A/B/C of CP030) stays the default; F4 cycles legacy → A → B → C, F5 cycles the
    /// faction. While a V2 layout is on, the legacy HUD is hidden (never two HUDs). No new mechanics: every value comes
    /// from the running game, every command is an existing one (CombatSim.Intervene, lordAuto, pause, camera).
    /// </summary>
    public sealed class SovHud : MonoBehaviour
    {
        public static readonly string[] Layouts = { "A", "B", "C" };
        public static readonly string[] LayoutNames = { "A · Classic Strategy", "B · Dungeon Overlord", "C · Sovereign Tactical" };
        public static readonly string[] Factions = { "crypt", "kingdoms", "tribes" };
        public static readonly string[] FactionNames = { "Władcy Krypty", "Związek Wolnych Królestw", "Zjednoczone Plemiona" };
        public static SovHud Instance { get; private set; }

        [Tooltip("Empty = legacy HUD (DsHud). A / B / C = V2 prototypes.")]
        public string layout = "";
        public string faction = "crypt";

        public PartyRunner runner;
        public EncounterView encounter;
        public WorldSimDriver world;
        public NecropolisWorld necropolis;
        public NecropolisDirector director;

        public UIDocument Document { get; private set; }
        public VisualElement Root { get; private set; }
        public readonly HudModel model = new();
        public int Selected { get; private set; } = -1;

        StyleSheet common, kit; readonly Dictionary<string, StyleSheet> layoutSheets = new();
        // bound components (each layout builds its own set)
        readonly List<SovHeroModule> heroes = new();
        SovBossFrame boss;
        SovMinimap minimap;
        SovPortrait unitPortrait, lordPortrait;
        Label unitName, unitSub, unitStats, expedition, lordSouls, lordRep, lordPlan, mechTitle, alertsTitle, tagLabel;
        SovBar unitHp, unitRes, lordWill;
        readonly List<SovButton> unitAbilities = new(), lordButtons = new();
        SovButton autoButton, pauseButton;
        VisualElement nameLayer, chronicle, mechanics, alerts, lordPips, foes, unitPanel;
        readonly List<Label> chronLines = new(), mechLines = new(), alertLines = new();
        readonly List<(VisualElement root, SovBar bar)> plates = new();
        DsTalkingHead talk;
        readonly List<(string text, float until, string kind)> alertQueue = new();
        readonly HashSet<int> deadSeen = new();
        CombatSim lastSim;

        void Awake()
        {
            Instance = this;
            if (!runner) runner = FindAnyObjectByType<PartyRunner>();
            if (!encounter && runner) encounter = runner.encounter;
            if (!world) world = FindAnyObjectByType<WorldSimDriver>();
            if (!necropolis) necropolis = FindAnyObjectByType<NecropolisWorld>();
            if (!director) director = FindAnyObjectByType<NecropolisDirector>();
            var holder = new GameObject("DS HUD V2 Document");
            holder.SetActive(false);
            holder.transform.SetParent(transform, false);
            Document = holder.AddComponent<UIDocument>();
            var ps = DsHud.CreatePanelSettings(); ps.name = "DS HUD V2 Panel"; ps.sortingOrder = 11;
            Document.panelSettings = ps;
            holder.SetActive(true);
            Apply();
        }

        void OnDestroy()
        {
            ReleasePortraits();
            if (Instance == this) Instance = null;
            if (DsHud.Instance) DsHud.Instance.visible = true;
        }

        public bool Active => Layouts.Contains(layout);

        /// <summary>Builds the selected layout (or hides V2 and shows the legacy HUD).</summary>
        public void SetLayout(string id, string factionId = null)
        {
            layout = id ?? ""; if (factionId != null) faction = factionId;
            Apply();
        }

        void Apply()
        {
            var root = Document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            ReleasePortraits();
            root.Clear(); root.styleSheets.Clear();
            heroes.Clear(); unitAbilities.Clear(); lordButtons.Clear(); chronLines.Clear(); mechLines.Clear(); alertLines.Clear(); plates.Clear();
            boss = null; minimap = null; unitPortrait = lordPortrait = null; talk = null; chronicle = mechanics = alerts = foes = unitPanel = null;
            unitName = unitSub = unitStats = expedition = lordSouls = lordRep = lordPlan = null; unitHp = unitRes = lordWill = null; lordPips = null;
            if (DsHud.Instance) DsHud.Instance.visible = !Active;
            if (!Active) { Root = null; return; }
            common ??= Resources.Load<StyleSheet>("UI/V2/SovHud_Common");
            kit ??= Resources.Load<StyleSheet>("UI/V2/SovHud_Kit");
            if (!layoutSheets.TryGetValue(layout, out var ls)) layoutSheets[layout] = ls = Resources.Load<StyleSheet>($"UI/V2/SovHud_Layout{layout}");
            foreach (var s in new[] { common, kit, ls }) if (s) root.styleSheets.Add(s);
            Root = Ds.El("sov-root", root);
            Root.style.flexGrow = 1;
            Root.AddToClassList("layout-" + layout.ToLowerInvariant());
            Root.AddToClassList("faction-" + faction);
            nameLayer = Ds.El("sov-nameplates", Root);
            switch (layout)
            {
                case "A": BuildA(); break;
                case "B": BuildB(); break;
                default: BuildC(); break;
            }
            talk = new DsTalkingHead(); talk.AddToClassList("sov-talk"); Root.Add(talk);
            tagLabel = Ds.Text("sov-tag", Root, $"PROTOTYP UI {LayoutNames[System.Array.IndexOf(Layouts, layout)]} · {FactionNames[System.Math.Max(0, System.Array.IndexOf(Factions, faction))]} · F4 układ · F5 frakcja");
        }

        void ReleasePortraits()
        {
            foreach (var h in heroes) h.portrait.portrait.Release();
            unitPortrait?.portrait.Release(); lordPortrait?.portrait.Release();
            talk?.portrait.Release();
        }

        // ------------------------------------------------------------------ layout A · CLASSIC STRATEGY
        void BuildA()
        {
            var top = Ds.El("sov-top", Root);
            boss = new SovBossFrame("sov-boss--a"); top.Add(boss);
            var col = Ds.El("sov-party sov-party--a", Root);
            for (int i = 0; i < 5; i++) AddHero(col, "sov-hero--card");
            expedition = Ds.Text("sov-expedition", Root);

            var console = new SovPanel("sov-console", null, true);
            Root.Add(console);
            var c = console.body;
            minimap = new SovMinimap("sov-minimap--a"); c.Add(minimap);
            unitPanel = Ds.El("sov-unit", c);
            unitPortrait = new SovPortrait("sov-unit__portrait"); unitPanel.Add(unitPortrait);
            var info = Ds.El("sov-unit__info", unitPanel);
            unitName = Ds.Text("sov-unit__name", info); unitSub = Ds.Text("sov-unit__sub", info);
            unitHp = new SovBar("hp", "sov-unit__hp"); info.Add(unitHp);
            unitRes = new SovBar("res-mana", "sov-unit__res"); info.Add(unitRes);
            unitStats = Ds.Text("sov-unit__stats", info);
            var abil = Ds.El("sov-unit__abilities", unitPanel);
            for (int i = 0; i < 4; i++) { var b = new SovButton(null, null, null, "sov-btn--ability"); b.pickingMode = PickingMode.Ignore; abil.Add(b); unitAbilities.Add(b); }
            var grid = Ds.El("sov-commands", c);
            LordGrid(grid, true);
            chronicle = new SovPanel("sov-chronicle sov-chronicle--a", "Kronika walki", false, true).body;
            Root.Add(chronicle.parent);
            for (int i = 0; i < 5; i++) chronLines.Add(Ds.Text("sov-chron__line", chronicle));
        }

        // ------------------------------------------------------------------ layout B · DUNGEON OVERLORD
        void BuildB()
        {
            var pillar = new SovPanel("sov-pillar", null, true);
            Root.Add(pillar);
            var p = pillar.body;
            var head = Ds.El("sov-lord__head", p);
            lordPortrait = new SovPortrait("sov-lord__portrait", true); head.Add(lordPortrait);
            var hi = Ds.El("sov-lord__info", head);
            Ds.Text("sov-lord__title", hi, "Władca Krypty");
            lordPlan = Ds.Text("sov-lord__plan", hi);
            var wrow = Ds.El("sov-lord__row", p); Sov.IconEl("sov-lord__icon", wrow, "lord_will");
            lordWill = new SovBar("will", "sov-lord__will"); wrow.Add(lordWill);
            lordPips = Ds.El("sov-lord__pips", p);
            var srow = Ds.El("sov-lord__row", p); Sov.IconEl("sov-lord__icon", srow, "res_souls"); lordSouls = Ds.Text("sov-lord__souls", srow);
            lordRep = Ds.Text("sov-lord__rep", p);
            Ds.El("sov-sep", p);
            Ds.Text("sov-section", p, "Kronika");
            chronicle = Ds.El("sov-chron sov-chron--b", p);
            for (int i = 0; i < 7; i++) chronLines.Add(Ds.Text("sov-chron__line", chronicle));
            Ds.El("sov-sep", p);
            minimap = new SovMinimap("sov-minimap--b"); p.Add(minimap);
            expedition = Ds.Text("sov-expedition sov-expedition--b", p);

            var top = Ds.El("sov-top sov-top--b", Root);
            boss = new SovBossFrame("sov-boss--b"); top.Add(boss);
            var intr = new SovPanel("sov-intruders", "Intruzi", false, true);
            Root.Add(intr);
            for (int i = 0; i < 5; i++) AddHero(intr.body, "sov-hero--intruder");
            alerts = Ds.El("sov-alerts", Root);
            for (int i = 0; i < 3; i++) alertLines.Add(Ds.Text("sov-alert", alerts));
            var seals = Ds.El("sov-seals", Root);
            LordGrid(seals, false);
        }

        // ------------------------------------------------------------------ layout C · SOVEREIGN TACTICAL
        void BuildC()
        {
            var top = Ds.El("sov-top sov-top--c", Root);
            boss = new SovBossFrame("sov-boss--c"); top.Add(boss);
            var party = Ds.El("sov-party sov-party--c", Root);
            for (int i = 0; i < 5; i++) AddHero(party, "sov-hero--compact");
            var mech = new SovPanel("sov-mechanics", "Bieżące mechaniki", false, true);
            Root.Add(mech);
            mechanics = mech.body;
            for (int i = 0; i < 6; i++) mechLines.Add(Ds.Text("sov-mech__line", mechanics));
            minimap = new SovMinimap("sov-minimap--c"); Root.Add(minimap);
            expedition = Ds.Text("sov-expedition sov-expedition--c", Root);
            var strip = Ds.El("sov-strip", Root);
            LordGrid(strip, false);
            var chron = new SovPanel("sov-chronicle sov-chronicle--c", null, false, true);
            Root.Add(chron); chronicle = chron.body;
            for (int i = 0; i < 3; i++) chronLines.Add(Ds.Text("sov-chron__line", chronicle));
        }

        void AddHero(VisualElement parent, string variant)
        {
            var h = new SovHeroModule(variant, variant == "sov-hero--intruder");
            parent.Add(h); heroes.Add(h);
            h.RegisterCallback<ClickEvent>(e => { Selected = h.heroId == Selected ? -1 : h.heroId; e.StopPropagation(); });
        }

        /// <summary>The Lord's existing commands: the three interventions (Will), auto decisions, pause, camera.</summary>
        void LordGrid(VisualElement parent, bool grid)
        {
            string cls = grid ? "sov-btn--cmd" : layout == "B" ? "sov-btn--seal" : "sov-btn--strip";
            (string icon, string text, string key, LordAction act)[] acts =
            {
                ("lord_reinforce", "Posiłki", "Z", LordAction.Reinforce), ("lord_empower", "Wzmocnienie", "X", LordAction.Empower), ("lord_trap", "Pułapka", "C", LordAction.Trap),
            };
            foreach (var a in acts)
            {
                var b = new SovButton(a.icon, a.key, a.text, cls);
                var act = a.act;
                b.clicked = () => { var sim = encounter ? encounter.Sim : null; if (sim != null && sim.lordWill > 0 && sim.outcome == CombatOutcome.Running) sim.Intervene(act); };
                parent.Add(b); lordButtons.Add(b);
            }
            autoButton = new SovButton("lord_auto", "V", "Auto", cls);
            autoButton.tooltip = "V — włącz lub wyłącz automat. Shift+V — zachowaj Wolę na bossa otwierającego koniec lochu. Ręczne rozkazy nadal działają.";
            autoButton.clicked = () =>
            {
                if (!encounter) return;
                encounter.reserveFinalWill = false;
                encounter.lordAuto = !encounter.lordAuto;
            };
            parent.Add(autoButton);
            if (layout == "B") return;
            pauseButton = new SovButton(null, "Spc", "Pauza", cls, "II");
            pauseButton.clicked = () => Time.timeScale = Time.timeScale > 0 ? 0 : 1;
            parent.Add(pauseButton);
            if (!grid) return;
            var rl = new SovButton(null, "Q", "Obrót", cls, "<"); rl.clicked = () => { if (director) director.yaw -= 45; }; parent.Add(rl);
            var rr = new SovButton(null, "E", "Obrót", cls, ">"); rr.clicked = () => { if (director) director.yaw += 45; }; parent.Add(rr);
            var zi = new SovButton(null, null, "Zbliż", cls, "+"); zi.clicked = () => { if (director) director.distance = Mathf.Max(director.minDistance, director.distance * 0.85f); }; parent.Add(zi);
            var zo = new SovButton(null, null, "Oddal", cls, "-"); zo.clicked = () => { if (director) director.distance = Mathf.Min(director.maxDistance, director.distance * 1.15f); }; parent.Add(zo);
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.f4Key.wasPressedThisFrame) { int i = System.Array.IndexOf(Layouts, layout); SetLayout(i + 1 < Layouts.Length ? Layouts[i + 1] : ""); }
                if (k.f5Key.wasPressedThisFrame && Active) SetLayout(layout, Factions[(System.Array.IndexOf(Factions, faction) + 1) % Factions.Length]);
                if (Active)
                {
                    if (k.zKey.wasPressedThisFrame) lordButtons.ElementAtOrDefault(0)?.clicked?.Invoke();
                    if (k.xKey.wasPressedThisFrame) lordButtons.ElementAtOrDefault(1)?.clicked?.Invoke();
                    if (k.cKey.wasPressedThisFrame) lordButtons.ElementAtOrDefault(2)?.clicked?.Invoke();
                    if (k.vKey.wasPressedThisFrame)
                    {
                        if (encounter && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed))
                        {
                            encounter.lordAuto = true;
                            encounter.reserveFinalWill = !encounter.reserveFinalWill;
                        }
                        else autoButton?.clicked?.Invoke();
                    }
                }
            }
            if (!Active) return;
            if (!encounter && runner) encounter = runner.encounter;
            var sim = encounter ? encounter.Sim : null;
            model.Read(sim, null, encounter ? encounter.Attempt : 1);
            if (sim != lastSim) { lastSim = sim; deadSeen.Clear(); if (sim != null && model.boss != null) Alert($"{model.boss.name} budzi się", "boss"); }
            BindHeroes(sim);
            BindBoss(sim);
            BindUnit(sim);
            BindLord(sim);
            BindMinimap();
            BindChronicle();
            BindMechanics(sim);
            BindAlerts(sim);
            BindTalk();
            Nameplates(sim);
        }

        Transform ActorOf(int id) => encounter && encounter.actors.TryGetValue(id, out var a) ? a.t : null;

        List<HeroVm> PartyView()
        {
            if (model.party.Count > 0 || !runner || runner.PartyState == null) return model.party;
            var ex = runner.PartyState; var list = new List<HeroVm>();
            for (int i = 0; i < ex.heroes.Count && i < runner.heroes.Count; i++)
            {
                var c = ex.heroes[i];
                list.Add(new HeroVm { id = c.id, name = c.profile?.name ?? c.name, className = c.profile?.spec?.className ?? "", spec = c.profile?.spec?.name ?? "", role = c.role.ToString(), level = c.level, hp = c.hp > 0 ? c.hp : c.maxHp, maxHp = c.maxHp, res = c.maxMana, maxRes = Mathf.Max(1, c.maxMana), resKind = c.profile?.spec?.resource ?? ResourceKind.Mana, alive = true });
            }
            return list;
        }

        Transform HeroTransform(List<HeroVm> party, int i)
        {
            var t = ActorOf(party[i].id);
            if (!t && runner && i < runner.heroes.Count && runner.heroes[i]) t = runner.heroes[i].transform;
            return t;
        }

        void BindHeroes(CombatSim sim)
        {
            var party = PartyView();
            if (layout == "C") party = party.OrderBy(h => h.role == "Tank" ? 0 : h.role == "Healer" ? 1 : 2).ToList();
            var speaking = VoiceDirector.Instance ? VoiceDirector.Instance.SpeakerCombatant : -1;
            for (int i = 0; i < heroes.Count; i++)
            {
                bool on = i < party.Count; Ds.Show(heroes[i], on); if (!on) continue;
                heroes[i].Set(party[i], HeroTransform(party, i), party[i].id == Selected, party[i].id == speaking);
                if (!party[i].alive && sim != null && deadSeen.Add(party[i].id)) Alert($"{party[i].name} poległ", "death");
            }
        }

        void BindBoss(CombatSim sim)
        {
            if (boss == null) return;
            bool on = model.boss != null;
            Ds.Show(boss, on);
            if (on) boss.Set(model.boss, ActorOf(model.boss.id), sim != null ? sim.time : 0);
        }

        void BindUnit(CombatSim sim)
        {
            if (unitPanel == null) return;
            var party = PartyView();
            int idx = party.FindIndex(h => h.id == Selected);
            if (idx < 0) idx = 0;
            bool on = idx < party.Count;
            Ds.Show(unitPanel, on);
            if (!on) return;
            var h = party[idx];
            Ds.Set(unitName, h.name);
            Ds.Set(unitSub, $"{h.className} · {h.spec} · {Sov.RolePl(h.role)} · poziom {h.level}");
            unitHp.SetValue(h.Pct); Ds.Set(unitHp.label, $"{h.hp:0} / {h.maxHp:0}");
            unitRes.SetKind(Sov.ResKind(h.resKind), new[] { "res-mana", "res-rage", "res-energy", "res-focus" });
            unitRes.SetValue(h.maxRes > 0 ? h.res / h.maxRes : 0); Ds.Set(unitRes.label, $"{h.res:0} / {h.maxRes:0}");
            var c = sim?.all.FirstOrDefault(x => x.id == h.id);
            Ds.Set(unitStats, c != null ? $"Moc {c.power:0}   Pancerz {c.armor * 100:0}%   Reakcja {c.reaction * 100:0}%   Wiedza {c.knowledge.Values.DefaultIfEmpty(0).Max() * 100:0}%" : "Poza walką");
            unitPortrait.Set(HeroTransform(party, idx), h.name.Substring(0, 1), h.level, h.Pct, h.alive, !string.IsNullOrEmpty(h.cast), false, Sov.ClassIcon(h.className), 256);
            var keys = Sov.RoleAbilities.TryGetValue(h.role, out var ks) ? ks : System.Array.Empty<string>();
            for (int i = 0; i < unitAbilities.Count; i++)
            {
                var b = unitAbilities[i]; bool has = i < keys.Length; Ds.Show(b, has); if (!has) continue;
                b.SetIcon("ab_" + keys[i]); b.tooltip = Sov.Abilities[keys[i]].name;
                float left = c != null && c.cooldowns.TryGetValue(keys[i], out var ready) ? ready - sim.time : 0;
                b.SetCooldown(Mathf.Max(0, left), Sov.Abilities[keys[i]].cd);
                Sov.States(b, false, !h.alive, left > 0);
            }
        }

        void BindLord(CombatSim sim)
        {
            var plan = encounter && encounter.expedition != null ? encounter.expedition.plan : null;
            int will = sim != null && sim.lordWillStart > 0 ? sim.lordWill : encounter && encounter.expedition != null ? encounter.expedition.lordWill : 0;
            int willMax = Mathf.Max(will, plan?.will ?? 3, 1);
            bool can = sim != null && sim.lordWill > 0 && sim.outcome == CombatOutcome.Running;
            foreach (var b in lordButtons) Sov.States(b, false, !can, false, can && model.boss != null && model.boss.Pct < 0.35f);
            if (autoButton != null)
            {
                Sov.States(autoButton, encounter && encounter.lordAuto);
                autoButton.SetLabel(encounter && encounter.lordAuto && encounter.reserveFinalWill ? "Finał" : "Auto");
            }
            if (pauseButton != null) Sov.States(pauseButton, Time.timeScale == 0);
            if (lordWill != null) { lordWill.SetValue((float)will / willMax); Ds.Set(lordWill.label, $"Wola {will} / {willMax}"); }
            if (lordPips != null)
            {
                while (lordPips.childCount < willMax) Ds.El("sov-pip sov-pip--will", lordPips);
                for (int i = 0; i < lordPips.childCount; i++) { Ds.Show(lordPips[i], i < willMax); Ds.Toggle(lordPips[i], "is-on", i < will); }
            }
            var snap = world ? world.Latest : null; var p = snap?.player;
            if (lordSouls != null) Ds.Set(lordSouls, p != null ? $"{p.souls} dusz · wizyt {p.visits}" : "dusze …");
            if (lordRep != null) Ds.Set(lordRep, p != null ? $"Reputacja {p.rep:0} / 100" : "");
            if (lordPlan != null)
            {
                var rules = plan != null ? plan.Profile : DifficultyRules.Of(Difficulty.Normal);
                string diff = plan == null ? "—" : plan.keyLevel > 0 ? $"Mythic+ {plan.keyLevel}" : plan.difficulty.ToString();
                Ds.Set(lordPlan, $"{plan?.name ?? snap?.planName ?? "plan —"} · {diff} · ilvl {rules.recommendedIlvl}");
            }
            if (lordPortrait != null)
            {
                // the Lord (the player) has no model yet: his seal stands in the frame - never another character's face
                lordPortrait.Set(null, "", 0, 1, true, false, VoiceDirector.Instance && VoiceDirector.Instance.Subtitle != null, "lord_will", 256);
                Sov.SetIcon(lordPortrait.portrait, "res_souls");
            }
            if (expedition != null)
            {
                string room = necropolis && necropolis.Current != null ? necropolis.Current.name : "—";
                string state = runner ? runner.outcome switch { PartyRunner.Outcome.Cleared => "wyprawa ukończona", PartyRunner.Outcome.Running => sim != null ? $"walka · próba {model.attempt}" : "marsz", _ => runner.OutcomeLabel } : "";
                Ds.Set(expedition, $"{room} · {state} · {Sov.Time(runner ? runner.Elapsed : 0)}");
            }
        }

        void BindMinimap()
        {
            if (minimap == null || !necropolis) return;
            var pts = new List<Vector3>();
            if (runner) foreach (var h in runner.heroes) if (h && h.gameObject.activeInHierarchy) pts.Add(h.transform.position);
            if (necropolis.Current != null) visitedRooms.Add(necropolis.Current.name);
            minimap.Set(necropolis, pts, director && director.Focus ? director.Focus.position : Vector3.zero, visitedRooms);
        }
        readonly HashSet<string> visitedRooms = new();

        void BindChronicle()
        {
            if (chronLines.Count == 0) return;
            var lines = encounter ? encounter.feed : null;
            int n = lines == null ? 0 : Mathf.Min(chronLines.Count, lines.Count);
            for (int i = 0; i < chronLines.Count; i++)
            {
                string s = i < n ? Strip(lines[lines.Count - n + i]) : "";
                if (s.Length > 90) s = s.Substring(0, 88) + "…";
                Ds.Set(chronLines[i], s);
            }
        }

        void BindMechanics(CombatSim sim)
        {
            if (mechLines.Count == 0) return;
            var L = new List<string>();
            var b = model.boss;
            if (b != null)
            {
                if (!string.IsNullOrEmpty(b.cast)) L.Add($"{(b.castInterruptible ? "⚡ przerwij" : "⛔ nieprzerywalne")}: {b.cast} · {b.castLeft:0.0} s");
                L.Add(b.enraged ? "Szał bossa trwa" : $"Szał za {Sov.Time(b.enrageLeft)}");
                if (!string.IsNullOrEmpty(b.phase)) L.Add($"Faza: {b.phase}");
                foreach (var m in b.phaseMarks) if (b.Pct >= m) { L.Add($"Następna faza przy {m * 100:0}% (teraz {b.Pct * 100:0}%)"); break; }
            }
            var tgt = model.party.FirstOrDefault(h => h.bossTarget);
            if (tgt != null) L.Add($"Cel bossa: {tgt.name}");
            foreach (var h in model.party) if (h.alive && h.Pct < 0.3f) L.Add($"Krytyczne zdrowie: {h.name} {h.Pct * 100:0}%");
            if (L.Count == 0) L.Add(sim == null ? "Brak walki – drużyna w marszu." : "Walka bez mechanik bossa.");
            for (int i = 0; i < mechLines.Count; i++) { Ds.Show(mechLines[i], i < L.Count); if (i < L.Count) Ds.Set(mechLines[i], L[i]); }
        }

        void Alert(string text, string kind) { alertQueue.Add((text, Time.unscaledTime + 6f, kind)); if (alertQueue.Count > 6) alertQueue.RemoveAt(0); }

        void BindAlerts(CombatSim sim)
        {
            if (necropolis && necropolis.Current != null && necropolis.Current.name != alertRoom)
            {
                if (alertRoom != null) Alert($"Intruzi wchodzą: {necropolis.Current.name}", "room");
                alertRoom = necropolis.Current.name;
            }
            alertQueue.RemoveAll(a => a.until < Time.unscaledTime);
            for (int i = 0; i < alertLines.Count; i++)
            {
                int j = alertQueue.Count - alertLines.Count + i;
                bool on = j >= 0 && j < alertQueue.Count; Ds.Show(alertLines[i], on); if (!on) continue;
                Ds.Set(alertLines[i], alertQueue[j].text);
                foreach (var k in new[] { "room", "death", "boss" }) Ds.Toggle(alertLines[i], "is-" + k, alertQueue[j].kind == k);
            }
        }
        string alertRoom;

        void BindTalk()
        {
            if (talk == null) return;
            var v = VoiceDirector.Instance;
            if (!v || v.Subtitle == null) { talk.Set(null, null, 0, 0, null); return; }
            talk.Set(v.SpeakerName, v.Subtitle, v.Progress, v.Loudness, encounter && v.SpeakerCombatant >= 0 ? ActorOf(v.SpeakerCombatant) : null);
        }

        static readonly string[] PlateKinds = { "hp", "hp-boss", "hp-foe" };

        void Nameplates(CombatSim sim)
        {
            var cam = Camera.main;
            int used = 0;
            if (sim != null && cam && encounter && Root?.panel != null)
                foreach (var a in encounter.actors.Values)
                {
                    if (!a.t || !a.c.Alive || a.c.isBoss) continue;
                    var wp = a.t.position + Vector3.up * 2.2f;
                    if (cam.WorldToViewportPoint(wp).z < 0) continue;
                    var pp = RuntimePanelUtils.CameraTransformWorldToPanel(Root.panel, wp, cam);
                    if (used >= plates.Count) { var r = Ds.El("sov-plate", nameLayer); var b = new SovBar("hp", "sov-plate__bar"); r.Add(b); plates.Add((r, b)); }
                    var (root, bar) = plates[used++];
                    Ds.Show(root, true);
                    root.style.left = pp.x; root.style.top = pp.y;
                    bar.SetValue(a.c.Pct);
                    bar.SetKind(a.c.side == Side.Party ? "hp" : "hp-foe", PlateKinds);
                    Ds.Toggle(root, "is-selected", a.c.id == Selected);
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

        /// <summary>True when the pointer is over an interactive V2 element (world input must ignore the click/scroll).</summary>
        public static bool PointerOver(Vector2 screen)
        {
            var h = Instance;
            if (!h || !h.Active || h.Document == null || h.Document.rootVisualElement?.panel == null) return false;
            var panel = h.Document.rootVisualElement.panel;
            var p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            var picked = panel.Pick(p);
            return picked != null && picked != h.Document.rootVisualElement && picked != h.Root;
        }
    }
}
