using System.Collections.Generic;
using DungeonSovereign.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace DungeonSovereign.UI.Hud
{
    /// <summary>
    /// VIS-04 (U09): Dungeon Sovereign UI component library for the V2 HUD prototypes. Every component is pure
    /// presentation: look = USS classes (SovHud_Common.uss, SovHud_Kit.uss generated with the faction textures by
    /// tools/ui/vis_frames.py, SovHud_Layout{A,B,C}.uss); values = HudModel / runtime state passed in by SovHud.
    /// Interaction states are classes: is-hover (pointer), is-pressed, is-selected, is-disabled, is-cooldown, is-warning,
    /// is-critical - the same eight states for every button-like element.
    /// </summary>
    public static class Sov
    {
        public static Texture2D Icon(string key) => string.IsNullOrEmpty(key) ? null : Resources.Load<Texture2D>("UI/V2/Icons/" + key);

        public static VisualElement IconEl(string cls, VisualElement parent, string key)
        {
            var e = Ds.El(cls, parent);
            SetIcon(e, key);
            return e;
        }

        public static void SetIcon(VisualElement e, string key)
        {
            var t = Icon(key);
            var want = t ? new StyleBackground(t) : new StyleBackground(StyleKeyword.None);
            if (e.style.backgroundImage != want) e.style.backgroundImage = want;
        }

        public static string ClassIcon(string className) => HudModel.ClassShort.TryGetValue(className ?? "", out var s) ? "class_" + s : "class_warrior";

        public static string RoleIcon(string role) => role switch
        {
            "Tank" => "role_tank", "Healer" => "role_healer", "Ranged" => "role_ranged", "Caster" => "role_caster", _ => "role_melee",
        };

        public static string RolePl(string role) => role switch
        {
            "Tank" => "obrońca", "Healer" => "uzdrowiciel", "Ranged" => "strzelec", "Caster" => "mag bojowy", _ => "wojownik",
        };

        public static string ResIcon(ResourceKind k) => k switch
        {
            ResourceKind.Rage => "res_rage", ResourceKind.Energy => "res_energy", ResourceKind.Focus => "res_focus", _ => "res_mana",
        };

        public static string ResKind(ResourceKind k) => k switch
        {
            ResourceKind.Rage => "res-rage", ResourceKind.Energy => "res-energy", ResourceKind.Focus => "res-focus", _ => "res-mana",
        };

        /// <summary>Hero abilities as the simulation uses them (cooldown keys and totals in CombatSim), with Polish names.</summary>
        public static readonly Dictionary<string, (string name, float cd)> Abilities = new()
        {
            ["wall"] = ("Mur tarcz", 30), ["taunt"] = ("Prowokacja", 8), ["slam"] = ("Uderzenie tarczą", 6), ["thunder"] = ("Grom", 10),
            ["dispel"] = ("Rozproszenie", 8), ["ward"] = ("Osłona", 40), ["group"] = ("Leczenie grupy", 10), ["focus"] = ("Modlitwa", 75),
            ["backstab"] = ("Cios w plecy", 5), ["volley"] = ("Salwa", 10), ["blizzard"] = ("Zamieć", 15), ["evocation"] = ("Przywołanie mocy", 60),
        };

        public static readonly Dictionary<string, string[]> RoleAbilities = new()
        {
            ["Tank"] = new[] { "slam", "taunt", "thunder", "wall" },
            ["Healer"] = new[] { "group", "dispel", "ward", "focus" },
            ["Melee"] = new[] { "backstab" },
            ["Ranged"] = new[] { "volley" },
            ["Caster"] = new[] { "blizzard", "evocation" },
        };

        public static void States(VisualElement e, bool selected = false, bool disabled = false, bool cooldown = false, bool warning = false, bool critical = false)
        {
            Ds.Toggle(e, "is-selected", selected); Ds.Toggle(e, "is-disabled", disabled); Ds.Toggle(e, "is-cooldown", cooldown);
            Ds.Toggle(e, "is-warning", warning); Ds.Toggle(e, "is-critical", critical);
        }

        /// <summary>Pointer hover/pressed classes for any element (UI Toolkit pseudo-states do not reach custom classes).</summary>
        public static void Interactive(VisualElement e)
        {
            e.pickingMode = PickingMode.Position;
            e.RegisterCallback<PointerEnterEvent>(_ => e.AddToClassList("is-hover"));
            e.RegisterCallback<PointerLeaveEvent>(_ => { e.RemoveFromClassList("is-hover"); e.RemoveFromClassList("is-pressed"); });
            e.RegisterCallback<PointerDownEvent>(_ => e.AddToClassList("is-pressed"));
            e.RegisterCallback<PointerUpEvent>(_ => e.RemoveFromClassList("is-pressed"));
        }

        public static string Time(float s) => s >= 60 ? $"{(int)(s / 60)}:{(int)(s % 60):00}" : s >= 10 ? $"{s:0}" : $"{s:0.0}";
    }

    /// <summary>Panel with the faction frame (9-slice) and optional title band and corner ornaments.</summary>
    public sealed class SovPanel : VisualElement
    {
        public readonly VisualElement body;
        public readonly Label title;
        public SovPanel(string cls, string titleText = null, bool corners = false, bool thin = false)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList(thin ? "sov-panel-thin" : "sov-panel");
            foreach (var c in cls.Split(' ')) if (c.Length > 0) AddToClassList(c);
            if (titleText != null) title = Ds.Text("sov-panel__title", this, titleText);
            body = Ds.El("sov-panel__body", this);
            if (corners) foreach (var k in new[] { "tl", "tr", "bl", "br" }) Ds.El("sov-corner sov-corner--" + k, this);
        }
    }

    /// <summary>Square command/ability button: icon, key hint, cooldown veil with seconds, label; eight states.</summary>
    public sealed class SovButton : VisualElement
    {
        readonly VisualElement icon, veil;
        readonly Label cd, key, label;
        public System.Action clicked;
        public SovButton(string iconKey, string keyHint = null, string text = null, string extra = "", string glyph = null)
        {
            AddToClassList("sov-btn"); if (extra.Length > 0) foreach (var c in extra.Split(' ')) AddToClassList(c);
            icon = Sov.IconEl("sov-btn__icon", this, iconKey);
            if (glyph != null) Ds.Text("sov-btn__glyph", this, glyph);   // camera/pause: plain sign, no borrowed ability art
            veil = Ds.El("sov-btn__veil", this);
            cd = Ds.Text("sov-btn__cd", this);
            key = Ds.Text("sov-btn__key", this, keyHint ?? "");
            label = Ds.Text("sov-btn__label", this, text ?? "");
            Ds.Show(key, !string.IsNullOrEmpty(keyHint)); Ds.Show(label, !string.IsNullOrEmpty(text));
            Sov.Interactive(this);
            RegisterCallback<ClickEvent>(e => { if (!ClassListContains("is-disabled")) clicked?.Invoke(); e.StopPropagation(); });
        }

        public void SetIcon(string k) => Sov.SetIcon(icon, k);
        public void SetLabel(string s) { Ds.Set(label, s ?? ""); Ds.Show(label, !string.IsNullOrEmpty(s)); }

        public void SetCooldown(float left, float total)
        {
            float f = total > 0 ? Mathf.Clamp01(left / total) : 0;
            veil.style.height = Length.Percent(f * 100f);
            Ds.Set(cd, f <= 0 ? "" : left >= 1 ? Mathf.CeilToInt(left).ToString() : left.ToString("0.0"));
            Ds.Toggle(this, "is-cooldown", f > 0);
        }
    }

    /// <summary>Bar with the kit's frame and fill textures (kind = hp, hp-foe, hp-boss, res-*, cast, cast-locked, will, rep).</summary>
    public sealed class SovBar : VisualElement
    {
        readonly VisualElement fill, marks, trail;
        public readonly Label label;
        float value = -1, trailValue = -1;
        public SovBar(string kind, string extra = "")
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("sov-bar"); AddToClassList(kind); if (extra.Length > 0) AddToClassList(extra);
            Ds.El("sov-bar__back", this);
            trail = Ds.El("sov-bar__trail", this);
            fill = Ds.El("sov-bar__fill", this);
            marks = Ds.El("sov-bar__marks", this);
            Ds.El("sov-bar__frame", this);
            label = Ds.Text("sov-bar__label", this);
        }

        /// <summary>Value 0..1; a pale trail follows lost health so a hit reads at a glance.</summary>
        public void SetValue(float v)
        {
            v = Mathf.Clamp01(v);
            if (trailValue < 0) trailValue = v;   // a freshly built bar shows no damage trail
            trailValue = v > trailValue ? v : Mathf.MoveTowards(trailValue, v, UnityEngine.Time.unscaledDeltaTime * 0.35f);
            trail.style.width = Length.Percent(trailValue * 100f);
            if (Mathf.Abs(v - value) < 0.0005f) return;
            value = v;
            fill.style.width = Length.Percent(v * 100f);
        }

        public void SetKind(string kind, IEnumerable<string> all)
        {
            foreach (var k in all) Ds.Toggle(this, k, k == kind);
        }

        public void SetMarks(IList<float> at)
        {
            if (marks.childCount == at.Count) return;
            marks.Clear();
            foreach (var a in at) { var m = Ds.El("sov-bar__mark", marks); m.style.left = Length.Percent(a * 100f); }
        }
    }

    /// <summary>Live portrait (PortraitStudio RenderTexture) inside the kit frame; low-health pulse, death veil, cast glow,
    /// speaking ring, level badge. Square or round (B).</summary>
    public sealed class SovPortrait : VisualElement
    {
        public readonly DsPortrait portrait;
        readonly Label level;
        readonly VisualElement dead, hurt, emblem;
        public SovPortrait(string extra = "", bool round = false)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("sov-portrait"); if (round) AddToClassList("sov-portrait--round"); if (extra.Length > 0) AddToClassList(extra);
            portrait = new DsPortrait("sov-portrait__live"); Add(portrait);
            hurt = Ds.El("sov-portrait__hurt", this);
            dead = Ds.El("sov-portrait__dead", this);
            Ds.El("sov-portrait__frame", this);
            emblem = Ds.El("sov-portrait__emblem", this);
            level = Ds.Text("sov-portrait__level", this);
        }

        public void Set(Transform actor, string fallback, int lvl, float hpPct, bool alive, bool casting, bool speaking, string emblemIcon, int size = 256)
        {
            portrait.Bind(actor, fallback, size);
            Ds.Set(level, lvl > 0 ? lvl.ToString() : "");
            Ds.Show(level, lvl > 0);
            Ds.Toggle(this, "is-low", alive && hpPct < 0.35f);
            Ds.Toggle(this, "is-dead", !alive);
            Ds.Toggle(this, "is-casting", alive && casting);
            Ds.Toggle(this, "is-speaking", speaking);
            Sov.SetIcon(emblem, emblemIcon);
            if (portrait.Handle != null) { portrait.Handle.SetDead(!alive); portrait.Handle.SetHealth(hpPct); portrait.Handle.SetCasting(alive && casting); }   // VIS-05
        }
    }

    /// <summary>Hero module: portrait, name, class/role icons, HP + resource bars, cast bar, status icons, longest cooldown.
    /// Variants by class: sov-hero--card (A column), --intruder (B), --compact (C).</summary>
    public sealed class SovHeroModule : VisualElement
    {
        public readonly SovPortrait portrait;
        readonly Label nameLabel, sub, castLabel;
        readonly SovBar hp, res, cast;
        readonly VisualElement statuses, role, castRow;
        readonly SovButton cd;
        public int heroId = -1;
        public SovHeroModule(string variant, bool round = false)
        {
            AddToClassList("sov-hero"); AddToClassList(variant);
            Sov.Interactive(this);
            portrait = new SovPortrait("sov-hero__portrait", round); Add(portrait);
            var col = Ds.El("sov-hero__info", this);
            var head = Ds.El("sov-hero__head", col);
            role = Ds.El("sov-hero__role", head);
            nameLabel = Ds.Text("sov-hero__name", head);
            sub = Ds.Text("sov-hero__sub", col);
            hp = new SovBar("hp", "sov-hero__hp"); col.Add(hp);
            res = new SovBar("res-mana", "sov-hero__res"); col.Add(res);
            castRow = Ds.El("sov-hero__castrow", col);
            cast = new SovBar("cast", "sov-hero__cast"); castRow.Add(cast);
            castLabel = Ds.Text("sov-hero__castlabel", castRow);
            statuses = Ds.El("sov-hero__statuses", col);
            cd = new SovButton(null, null, null, "sov-btn--mini sov-hero__cd"); Add(cd);
            cd.pickingMode = PickingMode.Ignore;
        }

        static readonly string[] ResKinds = { "res-mana", "res-rage", "res-energy", "res-focus" };

        public void Set(HeroVm h, Transform actor, bool selected, bool speaking)
        {
            heroId = h.id;
            Ds.Set(nameLabel, h.name);
            Ds.Set(sub, $"{h.className} · {h.spec}");
            Sov.SetIcon(role, Sov.RoleIcon(h.role));
            hp.SetValue(h.Pct); Ds.Set(hp.label, h.alive ? $"{h.hp:0}" : "poległ");
            res.SetKind(Sov.ResKind(h.resKind), ResKinds); res.SetValue(h.maxRes > 0 ? h.res / h.maxRes : 0);
            bool casting = !string.IsNullOrEmpty(h.cast);
            Ds.Show(castRow, casting); if (casting) { cast.SetValue(h.castPct); Ds.Set(castLabel, Sov.Abilities.TryGetValue(h.cast, out var ab) ? ab.name : h.cast); }
            portrait.Set(actor, h.name.Length > 0 ? h.name.Substring(0, 1) : "?", h.level, h.Pct, h.alive, casting, speaking, Sov.ClassIcon(h.className), 192);
            // statuses as icons (kind → icon), seconds in the tooltip text
            int n = h.states.Count;
            while (statuses.childCount < n) Ds.El("sov-status", statuses);
            for (int i = 0; i < statuses.childCount; i++)
            {
                var e = statuses[i]; bool on = i < n; Ds.Show(e, on); if (!on) continue;
                var s = h.states[i];
                Sov.SetIcon(e, s.kind == "target" ? "boss_cast" : "st_" + s.kind);
                e.tooltip = s.label;
            }
            bool hasCd = h.cdKey != null && h.cdLeft > 0;
            Ds.Show(cd, hasCd);
            if (hasCd) { cd.SetIcon("ab_" + h.cdKey); cd.SetCooldown(h.cdLeft, h.cdTotal); }
            Sov.States(this, selected, false, false, h.alive && h.Pct < 0.5f && h.Pct >= 0.25f, h.alive && h.Pct < 0.25f);
            Ds.Toggle(this, "is-dead", !h.alive);
            Ds.Toggle(this, "is-target", h.bossTarget);
        }
    }

    /// <summary>Boss frame: emblem socket with live portrait, name, phase name, HP bar with phase marks, cast bar
    /// (interruptible or locked), optional encounter timer + enrage clock and phase tracker (C).</summary>
    public sealed class SovBossFrame : VisualElement
    {
        readonly SovPortrait portrait;
        readonly Label nameLabel, phase, pct, castName, timer, enrage;
        readonly SovBar hp, cast;
        readonly VisualElement castRow, tracker, clocks;
        public SovBossFrame(string variant)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("sov-boss"); AddToClassList(variant);
            portrait = new SovPortrait("sov-boss__portrait", true); Add(portrait);
            var col = Ds.El("sov-boss__col", this);
            var head = Ds.El("sov-boss__head", col);
            nameLabel = Ds.Text("sov-boss__name", head);
            phase = Ds.Text("sov-boss__phase", head);
            hp = new SovBar("hp-boss", "sov-boss__hp"); col.Add(hp);
            pct = Ds.Text("sov-boss__pct", hp);
            castRow = Ds.El("sov-boss__castrow", col);
            Sov.IconEl("sov-boss__casticon", castRow, "boss_cast");
            cast = new SovBar("cast", "sov-boss__cast"); castRow.Add(cast);
            castName = Ds.Text("sov-boss__castname", cast);
            clocks = Ds.El("sov-boss__clocks", this);
            var t1 = Ds.El("sov-clock", clocks); Sov.IconEl("sov-clock__icon", t1, "lord_auto"); timer = Ds.Text("sov-clock__text", t1);
            var t2 = Ds.El("sov-clock sov-clock--enrage", clocks); Sov.IconEl("sov-clock__icon", t2, "boss_enrage"); enrage = Ds.Text("sov-clock__text", t2);
            tracker = Ds.El("sov-boss__tracker", col);
        }

        static readonly string[] CastKinds = { "cast", "cast-locked" };

        public void Set(BossVm b, Transform actor, float fightTime)
        {
            Ds.Set(nameLabel, b.name);
            Ds.Set(phase, string.IsNullOrEmpty(b.phase) ? "" : b.phase);
            hp.SetValue(b.Pct); hp.SetMarks(b.phaseMarks);
            Ds.Set(pct, $"{b.Pct * 100:0}%"); Ds.Set(hp.label, $"{b.hp:0} / {b.maxHp:0}");
            bool casting = !string.IsNullOrEmpty(b.cast);
            Ds.Toggle(castRow, "is-off", !casting);
            if (casting)
            {
                cast.SetValue(b.castPct); cast.SetKind(b.castInterruptible ? "cast" : "cast-locked", CastKinds);
                Ds.Set(castName, $"{b.cast}{(b.castInterruptible ? "" : " · nieprzerywalne")}  {b.castLeft:0.0} s");
            }
            Ds.Set(timer, Sov.Time(fightTime));
            Ds.Set(enrage, b.enraged ? "SZAŁ" : Sov.Time(b.enrageLeft));
            Ds.Toggle(this, "is-enraged", b.enraged);
            Ds.Toggle(clocks, "is-warning", !b.enraged && b.enrageLeft < 30);
            // phase tracker: one pip per phase threshold + the current
            int phases = b.phaseMarks.Count + 1;
            while (tracker.childCount < phases) Ds.El("sov-pip", tracker);
            int cur = 0; foreach (var m in b.phaseMarks) if (b.Pct < m) cur++;
            for (int i = 0; i < tracker.childCount; i++) { Ds.Show(tracker[i], i < phases); Ds.Toggle(tracker[i], "is-on", i == cur); Ds.Toggle(tracker[i], "is-done", i < cur); }
            portrait.Set(actor, "☠", 0, b.Pct, b.alive, casting, false, "boss_phase", 256);
        }
    }

    /// <summary>Minimap built from the real room layout (NecropolisWorld rooms: anchor position and footprint), the current
    /// room, visited rooms, living heroes as dots and the camera focus. Plain percent-positioned elements (Painter2D drew
    /// nothing in CP030).</summary>
    public sealed class SovMinimap : VisualElement
    {
        readonly VisualElement map, focus;
        readonly List<VisualElement> rooms = new(), dots = new();
        Rect bounds; bool built;
        public SovMinimap(string extra = "")
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("sov-minimap"); if (extra.Length > 0) AddToClassList(extra);
            Ds.El("sov-minimap__back", this);
            map = Ds.El("sov-minimap__map", this);
            focus = Ds.El("sov-minimap__focus", map);
            Ds.El("sov-minimap__frame", this);
        }

        Vector2 P(Vector3 w) => new((w.x - bounds.xMin) / bounds.width, 1 - (w.z - bounds.yMin) / bounds.height);

        public void Set(Architect.View.NecropolisWorld world, IList<Vector3> heroes, Vector3 camFocus, ICollection<string> visited)
        {
            if (!world || world.rooms.Count == 0) return;
            if (!built)
            {
                float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
                foreach (var r in world.rooms)
                {
                    if (!r.anchor) continue; var p = r.anchor.position;
                    x0 = Mathf.Min(x0, p.x - r.size.x / 2); x1 = Mathf.Max(x1, p.x + r.size.x / 2);
                    z0 = Mathf.Min(z0, p.z - r.size.z / 2); z1 = Mathf.Max(z1, p.z + r.size.z / 2);
                }
                float s = Mathf.Max(x1 - x0, z1 - z0) * 1.08f;
                bounds = new Rect((x0 + x1) / 2 - s / 2, (z0 + z1) / 2 - s / 2, s, s);
                foreach (var r in world.rooms)
                {
                    var e = Ds.El("sov-minimap__room", map); e.tooltip = r.name;
                    if (r.anchor)
                    {
                        var c = P(r.anchor.position);
                        float w = r.size.x / bounds.width, h = r.size.z / bounds.height;
                        e.style.left = Length.Percent((c.x - w / 2) * 100); e.style.top = Length.Percent((c.y - h / 2) * 100);
                        e.style.width = Length.Percent(w * 100); e.style.height = Length.Percent(h * 100);
                    }
                    rooms.Add(e);
                }
                built = true;
            }
            for (int i = 0; i < rooms.Count; i++)
            {
                var r = world.rooms[i];
                Ds.Toggle(rooms[i], "is-current", world.Current == r);
                Ds.Toggle(rooms[i], "is-visited", visited != null && visited.Contains(r.name));
            }
            while (dots.Count < heroes.Count) dots.Add(Ds.El("sov-minimap__dot", map));
            for (int i = 0; i < dots.Count; i++)
            {
                bool on = i < heroes.Count; Ds.Show(dots[i], on); if (!on) continue;
                var p = P(heroes[i]); dots[i].style.left = Length.Percent(p.x * 100); dots[i].style.top = Length.Percent(p.y * 100);
            }
            var f = P(camFocus); focus.style.left = Length.Percent(f.x * 100); focus.style.top = Length.Percent(f.y * 100);
        }
    }
}
